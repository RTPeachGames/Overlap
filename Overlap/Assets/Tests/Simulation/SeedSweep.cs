using System;
using System.Collections.Generic;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

namespace Overlap.Qa
{
    internal enum Policy { Witness, Mash, Deliberate, Delayed }

    // One comparison at a stage boundary. Every attempt replays the same prefix
    // including the RNG, odd/even shooter phase and carried resources.
    internal sealed class SeedSweep
    {
        private readonly Buttons[] timeline;
        private readonly uint seed;
        private readonly StageSequence sequence;
        private readonly int stage;
        public readonly GoalWindows Windows;
        public readonly Replay Pattern;
        public readonly int Edge, StartTick;
        public readonly bool Repaired;

        private GridSimulation Start()
        {
            var game = new GridSimulation(seed, sequence: sequence);
            for (int i = 1; i < stage; i++)
            {
                foreach (Buttons input in game.StageRoute) game.Step(input);
                if (game.Streak != i || game.State != RoundState.Ready)
                    throw new InvalidOperationException($"Stage {i} prefix failed.");
            }
            return game;
        }

        public SeedSweep(uint seed, StageSequence sequence, int stage, int ticks, int focusTick)
        {
            this.seed = seed;
            this.sequence = sequence;
            this.stage = stage;
            var probe = Start();
            StartTick = probe.Tick;
            Edge = probe.Edge;
            Repaired = probe.Repaired;
            Windows = new GoalWindows(Edge);
            timeline = new Buttons[ticks];
            var shooter = new ControlBuffer();
            // Start the staircase at the same parity as StageRoute. Tap fire
            // one tick early and let the real buffer decide when to consume it.
            int firstShot = probe.Shooter.Y * GridSimulation.ShooterPeriod + StartTick % 2;
            for (int t = 1; t <= ticks; t++)
            {
                double now = t * GridSimulation.TickSeconds;
                int age = t - firstShot;
                if (t > StartTick % 2 && age <= 0 && probe.ShooterActsNext) Tap(shooter, ShooterDown, now);
                if (age >= -1 && (age + 1) % GridSimulation.CooldownTicks == 0) Tap(shooter, FireLeft, now);
                if (age > 0 && age % GridSimulation.CooldownTicks == GridSimulation.ShooterPeriod)
                    Tap(shooter, ShooterUp, now);
                if (t == focusTick) Tap(shooter, Focus, now);
                timeline[t - 1] = shooter.ReadNext(probe, now);
                probe.Step(timeline[t - 1]);
                Windows.Observe(probe, t);
            }
            Pattern = probe.Recording;
        }

        private static void Tap(ControlBuffer buffer, Buttons button, double now)
        {
            buffer.Press(button, now);
            buffer.Release(button);
        }

        private static Buttons Decide(GridSimulation game, Policy policy, int tick)
        {
            if (policy != Policy.Mash && tick % 2 != 0) return None;
            if (game.SupportId == 0) return Left;
            if (policy == Policy.Mash) return tick % 2 == 0 ? Up : Right;
            if (game.SupportAt(game.Runner + new Cell(0, 1)) != 0) return Up;
            return game.SupportAt(game.Runner + new Cell(1, 0)) != 0 ? Right : None;
        }

        public sealed class Attempt
        {
            public Replay Trace;
            public string Outcome;
            public int Ticks, Shots, Blocked, Steps, Resets, FocusTicks, StockBefore, StockAfter;
            public RunResult Score;
        }

        public Attempt Run(Policy policy, int delay = 0)
        {
            if (policy == Policy.Witness && Windows.Route == null)
                throw new InvalidOperationException("No route within this window.");
            var game = Start();
            var score = new RunScore();
            score.Observe(0, game.State, 0);
            var attempt = new Attempt { Trace = game.Recording, StockBefore = game.Focus.Charges };
            var runner = new ControlBuffer();
            var pending = new Queue<Buttons>();
            for (int t = 1; t <= timeline.Length; t++)
            {
                double now = t * GridSimulation.TickSeconds;
                Buttons input = timeline[t - 1];
                if (policy == Policy.Witness)
                    input |= Windows.Route[t - 1];
                else
                {
                    pending.Enqueue(Decide(game, policy, t));
                    if (policy != Policy.Delayed || pending.Count > delay)
                    {
                        Buttons tap = pending.Dequeue();
                        if (tap != None) Tap(runner, tap, now);
                    }
                    input |= runner.ReadNext(game, now);
                }

                game.Step(input);
                if (game.Focus.ActiveTicks > 0) attempt.FocusTicks++;
                foreach (var e in game.Events)
                {
                    switch (e.Kind)
                    {
                        // Carry can kill the runner before a buffered shot launches.
                        case Change.Spawn when e.Position.Y != GridSimulation.SpawnRow:
                            attempt.Shots++;
                            break;
                        case Change.Step: attempt.Steps++; break;
                        case Change.Blocked: attempt.Blocked++; break;
                        case Change.Reset: attempt.Resets++; break;
                        case Change.KnotCollected:
                            score.TryAdjust($"knot:{e.PieceId}", -GridSimulation.KnotBonusMs);
                            break;
                        case Change.Rescued:
                            score.TryAdjust($"rescue:{e.Tick}", GridSimulation.RescuePenaltyMs);
                            break;
                    }
                }
                bool cleared = game.Streak == stage;
                score.Observe(now, game.State, cleared ? 1 : 0);
                if (cleared || game.Finished) break;
            }
            attempt.Score = score.Result;
            attempt.StockAfter = game.Focus.Charges;
            attempt.Ticks = game.Tick - StartTick;
            attempt.Outcome = game.Streak == stage ? "clear" : game.Finished ? "death" : "timeout";
            if (policy == Policy.Witness && (attempt.Outcome != "clear" || attempt.Ticks != Windows.First))
                throw new InvalidOperationException("Earliest route did not replay.");
            if (attempt.Outcome == "clear" && (Windows.First == 0 || attempt.Ticks < Windows.First))
                throw new InvalidOperationException("Runner beat the reachability bound.");
            return attempt;
        }
    }
}
