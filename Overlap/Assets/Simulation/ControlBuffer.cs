using System.Collections.Generic;

namespace Overlap.Simulation
{
    // One queue per independent action. Press times and now share an unscaled clock.
    public sealed class ControlBuffer
    {
        public const double RunnerWindow = 0.25, RowWindow = 0.41, FireWindow = 0.25;
        public const int RepeatDelayTicks = 2;

        private readonly Channel runner = new Channel(RunnerWindow);
        private readonly Channel row = new Channel(RowWindow);
        private readonly Channel fire = new Channel(FireWindow);
        private double? focusPress;

        private Channel For(Buttons button)
        {
            if (button == Buttons.FireRight || button == Buttons.FireLeft) return fire;
            if (button == Buttons.ShooterUp || button == Buttons.ShooterDown) return row;
            return runner;
        }

        public void Press(Buttons button, double time)
        {
            // Both seats share one press edge per tick. No hold repeat or backlog.
            if (button == Buttons.Focus) focusPress = time;
            else For(button).Press(button, time);
        }

        public void Release(Buttons button)
        {
            if (button != Buttons.Focus) For(button).Release(button);
        }

        public Buttons ReadNext(GridSimulation game, double now)
        {
            int tick = game.Tick + 1;
            Buttons result = runner.Take(tick, now);
            if (game.ShooterActsNext) result |= row.Take(tick, now);
            if (game.CanFireNext) result |= fire.Take(tick, now);
            if (!game.Tutorial && focusPress.HasValue && now - focusPress.Value <= RunnerWindow)
                result |= Buttons.Focus;
            focusPress = null;
            return result;
        }

        public void Clear()
        {
            runner.Clear();
            row.Clear();
            fire.Clear();
            focusPress = null;
        }

        private sealed class Channel
        {
            private readonly double window;
            private readonly List<(Buttons button, double time)> taps = new List<(Buttons, double)>();
            private readonly List<(Buttons button, double time)> held = new List<(Buttons, double)>();
            private int repeatAt;

            public Channel(double window) => this.window = window;

            public void Press(Buttons button, double time)
            {
                Expire(time);
                // Simultaneous controls in one state event use the lowest mask bit.
                // A release between presses distinguishes taps even at equal timestamps.
                int last = taps.Count - 1;
                if (last >= 0 && taps[last].time == time && held.Contains(taps[last]))
                {
                    if (button < taps[last].button) taps[last] = (button, time);
                }
                else taps.Add((button, time));
                held.Add((button, time));
            }

            public void Release(Buttons button)
            {
                for (int i = held.Count - 1; i >= 0; i--)
                    if (held[i].button == button) held.RemoveAt(i);
            }

            private void Expire(double now)
            {
                while (taps.Count > 0 && now - taps[0].time > window)
                    taps.RemoveAt(0);
            }

            public Buttons Take(int tick, double now)
            {
                Expire(now);
                if (taps.Count > 0)
                {
                    Buttons button = taps[0].button;
                    taps.RemoveAt(0);
                    repeatAt = tick + RepeatDelayTicks;
                    return button;
                }

                if (tick < repeatAt || held.Count == 0) return Buttons.None;
                var latest = held[held.Count - 1];
                for (int i = held.Count - 2; i >= 0 && held[i].time == latest.time; i--)
                    if (held[i].button < latest.button) latest = held[i];
                return latest.button;
            }

            public void Clear()
            {
                taps.Clear();
                held.Clear();
                repeatAt = 0;
            }
        }
    }
}
