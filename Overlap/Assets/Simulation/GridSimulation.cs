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
        Reset, LevelStart, Death, TutorialComplete, Goal, KnotCollected, Rescued, TrialComplete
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
        public bool HasStep(Cell c)
        {
            if (!Arcade || c.Y < 0 || c.Y > FinishRow) return false;
            if (c.Y == 0) return c.X >= 1 && c.X < Edge;
            // The first two pieces teach the bridge. Build the rest together.
            if (Streak != 0) return false;
            if (c.Y <= 2) return c.X == 1;
            if (Tutorial) return c.Y >= 4 && Math.Abs(c.X) < Edge;
            if (c.Y == 4) return c.X == 1;
            if (c.Y == 5) return c.X == 0 || c.X == 1;
            return c.Y == 6 && c.X == 0;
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
        public bool HasSecondChance { get; private set; }
        private Stage Stage => Recording.Sequence.At(Streak);
        public Cell Runner { get; private set; }
        public Cell Shooter { get; private set; }
        public int SupportId { get; private set; }
        public Shape Preview { get; private set; }
        public bool PreviewHasKnot => !Tutorial && !Finished && shotsFired == KnotShot - 1;
        public RoundState State { get; private set; } = RoundState.Ready;
        public bool RolesSwapped => Streak % 2 != 0;
        public bool Finished => State == RoundState.Death || State == RoundState.Results;
        public IReadOnlyList<Piece> Pieces { get; }
        // Valid until the next Step. Consume in order, even during frame catch-up.
        public IReadOnlyList<GridEvent> Events { get; }

        public GridSimulation(uint seed, bool tutorial = false, FocusSettings focus = null,
            StageSequence sequence = null, bool arcade = false)
        {
            Focus = new SharedFocus(focus ?? FocusSettings.Default);
            Recording = new Replay(seed, tutorial, Focus.Settings,
                tutorial ? StageSequence.Default : sequence ?? StageSequence.Default, arcade);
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
            Runner = new Cell(Edge, 0);
            SupportId = 0;
            Shooter = new Cell(-Edge, Arcade ? (Streak == 0 ? 3 : 1) : ShooterStartRow);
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
                    // Reserve the right three interior columns for the repair staircase.
                    // Vertical Row and Plus, all others upright, fit in the two leftmost columns.
                    turns = shape == Shape.Row || shape == Shape.Plus ? 1 : 0;
                    x = -Edge + (shape == Shape.Square || shape == Shape.Row || shape == Shape.Plus ? 1 : 2);
                }
                Spawn(shape, turns, new Cell(x, SpawnRow), new Cell(0, -1), !Tutorial && stageAge / interval == 1);
            }
            // A shot can deliver a knot to a rider, even on a tick they step away.
            CollectKnots();

            Cell delta;
            if ((input & Buttons.Left) != 0) delta = new Cell(-1, 0);
            else if ((input & Buttons.Right) != 0) delta = new Cell(1, 0);
            else if ((input & Buttons.Up) != 0) delta = new Cell(0, 1);
            else if ((input & Buttons.Down) != 0) delta = new Cell(0, -1);
            else return;

            Cell target = Runner + delta;
            int id = SupportAt(target);
            if (id == 0)
            {
                Emit(Change.Blocked, target);
                return;
            }

            Runner = target;
            SupportId = id;
            Emit(Change.Step, Runner, id);
            CollectKnots();
            ResolveBoundary();
        }

        private void CollectKnots()
        {
            if (SupportId == 0 || Runner.Y <= DeathRow || Tutorial) return;
            for (int i = 0; i < pieces.Count; i++)
            {
                var piece = pieces[i];
                if (!(piece.Knot is Cell cell) || cell.X != Runner.X || cell.Y != Runner.Y) continue;
                pieces[i] = piece.Collect();
                Emit(Change.KnotCollected, cell, piece.Id);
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
                var muzzle = Shooter + new Cell(right ? 0 : Tutorial && !Arcade ? 6 : 2 * Edge, 0);
                var velocity = new Cell(right ? 1 : -1, 0);
                Spawn(Preview, 0, muzzle + velocity, velocity, PreviewHasKnot);
                shotsFired++;
                Shape next = (Shape)Next(5);
                Preview = (Arcade && Tutorial) || (Repaired && shotsFired <= GoalRow) ? Shape.Row : next;
            }
        }

        private void Spawn(Shape shape, int turns, Cell origin, Cell velocity, bool hasKnot)
        {
            var piece = new Piece(++lastId, shape, turns, origin, velocity, Tick, boardTime, hasKnot);
            pieces.Add(piece);
            Emit(Change.Spawn, origin, piece.Id);
        }

        private bool ResolveBoundary()
        {
            // Side exits never spend a rescue.
            if (Math.Abs(Runner.X) >= Edge || (Tutorial && Runner.Y <= DeathRow))
            {
                Runner = new Cell(Edge, 0);
                SupportId = 0;
                Emit(Change.Reset, Runner);
                return true;
            }
            if (Runner.Y > DeathRow && Runner.Y < FinishRow) return false;

            if (Runner.Y <= DeathRow)
            {
                if (HasSecondChance)
                {
                    HasSecondChance = false;
                    Runner = new Cell(Edge, 0);
                    SupportId = 0;
                    Emit(Change.Rescued, Runner);
                    return true;
                }
                State = RoundState.Death;
                ClearBoard();
                Streak = 0;
                Emit(Change.Death, Runner);
                return true;
            }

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
                if (Stage.GrantSecondChance && sequence.SecondChanceEnabled) HasSecondChance = true;
            }
            Streak++;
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
