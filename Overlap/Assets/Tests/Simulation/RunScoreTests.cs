using NUnit.Framework;
using Overlap.Simulation;

public class RunScoreTests
{
    [Test]
    public void PauseAndHandoffExcludeOnlyNoninteractiveIntervals()
    {
        var run = new RunScore();
        run.Observe(10, RoundState.Ready, 0);
        run.Observe(10.075, RoundState.Paused, 0);
        run.Observe(20, RoundState.Paused, 0);
        Assert.IsFalse(run.TryAdjust("paused", 1000));
        Assert.AreEqual(75, run.Result.ElapsedMs);
        run.Observe(30, RoundState.Ready, 0);
        run.Observe(31, RoundState.Success, 0);
        run.Observe(32, RoundState.Transition, 0);
        Assert.IsFalse(run.TryAdjust("swap", -500));
        run.Observe(40, RoundState.Ready, 1);
        run.Observe(40.05, RoundState.Active, 1);
        Assert.AreEqual(1075, run.Result.LastClearAdjustedMs);
        Assert.AreEqual(1125, run.Result.ElapsedMs);
    }

    [Test]
    public void FocusAndCatchUpDoNotChangeRealTimeOrRoundPerTick()
    {
        var run = new RunScore();
        run.Observe(100000, RoundState.Ready, 0);
        for (int frame = 1; frame <= 360000; frame++)
        {
            double now = 100000 + frame / 60.0;
            run.Observe(now, RoundState.Active, 0);
            // Quarter-rate board ticks in the first half, multiple ticks per frame later.
            int ticks = frame <= 180000 ? (frame % 24 == 0 ? 1 : 0) : 3;
            for (int i = 0; i < ticks; i++) run.Observe(now, RoundState.Active, 0);
        }
        Assert.AreEqual(6000000, run.Result.ElapsedMs);
    }

    [Test]
    public void AdjustmentsAreOncePerRunAndOnlyTheFinalSumIsFloored()
    {
        var run = new RunScore();
        run.Observe(3, RoundState.Active, 0);
        run.Observe(4.5, RoundState.Active, 0);
        Assert.IsTrue(run.TryAdjust("cell-9", -2500));
        Assert.IsFalse(run.TryAdjust("cell-9", -500));
        Assert.Zero(run.Result.AdjustedMs);
        Assert.IsTrue(run.TryAdjust("fall-2", 1250));
        Assert.IsFalse(run.TryAdjust("fall-2", 1250));
        CollectionAssert.AreEqual(new[] { ("cell-9", -2500), ("fall-2", 1250) }, run.Adjustments);
        Assert.AreEqual(1500, run.Result.ElapsedMs);
        Assert.AreEqual(2500, run.Result.BonusMs);
        Assert.AreEqual(1250, run.Result.PenaltyMs);
        Assert.AreEqual(250, run.Result.AdjustedMs);
        run.Observe(5, RoundState.Ready, 1);
        run.Observe(7, RoundState.Death, 0);
        run.Observe(30, RoundState.Results, 0);
        Assert.IsFalse(run.TryAdjust("late", 500));
        Assert.AreEqual(1, run.Result.StagesCleared);
        Assert.AreEqual(750, run.Result.LastClearAdjustedMs);
        Assert.AreEqual(4000, run.Result.ElapsedMs);
        Assert.AreEqual(2750, run.Result.AdjustedMs);

        var retry = new RunScore();
        retry.Observe(31, RoundState.Ready, 0);
        Assert.AreEqual(default(RunResult), retry.Result);
        Assert.IsEmpty(retry.Adjustments);
        Assert.IsTrue(retry.TryAdjust("cell-9", -2500));
    }

    [Test]
    public void EndlessRanksByClearsThenAdjustedTimeAtLastClear()
    {
        RunResult Finish(int stages, double clear, int adjustment, double death)
        {
            var run = new RunScore();
            run.Observe(0, RoundState.Ready, 0);
            run.TryAdjust("event", adjustment);
            run.Observe(clear, RoundState.Ready, stages);
            run.TryAdjust("failed-stage", -3000);
            run.Observe(death, RoundState.Death, 0);
            return run.Result;
        }

        var one = Finish(1, 15, 0, 17);
        Assert.Less(RunResult.CompareEndless(Finish(2, 45, 500, 48), one), 0);
        Assert.Less(RunResult.CompareEndless(Finish(1, 16, -1500, 49), one), 0);
        Assert.Zero(RunResult.CompareEndless(Finish(1, 14, 1000, 20), one));
        Assert.Zero(RunResult.CompareEndless(Finish(0, 0, 0, 5), Finish(0, 0, 0, 50)));
    }
}
