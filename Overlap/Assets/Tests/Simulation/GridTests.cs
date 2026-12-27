using System;
using System.Linq;
using NUnit.Framework;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class GridTests
{
    // Seed zero. Walk up a staircase of leftward shots, transferring onto falling pieces.
    // These are normal role inputs, including after the first swap. No injected state.
    private static readonly int[] GameRight =
        { 69, 76, 89, 96, 106, 110, 112, 114, 115, 117, 216, 226, 239, 246, 256, 269, 279, 286, 295, 296 };
    private static readonly int[] GameUp =
        { 63, 66, 85, 86, 95, 109, 111, 113, 116, 118, 120, 121, 122, 123, 124, 125,
          213, 215, 235, 236, 245, 262, 263, 276, 293, 297, 298, 299, 301, 302, 303, 304 };
    private static readonly int[] TutorialRight = { 76, 92, 99, 109, 119, 129, 136, 156, 159 };
    private static readonly int[] TutorialUp =
        { 63, 66, 69, 72, 89, 106, 116, 126, 146, 147, 148, 149, 155, 157, 158, 161, 162, 163 };

    private static Buttons Route(int tick, bool tutorial)
    {
        // After the odd-tick swap, deliver shooter commands at the next even tick.
        int age = !tutorial && tick > 125 ? tick - 126 : tick;
        Buttons input = age <= 22 ? ShooterDown : age % 10 == 4 ? ShooterUp : None;
        if (age >= 22 && age % 10 == 2) input |= FireLeft;
        if (tick % 2 != 0) input = None;
        if (tutorial ? tick == 49 || tick == 160 : tick == 35 || tick == 119 || tick == 171)
            input |= Left;
        if ((tutorial ? TutorialRight : GameRight).Contains(tick)) input |= Right;
        if ((tutorial ? TutorialUp : GameUp).Contains(tick)) input |= Up;
        return input;
    }

    private static GridSimulation PlayTo(int tick, bool tutorial = false)
    {
        var game = new GridSimulation(0, tutorial);
        for (int i = 1; i <= tick; i++) game.Step(Route(i, tutorial));
        return game;
    }

    [TestCase(false, 304)]
    [TestCase(true, 163)]
    public void RecordedInputsReproduceEveryTickAndEvent(bool tutorial, int duration)
    {
        string text = PlayTo(duration, tutorial).Recording.ToString();
        Replay replay = Replay.Parse(text.Replace("\n", "\r\n"));
        var original = new GridSimulation(0, tutorial);
        var copy = new GridSimulation(replay.Seed, replay.Tutorial);
        foreach (Buttons input in replay.Inputs())
        {
            original.Step(Route(original.Tick + 1, tutorial));
            copy.Step(input);
            CollectionAssert.AreEqual(original.Events, copy.Events);
            CollectionAssert.AreEqual(original.Pieces, copy.Pieces);
            Assert.AreEqual(original.Runner, copy.Runner);
            Assert.AreEqual(original.SupportId, copy.SupportId);
            Assert.AreEqual(original.Shooter, copy.Shooter);
            Assert.AreEqual(original.Preview, copy.Preview);
            Assert.AreEqual(original.Streak, copy.Streak);
            if (copy.SupportId != 0)
                Assert.AreEqual(copy.SupportId, copy.SupportAt(copy.Runner), $"tick {copy.Tick}");
        }
        Assert.AreEqual(duration, copy.Tick);
        Assert.AreEqual(text, copy.Recording.ToString());
        Assert.IsEmpty(copy.Pieces);
        Assert.AreEqual(tutorial, copy.Finished);
        Assert.AreEqual(tutorial ? Change.TutorialComplete : Change.LevelStart, copy.Events.Last().Kind);
        Assert.AreEqual(tutorial ? 0 : 2, copy.Streak);
    }

    [Test]
    public void WinClearsBoardAndWidensBothSides()
    {
        var game = PlayTo(124);
        game.Step(Up | ShooterUp | FireRight);
        Assert.AreEqual(1, game.Streak);
        Assert.AreEqual(new Cell(4, 0), game.Runner);
        Assert.AreEqual(0, game.SupportId);
        game.Step();
        Assert.AreEqual(new Cell(-4, 11), game.Shooter);
        Assert.IsEmpty(game.Pieces);
        for (int i = 127; i <= 145; i++) game.Step();
        Assert.AreEqual(145, game.Pieces.Single().Born);
    }

    [Test]
    public void BlockedMoveAndFirstDirectionPriority()
    {
        var game = new GridSimulation(17);
        game.Step(Down | Left | Up | Right);
        Assert.AreEqual(new Cell(3, 0), game.Runner);
        Assert.AreEqual(Change.Blocked, game.Events.Single().Kind);
        Assert.AreEqual(new Cell(2, 0), game.Events.Single().Position);
        Assert.AreEqual(0, game.SupportAt(new Cell(3, 0)));
    }

    [Test]
    public void ShooterConsumesVerticalFlagsBeforeShotAndHonoursStrictCooldown()
    {
        var game = new GridSimulation(0);
        for (int i = 1; i <= 9; i++) game.Step(FireLeft);
        Assert.IsEmpty(game.Pieces);
        Assert.IsTrue(game.CanFireNext);
        game.Step(ShooterUp | ShooterDown | FireRight | FireLeft);
        Piece shot = game.Pieces.Single();
        Assert.AreEqual(new Cell(-2, 11), shot.Origin);
        Assert.AreEqual(Shape.Row, shot.Shape);
        Assert.AreEqual(10, game.CooldownRemaining);
        for (int i = 11; i <= 19; i++) game.Step(FireLeft);
        Assert.AreEqual(new Cell(-1, 11), game.Pieces.Single().Origin);
        game.Step(ShooterDown | FireLeft);
        Assert.AreEqual(new Cell(2, 10), game.Pieces.Single(p => p.Velocity.X == -1).Origin);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void ShooterStopsAtPlayableRowsAndCanReverse(bool tutorial)
    {
        var game = new GridSimulation(0, tutorial);
        for (int i = 0; i < 40; i++) game.Step(ShooterUp);
        Assert.AreEqual(GridSimulation.GoalRow, game.Shooter.Y);
        for (int i = 0; i < 50; i++) game.Step(ShooterDown);
        Assert.AreEqual(GridSimulation.DeathRow + 1, game.Shooter.Y);
        Assert.IsFalse(game.Events.Any(e => e.Kind == Change.ShooterMove));
        game.Step(ShooterUp);
        Assert.AreEqual(GridSimulation.DeathRow + 1, game.Shooter.Y);
        game.Step(ShooterUp);
        Assert.AreEqual(GridSimulation.DeathRow + 2, game.Shooter.Y);
    }

    [Test]
    public void RightwardShotCarriesOutButTrailingCellsRemainUsable()
    {
        var game = new GridSimulation(0);
        for (int tick = 1; tick <= 22; tick++)
            game.Step(ShooterDown | (tick == 22 ? FireRight : None));
        for (int tick = 23; tick < 43; tick++) game.Step();
        game.Step(Left);
        Assert.AreEqual(new Cell(2, 0), game.Runner);
        int id = game.SupportId;
        Assert.AreEqual(2, id);
        for (int tick = 44; tick <= 50; tick++) game.Step();
        Assert.AreEqual(new Cell(3, 0), game.Runner);
        Assert.AreEqual(0, game.SupportId);
        Assert.AreEqual(id, game.SupportAt(new Cell(2, 0)));
        game.Step(Left);
        Assert.AreEqual(id, game.SupportId);
    }

    [TestCase(false, 20, Shape.Hook, 2)]
    [TestCase(true, 35, Shape.Row, 1)]
    public void FirstSpawnWaitsForNextGlobalFallTick(bool tutorial, int tick, Shape shape, int turns)
    {
        var game = new GridSimulation(0, tutorial);
        for (int i = 1; i < tick; i++) game.Step();
        Assert.IsEmpty(game.Pieces);
        game.Step();
        Piece first = game.Pieces.Single();
        Assert.AreEqual(new Cell(0, 19), first.Origin);
        Assert.AreEqual(shape, first.Shape);
        Assert.AreEqual(turns, first.Turns);
        do game.Step(); while (game.Tick % 7 != 0);
        Assert.AreEqual(new Cell(0, 18), game.Pieces.Single().Origin);
    }

    [Test]
    public void OldestWinsTiesButSelectedShotKeepsRiderThroughCrossing()
    {
        var game = PlayTo(63);
        Assert.AreEqual(3, game.SupportId);
        game = PlayTo(112);
        Assert.AreEqual(12, game.SupportId);
        Piece crossing = game.Pieces.Single(p => p.Id == 4);
        Assert.IsTrue(crossing.Falling);
        Assert.IsTrue(Enumerable.Range(0, 4).Any(i => crossing.Unit(i).Equals(game.Runner)));
        game.Step(Up);
        CollectionAssert.AreEqual(new[] { Change.Move, Change.Carry, Change.Step }, game.Events.Select(e => e.Kind));
        Assert.AreEqual(new Cell(-1, 8), game.Runner);
        Assert.AreEqual(12, game.SupportId);
    }

    [Test]
    public void OutboundCarryResetsBeforeInputAndShotRetiresAfterLastCell()
    {
        var game = PlayTo(35);
        for (int i = 36; i < 64; i++) game.Step();
        Assert.AreEqual(new Cell(-2, 0), game.Runner);
        game.Step(Left);
        Assert.AreEqual(new Cell(3, 0), game.Runner);
        Assert.AreEqual(0, game.SupportId);
        Assert.AreEqual(Change.Reset, game.Events.Last().Kind);
        Assert.IsFalse(game.Pieces.Any(p => p.Id == 2));
        Assert.IsTrue(game.Events.Any(e => e.Kind == Change.Despawn && e.PieceId == 2));
    }

    [TestCase(false, 116)]
    [TestCase(true, 136)]
    public void FallingSupportReachesDeathOrTutorialReset(bool tutorial, int start)
    {
        var game = PlayTo(start, tutorial);
        Assert.IsTrue(game.Pieces.Single(p => p.Id == game.SupportId).Falling);
        for (int i = 0; i < 120; i++)
        {
            game.Step();
            if (game.Events.Any(e => e.Kind == Change.Reset || e.Kind == Change.Death)) break;
        }
        Assert.AreEqual(0, game.SupportId);
        Assert.AreEqual(!tutorial, game.Finished);
        Assert.AreEqual(tutorial ? 0 : GridSimulation.DeathRow, game.Runner.Y);
        int tick = game.Tick;
        game.Step(Left);
        Assert.AreEqual(tutorial ? tick + 1 : tick, game.Tick);
        Assert.AreEqual(tutorial, game.Pieces.Count > 0);
    }

    [Test]
    public void LongRunRetiresPiecesWithoutRecyclingIdsOrDroppingSpawns()
    {
        var game = new GridSimulation(17);
        int count = 0;
        for (int i = 1; i <= 1800; i++)
        {
            game.Step(i % 10 == 0 ? FireRight : None);
            foreach (var e in game.Events)
                if (e.Kind == Change.Spawn) Assert.AreEqual(++count, e.PieceId);
            Assert.LessOrEqual(game.Pieces.Count, 20);
        }
        Assert.AreEqual(270, count);
        Assert.Greater(game.Pieces.First().Id, 20);
    }

    [Test]
    public void ReplayPreservesSeedAndTrailingIdleTime()
    {
        var game = new GridSimulation(uint.MaxValue, true);
        game.Step(Left);
        game.Step();
        game.Step();
        Assert.AreEqual("Overlap 2 4294967295 1 3\n1 1\n", game.Recording.ToString());
        CollectionAssert.AreEqual(new[] { Left, None, None }, Replay.Parse(game.Recording.ToString()).Inputs());
    }

    [TestCase("Overlap 1 0 0 2")]
    [TestCase("Overlap 2 -1 1 2")]
    [TestCase("Overlap 2 0 2 2")]
    [TestCase("Overlap 2 0 0 2\n2 1\n2 4")]
    [TestCase("Overlap 2 0 0 2\n3 1")]
    [TestCase("Overlap 2 0 0 2\n1 256")]
    public void InvalidReplaysFailBeforePlayback(string text)
    {
        Assert.Throws<FormatException>(() => Replay.Parse(text));
    }
}
