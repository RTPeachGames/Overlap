using System;

namespace Overlap.Simulation
{
    // Immutable for the run, including replay playback. Times use player ticks.
    public sealed class FocusSettings
    {
        public static readonly FocusSettings Default = new FocusSettings(2, 30, 50, 150);
        public readonly int Capacity, DurationTicks, SpeedPercent, RechargeTicks;

        public FocusSettings(int capacity, int durationTicks, int speedPercent, int rechargeTicks)
        {
            if (capacity < 1) throw new ArgumentOutOfRangeException(nameof(capacity));
            if (durationTicks < 1) throw new ArgumentOutOfRangeException(nameof(durationTicks));
            if (speedPercent < 1 || speedPercent >= 100) throw new ArgumentOutOfRangeException(nameof(speedPercent));
            if (rechargeTicks < 1) throw new ArgumentOutOfRangeException(nameof(rechargeTicks));
            Capacity = capacity;
            DurationTicks = durationTicks;
            SpeedPercent = speedPercent;
            RechargeTicks = rechargeTicks;
        }
    }

    public sealed class SharedFocus
    {
        public FocusSettings Settings { get; }
        public int Charges { get; private set; }
        public int ActiveTicks { get; private set; }
        public int UntilCharge { get; private set; }

        internal SharedFocus(FocusSettings settings)
        {
            Settings = settings;
            Charges = 1;
            if (Charges < settings.Capacity) UntilCharge = settings.RechargeTicks;
        }

        internal SharedFocus Snapshot() => (SharedFocus)MemberwiseClone();

        internal void Grant()
        {
            if (Charges < Settings.Capacity) Charges++;
            if (Charges == Settings.Capacity) UntilCharge = 0;
        }

        // Include this tick in the displayed duration. While active, freeze any
        // partial recharge and discard new requests instead of queuing an extension.
        internal int Step(bool requested)
        {
            if (ActiveTicks > 0) ActiveTicks--;
            if (requested && ActiveTicks == 0 && Charges > 0)
            {
                Charges--;
                ActiveTicks = Settings.DurationTicks;
                if (UntilCharge == 0) UntilCharge = Settings.RechargeTicks;
            }
            if (ActiveTicks > 0) return Settings.SpeedPercent;
            if (UntilCharge > 0 && --UntilCharge == 0)
            {
                Grant();
                if (Charges < Settings.Capacity) UntilCharge = Settings.RechargeTicks;
            }
            return 100;
        }
    }
}
