using System;
using System.Collections.Generic;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

namespace Overlap.Qa
{
    // Exhaust all runner choices for one fixed shooter + Focus timeline. The
    // probe waits at spawn, so it never ends the stage or changes the timeline.
    internal sealed class GoalWindows
    {
        private static readonly (Cell delta, Buttons tap)[] Moves =
        {
            (new Cell(-1, 0), Left), (new Cell(1, 0), Right),
            (new Cell(0, 1), Up), (new Cell(0, -1), Down)
        };

        // A rider's piece and unit identify the exact position after each carry.
        // Store a predecessor only on steps, so we can replay the earliest clear.
        private readonly List<(int parent, int tick, Buttons tap)> steps =
            new List<(int, int, Buttons)> { default };
        private Dictionary<int, int> riders = new Dictionary<int, int>();
        private Dictionary<int, int> next = new Dictionary<int, int>();
        private readonly int[,] oldest;
        private int lastGoal, consecutive;

        public int First => Route?.Length ?? 0;
        public int Count { get; private set; }
        public int Longest { get; private set; }
        public Buttons[] Route { get; private set; }

        public GoalWindows(int edge)
        {
            oldest = new int[edge * 2, GridSimulation.GoalRow - GridSimulation.DeathRow + 1];
        }

        private static int Unit(Piece piece, int index) => 4 * piece.Id - index;

        // Call after Step, once per tick from an empty Game stage.
        public void Observe(GridSimulation probe, int tick)
        {
            int edge = probe.Edge;
            Array.Clear(oldest, 0, oldest.Length);
            next.Clear();
            foreach (var piece in probe.Pieces)
            for (int i = 0; i < 4; i++)
            {
                Cell c = piece.Unit(i);
                if (Math.Abs(c.X) >= edge || c.Y <= GridSimulation.DeathRow || c.Y > GridSimulation.GoalRow)
                    continue;
                ref int first = ref oldest[c.X + edge, c.Y - GridSimulation.DeathRow];
                if (first == 0) first = Unit(piece, i);
            }

            // Waiting at spawn subsumes all side resets and possible rescues.
            Visit(new Cell(edge - 1, 0), default, 0, Left);
            foreach (var piece in probe.Pieces)
            for (int i = 0; i < 4; i++)
            {
                int unit = Unit(piece, i);
                if (!riders.TryGetValue(unit, out int parent)) continue;
                Cell c = piece.Unit(i);
                if (Math.Abs(c.X) >= edge || c.Y <= GridSimulation.DeathRow) continue;
                next[unit] = parent; // wait or blocked move
                foreach (var move in Moves) Visit(c + move.delta, piece, parent, move.tap);
            }
            (riders, next) = (next, riders);

            void Visit(Cell target, Piece current, int parent, Buttons tap)
            {
                if (Math.Abs(target.X) >= edge || target.Y <= GridSimulation.DeathRow) return;
                int dest = oldest[target.X + edge, target.Y - GridSimulation.DeathRow];
                if (dest == 0) return;
                if (target.Y == GridSimulation.GoalRow)
                {
                    if (lastGoal == tick) return;
                    Count++;
                    consecutive = lastGoal + 1 == tick ? consecutive + 1 : 1;
                    Longest = Math.Max(Longest, consecutive);
                    lastGoal = tick;
                    if (Route != null) return;
                    Route = new Buttons[tick];
                    Route[tick - 1] = tap;
                    for (int n = parent; n != 0; n = steps[n].parent)
                        Route[steps[n].tick - 1] = steps[n].tap;
                    return;
                }

                // Like SupportAt, prefer the existing ride over an older overlap.
                if (current.Id != 0)
                for (int j = 0; j < 4; j++)
                {
                    Cell other = current.Unit(j);
                    if (other.X == target.X && other.Y == target.Y) dest = Unit(current, j);
                }
                if (next.ContainsKey(dest)) return;
                next.Add(dest, steps.Count);
                steps.Add((parent, tick, tap));
            }
        }
    }
}
