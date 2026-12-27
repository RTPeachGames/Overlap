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
        public const int Version = 4;
        public uint Seed { get; }
        public bool Tutorial { get; }
        public FocusSettings Focus { get; }
        public int Ticks { get; private set; }

        private readonly List<(int tick, Buttons input)> inputs = new List<(int, Buttons)>();

        internal Replay(uint seed, bool tutorial, FocusSettings focus)
        {
            Seed = seed;
            Tutorial = tutorial;
            Focus = focus;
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
            text.Append(FormattableString.Invariant($"Overlap {Version} {Seed} {mode} {Ticks} "));
            text.Append(FormattableString.Invariant($"{Focus.Capacity} {Focus.DurationTicks} {Focus.SpeedPercent} {Focus.RechargeTicks}\n"));
            foreach (var item in inputs)
                text.Append(FormattableString.Invariant($"{item.tick} {(ushort)item.input}\n"));
            return text.ToString();
        }

        public static Replay Parse(string text)
        {
            using var reader = new StringReader(text);
            string[] header = (reader.ReadLine() ?? "").Split(' ');
            if (header.Length != 9 || header[0] != "Overlap" || Number(header[1]) != Version ||
                Number(header[3]) > 1 || Number(header[4]) > int.MaxValue)
                throw new FormatException("Invalid or incompatible replay header.");

            var focus = new FocusSettings(Positive(header[5]), Positive(header[6]), Positive(header[7], 99),
                Positive(header[8]));
            var result = new Replay(Number(header[2]), Number(header[3]) == 1, focus)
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

        private static int Positive(string value, int max = int.MaxValue)
        {
            uint number = Number(value);
            if (number == 0 || number > max) throw new FormatException("Invalid Focus setting.");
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
