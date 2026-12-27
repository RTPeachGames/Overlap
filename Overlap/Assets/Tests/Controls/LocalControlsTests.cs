using NUnit.Framework;
using Overlap.Controls;
using Overlap.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using static Overlap.Simulation.Buttons;

public class LocalControlsTests : InputTestFixture
{
    private Keyboard keys;
    private Gamepad first, second;
    private LocalControls controls;
    private GridSimulation game;

    public override void Setup()
    {
        base.Setup();
        keys = InputSystem.AddDevice<Keyboard>();
        first = InputSystem.AddDevice<Gamepad>();
        second = InputSystem.AddDevice<Gamepad>();
        controls = new LocalControls();
        game = new GridSimulation(0);
    }

    public override void TearDown()
    {
        controls?.Dispose();
        base.TearDown();
    }

    private Buttons Step()
    {
        Buttons buttons = controls.ReadNext(game, currentTime);
        game.Step(buttons);
        return buttons;
    }

    [Test]
    public void FocusCombinesBothSeatsWithoutRepeatingOrDisplacingMovement()
    {
        Step();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W, Key.LeftArrow, Key.Q, Key.RightShift));
        InputSystem.Update();
        Assert.AreEqual(Focus | ShooterUp | Left, Step());
        Assert.Zero(game.Focus.Charges);
        for (int i = 0; i < 32; i++) Assert.AreEqual(None, Step() & Focus);
        Assert.Zero(game.Focus.Charges);
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        InputSystem.Update();

        for (int i = 0; i < 150; i++) Step();
        Assert.AreEqual(1, game.Focus.Charges);
        controls.SetRoles(true);
        Press(first.buttonSouth);
        Release(first.buttonSouth);
        Press(second.buttonSouth);
        Assert.AreEqual(Focus, Step());
        Assert.Zero(game.Focus.Charges);
        Assert.AreEqual(None, Step());
        Release(second.buttonSouth);
        Press(keys.rightShiftKey);
        Assert.AreEqual(Focus, Step());
        Release(keys.rightShiftKey);
        Press(keys.qKey);
        Assert.AreEqual(Focus, Step());
        Release(keys.qKey);
        Press(first.buttonSouth);
        Assert.AreEqual(Focus, Step());
        Press(second.buttonSouth);
        controls.SetRoles(false);
        Assert.AreEqual(None, Step());
        Release(second.buttonSouth);
        Press(second.buttonSouth);
        Assert.AreEqual(Focus, Step());
    }

    [TestCase(Key.A, false, -1)]
    [TestCase(Key.D, false, 1)]
    [TestCase(Key.LeftArrow, true, -1)]
    [TestCase(Key.RightArrow, true, 1)]
    public void ShotTravelsInPressedDirection(Key key, bool swapped, int direction)
    {
        game = new GridSimulation(0, arcade: true);
        controls.SetRoles(swapped);
        Press(keys[key]);
        Step();
        Step();
        Assert.AreEqual(1, game.Pieces.Count);
        Assert.AreEqual(direction, game.Pieces[0].Velocity.X);
        Assert.AreEqual(-direction * (game.Edge - 1), game.Pieces[0].Origin.X);
    }

    [Test]
    public void SharedKeyboardKeepsSubFrameTapsAndChangesRolesTwice()
    {
        for (int i = 0; i < 9; i++) Step();
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W, Key.A, Key.LeftArrow));
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.UpArrow));
        InputSystem.QueueStateEvent(keys, new KeyboardState());
        InputSystem.Update();
        Assert.AreEqual(Left | ShooterUp | FireLeft, Step());
        Assert.AreEqual(Up, Step());
        controls.SetRoles(true);
        InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W, Key.DownArrow, Key.RightArrow));
        InputSystem.Update();
        Assert.AreEqual(Up | ShooterDown, Step());
        while (game.Tick < 19) Step();
        Assert.AreEqual(Up | ShooterDown | FireRight, Step());
        controls.SetRoles(false);
        for (int i = 0; i < 10; i++) Assert.AreEqual(None, Step());
        Release(keys.wKey);
        Press(keys.wKey);
        Assert.AreEqual(None, Step());
        Assert.AreEqual(ShooterUp, Step());
    }

    [Test]
    public void GamepadsRemainIndependentAcrossSwapAndClear()
    {
        for (int i = 0; i < 9; i++) Step();
        Press(first.dpad.left);
        Set(second.leftStick, Vector2.up);
        Assert.AreEqual(FireLeft | Up, Step());
        Press(second.dpad.right);
        controls.SetRoles(true);
        for (int i = 0; i < 11; i++) Assert.AreEqual(None, Step());
        Set(second.leftStick, Vector2.zero);
        Release(first.dpad.left);
        Release(second.dpad.right);
        Press(first.dpad.down);
        Press(second.dpad.right);
        Assert.AreEqual(Down | FireRight, Step());
        Press(second.dpad.up);
        controls.Clear();
        for (int i = 0; i < 10; i++) Assert.AreEqual(None, Step());
        Release(second.dpad.up);
        Press(second.dpad.up);
        Assert.AreEqual(None, Step());
        Assert.AreEqual(ShooterUp, Step());
        controls.SetRoles(false);
        Release(first.dpad.down);
        Press(first.dpad.down);
        Assert.AreEqual(None, Step());
        Assert.AreEqual(ShooterDown, Step());
    }

    [Test]
    public void RemovingFirstPadDoesNotReassignSecond()
    {
        InputSystem.RemoveDevice(first);
        Press(second.dpad.left);
        Assert.AreEqual(Left, Step());
        var replacement = InputSystem.AddDevice<Gamepad>();
        Press(replacement.dpad.up);
        Assert.AreEqual(ShooterUp, Step());
    }
}
