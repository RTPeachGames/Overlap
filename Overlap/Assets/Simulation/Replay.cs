using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace Overlap.Simulation
{
    // One scene run. Omit idle ticks but keep duration, including trailing silence.
    public sealed class Replay
    {
        public const int Version = 9;
        internal int Format { get; }
        public bool Arcade => Format >= 7;
        public GridSimulation CreateGame() => new GridSimulation(Seed, Tutorial, Focus, Sequence, Format);
        public uint Seed { get; }
        public bool Tutorial { get; }
        public FocusSettings Focus { get; }
        public StageSequence Sequence { get; }
        public int Ticks { get; private set; }

        private readonly List<(int tick, Buttons input)> inputs = new List<(int, Buttons)>();

        internal Replay(uint seed, bool tutorial, FocusSettings focus, StageSequence sequence, int format)
        {
            Format = format;
            Seed = seed;
            Tutorial = tutorial;
            Focus = focus;
            Sequence = sequence;
        }

        internal void Append(Buttons input)
        {
            Ticks++;
            if (input != Buttons.None) inputs.Add((Ticks, input));
        }

        public override string ToString()
        {
            var text = new StringBuilder();
            int mode = Tutorial ? 1 : 0;
            text.Append(FormattableString.Invariant($"Overlap {Format} {Seed} {mode} {Ticks} "));
            text.Append(FormattableString.Invariant($"{Focus.Capacity} {Focus.DurationTicks} {Focus.SpeedPercent} {Focus.RechargeTicks}\n"));
            if (!Tutorial)
            {
                text.Append(FormattableString.Invariant($"Stages {Sequence.Stages.Count} {(Sequence.FiniteTrial ? 1 : 0)} {(Sequence.SecondChanceEnabled ? 1 : 0)} {Sequence.ExpansionStage}\n"));
                foreach (var stage in Sequence.Stages)
                    text.Append(FormattableString.Invariant($"{stage.Pattern} {stage.MoveMilliseconds} {stage.SpawnTicks} {(stage.GrantFocus ? 1 : 0)} {(stage.GrantSecondChance ? 1 : 0)}\n"));
            }
            foreach (var item in inputs)
                text.Append(FormattableString.Invariant($"{item.tick} {(ushort)item.input}\n"));
            return text.ToString();
        }

        public static Replay Parse(string text)
        {
            using var reader = new StringReader(text);
            string[] header = (reader.ReadLine() ?? "").Split(' ');
            if (header.Length != 9 || header[0] != "Overlap" || (header[1] != "6" && header[1] != "7" && header[1] != "8" && header[1] != Version.ToString(CultureInfo.InvariantCulture)) ||
                Number(header[3]) > 1 || Number(header[4]) > int.MaxValue)
                throw new FormatException("Invalid or incompatible replay header.");

            var focus = new FocusSettings(Positive(header[5]), Positive(header[6]), Positive(header[7], 99),
                Positive(header[8]));
            bool tutorial = Number(header[3]) == 1;
            var result = new Replay(Number(header[2]), tutorial, focus,
                tutorial ? StageSequence.Default : ReadStages(reader), (int)Number(header[1]))
            {
                Ticks = (int)Number(header[4])
            };
            uint previous = 0;
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                string[] row = line.Split(' ');
                if (row.Length != 2) throw new FormatException("Expected tick and input.");
                uint tick = Number(row[0]), mask = Number(row[1]);
                if (tick <= previous || tick > result.Ticks || mask == 0 || mask > 511)
                    throw new FormatException("Invalid tick order, duration or input.");
                result.inputs.Add(((int)tick, (Buttons)mask));
                previous = tick;
            }
            return result;
        }

        private static StageSequence ReadStages(StringReader reader)
        {
            string[] header = (reader.ReadLine() ?? "").Split(' ');
            if (header.Length != 5 || header[0] != "Stages") throw new FormatException("Expected stages.");
            var stages = new Stage[Positive(header[1], StageSequence.MaxStages)];
            for (int i = 0; i < stages.Length; i++)
            {
                string[] row = (reader.ReadLine() ?? "").Split(' ');
                if (row.Length != 5) throw new FormatException("Expected a stage definition.");
                stages[i] = new Stage(row[0], Positive(row[1]), Positive(row[2]), Flag(row[3]), Flag(row[4]));
                if (!stages[i].Valid()) throw new FormatException("Invalid stage.");
            }
            int expansion = Positive(header[4], StageSequence.MaxStages);
            if (expansion < 2) throw new FormatException("Expansion must follow the first stage.");
            return new StageSequence(stages, Flag(header[2]), Flag(header[3]), expansion);
        }

        private static bool Flag(string value) => value == "1" ? true :
            value == "0" ? false : throw new FormatException("Expected 0 or 1.");

        private static int Positive(string value, int max = int.MaxValue)
        {
            uint number = Number(value);
            if (number == 0 || number > max) throw new FormatException("Invalid positive setting.");
            return (int)number;
        }

        private static uint Number(string value)
        {
            if (uint.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out uint number))
                return number;
            throw new FormatException("Expected an unsigned decimal integer.");
        }

        public IEnumerable<Buttons> Inputs()
        {
            int index = 0;
            int duration = Ticks;
            for (int i = 0; i < duration; i++)
                yield return index < inputs.Count && inputs[index].tick == i + 1
                    ? inputs[index++].input : Buttons.None;
        }
    }
}
