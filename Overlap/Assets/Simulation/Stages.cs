using System;
using System.Collections.Generic;

namespace Overlap.Simulation
{
    // Inspector data. Pattern is a weighted draw from the run's seeded stream.
    [Serializable]
    public struct Stage
    {
        internal const string Shapes = "SRPZH"; // Shape enum order
        public string Pattern;
        public int MoveMilliseconds;
        public int SpawnTicks;
        public bool GrantFocus;
        public bool GrantSecondChance;

        public Stage(string pattern, int moveMilliseconds, int spawnTicks,
            bool grantFocus = false, bool grantSecondChance = false)
        {
            Pattern = pattern;
            MoveMilliseconds = moveMilliseconds;
            SpawnTicks = spawnTicks;
            GrantFocus = grantFocus;
            GrantSecondChance = grantSecondChance;
        }

        internal Shape FallingShape(int index) => (Shape)Shapes.IndexOf(Pattern[index]);

        internal bool Valid()
        {
            if (string.IsNullOrEmpty(Pattern) || Pattern.Length > 32 ||
                MoveMilliseconds < 500 || MoveMilliseconds > 700 ||
                SpawnTicks < 15 || SpawnTicks > 20) return false;
            foreach (char symbol in Pattern)
                if (Shapes.IndexOf(symbol) < 0) return false;
            return true;
        }
    }

    // Snapshot once. Inspector edits cannot change the run or its replay mid-stage.
    public sealed class StageSequence
    {
        public const int MaxStages = 32;
        public const int DefaultExpansionStage = 4;
        public static Stage[] InitialStages() => new[]
        {
            new Stage("SRPZH", 700, 20, grantFocus: true),
            new Stage("SRPZH", 700, 20),
            new Stage("SRPZHZ", 680, 19, grantSecondChance: true),
            new Stage("SRPZHZH", 670, 18, grantFocus: true),
            new Stage("PZHZH", 650, 17)
        };

        public static readonly StageSequence Default = new StageSequence(InitialStages());
        public IReadOnlyList<Stage> Stages { get; }
        public int ExpansionStage { get; }
        public bool FiniteTrial { get; }
        public bool SecondChanceEnabled { get; }

        public StageSequence(Stage[] stages, bool finiteTrial = false, bool secondChanceEnabled = false,
            int expansionStage = DefaultExpansionStage)
        {
            if (expansionStage < 2 || expansionStage > MaxStages)
                throw new ArgumentOutOfRangeException(nameof(expansionStage));
            ExpansionStage = expansionStage;
            if (stages == null || stages.Length == 0 || stages.Length > MaxStages)
                throw new ArgumentException($"Expected 1 to {MaxStages} stages.");
            for (int i = 0; i < stages.Length; i++)
                if (!stages[i].Valid()) throw new ArgumentException($"Invalid pattern or timing for stage {i + 1}.");
            Stages = Array.AsReadOnly((Stage[])stages.Clone());
            FiniteTrial = finiteTrial;
            SecondChanceEnabled = secondChanceEnabled;
        }

        // Endless continues the last challenge without repeating its milestone.
        internal Stage At(int cleared) => Stages[Math.Min(cleared, Stages.Count - 1)];
    }
}
