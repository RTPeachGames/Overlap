using NUnit.Framework;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class ArcadeTests
{
    [Test]
    public void PracticeKeepsTheShooterVisibleAndEveryLandingInReach()
    {
        var g = new GridSimulation(14, tutorial: true, arcade: true);
        for (int i = 0; i < 40; i++) g.Step(ShooterUp);
        Assert.AreEqual(g.FinishRow, g.Shooter.Y);
        for (int i = 0; i < 40; i++) g.Step(ShooterDown);
        Assert.AreEqual(0, g.Shooter.Y);
        for (int x = 1 - g.Edge; x < g.Edge; x++)
            Assert.AreEqual(GridSimulation.Landing, g.SupportAt(new Cell(x, 4)));
    }

    [Test]
    public void StarterBridgeIsStraightThenPreviewsVary()
    {
        var g = new GridSimulation(0, arcade: true);
        Assert.AreEqual(Shape.Row, g.Preview);
        for (int i = 0; i < 50; i++)
        {
            g.Step(FireLeft);
            if (g.Preview != Shape.Row) return;
        }
        Assert.Fail("Only straight previews in the opening barrage");
    }

    [Test]
    public void GuidedClimbWaitsForBothPlayers()
    {
        var g = new GridSimulation(0, tutorial: true, arcade: true);
        for (int i = 0; i < 80; i++) g.Step();
        g.Step(Left);
        Assert.AreEqual(GridSimulation.Landing, g.SupportId);
        g.Step(Up);
        g.Step(Up);
        g.Step(Up);
        Assert.AreEqual(2, g.Runner.Y);
        Assert.AreEqual(Change.Blocked, g.Events[0].Kind);
        g.Step();
        g.Step(FireLeft);
        for (int i = 0; i < 3; i++) g.Step(Up);
        Assert.AreEqual(RoundState.Results, g.State);
    }

    [Test]
    public void FirstStageIsPlayableImmediatelyAcrossTheFirstGap()
    {
        var g = new GridSimulation(32, arcade: true);
        g.Step(Left);
        Assert.AreEqual(2, g.Runner.X);
        g.Step(Left | FireLeft);
        Assert.AreEqual(1, g.Runner.X);
        Assert.AreEqual(1, g.Pieces.Count);
        for (int i = 0; i < 5; i++) g.Step(Up);
        Assert.AreEqual(5, g.Runner.Y);
        g.Step(Left);
        g.Step(Up);
        Assert.AreEqual(6, g.Runner.Y);
        for (int y = 7; y <= g.FinishRow; y++)
            for (int x = 1 - g.Edge; x < g.Edge; x++)
                Assert.IsFalse(g.HasStep(new Cell(x,y)));
        Assert.AreEqual(0, g.Runner.X);
    }

    [Test]
    public void StageRoutesReplayAcrossExpansionAtArcadeSpeed()
    {
        for (uint seed = 0; seed < 16; seed++)
        {
            var g = new GridSimulation(seed, arcade: true);
            for (int i = 1; i <= 5; i++)
            {
                foreach (var b in g.StageRoute) g.Step(b);
                Assert.AreEqual(i, g.Streak);
                Assert.AreEqual(i % 2 == 1, g.RolesSwapped);
            }
            var replay = Replay.Parse(g.Recording.ToString());
            var copy = replay.CreateGame();
            Assert.AreEqual(.075, copy.StepSeconds);
            foreach (var b in replay.Inputs()) copy.Step(b);
            Assert.AreEqual(5, copy.Streak);
            Assert.AreEqual(g.Recording.ToString(), copy.Recording.ToString());
        }
    }
}
