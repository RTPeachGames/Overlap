using System;
using System.Collections.Generic;

namespace Overlap.Simulation
{
    [Flags]
    public enum Buttons : ushort
    {
        None = 0, Left = 1, Right = 2, Up = 4, Down = 8,
        ShooterUp = 16, ShooterDown = 32, FireRight = 64, FireLeft = 128,
        Focus = 256
    }

    public enum RoundState { Ready, Active, Success, Transition, Paused, Death, Results }

    public enum Change
    {
        Spawn, Move, Despawn, ShooterMove, Carry, Step, Blocked,
        Reset, LevelStart, Death, TutorialComplete, Goal, KnotCollected, Rescued, TrialComplete, Damage, HeartCollected
    }

    public readonly struct GridEvent
    {
        public readonly int Tick, PieceId;
        public readonly Change Kind;
        public readonly RoundState State;
        public readonly Cell Position;

        internal GridEvent(int tick, RoundState state, Change kind, Cell position, int pieceId)
        {
            Tick = tick;
            State = state;
            Kind = kind;
            Position = position;
            PieceId = pieceId;
        }
    }

    public sealed partial class GridSimulation
    {
        public const int InitialEdge = 3, ExpandedEdge = 6;
        private static readonly int[] NarrowLanes = { 0 };
        private static readonly int[] WideLanes = { 0, 2, -2 };
        private static readonly int[] LateLanes = { 0, 2, -2, 3, -3 };
        public const int DeathRow = -4, GoalRow = 16, SpawnRow = 19;
        public const double TickSeconds = 0.1, ArcadeSeconds = 0.075;
        public double StepSeconds => Arcade ? ArcadeSeconds : TickSeconds;
        public bool Arcade => Recording.Arcade;
        public int FinishRow => Arcade && Tutorial ? 5 : GoalRow;
        public const int Landing = -1;

        // Fixed steps are safe resting places. Moving pieces take priority on overlap.
        public bool HasStep(Cell c) => FixedBlock(c).HasValue;

        public Shape? FixedBlock(Cell c)
        {
            if (!Arcade || c.Y < 0 || c.Y > FinishRow || Math.Abs((long)c.X) >= Edge) return null;
            if (c.Y == 0) return c.X * HomeSide >= 1 ? (Tutorial ? Shape.Plus : Shape.Hook) : (Shape?)null;
            if (UsesHearts && Edge == ExpandedEdge)
            {
                // Three separated islands. Mirror the crossing without moving the entry ledge.
                int x = RolesSwapped ? c.X : -c.X;
                if ((c.Y == 3 || c.Y == 4) && (x == 2 || x == 3)) return Shape.Square;
                if ((c.Y == 8 && x >= -3 && x <= -1) || (c.Y == 7 && x == -2)) return Shape.Plus;
                if ((x == 2 && c.Y >= 11 && c.Y <= 13) || (c.Y == 11 && x == 1)) return Shape.Hook;
                return null;
            }
            if (Streak != 0) return null;
            if (c.Y <= 2 && c.X == 1) return Tutorial ? Shape.Plus : Shape.Hook;
            if (Tutorial) return c.Y >= 4 ? Shape.Plus : (Shape?)null;
            if ((c.Y == 4 && c.X == 1) || (c.Y == 5 && (c.X == 0 || c.X == 1)) ||
                (c.Y == 6 && c.X == 0)) return Shape.ZigZag;
            return null;
        }
        public const int ShooterPeriod = 2, CooldownTicks = 10;
        // Prototype budget per stage. Missed offers expire with the piece.
        public const int KnotBonusMs = 2000;
        public const int RescuePenaltyMs = 5000;
        private const int ShooterStartRow = 11;
        private const int KnotShot = 3;
        private const Buttons Fire = Buttons.FireLeft | Buttons.FireRight;

        private readonly List<Piece> pieces = new List<Piece>();
        private readonly List<GridEvent> events = new List<GridEvent>();
        private uint random;
        private int lastId, lastFire, levelStart, shotsFired;
        // Hundredths of a board tick. Preserve fractional progress across speed changes.
        private long boardTime, stageStart;
        public SharedFocus Focus { get; }
        public bool ShooterActsNext => (Tick + 1) % ShooterPeriod == 0;
        public int CooldownRemaining => Math.Max(0, lastFire + CooldownTicks - Tick);
        public bool CanFireNext => ShooterActsNext && CooldownRemaining <= 1;

        public Replay Recording { get; }
        public int Tick => Recording.Ticks;
        public bool Tutorial => Recording.Tutorial;
        public int Streak { get; private set; }
        public int Edge { get; private set; }
        private int[] Lanes => Edge != ExpandedEdge ? NarrowLanes :
            Streak < Recording.Sequence.ExpansionStage ? WideLanes : LateLanes;
        // Version 8 shares one pool between both seats. Amounts use integer halves.
        public bool UsesHearts => !Tutorial && Recording.Format >= 8;
        public int HalfHearts { get; private set; }
        public int HeartSlots { get; private set; }
        public int NextHeartStage => !UsesHearts || Streak >= 9 ? 0 : (Streak / 3 + 1) * 3;
        public static int HeartAward(int cleared) => cleared == 3 ? 1 : cleared == 6 ? 2 : cleared == 9 ? 3 : 0;
        public bool HasSecondChance { get; private set; }
        private Stage Stage => Recording.Sequence.At(Streak);
        public Cell Runner { get; private set; }
        public Cell Shooter { get; private set; }
        public int SupportId { get; private set; }
        public Shape Preview { get; private set; }
        public bool PreviewHasKnot => PreviewBonus == Pickup.Clock;
        public Pickup PreviewBonus
        {
            get
            {
                if (Tutorial || Finished) return Pickup.None;
                if (Recording.Format < 9) return shotsFired == KnotShot - 1 ? Pickup.Clock : Pickup.None;
                return shotsFired == 0 ? Pickup.Clock : shotsFired == 3 ? Pickup.Heart : Pickup.None;
            }
        }
        // Keep the side stable through the final hit even after the streak resets.
        public int HomeSide { get; private set; } = 1;
        public Cell Home => new Cell(HomeSide * Edge, 0);
        public RoundState State { get; private set; } = RoundState.Ready;
        public bool RolesSwapped => Streak % 2 != 0;
        public bool Finished => State == RoundState.Death || State == RoundState.Results;
        public IReadOnlyList<Piece> Pieces { get; }
        // Valid until the next Step. Consume in order, even during frame catch-up.
        public IReadOnlyList<GridEvent> Events { get; }

        public GridSimulation(uint seed, bool tutorial = false, FocusSettings focus = null,
            StageSequence sequence = null, bool arcade = false)
            : this(seed, tutorial, focus, sequence, arcade ? Replay.Version : 6) { }

        internal GridSimulation(uint seed, bool tutorial, FocusSettings focus, StageSequence sequence, int format)
        {
            Focus = new SharedFocus(focus ?? FocusSettings.Default);
            Recording = new Replay(seed, tutorial, Focus.Settings,
                tutorial ? StageSequence.Default : sequence ?? StageSequence.Default, format);
            HeartSlots = UsesHearts ? 2 : 0;
            HalfHearts = HeartSlots * 2;
            Pieces = pieces.AsReadOnly();
            Events = events.AsReadOnly();
            random = seed;
            PrepareRound();
        }

        private int Next(int count)
        {
            // Fixed 32-bit LCG, including seed zero. Use high bits for small ranges.
            random = unchecked(1664525u * random + 1013904223u);
            return (int)(((ulong)random * (uint)count) >> 32);
        }

        private void Emit(Change kind, Cell position, int id = 0) =>
            events.Add(new GridEvent(Tick, State, kind, position, id));

        private void PrepareRound()
        {
            levelStart = lastFire = Tick;
            stageStart = boardTime;
            shotsFired = 0;
            Edge = Tutorial ? 2 : Streak + 1 >= Recording.Sequence.ExpansionStage ? ExpandedEdge : InitialEdge;
            Repaired = false;
            Preview = (Shape)Next(5);
            HomeSide = Recording.Format >= 9 && RolesSwapped ? -1 : 1;
            Runner = Home;
            SupportId = 0;
            Shooter = new Cell(-Home.X, Arcade ? (Streak == 0 ? 3 : 1) : ShooterStartRow);
            if (Arcade)
            {
                lastFire -= CooldownTicks;
                if (Streak == 0) Preview = Shape.Row;
            }
            State = RoundState.Ready;
            if (!Tutorial) ValidateRoute();
        }

        public void SetPaused(bool paused)
        {
            if (paused && (State == RoundState.Ready || State == RoundState.Active))
                State = RoundState.Paused;
            else if (!paused && State == RoundState.Paused)
                State = Tick == levelStart ? RoundState.Ready : RoundState.Active;
        }

        public void Step(Buttons input = Buttons.None)
        {
            events.Clear();
            if (State == RoundState.Ready) State = RoundState.Active;
            if (State != RoundState.Active) return;
            Recording.Append(input);
            int advance = Focus.Step(!Tutorial && (input & Buttons.Focus) != 0);
            boardTime += advance;
            MovePieces(advance);
            if (SupportId != 0 && ResolveBoundary())
            {
                if (Finished) return;
                // Edge/tutorial reset consumes the runner action only.
                input &= Fire | Buttons.ShooterUp | Buttons.ShooterDown;
            }

            UpdateShooter(input);
            long stageAge = boardTime - stageStart;
            int interval = (Tutorial ? 35 : Stage.SpawnTicks) * 100;
            if (!(Tutorial && Arcade) && stageAge % interval < advance)
            {
                int[] lanes = Lanes;
                int x = lanes[Next(lanes.Length)];
                Shape shape = Tutorial ? Shape.Row : Stage.FallingShape(Next(Stage.Pattern.Length));
                int turns = Tutorial ? 1 : Next(4);
                if (Repaired && Tick - levelStart <= RouteTicks)
                {
                    // Reserve the home side for the repair staircase.
                    // Vertical Row and Plus, all others upright, fit in the two opposite columns.
                    turns = shape == Shape.Row || shape == Shape.Plus ? 1 : 0;
                    bool extendsRight = shape == Shape.Square || shape == Shape.Row || shape == Shape.Plus;
                    x = -Home.X + HomeSide * (extendsRight == (HomeSide > 0) ? 1 : 2);
                }
                Spawn(shape, turns, new Cell(x, SpawnRow), new Cell(0, -1), !Tutorial && stageAge / interval == 1 ? Pickup.Clock : Pickup.None);
            }
            // A shot can deliver a pickup to a rider, even on a tick they step away.
            CollectBonuses();

            Cell delta;
            if ((input & Buttons.Left) != 0) delta = new Cell(-1, 0);
            else if ((input & Buttons.Right) != 0) delta = new Cell(1, 0);
            else if ((input & Buttons.Up) != 0) delta = new Cell(0, 1);
            else if ((input & Buttons.Down) != 0) delta = new Cell(0, -1);
            else return;

            Cell target = Runner + delta;
            // The off-board starting spot is safe until the runner actually enters.
            if (SupportId != 0 && (UsesHearts || IsHome(target)) && Math.Abs(target.X) >= Edge)
            {
                Runner = target;
                if (IsHome(target)) Emit(Change.Step, Runner);
                ResolveBoundary();
                return;
            }
            int id = SupportAt(target);
            if (id == 0)
            {
                Emit(Change.Blocked, target);
                return;
            }

            Runner = target;
            SupportId = id;
            Emit(Change.Step, Runner, id);
            CollectBonuses();
            ResolveBoundary();
        }

        private void CollectBonuses()
        {
            if (SupportId == 0 || Runner.Y <= DeathRow || Tutorial) return;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                if (!(piece.BonusCell is Cell cell) || cell.X != Runner.X || cell.Y != Runner.Y) continue;
                pieces[i] = piece.Collect();
                if (piece.Bonus == Pickup.Heart)
                {
                    HalfHearts += 2;
                    HeartSlots = Math.Max(HeartSlots, (HalfHearts + 1) / 2);
                    Emit(Change.HeartCollected, cell, piece.Id);
                }
                else Emit(Change.KnotCollected, cell, piece.Id);
            }
        }

        // Pieces pass through each other. Keep an existing ride, otherwise oldest wins.
        public int SupportAt(Cell target)
        {
            if (Math.Abs((long)target.X) >= Edge || target.Y < DeathRow || target.Y > GoalRow)
                return 0;
            int first = 0;
            foreach (Piece piece in pieces)
            {
                for (int i = 0; i < 4; i++)
                {
                    Cell c = piece.Unit(i);
                    if (c.X != target.X || c.Y != target.Y) continue;
                    if (piece.Id == SupportId) return piece.Id;
                    if (first == 0) first = piece.Id;
                    break;
                }
            }
            return first == 0 && HasStep(target) ? Landing : first;
        }

        private void MovePieces(int advance)
        {
            // One hundredth of a board tick equals one nominal millisecond.
            int period = Tutorial ? 700 : Stage.MoveMilliseconds;
            for (int i = 0; i < pieces.Count; i++)
            {
                Piece piece = pieces[i];
                long clock = piece.Falling ? boardTime : boardTime - piece.BoardBirth;
                // Crossed a period boundary, even when the speed does not divide 100.
                if (clock % period >= advance) continue;
                pieces[i] = piece = piece.Advance();
                Emit(Change.Move, piece.Origin, piece.Id);
                if (SupportId == piece.Id)
                {
                    Runner += piece.Velocity;
                    Emit(Change.Carry, Runner, piece.Id);
                }
                if (!piece.HasExited(Edge)) continue;
                Emit(Change.Despawn, piece.Origin, piece.Id);
                pieces.RemoveAt(i--);
            }
        }

        private void UpdateShooter(Buttons input)
        {
            if (Tick % ShooterPeriod != 0) return;

            int dy = ((input & Buttons.ShooterUp) != 0 ? 1 : 0)
                   - ((input & Buttons.ShooterDown) != 0 ? 1 : 0);
            int row = Shooter.Y + dy;
            if (dy != 0 && row > (Tutorial && Arcade ? -1 : DeathRow) && row <= FinishRow)
            {
                Shooter += new Cell(0, dy);
                Emit(Change.ShooterMove, Shooter);
            }
            if ((input & Fire) != 0 && CooldownRemaining == 0)
            {
                lastFire = Tick;
                bool right = (input & Buttons.FireRight) != 0;
                // The jam shoots from x + 6 even on the narrower tutorial board.
                var muzzle = new Cell(right ? -Edge : Tutorial && !Arcade ? 6 - Edge : Edge, Shooter.Y);
                var velocity = new Cell(right ? 1 : -1, 0);
                Spawn(Preview, 0, muzzle + velocity, velocity, PreviewBonus);
                shotsFired++;
                Shape next = (Shape)Next(5);
                Preview = (Arcade && Tutorial) || (Repaired && shotsFired <= GoalRow) ? Shape.Row : next;
            }
        }

        private void Spawn(Shape shape, int turns, Cell origin, Cell velocity, Pickup bonus)
        {
            var piece = new Piece(++lastId, shape, turns, origin, velocity, Tick, boardTime, bonus);
            pieces.Add(piece);
            Emit(Change.Spawn, origin, piece.Id);
        }

        private bool IsHome(Cell cell) => Recording.Format >= 9 && cell.Y == 0 && cell.X == Home.X;

        private bool ResolveBoundary()
        {
            if (IsHome(Runner))
            {
                // Step or ride home without a damage event, freeze or lingering attachment.
                SupportId = 0;
                return true;
            }
            bool wall = Math.Abs(Runner.X) >= Edge;
            if (wall || Runner.Y <= DeathRow)
            {
                if (UsesHearts)
                {
                    HalfHearts = Math.Max(0, HalfHearts - (wall ? 1 : 2));
                    Emit(Change.Damage, Runner);
                    if (HalfHearts == 0) return Die();
                }
                else if (!wall && !Tutorial && !HasSecondChance) return Die();

                bool rescue = !wall && HasSecondChance;
                if (rescue) HasSecondChance = false;
                Runner = Home;
                SupportId = 0;
                Emit(rescue ? Change.Rescued : Change.Reset, Runner);
                return true;
            }
            if (Runner.Y < FinishRow) return false;

            // Commit the goal and handoff in one tick. No animation callback can score.
            State = RoundState.Success;
            Emit(Change.Goal, Runner);
            State = RoundState.Transition;
            ClearBoard();
            if (Tutorial)
            {
                State = RoundState.Results;
                Emit(Change.TutorialComplete, Runner);
                return true;
            }
            var sequence = Recording.Sequence;
            if (Streak < sequence.Stages.Count)
            {
                if (Stage.GrantFocus) Focus.Grant();
                if (!UsesHearts && Stage.GrantSecondChance && sequence.SecondChanceEnabled) HasSecondChance = true;
            }
            Streak++;
            if (UsesHearts)
            {
                int earned = HeartAward(Streak);
                HeartSlots += earned;
                HalfHearts += earned * 2;
            }
            if (sequence.FiniteTrial && Streak == sequence.Stages.Count)
            {
                State = RoundState.Results;
                Emit(Change.TrialComplete, Runner);
                return true;
            }
            PrepareRound();
            Emit(Change.LevelStart, Runner);
            return true;
        }

        private bool Die()
        {
            State = RoundState.Death;
            ClearBoard();
            Streak = 0;
            Emit(Change.Death, Runner);
            return true;
        }

        private void ClearBoard()
        {
            foreach (Piece piece in pieces) Emit(Change.Despawn, piece.Origin, piece.Id);
            pieces.Clear();
            SupportId = 0;
            lastFire = Tick;
        }

        // Scene navigation is outside the replay. Stop ticks before requesting a load.
        public void EndRun()
        {
            events.Clear();
            State = RoundState.Results;
            ClearBoard();
            Streak = 0;
        }
    }
}
