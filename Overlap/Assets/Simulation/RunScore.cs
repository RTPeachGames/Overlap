using System;
using System.Collections.Generic;

namespace Overlap.Simulation
{
    public readonly struct RunResult
    {
        public readonly int StagesCleared;
        public readonly long ElapsedMs, BonusMs, PenaltyMs, LastClearAdjustedMs;
        public long AdjustedMs => Math.Max(0, ElapsedMs - BonusMs + PenaltyMs);

        internal RunResult(int stages, long elapsed, long bonus, long penalty, long lastClear)
        {
            StagesCleared = stages;
            ElapsedMs = elapsed;
            BonusMs = bonus;
            PenaltyMs = penalty;
            LastClearAdjustedMs = lastClear;
        }

        // Best first. Compare the same completed distance, excluding the failed attempt.
        public static int CompareEndless(RunResult a, RunResult b)
        {
            int stages = b.StagesCleared.CompareTo(a.StagesCleared);
            return stages != 0 ? stages : a.LastClearAdjustedMs.CompareTo(b.LastClearAdjustedMs);
        }
    }

    // One instance per Game scene. Sample the same real timestamp for all ticks in a frame.
    public sealed class RunScore
    {
        private readonly HashSet<string> eventIds = new HashSet<string>();
        private readonly List<(string Id, int DeltaMs)> adjustments = new List<(string, int)>();
        private double lastSample, activeSince, bankedSeconds;
        private bool active, finished;
        private long bonus, penalty, lastClear;
        private int stages;

        public IReadOnlyList<(string Id, int DeltaMs)> Adjustments { get; }
        public RunResult Result
        {
            get
            {
                double seconds = bankedSeconds + (active ? lastSample - activeSince : 0);
                return new RunResult(stages, (long)Math.Round(seconds * 1000), bonus, penalty, lastClear);
            }
        }

        public RunScore() => Adjustments = adjustments.AsReadOnly();

        // The previous state owns the interval ending now. Ready already accepts input.
        // Bank whole intervals only at boundaries, never round or accumulate per frame.
        public void Observe(double now, RoundState state, int streak)
        {
            if (finished || now < lastSample) return;
            lastSample = now;
            bool playing = state == RoundState.Ready || state == RoundState.Active;
            if (playing != active)
            {
                if (active) bankedSeconds += now - activeSince;
                else activeSince = now;
                active = playing;
            }

            // GridSimulation clears its streak on death and navigation.
            if (streak > stages)
            {
                stages = streak;
                lastClear = Result.AdjustedMs;
            }
            finished = state == RoundState.Death || state == RoundState.Results;
        }

        // Stable, run-unique source ID. Negative for a collectible, positive for a penalty.
        public bool TryAdjust(string eventId, int deltaMs)
        {
            if (!active || deltaMs == 0 || string.IsNullOrWhiteSpace(eventId) || !eventIds.Add(eventId))
                return false;
            adjustments.Add((eventId, deltaMs));
            if (deltaMs < 0) bonus -= deltaMs;
            else penalty += deltaMs;
            return true;
        }
    }
}
