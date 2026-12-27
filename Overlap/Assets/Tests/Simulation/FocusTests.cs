using System.Linq;
using NUnit.Framework;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class FocusTests
{
    [TestCase(FireLeft)]
    [TestCase(FireRight)]
    public void HalfSpeedMovesBothAxesAndSpawnsWithoutSlowingPlayers(Buttons fire)
    {
        var normal = new GridSimulation(0);
        var slow = new GridSimulation(0, focus: new FocusSettings(2, 28, 50, 150));
        for (int tick = 1; tick <= 48; tick++)
        {
            Buttons input = tick >= 20 ? fire | Left | (tick % 4 == 0 ? ShooterDown : ShooterUp) : None;
            normal.Step(input);
            slow.Step(input | (tick == 21 ? Focus : None));
            Assert.AreEqual(normal.Tick, slow.Tick);
            Assert.AreEqual(normal.Shooter, slow.Shooter);
            Assert.AreEqual(normal.CooldownRemaining, slow.CooldownRemaining);
            if (tick >= 20)
            {
                Assert.IsTrue(slow.Events.Any(e => e.Kind == Change.Blocked), $"runner tick {tick}");
                Assert.AreEqual(tick % 10 == 0, slow.Pieces.Any(p => !p.Falling && p.Born == tick));
            }
        }

        int direction = fire == FireRight ? 1 : -1;
        Piece Shot(GridSimulation g) => g.Pieces.Single(p => !p.Falling && p.Born == 20);
        Assert.AreEqual(2 * direction, Shot(normal).Origin.X);
        Assert.Zero(Shot(slow).Origin.X);
        Assert.AreEqual(15, normal.Pieces.First(p => p.Falling).Origin.Y);
        Assert.AreEqual(17, slow.Pieces.Single(p => p.Falling).Origin.Y);
        Assert.AreEqual(2, normal.Pieces.Count(p => p.Falling));
        Assert.AreEqual(1, slow.Focus.ActiveTicks);
        while (slow.Tick < 54) slow.Step();
        Assert.Zero(slow.Focus.ActiveTicks);
        Assert.AreEqual(54, slow.Pieces.Last(p => p.Falling).Born);
    }

    [Test]
    public void ShotBornMidFocusWaitsFullPeriodAndRunnerCanStepBetweenMoves()
    {
        var game = new GridSimulation(0, focus: new FocusSettings(1, 50, 33, 10));
        for (int tick = 1; tick <= 22; tick++)
            game.Step(ShooterDown | (tick == 22 ? FireLeft | Left | Focus : None));
        Assert.AreEqual(new Cell(2, 0), game.Runner);
        int id = game.SupportId;
        Assert.AreNotEqual(0, id);
        while (game.Tick < 43) game.Step();
        Assert.AreEqual(new Cell(2, 0), game.Runner);
        game.Step();
        Assert.AreEqual(new Cell(1, 0), game.Runner);
        Assert.IsTrue(game.Events.Any(e => e.Kind == Change.Carry && e.PieceId == id));
    }

    [Test]
    public void RequestsCannotStackOrSpendEmptyStockAndRechargeStopsAtCap()
    {
        var game = new GridSimulation(0, focus: new FocusSettings(2, 2, 25, 3));
        var focus = game.Focus;
        Assert.AreEqual(1, focus.Charges);
        for (int i = 0; i < 3; i++) game.Step();
        Assert.AreEqual(2, focus.Charges);
        game.Step(Focus);
        game.Step(Focus);
        Assert.AreEqual(1, focus.Charges);
        Assert.AreEqual(1, focus.ActiveTicks);
        game.Step();
        Assert.AreEqual(2, focus.UntilCharge);
        game.Step(Focus);
        game.Step();
        Assert.Zero(focus.Charges);
        Assert.AreEqual(2, focus.UntilCharge);
        game.Step(Focus);
        Assert.Zero(focus.ActiveTicks);
        Assert.Zero(focus.Charges);
        game.SetPaused(true);
        game.Step(Focus);
        Assert.AreEqual(1, focus.UntilCharge);
        game.SetPaused(false);
        game.Step();
        Assert.AreEqual(1, focus.Charges);
        Assert.AreEqual(3, focus.UntilCharge);
        for (int i = 0; i < 10; i++) game.Step();
        Assert.AreEqual(2, focus.Charges);
        Assert.Zero(focus.UntilCharge);
        game.EndRun();
        game.Step(Focus);
        Assert.AreEqual(2, focus.Charges);
    }

    [Test]
    public void CustomSpeedAndSharedRequestsRoundTripWithoutLosingFractionalProgress()
    {
        var game = new GridSimulation(17, focus: new FocusSettings(1, 17, 35, 40));
        for (int tick = 1; tick <= 90; tick++)
            game.Step(tick == 10 || tick == 70 ? Focus | FireRight : None);
        var text = game.Recording.ToString();
        TestContext.WriteLine(text);
        var replay = Replay.Parse(text);
        var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
        foreach (Buttons input in replay.Inputs())
        {
            copy.Step(input);
            if (copy.Tick == 31) Assert.IsFalse(copy.Pieces.Any(p => p.Falling));
            if (copy.Tick == 32) Assert.IsTrue(copy.Pieces.Single(p => p.Falling).Knot.HasValue);
        }
        CollectionAssert.AreEqual(game.Pieces, copy.Pieces);
        Assert.AreEqual(game.Focus.UntilCharge, copy.Focus.UntilCharge);
        Assert.AreEqual(text, copy.Recording.ToString());
    }

    [Test]
    public void TutorialKeepsItsOriginalSpawnClock()
    {
        var game = new GridSimulation(0, true);
        for (int i = 0; i < 35; i++) game.Step(Focus);
        Assert.Zero(game.Focus.ActiveTicks);
        Assert.AreEqual(35, game.Pieces.Single().Born);
    }
}
