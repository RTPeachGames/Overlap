using System.Collections;
using System.Linq;
using NUnit.Framework;
using Overlap.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class SceneControlsTests : InputTestFixture
{
    private Scene scene;

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.timeScale = 1;
        if (scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
    }

    private static Replay SceneRecording()
    {
        // The scene scripts remain in Assembly-CSharp.
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        return (Replay)root.GetType().GetProperty("Recording").GetValue(root);
    }

    [UnityTest]
    public IEnumerator BothPadsKeepTheirSeatsThroughPauseAndTwoForcedRoleSwaps()
    {
        var first = InputSystem.AddDevice<Gamepad>();
        var second = InputSystem.AddDevice<Gamepad>();
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var menu = GameObject.Find("Menu");
        var players = GameObject.Find("PlayerManager");
        var recording = SceneRecording();
        yield return new WaitForSeconds(1.1f);

        void PressBoth()
        {
            currentTime = Time.realtimeSinceStartupAsDouble;
            InputSystem.QueueStateEvent(first, new GamepadState().WithButton(GamepadButton.DpadLeft));
            InputSystem.QueueStateEvent(second, new GamepadState().WithButton(GamepadButton.DpadRight));
            InputSystem.Update();
        }

        PressBoth();
        players.SendMessage("OnLevelStart");
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(recording.Inputs().All(input => input == Buttons.None));
        InputSystem.QueueStateEvent(first, new GamepadState());
        InputSystem.QueueStateEvent(second, new GamepadState());
        PressBoth();
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(recording.Inputs().Any(input => (input & Buttons.FireLeft) != 0));
        Assert.IsTrue(recording.Inputs().Any(input => (input & Buttons.Left) != 0));
        Assert.IsFalse(recording.Inputs().Any(input => (input & (Buttons.Right | Buttons.FireRight)) != 0));

        menu.SendMessage("Pause");
        int pausedAt = recording.Ticks;
        yield return null;
        menu.SendMessage("Pause");
        yield return new WaitForSeconds(1.1f);
        Assert.IsTrue(recording.Inputs().Skip(pausedAt).All(input => input == Buttons.None));
        players.SendMessage("OnLevelStart");
        InputSystem.QueueStateEvent(first, new GamepadState());
        InputSystem.QueueStateEvent(second, new GamepadState());
        PressBoth();
        yield return new WaitForSeconds(0.35f);
        var resumed = recording.Inputs().Skip(pausedAt).ToArray();
        Assert.IsTrue(resumed.Any(input => (input & Buttons.FireRight) != 0));
        Assert.IsTrue(resumed.Any(input => (input & Buttons.Right) != 0));
        Assert.IsFalse(resumed.Any(input => (input & (Buttons.Left | Buttons.FireLeft)) != 0));
        TestContext.WriteLine(recording.ToString());
    }

    [UnityTest]
    public IEnumerator PauseDiscardsQueuedAndHeldButtonsInGame()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var menu = GameObject.Find("Menu");
        var recording = SceneRecording();
        yield return new WaitForSeconds(1.1f);

        // Match the fixture clock to the unscaled clock TetrisRoot uses for expiry.
        currentTime = Time.realtimeSinceStartupAsDouble;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.A, Key.LeftArrow));
        InputSystem.Update();
        Assert.IsTrue(keyboard.wKey.isPressed);
        menu.SendMessage("Pause");
        int pausedAt = recording.Ticks;
        Assert.AreEqual(0, Time.timeScale);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.D, Key.RightArrow));
        InputSystem.Update();
        Assert.IsTrue(keyboard.sKey.isPressed);
        yield return null;
        yield return null;
        Assert.AreEqual(pausedAt, recording.Ticks);
        menu.SendMessage("Pause");
        yield return new WaitForSeconds(0.35f);
        Assert.Greater(recording.Ticks, pausedAt);
        Assert.IsTrue(recording.Inputs().All(input => input == Buttons.None));

        currentTime = Time.realtimeSinceStartupAsDouble;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.D, Key.RightArrow));
        InputSystem.QueueStateEvent(keyboard, new KeyboardState());
        InputSystem.Update();
        yield return new WaitForSeconds(0.35f);
        TestContext.WriteLine(recording.ToString());
        var inputs = recording.Inputs().ToArray();
        Assert.AreEqual(1, inputs.Count(input => (input & Buttons.ShooterDown) != 0));
        Assert.AreEqual(1, inputs.Count(input => (input & Buttons.FireLeft) != 0));
        Assert.AreEqual(1, inputs.Count(input => (input & Buttons.Right) != 0));
    }
}
