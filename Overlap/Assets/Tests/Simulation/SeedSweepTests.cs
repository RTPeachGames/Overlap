using System.Linq;
using NUnit.Framework;
using Overlap.Qa;
using Overlap.Simulation;

public class SeedSweepTests
{
    [TestCase(1, 3, 125)]
    [TestCase(4, 6, 148)]
    public void FirstPossibleGoalChangesTheVerdictAtTheExactDeadline(int stage, int edge, int tick)
    {
        var shortRun = new SeedSweep(0, StageSequence.Default, stage, tick - 1, 0);
        Assert.Zero(shortRun.Windows.Count);
        Assert.IsNull(shortRun.Windows.Route);
        var sweep = new SeedSweep(0, StageSequence.Default, stage, tick, 0);
        Assert.AreEqual(edge, sweep.Edge);
        Assert.AreEqual(tick, sweep.Windows.First);
        Assert.AreEqual(1, sweep.Windows.Count);
        Assert.AreEqual(1, sweep.Windows.Longest);
        var win = sweep.Run(Policy.Witness);
        Assert.AreEqual("clear", win.Outcome);
        Assert.AreEqual(tick, win.Ticks);
        Assert.AreEqual(1, win.Score.StagesCleared);
        Assert.AreEqual(win.Score.AdjustedMs, win.Score.LastClearAdjustedMs);
        if (stage == 1)
        {
            Assert.AreEqual(4000, win.Score.BonusMs);
            Assert.AreEqual(8500, win.Score.AdjustedMs);
            Assert.AreEqual(2, win.StockAfter);
        }
    }

    [Test]
    public void SameExpandedPatternClearsAndMissesWithDifferentLatency()
    {
        var sweep = new SeedSweep(0, StageSequence.Default, 5, 220, 0);
        var deliberate = sweep.Run(Policy.Deliberate);
        Assert.AreEqual("clear", deliberate.Outcome);
        Assert.AreEqual(deliberate.Trace.ToString(), sweep.Run(Policy.Delayed, 0).Trace.ToString());
        var miss = sweep.Run(Policy.Delayed, 2);
        Assert.AreEqual("timeout", miss.Outcome);
        Assert.AreEqual(220, miss.Ticks);
        Assert.Greater(miss.Blocked, deliberate.Blocked);
        Assert.Greater(sweep.Run(Policy.Mash).Blocked, deliberate.Blocked);

        var replay = Replay.Parse(miss.Trace.ToString());
        var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
        foreach (Buttons input in replay.Inputs()) copy.Step(input);
        Assert.AreEqual(sweep.StartTick + miss.Ticks, copy.Tick);
        Assert.AreEqual(4, copy.Streak);
        Assert.AreEqual(6, copy.Edge);
        Assert.IsFalse(copy.Finished);
        Assert.AreEqual(miss.Trace.ToString(), copy.Recording.ToString());
    }

    [Test]
    public void DeathBeforeShooterUpdateDoesNotCountUnlaunchedShot()
    {
        var sweep = new SeedSweep(34, StageSequence.Default, 1, 220, 0);
        var attempt = sweep.Run(Policy.Delayed, 2);
        Assert.AreEqual("death", attempt.Outcome);
        Assert.AreEqual(182, attempt.Ticks);
        Assert.AreEqual(Buttons.FireLeft, attempt.Trace.Inputs().Last() & Buttons.FireLeft);
        Assert.AreEqual(16, attempt.Shots);
    }

    [Test]
    public void BufferedShotsKeepTheirCadenceDuringFocus()
    {
        var sweep = new SeedSweep(0, StageSequence.Default, 1, 80, 30);
        var attempt = sweep.Run(Policy.Deliberate);
        Assert.AreEqual(30, attempt.FocusTicks);
        Assert.AreEqual(0, attempt.StockAfter);
        Assert.AreEqual(8000, attempt.Score.ElapsedMs);
        var inputs = attempt.Trace.Inputs().ToArray();
        CollectionAssert.AreEqual(new[] { 22, 32, 42, 52, 62, 72 },
            Enumerable.Range(1, inputs.Length).Where(t => (inputs[t - 1] & Buttons.FireLeft) != 0));
        Assert.AreEqual(Buttons.Focus, inputs[29] & Buttons.Focus);
    }
}
