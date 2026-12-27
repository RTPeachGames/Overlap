using NUnit.Framework;
using Overlap.Simulation;
using static Overlap.Simulation.Buttons;

public class ControlBufferTests
{
    private GridSimulation game;
    private ControlBuffer input;

    [SetUp]
    public void Start()
    {
        game = new GridSimulation(0);
        input = new ControlBuffer();
    }

    private void Tap(Buttons button, double time)
    {
        input.Press(button, time);
        input.Release(button);
    }

    private Buttons Step(double now)
    {
        Buttons buttons = input.ReadNext(game, now);
        game.Step(buttons);
        return buttons;
    }

    [Test]
    public void RapidReleasedTapsSurviveAtIndependentCadences()
    {
        Tap(ShooterUp, 0.01);
        Tap(ShooterDown, 0.02);
        Tap(Left, 0.03);
        Tap(Right, 0.04);
        Assert.AreEqual(Left, Step(0.1));
        Assert.AreEqual(Right | ShooterUp, Step(0.2));
        Assert.AreEqual(None, Step(0.3));
        Assert.AreEqual(ShooterDown, Step(0.4));
        Assert.AreEqual(11, game.Shooter.Y);
    }

    [Test]
    public void EqualTimeChordUsesPriorityButTwoTapsAreDistinct()
    {
        input.Press(Up, 0);
        input.Press(Left, 0);
        Assert.AreEqual(Left, Step(0.1));
        Assert.AreEqual(None, Step(0.2));
        Assert.AreEqual(Left, Step(0.3));
        input.Release(Left);
        Assert.AreEqual(Up, Step(0.4));
        input.Release(Up);
        Tap(Down, 0.46);
        Tap(Down, 0.46);
        Assert.AreEqual(Down, Step(0.5));
        Assert.AreEqual(Down, Step(0.6));
    }

    [Test]
    public void NewPressBeatsRepeatAndClearRequiresFreshPress()
    {
        input.Press(Down, 0);
        Assert.AreEqual(Down, Step(0.1));
        input.Press(Up, 0.15);
        Assert.AreEqual(Up, Step(0.2));
        Assert.AreEqual(None, Step(0.3));
        Assert.AreEqual(Up, Step(0.4));
        input.Press(ShooterUp, 0.42);
        input.Press(FireRight, 0.45);
        input.Clear();
        for (int i = 5; i <= 12; i++) Assert.AreEqual(None, Step(i * 0.1));
        Assert.IsEmpty(game.Pieces);
    }

    [Test]
    public void StaleTapsExpireButFreshShotBuffersAndHeldShotRepeats()
    {
        Tap(Left, 0);
        Tap(ShooterUp, 0);
        Tap(FireRight, 0);
        for (int i = 1; i <= 10; i++) Assert.AreEqual(None, Step(0.5 + i * 0.1));
        Assert.IsEmpty(game.Pieces);
        Tap(FireLeft, 1.52);
        Tap(FireRight, 1.59);
        Step(1.6);
        Assert.AreEqual(FireLeft, Step(1.7));
        for (int i = 13; i <= 20; i++) Assert.AreEqual(None, Step(0.5 + i * 0.1));
        input.Press(FireRight, 2.55);
        Assert.AreEqual(None, Step(2.6));
        Assert.AreEqual(FireRight, Step(2.7));
        for (int i = 23; i < 32; i++) Assert.AreEqual(None, Step(0.5 + i * 0.1));
        Assert.AreEqual(FireRight, Step(3.7));
    }
}
