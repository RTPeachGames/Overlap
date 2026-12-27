using System;
using System.Collections.Generic;

namespace Overlap.Simulation
{
    public sealed partial class GridSimulation
    {
        // Eleven shooter turns to reach row zero, then one shot per row through the goal.
        private const int RouteTicks = ShooterStartRow * ShooterPeriod + GoalRow * CooldownTicks + 1;
        public bool Repaired { get; private set; }
        public IReadOnlyList<Buttons> StageRoute { get; private set; } = Array.Empty<Buttons>();

        // Empty-board probe. Keep the global fall phase, shooter parity, Focus and RNG
        // after drawing the preview. Only relative piece age and ID order matter.
        private GridSimulation(GridSimulation start)
        {
            Focus = start.Focus.Snapshot();
            Recording = new Replay(start.Recording.Seed, false, Focus.Settings, start.Recording.Sequence, start.Recording.Format);
            HeartSlots = start.HeartSlots;
            HalfHearts = start.HalfHearts;
            if (start.Tick % ShooterPeriod != 0) Recording.Append(Buttons.None);
            levelStart = Tick;
            lastFire = Tick - (start.Tick - start.lastFire);
            stageStart = boardTime = start.boardTime;
            random = start.random;
            Streak = start.Streak;
            Edge = start.Edge;
            HomeSide = start.HomeSide;
            Runner = start.Runner;
            Shooter = start.Shooter;
            Preview = start.Preview;
            Repaired = start.Repaired;
            Pieces = pieces.AsReadOnly();
            Events = events.AsReadOnly();
        }

        private void ValidateRoute()
        {
            var route = FindRoute();
            if (route == null)
            {
                Repaired = true;
                Preview = Shape.Row;
                route = FindRoute();
                if (route == null) throw new InvalidOperationException("Invalid repair staircase.");
            }
            StageRoute = Array.AsReadOnly(route);
        }

        // Shooter inputs fix the entire piece timeline. The idle probe never leaves
        // spawn. Each alternative runner rides one particular unit until stepping.
        private Buttons[] FindRoute()
        {
            var probe = new GridSimulation(this);
            var inputs = new Buttons[RouteTicks];
            var oldest = new int[2 * Edge, GoalRow - DeathRow + 1];
            // At most one shot and one fall per tick. Zero denotes no unit/path.
            var paths = new int[8 * RouteTicks + 1];
            var next = new int[paths.Length];
            var history = new List<(int parent, int tick, Buttons move)> { default, default };
            int parityDelay = probe.Tick;
            int firstShot = Shooter.Y * ShooterPeriod + parityDelay;
            for (int t = 0; t < inputs.Length; t++)
            {
                int sinceShot = t + 1 - firstShot;
                if (t >= parityDelay && probe.ShooterActsNext)
                {
                    if (sinceShot <= 0) inputs[t] |= Buttons.ShooterDown;
                    if (sinceShot >= 0 && sinceShot % CooldownTicks == 0) inputs[t] |= HomeSide > 0 ? Buttons.FireLeft : Buttons.FireRight;
                    if (sinceShot > 0 && sinceShot % CooldownTicks == ShooterPeriod) inputs[t] |= Buttons.ShooterUp;
                }
                probe.Step(inputs[t]);
                Array.Clear(oldest, 0, oldest.Length);
                Array.Clear(next, 0, next.Length);
                foreach (var piece in probe.pieces)
                for (int i = 0; i < 4; i++)
                {
                    Cell c = piece.Unit(i);
                    if (Math.Abs(c.X) >= Edge || c.Y <= DeathRow || c.Y > GoalRow) continue;
                    int unit = 4 * piece.Id - i;
                    // Waiting on a specific unit includes its carry. Discard exits.
                    next[unit] = paths[unit];
                    if (oldest[c.X + Edge, c.Y - DeathRow] == 0)
                        oldest[c.X + Edge, c.Y - DeathRow] = unit;
                }

                // At most one runner tap every two ticks. Waiting at spawn is always safe.
                if (probe.Tick % 2 == 0)
                {
                    int entry = oldest[HomeSide > 0 ? 2 * Edge - 1 : 1, -DeathRow];
                    if (entry != 0 && next[entry] == 0)
                    {
                        next[entry] = history.Count;
                        history.Add((1, t, HomeSide > 0 ? Buttons.Left : Buttons.Right));
                    }
                    foreach (var piece in probe.pieces)
                    for (int i = 0; i < 4; i++)
                    {
                        int unit = 4 * piece.Id - i;
                        if (paths[unit] == 0 || next[unit] == 0) continue;
                        Cell c = piece.Unit(i);
                        foreach (var step in Steps)
                        {
                            Cell target = c + step.delta;
                            if (Math.Abs(target.X) >= Edge) continue;
                            int dest = oldest[target.X + Edge, target.Y - DeathRow];
                            if (dest == 0) continue;
                            // Mirror SupportAt's preference for the current piece.
                            for (int j = 0; j < 4; j++)
                            {
                                Cell other = piece.Unit(j);
                                if (other.X == target.X && other.Y == target.Y) dest = 4 * piece.Id - j;
                            }
                            if (next[dest] != 0) continue;
                            next[dest] = history.Count;
                            history.Add((paths[unit], t, step.button));
                            if (target.Y != GoalRow) continue;
                            for (int node = next[dest]; node > 1; node = history[node].parent)
                                inputs[history[node].tick] |= history[node].move;
                            Array.Resize(ref inputs, t + 1);
                            return inputs;
                        }
                    }
                }
                (paths, next) = (next, paths);
            }
            return null;
        }

        private static readonly (Cell delta, Buttons button)[] Steps =
        {
            (new Cell(0, 1), Buttons.Up), (new Cell(1, 0), Buttons.Right), (new Cell(-1, 0), Buttons.Left)
        };
    }
}
