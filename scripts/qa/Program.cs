using System;
using System.IO;
using System.Linq;
using Overlap.Qa;
using Overlap.Simulation;

if (args.Length == 2 && args[0] == "--replay")
{
    var replay = Replay.Parse(File.ReadAllText(args[1]));
    var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
    foreach (var input in replay.Inputs()) copy.Step(input);
    Console.WriteLine($"Seed {replay.Seed}, tick {copy.Tick}, {copy.State}, streak {copy.Streak}, " +
                      $"edge {copy.Edge}, runner {copy.Runner}, Focus {copy.Focus.Charges}");
    return replay.ToString() == copy.Recording.ToString() ? 0 : 1;
}

if (args.Length > 6 || args.Any(a => !uint.TryParse(a, out _)))
{
    Console.Error.WriteLine("Expected [firstSeed [count [ticks [delayTicks [focusTick [lastMoveMs]]]]]]");
    Console.Error.WriteLine("Or --replay path/to/trace.txt");
    return 2;
}

uint first = args.Length > 0 ? uint.Parse(args[0]) : 0;
int Setting(int index, int fallback, int min, int max)
{
    if (args.Length <= index) return fallback;
    uint value = uint.Parse(args[index]);
    if (value < min || value > max)
    {
        Console.Error.WriteLine($"Argument {index + 1} must be {min}..{max}");
        Environment.Exit(2);
    }
    return (int)value;
}

var stages = StageSequence.InitialStages();
int count = Setting(1, 64, 1, int.MaxValue);
if ((long)first + count - 1 > uint.MaxValue)
{
    Console.Error.WriteLine("Seed range exceeds UInt32.");
    return 2;
}
int ticks = Setting(2, 220, 1, 10000);
int delay = Setting(3, 2, 0, 10000);
int focus = Setting(4, 0, 0, ticks);
stages[^1].MoveMilliseconds = Setting(5, stages[^1].MoveMilliseconds, 500, 700);
var sequence = new StageSequence(stages);
var policies = new[] { Policy.Mash, Policy.Deliberate, Policy.Delayed };
string output = Path.Combine("Temp", $"seeds-{Guid.NewGuid():N}");
Directory.CreateDirectory(output);
Console.WriteLine(output);
using var csv = new StreamWriter(Path.Combine(output, "attempts.csv"));
csv.WriteLine("seed,stage,edge,move_ms,repaired,start_tick,limit,focus_tick,first_goal,goal_ticks,longest_window," +
              "policy,delay_ticks,outcome,classification,ticks,steps,blocked,resets,shots,focus_ticks,stock_before," +
              "stock_after,bonus_ms,penalty_ms,adjusted_ms,trace");
bool allReachable = true;
for (int stage = 1; stage <= stages.Length; stage++)
{
    int impossible = 0, repaired = 0;
    var clears = policies.ToDictionary(p => p, _ => 0);
    for (int i = 0; i < count; i++)
    {
        uint seed = first + (uint)i;
        string id = $"{seed}-{stage}";
        SeedSweep sweep = null;
        try
        {
            sweep = new SeedSweep(seed, sequence, stage, ticks, focus);
            var windows = sweep.Windows;
            if (sweep.Repaired) repaired++;
            if (windows.First == 0)
            {
                impossible++;
                allReachable = false;
                File.WriteAllText(Path.Combine(output, $"{id}-pattern.txt"), sweep.Pattern.ToString());
            }
            else Export(Policy.Witness);
            foreach (var policy in policies) Export(policy);

            void Export(Policy policy)
            {
                int lag = policy == Policy.Delayed ? delay : 0;
                var a = sweep.Run(policy, lag);
                bool cleared = a.Outcome == "clear";
                if (cleared && policy != Policy.Witness) clears[policy]++;
                string classification = windows.First == 0 ? "impossible_by_limit" :
                    cleared ? "valid" : "valid_miss";
                string trace = "";
                if (!cleared || i == 0)
                {
                    trace = $"{id}-{policy}.txt";
                    File.WriteAllText(Path.Combine(output, trace), a.Trace.ToString());
                }
                csv.WriteLine(string.Join(",", seed, stage, sweep.Edge, stages[stage - 1].MoveMilliseconds,
                    sweep.Repaired, sweep.StartTick, ticks, focus, windows.First, windows.Count, windows.Longest,
                    policy, lag, a.Outcome, classification, a.Ticks, a.Steps, a.Blocked, a.Resets, a.Shots,
                    a.FocusTicks, a.StockBefore, a.StockAfter, a.Score.BonusMs, a.Score.PenaltyMs,
                    a.Score.AdjustedMs, trace));
            }
        }
        catch (Exception error)
        {
            Console.Error.WriteLine($"Seed {seed} stage {stage}: {error}");
            if (sweep != null) File.WriteAllText(Path.Combine(output, $"{id}-pattern.txt"), sweep.Pattern.ToString());
            return 1;
        }
    }
    Console.WriteLine($"Stage {stage} of {count} seeds: {impossible} impossible by limit, {repaired} repaired. " +
                      string.Join(", ", policies.Select(p => $"{p} {clears[p]} clears")));
}
return allReachable ? 0 : 3;
