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
    {
        69, 76, 89, 96, 106, 110, 112, 114, 115, 117,
        168, 178, 186, 196, 206, 216, 226, 236, 246, 258, 266,
        324, 332, 344, 354, 364, 372, 384, 392, 402, 428, 434, 446, 454, 462,
        506, 516, 528, 536, 546, 556, 566, 576, 586, 598, 606, 618, 626, 636,
        682, 690, 700, 710, 720, 732, 740, 752, 762, 772, 802,
        860, 868, 878, 888, 900, 910, 918, 930, 938, 948, 958,
        1010, 1018, 1028, 1040, 1048, 1058, 1070, 1080, 1098, 1110, 1118, 1128, 1138, 1150
    };
    private static readonly int[] GameUp =
    {
        63, 66, 85, 86, 95, 109, 111, 113, 116, 118, 120, 121, 122, 123, 124, 125,
        158, 160, 162, 188, 198, 200, 208, 228, 230, 238, 248, 268, 270, 280, 288, 290, 292,
        316, 334, 336, 338, 346, 356, 374, 394, 404, 406, 422, 424, 426, 442, 444, 464, 466,
        498, 508, 510, 518, 538, 548, 550, 568, 578, 588, 590, 592, 608, 628, 638, 640,
        672, 674, 692, 702, 712, 722, 724, 734, 742, 744, 754, 782, 794, 796, 798, 816, 818,
        850, 852, 870, 880, 890, 892, 902, 920, 922, 940, 950, 952, 960, 962, 974, 976, 978,
        1002, 1020, 1030, 1032, 1050, 1060, 1062, 1072, 1082, 1088, 1100, 1102, 1104, 1120, 1140, 1142, 1152
    };
    private static readonly int[] GameLeft = { 35, 119, 156, 232, 314, 496, 670, 848, 1000 };
    private static readonly int[] TutorialRight = { 76, 92, 99, 109, 119, 129, 136, 156, 159 };
    private static readonly int[] TutorialUp =
        { 63, 66, 69, 72, 89, 106, 116, 126, 146, 147, 148, 149, 155, 157, 158, 161, 162, 163 };

    // Shooter starts the staircase again on the next even boundary after each goal.
    private static readonly int[] Wins = { 125, 292, 466, 640, 818, 978, 1152 };

    private static Buttons Route(int tick, bool tutorial)
    {
        int previous = tutorial ? 0 : Wins.LastOrDefault(win => win < tick);
        int age = tick - previous - previous % 2;
        Buttons input = age <= 22 ? ShooterDown : age % 10 == 4 ? ShooterUp : None;
        if (age >= 22 && age % 10 == 2) input |= FireLeft;
        if (age == 0 || tick % 2 != 0) input = None;
        if (tutorial ? tick == 49 || tick == 160 : GameLeft.Contains(tick))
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

    [TestCase(false, 1152)]
    [TestCase(true, 163)]
    public void RecordedInputsReproduceEveryTickAndEvent(bool tutorial, int duration)
    {
        string text = PlayTo(duration, tutorial).Recording.ToString();
        Replay replay = Replay.Parse(text.Replace("\n", "\r\n"));
        var original = new GridSimulation(0, tutorial);
        var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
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
        Assert.AreEqual(tutorial ? 0 : 7, copy.Streak);
    }

    [Test]
    public void SevenGoalsCommitOnceAndRenewResourcesEvenBeyondTheLastLayout()
    {
        var game = new GridSimulation(0);
        int wins = 0, lateSpawns = 0;
        for (int tick = 1; tick <= Wins.Last(); tick++)
        {
            var oldIds = game.Pieces.Select(p => p.Id).ToArray();
            game.Step(Route(tick, false));
            if (Wins.Contains(tick))
            {
                wins++;
                Assert.AreEqual(RoundState.Success, game.Events.Single(e => e.Kind == Change.Goal).State);
                Assert.AreEqual(RoundState.Ready, game.Events.Single(e => e.Kind == Change.LevelStart).State);
                Assert.IsTrue(game.Events.Any(e => e.State == RoundState.Transition));
                CollectionAssert.AreEquivalent(
                    oldIds.Concat(game.Events.Where(e => e.Kind == Change.Spawn).Select(e => e.PieceId)),
                    game.Events.Where(e => e.Kind == Change.Despawn).Select(e => e.PieceId));
                Assert.IsEmpty(game.Pieces);
                Assert.AreEqual(0, game.SupportId);
                Assert.AreEqual(GridSimulation.CooldownTicks, game.CooldownRemaining);
                Assert.IsFalse(game.CanFireNext);
                Assert.AreEqual(new Cell(game.Edge, 0), game.Runner);
                Assert.AreEqual(new Cell(-game.Edge, 11), game.Shooter);
                Assert.AreEqual(RoundState.Ready, game.State);
            }
            else
            {
                Assert.IsFalse(game.Events.Any(e => e.Kind == Change.Goal || e.Kind == Change.LevelStart));
                Assert.AreEqual(RoundState.Active, game.State);
                if (wins >= 5)
                    foreach (var piece in game.Pieces.Where(p => p.Falling && p.Born == tick))
                    {
                        CollectionAssert.Contains(new[] { -3, -2, 0, 2, 3 }, piece.Origin.X);
                        lateSpawns++;
                    }
            }
            Assert.AreEqual(wins, game.Streak, $"tick {tick}");
            Assert.AreEqual(wins % 2 == 1, game.RolesSwapped);
        }
        Assert.Greater(lateSpawns, 0);
        TestContext.WriteLine(game.Recording.ToString());
    }

    [Test]
    public void MilestonesCarryOnceAcrossSwapsAndStopAtTheLastAuthoredStage()
    {
        var stages = StageSequence.InitialStages();
        stages[4].GrantFocus = true;
        stages[4].GrantSecondChance = true;
        var sequence = new StageSequence(stages, secondChanceEnabled: true);
        var game = new GridSimulation(0, focus: new FocusSettings(5, 30, 50, 10000), sequence: sequence);
        for (int tick = 1; tick <= Wins.Last(); tick++)
        {
            game.Step(Route(tick, false));
            int clears = Wins.Count(t => t <= tick);
            Assert.AreEqual(new[] { 1, 2, 2, 2, 3, 4, 4, 4 }[clears], game.Focus.Charges);
            Assert.AreEqual(clears >= 3, game.HasSecondChance);
            Assert.AreEqual(clears >= 3 ? 6 : 3, game.Edge);
        }
        Assert.AreEqual(7, game.Streak);
        Assert.IsTrue(game.RolesSwapped);
        Assert.AreEqual(1, new GridSimulation(0).Focus.Charges);
        Assert.IsFalse(new GridSimulation(0).HasSecondChance);
    }

    [Test]
    public void TrialFinishesAtFiveAndSnapshotsCappedStockAndLastClear()
    {
        var game = new GridSimulation(0, sequence: new StageSequence(StageSequence.InitialStages(), finiteTrial: true));
        var run = new RunScore();
        run.Observe(0, game.State, game.Streak);
        for (int tick = 1; tick <= Wins[4]; tick++)
        {
            game.Step(Route(tick, false));
            run.Observe(tick * GridSimulation.TickSeconds, game.State, game.Streak);
            Assert.IsFalse(game.HasSecondChance);
            if (tick >= Wins[0])
            {
                Assert.AreEqual(2, game.Focus.Charges);
                Assert.Zero(game.Focus.UntilCharge);
            }
        }
        Assert.AreEqual(Change.TrialComplete, game.Events.Last().Kind);
        Assert.AreEqual(RoundState.Results, game.State);
        Assert.IsEmpty(game.Pieces);
        game.Step(Focus);
        run.Observe(1000, game.State, game.Streak);
        Assert.IsEmpty(game.Events);
        Assert.AreEqual(Wins[4], game.Tick);
        Assert.AreEqual(5, run.Result.StagesCleared);
        Assert.AreEqual(81800, run.Result.LastClearAdjustedMs);
        Assert.AreEqual(run.Result.LastClearAdjustedMs, run.Result.ElapsedMs);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void OnlyAnEnabledEarnedRescueSurvivesAFallWithoutRenewingTheStage(bool enabled)
    {
        var sequence = new StageSequence(StageSequence.InitialStages(), secondChanceEnabled: enabled);
        var game = new GridSimulation(0, sequence: sequence);
        for (int stage = 1; stage <= 4; stage++)
            foreach (var input in game.StageRoute)
            {
                game.Step(input);
                if (game.Tick == 624) break; // Seed zero rides a falling support on stage four.
            }
        Assert.AreEqual(3, game.Streak);
        Assert.AreEqual(enabled, game.HasSecondChance);
        Assert.IsTrue(game.Pieces.Single(p => p.Id == game.SupportId).Falling);
        for (int i = 0; i < 150 && game.SupportId != 0; i++) game.Step();
        Assert.AreEqual(enabled ? Change.Rescued : Change.Death, game.Events.Last().Kind);
        Assert.IsFalse(game.HasSecondChance);
        Assert.AreEqual(!enabled, game.Finished);
        if (!enabled) return;
        Assert.AreEqual(new Cell(game.Edge, 0), game.Runner);
        Assert.AreEqual(3, game.Streak);
        Assert.IsTrue(game.RolesSwapped);
        Assert.IsNotEmpty(game.Pieces);
        Assert.AreEqual(RoundState.Active, game.State);
        TestContext.WriteLine(game.Recording.ToString());
        for (int i = 0; i < 100; i++)
        {
            game.Step(FireRight);
            Assert.IsFalse(game.Events.Any(e => e.Kind == Change.Rescued));
            Assert.IsFalse(game.Pieces.Any(p => p.Born == game.Tick && p.Knot.HasValue));
        }
    }

    [Test]
    public void CustomPatternAndClocksAreFrozenIntoTheReplay()
    {
        var stages = new[] { new Stage("Z", 500, 15, true, true) };
        var game = new GridSimulation(12, sequence: new StageSequence(stages, true, true));
        stages[0] = default;
        for (int i = 1; i <= 20; i++) game.Step(i == 10 ? FireRight : None);
        Assert.AreEqual(15, game.Pieces.Single(p => p.Falling).Born);
        Assert.AreEqual(Shape.ZigZag, game.Pieces.Single(p => p.Falling).Shape);
        Assert.AreEqual(18, game.Pieces.Single(p => p.Falling).Origin.Y);
        Assert.Zero(game.Pieces.Single(p => !p.Falling).Origin.X);
        var replay = Replay.Parse(game.Recording.ToString());
        var copy = new GridSimulation(replay.Seed, replay.Tutorial, replay.Focus, replay.Sequence);
        foreach (Buttons input in replay.Inputs()) copy.Step(input);
        CollectionAssert.AreEqual(game.Pieces, copy.Pieces);
        Assert.AreEqual(game.Recording.ToString(), copy.Recording.ToString());
        Assert.IsTrue(replay.Sequence.SecondChanceEnabled && replay.Sequence.FiniteTrial);
        Assert.Throws<ArgumentException>(() => new StageSequence(stages));
    }

    [TestCase(0, RoundState.Ready)]
    [TestCase(125, RoundState.Ready)]
    [TestCase(181, RoundState.Active)]
    public void PauseFreezesRoundAndRestartRetiresAllResources(int tick, RoundState state)
    {
        var game = PlayTo(tick);
        var pieces = game.Pieces.ToArray();
        int cooldown = game.CooldownRemaining;
        string replay = game.Recording.ToString();
        for (int i = 0; i < 3; i++)
        {
            game.SetPaused(true);
            game.Step(Left | FireRight);
            Assert.AreEqual(RoundState.Paused, game.State);
            Assert.IsEmpty(game.Events);
            Assert.AreEqual(cooldown, game.CooldownRemaining);
            CollectionAssert.AreEqual(pieces, game.Pieces);
            Assert.AreEqual(replay, game.Recording.ToString());
            game.SetPaused(false);
            Assert.AreEqual(state, game.State);
        }

        game.SetPaused(true);
        game.EndRun();
        CollectionAssert.AreEquivalent(pieces.Select(p => p.Id), game.Events.Select(e => e.PieceId));
        game.EndRun();
        game.SetPaused(false);
        game.Step(FireLeft);
        Assert.IsEmpty(game.Events);
        Assert.IsEmpty(game.Pieces);
        Assert.AreEqual(RoundState.Results, game.State);
        Assert.AreEqual(0, game.Streak);
        Assert.IsFalse(game.RolesSwapped);
        Assert.AreEqual(tick, game.Tick);
    }

    [Test]
    public void FocusSurvivesGoalAndPauseWithOneMilestoneCharge()
    {
        var game = PlayTo(124);
        game.Step(Up | Focus);
        Assert.IsTrue(game.RolesSwapped);
        Assert.AreEqual(RoundState.Ready, game.State);
        game.SetPaused(true);
        game.Step(Focus);
        game.SetPaused(false);
        Assert.AreEqual(RoundState.Ready, game.State);
        Assert.AreEqual(30, game.Focus.ActiveTicks);
        Assert.AreEqual(1, game.Focus.Charges);
        game.Step(Focus | ShooterDown);
        Assert.AreEqual(29, game.Focus.ActiveTicks);
        Assert.AreEqual(10, game.Shooter.Y);
        Assert.AreEqual(1, game.Focus.Charges);
        while (game.Tick < 159) game.Step();
        Assert.IsEmpty(game.Pieces);
        game.Step();
        Assert.IsTrue(game.Pieces.Single().Knot.HasValue);
    }

    [Test]
    public void FirstWinClearsBoardWithoutWidening()
    {
        var game = PlayTo(124);
        game.Step(Up | ShooterUp | FireRight);
        Assert.AreEqual(1, game.Streak);
        Assert.AreEqual(new Cell(3, 0), game.Runner);
        Assert.AreEqual(0, game.SupportId);
        game.Step();
        Assert.AreEqual(new Cell(-3, 11), game.Shooter);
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
        Assert.AreEqual(tutorial ? RoundState.Active : RoundState.Death, game.State);
        if (!tutorial)
        {
            game.SetPaused(true);
            Assert.AreEqual(RoundState.Death, game.State);
            Assert.AreEqual(GridSimulation.CooldownTicks, game.CooldownRemaining);
        }
        Assert.AreEqual(tutorial ? 0 : GridSimulation.DeathRow, game.Runner.Y);
        int tick = game.Tick;
        game.Step(Left);
        Assert.AreEqual(tutorial ? tick + 1 : tick, game.Tick);
        Assert.AreEqual(tutorial, game.Pieces.Count > 0);
    }

    [Test]
    public void ShooterCanDeliverKnotToRiderWithoutRunnerStep()
    {
        var game = new GridSimulation(0);
        for (int tick = 1; tick <= 48; tick++)
        {
            Buttons input = tick <= 22 ? ShooterDown : None;
            if (tick == 22) input |= FireLeft | Left;
            if (tick == 32 || tick == 42) input |= FireRight;
            game.Step(input);
        }
        var marked = game.Pieces.Single(p => !p.Falling && p.Knot.HasValue);
        Assert.AreNotEqual(marked.Id, game.SupportId);
        Assert.AreEqual(new Cell(-2, 0), marked.Knot.Value);
        game.SetPaused(true);
        game.Step();
        Assert.IsEmpty(game.Events);
        game.SetPaused(false);
        game.Step();
        var delivery = game.Events.Single(e => e.Kind == Change.KnotCollected);
        Assert.AreEqual(49, delivery.Tick);
        Assert.AreEqual(new Cell(-1, 0), delivery.Position);
        Assert.AreEqual(marked.Id, delivery.PieceId);
        for (int i = 0; i < 50; i++)
        {
            game.Step();
            Assert.IsFalse(game.Events.Any(e => e.Kind == Change.KnotCollected));
        }
    }

    [Test]
    public void TwoStepDetourCollectsCrossingKnotAndStillClearsAtTick125()
    {
        long Clear(bool detour)
        {
            var game = new GridSimulation(0);
            var run = new RunScore();
            run.Observe(0, game.State, game.Streak);
            for (int tick = 1; tick <= 125; tick++)
            {
                var input = Route(tick, false);
                if (detour && tick == 99) input |= Right;
                if (detour && tick == 100) input |= Left;
                game.Step(input);
                foreach (var e in game.Events.Where(e => e.Kind == Change.KnotCollected))
                {
                    var carrier = game.Pieces.Single(p => p.Id == e.PieceId);
                    Assert.IsNull(carrier.Knot);
                    Assert.AreEqual(game.Runner, e.Position);
                    Assert.AreEqual(carrier.Falling ? 99 : 69, tick);
                    if (carrier.Falling) Assert.AreNotEqual(game.SupportId, carrier.Id);
                    Assert.IsTrue(run.TryAdjust($"knot:{carrier.Id}", -GridSimulation.KnotBonusMs));
                }
                run.Observe(tick * GridSimulation.TickSeconds, game.State, game.Streak);
            }
            Assert.AreEqual(1, game.Streak);
            Assert.AreEqual(detour ? 2 : 1, run.Adjustments.Count);
            if (detour) TestContext.WriteLine(game.Recording.ToString());
            return run.Result.LastClearAdjustedMs;
        }

        Assert.AreEqual(10500, Clear(false));
        Assert.AreEqual(8500, Clear(true));
    }

    [TestCase(FireLeft)]
    [TestCase(FireRight)]
    public void OnlyTwoOffersPerStageDespiteContinuousFire(Buttons fire)
    {
        var game = new GridSimulation(17);
        int offers = 0;
        for (int tick = 1; tick <= 1800; tick++)
        {
            game.Step(fire);
            Assert.AreEqual(tick >= 20 && tick < 30, game.PreviewHasKnot);
            foreach (var piece in game.Pieces)
            {
                if (!(piece.Knot is Cell knot)) continue;
                if (piece.Born == tick) offers++;
                Assert.AreEqual(piece.Falling ? 20 : 30, piece.Born);
                Assert.AreEqual(piece.Falling ? piece.Unit(3) : piece.Origin, knot);
                Assert.IsTrue(Enumerable.Range(0, 4).Any(i => piece.Unit(i).Equals(knot)));
            }
            Assert.IsFalse(game.Events.Any(e => e.Kind == Change.KnotCollected));
        }
        Assert.AreEqual(2, offers);
        Assert.IsFalse(game.Pieces.Any(p => p.Knot.HasValue));
    }

    [Test]
    public void NoTutorialKnotsAndEachNewStageRenewsOffers()
    {
        foreach (bool tutorial in new[] { true, false })
        {
            var game = new GridSimulation(0, tutorial);
            int offers = 0;
            for (int tick = 1; tick <= (tutorial ? 163 : Wins[1]); tick++)
            {
                game.Step(Route(tick, tutorial));
                if (tutorial)
                {
                    Assert.IsFalse(game.PreviewHasKnot);
                    Assert.IsFalse(game.Events.Any(e => e.Kind == Change.KnotCollected));
                }
                offers += game.Pieces.Count(p => p.Born == tick && p.Knot.HasValue);
            }
            Assert.AreEqual(tutorial ? 0 : 4, offers);
        }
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
        Assert.AreEqual("Overlap 6 4294967295 1 3 2 30 50 150\n1 1\n", game.Recording.ToString());
        CollectionAssert.AreEqual(new[] { Left, None, None }, Replay.Parse(game.Recording.ToString()).Inputs());
    }

    [TestCase("Overlap 1 0 0 2")]
    [TestCase("Overlap 2 0 0 2")]
    [TestCase("Overlap 3 0 0 2")]
    [TestCase("Overlap 5 0 1 0 2 30 50 150")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 1\nS 650 18 0 0")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 33\nS 650 18 0 0")]
    [TestCase("Overlap 4 0 0 2 2 30 50 150")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 0 0 0 4")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 4\nX 600 18 0 0")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 4\nS 0 18 0 0")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 4\nS 600 0 0 0")]
    [TestCase("Overlap 6 0 0 0 2 30 50 150\nStages 1 0 0 4\nS 600 18 0 2")]
    [TestCase("Overlap 6 -1 1 2 2 30 50 150")]
    [TestCase("Overlap 6 0 2 2 2 30 50 150")]
    [TestCase("Overlap 6 0 1 2 2 30 50 150\n2 1\n2 4")]
    [TestCase("Overlap 6 0 1 2 2 30 50 150\n3 1")]
    [TestCase("Overlap 6 0 1 2 2 30 50 150\n1 512")]
    [TestCase("Overlap 6 0 0 2 2 30 100 150")]
    [TestCase("Overlap 6 0 0 2 2 30 50 0")]
    public void InvalidReplaysFailBeforePlayback(string text)
    {
        Assert.Throws<FormatException>(() => Replay.Parse(text));
    }
}
