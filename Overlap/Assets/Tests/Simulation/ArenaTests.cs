using System;
using System.Linq;
using NUnit.Framework;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class ArenaTests
{
    [TestCase(2)]
    [TestCase(4)]
    [TestCase(6)]
    public void OneExpansionSurvivesEndlessPlayAndReplaysEveryWitness(int milestone)
    {
        var sequence = new StageSequence(StageSequence.InitialStages(), expansionStage: milestone);
        for (uint seed = 0; seed < 16; seed++)
        {
            var game = new GridSimulation(seed, sequence: sequence);
            for (int stage = 1; stage <= 8; stage++)
            {
                int edge = stage >= milestone ? 6 : 3;
                Assert.AreEqual(edge, game.Edge);
                Assert.AreEqual(new Cell(edge, 0), game.Runner);
                Assert.AreEqual(new Cell(-edge, 11), game.Shooter);
                int lastMove = game.Tick - 1;
                foreach (var input in game.StageRoute)
                {
                    if ((input & (Left | Right | Up | Down)) != 0)
                    {
                        Assert.GreaterOrEqual(game.Tick + 1 - lastMove, 2);
                        lastMove = game.Tick + 1;
                    }
                    if ((input & FireLeft) != 0) Assert.IsTrue(game.CanFireNext);
                    game.Step(input);
                }
                Assert.AreEqual(stage, game.Streak, $"seed {seed}, stage {stage}");
                var goal = game.Events.Single(e => e.Kind == Change.Goal).Position;
                Assert.AreEqual(GridSimulation.GoalRow, goal.Y);
                Assert.Less(Math.Abs(goal.X), edge);
            }
            var replay = Replay.Parse(game.Recording.ToString());
            Assert.AreEqual(milestone, replay.Sequence.ExpansionStage);
            var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
            foreach (var input in replay.Inputs()) copy.Step(input);
            Assert.AreEqual(8, copy.Streak);
            Assert.AreEqual(game.Recording.ToString(), copy.Recording.ToString());
            Assert.AreEqual(3, new GridSimulation(seed, sequence: sequence).Edge);
        }
    }

    [Test]
    public void FailedSearchRepairsFastRowPatternAndRetainsCarriedFocus()
    {
        var sequence = new StageSequence(new[] { new Stage("R", 500, 20) }, expansionStage: 2);
        var game = new GridSimulation(0, focus: new FocusSettings(2, 80, 33, 150), sequence: sequence);
        Assert.IsTrue(game.Repaired);
        var route = game.StageRoute;
        for (int i = 0; i < route.Count; i++)
            game.Step(i == route.Count - 1 ? route[i] | Focus : route[i]);
        Assert.AreEqual(1, game.Streak);
        Assert.AreEqual(80, game.Focus.ActiveTicks);
        Assert.AreEqual(6, game.Edge);
        foreach (var input in game.StageRoute) game.Step(input);
        Assert.AreEqual(2, game.Streak);
        TestContext.WriteLine(game.Recording.ToString());
    }

    [TestCase(1)]
    [TestCase(2)]
    [TestCase(3)]
    public void BothMuzzlesAndEveryRotatedFallStayAligned(int stage)
    {
        var sequence = new StageSequence(StageSequence.InitialStages(), expansionStage: 2);
        var game = new GridSimulation(17, sequence: sequence);
        for (int i = 1; i < stage; i++)
            foreach (var input in game.StageRoute) game.Step(input);
        int shots = 0, falls = 0;
        for (int i = 0; i < 600; i++)
        {
            game.Step(shots % 2 == 0 ? FireRight | ShooterUp : FireLeft | ShooterDown);
            foreach (var piece in game.Pieces.Where(p => p.Born == game.Tick))
            {
                if (!piece.Falling)
                {
                    int sign = shots++ % 2 == 0 ? -1 : 1;
                    Assert.AreEqual(new Cell(sign * (game.Edge - 1), game.Shooter.Y), piece.Origin);
                    continue;
                }
                falls++;
                Assert.AreEqual(GridSimulation.SpawnRow, piece.Origin.Y);
                Assert.LessOrEqual(Math.Abs(piece.Origin.X), stage == 1 ? 0 : stage == 2 ? 2 : 3);
                for (int j = 0; j < 4; j++)
                {
                    Assert.Less(Math.Abs(piece.Unit(j).X), game.Edge);
                    Assert.Greater(piece.Unit(j).Y, GridSimulation.GoalRow);
                }
            }
        }
        Assert.AreEqual(60, shots);
        Assert.GreaterOrEqual(falls, 30);
    }

    // Repeatable sensitivity measurement. Each attempt starts at a known stage
    // boundary. Earlier stages use witnesses, the measured runner has no lookahead.
    [TestCase(650, 2, "54, 46, 50, 47, 59")]
    [TestCase(650, 3, "54, 45, 49, 45, 59")]
    [TestCase(650, 4, "46, 44, 39, 43, 41")]
    [TestCase(600, 2, "54, 46, 50, 47, 9")]
    [TestCase(550, 2, "54, 46, 50, 47, 12")]
    public void ReactiveClimbs(int lastPeriod, int interval, string expected)
    {
        var stages = StageSequence.InitialStages();
        stages[4].MoveMilliseconds = lastPeriod;
        var sequence = new StageSequence(stages);
        int[] clears = new int[stages.Length];
        for (uint seed = 0; seed < 64; seed++)
        for (int stage = 0; stage < stages.Length; stage++)
        {
            var game = new GridSimulation(seed, sequence: sequence);
            for (int i = 0; i < stage; i++)
                foreach (var input in game.StageRoute) game.Step(input);
            Assert.AreEqual(stage, game.Streak);
            for (int t = 1; t <= 220 && !game.Finished && game.Streak == stage; t++)
            {
                Buttons input = None;
                if (t <= 22 && t % 2 == 0) input |= ShooterDown;
                if (t >= 22 && t % 10 == 2) input |= FireLeft;
                if (t >= 24 && t % 10 == 4) input |= ShooterUp;
                if (t % interval == 0)
                {
                    if (game.SupportId == 0) input |= Left;
                    else if (game.SupportAt(game.Runner + new Cell(0, 1)) != 0) input |= Up;
                    else if (game.SupportAt(game.Runner + new Cell(1, 0)) != 0) input |= Right;
                }
                game.Step(input);
            }
            if (game.Streak == stage + 1) clears[stage]++;
        }
        TestContext.WriteLine($"Clears per 64 seeds at {lastPeriod} ms, every {interval} ticks: {string.Join(", ", clears)}");
        Assert.AreEqual(expected, string.Join(", ", clears));
    }
}
