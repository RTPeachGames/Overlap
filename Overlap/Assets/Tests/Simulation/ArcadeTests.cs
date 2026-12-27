using NUnit.Framework;
using System.Linq;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class ArcadeTests
{
    [Test]
    public void BothRolesAndEntryLedgeChangeSidesWithoutReversingFire()
    {
        for (int stage = 1; stage <= 5; stage++)
        {
            var g = new GridSimulation(0, arcade: true);
            for (int i = 1; i < stage; i++)
                foreach (Buttons b in g.StageRoute) g.Step(b);
            int side = stage % 2 == 0 ? -1 : 1;
            Assert.AreEqual(new Cell(side * g.Edge, 0), g.Runner);
            Assert.AreEqual(-side * g.Edge, g.Shooter.X);
            int hearts = g.HalfHearts;
            g.Step(side > 0 ? Left : Right);
            Assert.AreEqual(GridSimulation.Landing, g.SupportId);
            g.Step(side > 0 ? Right : Left);
            Assert.AreEqual(g.Home, g.Runner);
            Assert.Zero(g.SupportId);
            Assert.AreEqual(hearts, g.HalfHearts);
            Assert.IsFalse(g.Events.Any(e => e.Kind == Change.Reset || e.Kind == Change.Damage));
            foreach (var direction in new[] { FireRight, FireLeft })
            {
                while (!g.CanFireNext) g.Step();
                g.Step(direction);
                var shot = g.Pieces.Last(p => !p.Falling);
                int dx = direction == FireRight ? 1 : -1;
                Assert.AreEqual(dx, shot.Velocity.X);
                Assert.AreEqual(-dx * (g.Edge - 1), shot.Origin.X);
            }
        }
    }

    [Test]
    public void RidingIntoTheHomeSquareDetachesWithoutDamageOrReset()
    {
        var g = new GridSimulation(0, arcade: true);
        for (int tick = 1; tick <= 26; tick++) g.Step(tick == 6 ? FireRight | ShooterDown : ShooterDown);
        g.Step(Left);
        Assert.Greater(g.SupportId, 0);
        while (g.Tick < 34) g.Step();
        Assert.AreEqual(g.Home, g.Runner);
        Assert.Zero(g.SupportId);
        Assert.AreEqual(4, g.HalfHearts);
        Assert.IsTrue(g.Events.Any(e => e.Kind == Change.Carry));
        Assert.IsFalse(g.Events.Any(e => e.Kind == Change.Reset || e.Kind == Change.Damage));
        g.Step(Left);
        Assert.AreEqual(2, g.Runner.X);
    }

    [Test]
    public void PreviewRewardsTravelOnTheMarkedTileAndCollectOnlyOnce()
    {
        var g = new GridSimulation(0, arcade: true);
        Assert.AreEqual(Pickup.Clock, g.PreviewBonus);
        for (int i = 0; i < 5; i++) g.Step(ShooterDown);
        g.Step(Left | ShooterDown | FireLeft);
        Assert.AreEqual(1, g.Events.Count(e => e.Kind == Change.KnotCollected));
        Assert.IsNull(g.Pieces[0].BonusCell);
        g.Step();
        Assert.IsFalse(g.Events.Any(e => e.Kind == Change.KnotCollected));

        g = new GridSimulation(0, arcade: true);
        int shots = 0, awards = 0;
        foreach (Buttons b in g.StageRoute)
        {
            if (g.CanFireNext && (b & (FireLeft | FireRight)) != 0)
            {
                shots++;
                Assert.AreEqual(shots == 1 ? Pickup.Clock : shots == 4 ? Pickup.Heart : Pickup.None, g.PreviewBonus);
            }
            g.Step(b);
            awards += g.Events.Count(e => e.Kind == Change.HeartCollected);
        }
        Assert.AreEqual(1, awards);
        Assert.AreEqual(6, g.HalfHearts);
        Assert.AreEqual(Pickup.Clock, g.PreviewBonus);
    }

    [Test]
    public void ExpandedStagesHaveThreeSeparatedFixedPiecesAndAnOpenGate()
    {
        var g = new GridSimulation(0, arcade: true);
        for (int stage = 1; stage <= 5; stage++)
        {
            if (stage == 2 || stage == 3) Assert.IsFalse(g.HasStep(new Cell(2, 3)));
            if (stage >= 4)
            {
                int count = 0;
                for (int y = 1; y <= g.FinishRow; y++)
                for (int x = 1 - g.Edge; x < g.Edge; x++)
                {
                    if (g.SupportAt(new Cell(x, y)) != GridSimulation.Landing) continue;
                    count++;
                    Assert.IsTrue(y == 3 || y == 4 || y == 7 || y == 8 || (y >= 11 && y <= 13));
                }
                Assert.AreEqual(12, count);
                int side = stage == 4 ? 1 : -1;
                Assert.AreEqual(Shape.Square, g.FixedBlock(new Cell(side * 2, 4)));
                Assert.AreEqual(Shape.Plus, g.FixedBlock(new Cell(-side * 2, 8)));
                Assert.AreEqual(Shape.Hook, g.FixedBlock(new Cell(side * 2, 12)));
            }
            foreach (Buttons b in g.StageRoute) g.Step(b);
        }
    }

    [Test]
    public void FurnaceAndTwoWallsSpendExactlyTwoSharedHearts()
    {
        var g = new GridSimulation(0, arcade: true);
        Assert.AreEqual(4, g.HalfHearts);
        g.Step(Right); // Waiting outside the board is safe.
        Assert.AreEqual(4, g.HalfHearts);
        g.Step(Left);
        g.Step(Left);
        for (int i = 0; i < 500 && g.HalfHearts == 4; i++)
            g.Step(g.SupportId < 0 && g.SupportAt(new Cell(1,1)) > 0 ? Up : None);
        Assert.AreEqual(2, g.HalfHearts);
        Assert.AreEqual(g.Edge, g.Runner.X);
        Assert.AreEqual(RoundState.Active, g.State);
        // Hit the right edge one row ABOVE the safe entrance twice.
        g.Step(Left | ShooterDown);
        g.Step();
        g.Step(Up | ShooterDown | FireLeft);
        g.Step(Right);
        Assert.AreEqual(1, g.HalfHearts);
        Assert.AreEqual(g.Home, g.Runner);
        g.Step(Left);
        g.Step(Up);
        g.Step(Right);
        Assert.AreEqual(0, g.HalfHearts);
        Assert.AreEqual(RoundState.Death, g.State);
        Assert.IsEmpty(g.Pieces);
        var replay = Replay.Parse(g.Recording.ToString());
        var copy = replay.CreateGame();
        foreach (Buttons input in replay.Inputs()) copy.Step(input);
        Assert.AreEqual(RoundState.Death, copy.State);
        Assert.AreEqual(0, copy.HalfHearts);
    }

    [Test]
    public void MilestoneAwardsStackWithCollectedHeartsAndStopAfterNine()
    {
        var g = new GridSimulation(0, arcade: true);
        Assert.AreEqual(3, g.NextHeartStage);
        int collected = 0;
        for (int stage = 1; stage <= 12; stage++)
        {
            foreach (Buttons b in g.StageRoute)
            {
                g.Step(b);
                collected += g.Events.Count(e => e.Kind == Change.HeartCollected);
            }
            int hearts = stage < 3 ? 2 : stage < 6 ? 3 : stage < 9 ? 5 : 8;
            hearts += collected;
            Assert.AreEqual(hearts, g.HeartSlots);
            Assert.AreEqual(2 * hearts, g.HalfHearts);
            Assert.AreEqual(stage < 3 ? 3 : stage < 6 ? 6 : stage < 9 ? 9 : 0, g.NextHeartStage);
            Assert.IsFalse(g.HasSecondChance);
        }
    }

    [Test]
    public void OldArcadeTracesRetainTheOriginalBoundaryRules()
    {
        var fresh = new GridSimulation(0, arcade: true);
        fresh.Step(Left);
        fresh.Step(Right);
        Assert.AreEqual(4, fresh.HalfHearts);
        string current = fresh.Recording.ToString();
        var v8 = Replay.Parse(current.Replace("Overlap 9 ", "Overlap 8 "));
        var previous = v8.CreateGame();
        foreach (var b in v8.Inputs()) previous.Step(b);
        Assert.AreEqual(3, previous.HalfHearts);
        Assert.AreEqual(Pickup.None, previous.PreviewBonus);
        string trace = current.Replace("Overlap 9 ", "Overlap 7 ");
        var replay = Replay.Parse(trace);
        var old = replay.CreateGame();
        foreach (var b in replay.Inputs()) old.Step(b);
        Assert.IsFalse(old.UsesHearts);
        Assert.AreEqual(old.Edge - 1, old.Runner.X);
        Assert.AreEqual(trace, old.Recording.ToString());
        var practice = new GridSimulation(0, tutorial: true, arcade: true);
        Assert.IsFalse(practice.UsesHearts);
        Assert.AreEqual(0, practice.HeartSlots);
    }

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
