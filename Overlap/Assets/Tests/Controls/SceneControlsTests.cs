using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using Overlap.Controls;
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

    // Optional camera-only artifacts in the disposable project's evidence directory.
    private static IEnumerator CaptureBoard(string name)
    {
        string output = System.Environment.GetEnvironmentVariable("OVERLAP_QA_CAPTURE");
        if (string.IsNullOrEmpty(output)) yield break;
        // Synchronous clears can queue both 1.83 s role animations in one frame.
        // Keep the board at the recorded tick until the overlays have cleared.
        yield return new WaitForSeconds(4.25f);
        var camera = GameObject.Find("Main Camera").GetComponent<Camera>();
        var target = RenderTexture.GetTemporary(960, 540, 24);
        var pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
        var oldTarget = camera.targetTexture;
        var oldActive = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            File.WriteAllBytes(Path.Combine(output, name + ".png"), pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = oldTarget;
            RenderTexture.active = oldActive;
            RenderTexture.ReleaseTemporary(target);
            Object.Destroy(pixels);
        }
    }

    private static void AssertNextBesideBoard(GridSimulation game)
    {
        var labels = GameObject.Find("Arcade").GetComponentsInChildren<UnityEngine.UI.Text>()
            .Where(text => text.enabled).ToArray();
        var next = labels.Single(text => text.text == "NEXT");
        var position = next.rectTransform.anchoredPosition;
        // Canvas coordinates start at screen center. Leave room for the shooter
        // and keep the preview within five tile widths of the left board edge.
        float half = (game.Edge - .5f) * 40;
        Assert.That(-game.HomeSide * position.x - half, Is.InRange(150f, 200f));
        Assert.That(position.y, Is.InRange(50f, 125f));
        Assert.GreaterOrEqual(next.fontSize, 24);
        var aim = labels.Single(text => text.text.EndsWith("    Aim")).rectTransform.anchoredPosition;
        Assert.IsTrue(game.HomeSide * (position.x - aim.x) > 240 || aim.y < -100, "Controls overlap the preview");
    }

    [UnityTest]
    public IEnumerator OpeningAndGameUseOnlyTheJamLoopAtItsOriginalVolume()
    {
        foreach (string name in new[] { "Opening Screen", "Game" })
        {
            yield return SceneManager.LoadSceneAsync(name, LoadSceneMode.Additive);
            scene = SceneManager.GetSceneByName(name);
            yield return null;
            var sources = scene.GetRootGameObjects()
                .SelectMany(obj => obj.GetComponentsInChildren<AudioSource>(true)).ToArray();
            var original = sources.Single(s => s.loop && s.gameObject.name == "Game");
            var player = sources.Single(s => s.loop && s.isPlaying);
            Assert.AreEqual("game-music-7408", player.clip.name);
            Assert.AreSame(original.clip, player.clip);
            Assert.AreEqual(original.volume, player.volume);
            Assert.IsFalse(original.isPlaying);
            var controller = player.GetComponent("ArcadeSound");
            var toggle = controller.GetType().GetMethod("ToggleMusic");
            bool muted = player.mute;
            toggle.Invoke(controller, null);
            Assert.AreEqual(!muted, player.mute);
            toggle.Invoke(controller, null);
            Assert.AreEqual(muted, player.mute);
            yield return SceneManager.UnloadSceneAsync(scene);
        }
    }

    [UnityTest]
    public IEnumerator ArcadeArrowsStepImmediatelyAndEscapeFreezesThePlayerAndAudio()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var game = (GridSimulation)root.GetType().GetProperty("Game").GetValue(root);
        Assert.IsTrue(game.Arcade);
        var layer = GameObject.Find("Arcade");
        Assert.IsNotNull(layer);
        Assert.IsTrue(layer.GetComponent<Canvas>().isActiveAndEnabled);
        AssertNextBesideBoard(game);
        Assert.IsTrue(ArcadeLabel("HOME"));
        Assert.IsTrue(ArcadeLabel("-2 SEC"));
        var music = layer.GetComponents<AudioSource>().Single(source => source.loop);
        bool originalMute = music.mute;
        void KeyEvent(params Key[] keys)
        {
            currentTime = Time.realtimeSinceStartupAsDouble;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
        }
        KeyEvent(Key.M);
        yield return null;
        KeyEvent();
        yield return null; // ArcadeCanvas consumes the press in LateUpdate.
        Assert.AreEqual(!originalMute, music.mute);
        KeyEvent(Key.LeftArrow);
        yield return null;
        KeyEvent();
        yield return new WaitForSecondsRealtime(.18f);
        Assert.AreEqual(2, game.Runner.X);
        KeyEvent(Key.Escape);
        yield return null;
        KeyEvent();
        yield return null;
        Assert.AreEqual(RoundState.Paused, game.State);
        Assert.IsTrue(AudioListener.pause);
        Assert.IsTrue(layer.GetComponentsInChildren<UnityEngine.UI.Text>()
            .Any(text => text.enabled && text.text == "PAUSED"));
        Assert.IsFalse(layer.GetComponentsInChildren<UnityEngine.UI.Text>()
            .Any(text => text.enabled && text.text == "NEXT"));
        int frozen = game.Tick;
        KeyEvent(Key.M);
        yield return null;
        KeyEvent();
        yield return null; // ArcadeCanvas consumes the press in LateUpdate.
        Assert.AreEqual(originalMute, music.mute);
        Assert.AreEqual(RoundState.Paused, game.State);
        KeyEvent();
        yield return new WaitForSecondsRealtime(.18f);
        Assert.AreEqual(frozen, game.Tick);
        KeyEvent(Key.Escape);
        yield return null;
        KeyEvent();
        yield return new WaitForSecondsRealtime(.18f);
        Assert.IsFalse(AudioListener.pause);
        Assert.Greater(game.Tick, frozen);
        AssertNextBesideBoard(game);
    }

    private static bool ArcadeLabel(string value) =>
        GameObject.Find("Arcade").GetComponentsInChildren<UnityEngine.UI.Text>()
            .Any(text => text.enabled && text.text == value);

    [UnityTest]
    public IEnumerator ClearAndBothSwapsHoldClockAndDiscardInputUntilReady()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var game = new GridSimulation(0, arcade: true);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        var menu = GameObject.Find("Menu");
        for (int stage = 1; stage <= 2; stage++)
        {
            foreach (Buttons input in game.StageRoute) root.SendMessage("Advance", input);
            int tick = game.Tick;
            long time = run.Result.ElapsedMs;
            Assert.AreEqual(stage, run.Result.StagesCleared);
            yield return null;
            Assert.IsTrue(ArcadeLabel($"STAGE {stage:00} CLEAR!"));
            var scratch = GameObject.Find("Arcade").GetComponents<AudioSource>()
                .Single(source => source.clip && source.clip.name == "Sound for Role switch");
            Assert.IsFalse(scratch.isPlaying);
            menu.SendMessage("Pause");
            float Progress() => (float)root.GetType().GetProperty("TransitionProgress").GetValue(root);
            float progress = Progress();
            yield return new WaitForSecondsRealtime(.18f);
            Assert.AreEqual(progress, Progress());
            menu.SendMessage("Pause");
            yield return new WaitForSecondsRealtime(1.95f);
            Assert.IsTrue(ArcadeLabel("SWAP ROLES!"));
            Assert.IsTrue(scratch.isPlaying);
            Assert.IsFalse(GameObject.Find("balck screen animation").GetComponent<AudioSource>().isPlaying);
            Assert.IsTrue(ArcadeLabel("RUNNER") && ArcadeLabel("SHOOTER"));
            Assert.AreEqual(game.RolesSwapped, stage == 1);
            Assert.AreEqual(time, run.Result.ElapsedMs);
            Assert.AreEqual(tick, game.Tick);
            currentTime = Time.realtimeSinceStartupAsDouble;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.UpArrow));
            yield return null;
            double deadline = Time.realtimeSinceStartupAsDouble + 3;
            while (Progress() < 1 && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.AreEqual(1f, Progress());
            Assert.AreEqual(tick, game.Tick);
            Assert.AreEqual(time, run.Result.ElapsedMs);
            AssertNextBesideBoard(game);
            Assert.AreEqual(stage == 1 ? -game.Edge : game.Edge, game.Runner.X);
            Assert.AreEqual(-game.Runner.X, game.Shooter.X);
            string hint = stage == 1 ? "Runner    Press D" : "Runner    Press LEFT";
            if (!ArcadeLabel(hint)) yield return null;
            Assert.IsTrue(ArcadeLabel(hint), "Expected " + hint + " after handoff. Visible labels " +
                string.Join(", ", GameObject.Find("Arcade").GetComponentsInChildren<UnityEngine.UI.Text>()
                    .Where(text => text.enabled).Select(text => text.text)));
            Assert.IsTrue(ArcadeLabel("TEAM LIVES"));
            Assert.IsTrue(ArcadeLabel("CLEAR 03    +1 HEART"));
            if (stage == 1)
            {
                // The next route is injected in a single frame. Let the original
                // clip's silent padding finish first, without advancing the route.
                if (scratch.isPlaying) Assert.Greater(scratch.time, 2.45f);
                ((Behaviour)root).enabled = false;
                yield return new WaitForSecondsRealtime(.65f);
                ((Behaviour)root).enabled = true;
                Assert.IsFalse(scratch.isPlaying);
            }
            else
            {
                yield return new WaitForSecondsRealtime(.24f);
                Assert.Greater(game.Tick, tick);
                Assert.Greater(run.Result.ElapsedMs, time);
                Assert.IsTrue(game.Recording.Inputs().Skip(tick).All(input => input == Buttons.None));
            }
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            InputSystem.Update();
        }
    }

    [UnityTest]
    public IEnumerator SideExitReturnsToStartWithNoTicksOrTimeCharged()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var game = new GridSimulation(0, arcade: true);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        foreach (Buttons input in new[] { Buttons.Left, Buttons.Left | Buttons.FireLeft, Buttons.Up, Buttons.Up, Buttons.Up })
            root.SendMessage("Advance", input);
        Assert.Greater(game.SupportId, 0);
        while (game.Tick < 40 && game.SupportId != 0) root.SendMessage("Advance", Buttons.None);
        Assert.IsTrue(game.Events.Any(e => e.Kind == Change.Reset));
        long held = run.Result.ElapsedMs;
        int tick = game.Tick;
        yield return new WaitForSecondsRealtime(.35f);
        Assert.IsTrue(ArcadeLabel("WALL    -1/2 HEART"));
        Assert.AreEqual(3, game.HalfHearts);
        Assert.AreEqual(tick, game.Tick);
        Assert.AreEqual(held, run.Result.ElapsedMs);
        yield return new WaitForSecondsRealtime(1);
        Assert.AreEqual(game.Edge, game.Runner.X);
        Assert.Zero(game.Runner.Y);
        Assert.Greater(game.Tick, tick);
        Assert.Greater(run.Result.ElapsedMs, held);
        AssertNextBesideBoard(game);
    }

    [UnityTest]
    public IEnumerator ReloadAfterPausedExpansionStartsNarrowWithFreshRolesAndScore()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        MonoBehaviour Root() => (MonoBehaviour)GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        LocalControls Controls()
        {
            var players = GameObject.Find("PlayerManager").GetComponent("PlayersManager");
            return (LocalControls)players.GetType().GetProperty("Controls").GetValue(players);
        }
        var root = Root();
        root.enabled = false;
        var game = new GridSimulation(0);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        for (int stage = 1; stage <= 4; stage++)
        {
            var route = game.StageRoute;
            for (int t = 0; t < route.Count; t++)
            {
                root.SendMessage("Advance", route[t]);
                if (t != 79 || (stage != 2 && stage != 4)) continue;
                yield return null;
                AssertNextBesideBoard(game);
                yield return CaptureBoard(stage == 2 ? "narrow" : "expanded");
                if (stage == 4) break;
            }
        }
        Assert.AreEqual(6, game.Edge);
        Assert.IsTrue(Controls().Swapped);
        root.SendMessage("Advance", Buttons.Focus);
        GameObject.Find("Menu").SendMessage("Pause");
        Assert.AreEqual(RoundState.Paused, game.State);
        root.SendMessage("EndRun");
        Assert.IsEmpty(game.Pieces);
        TestContext.WriteLine(game.Recording.ToString());
        // Keep the test runner scene. Physical R and the opening graph are a manual gate.
        yield return SceneManager.UnloadSceneAsync(scene);
        Assert.AreEqual(1, Time.timeScale);
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        root = Root();
        var fresh = (GridSimulation)root.GetType().GetProperty("Game").GetValue(root);
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        Assert.AreNotSame(game, fresh);
        Assert.AreEqual(3, fresh.Edge);
        Assert.Zero(fresh.Streak);
        Assert.IsFalse(Controls().Swapped);
        Assert.AreEqual(1, fresh.Focus.Charges);
        Assert.Zero(fresh.Focus.ActiveTicks);
        Assert.Zero(run.Result.StagesCleared);
        Assert.IsEmpty(run.Adjustments);
    }

    private static readonly int[] RightTicks = { 69, 76, 89, 96, 106, 110, 112, 114, 115, 117 };
    private static readonly int[] UpTicks = { 63, 66, 85, 86, 95, 109, 111, 113, 116, 118, 120, 121, 122, 123, 124 };

    private static Buttons FirstStage(int tick)
    {
        Buttons input = Buttons.None;
        if (tick <= 22 && tick % 2 == 0) input |= Buttons.ShooterDown;
        if (tick >= 22 && tick % 10 == 2) input |= Buttons.FireLeft;
        if (tick >= 24 && tick % 10 == 4) input |= Buttons.ShooterUp;
        if (tick == 35 || tick == 119) input |= Buttons.Left;
        if (RightTicks.Contains(tick)) input |= Buttons.Right;
        if (UpTicks.Contains(tick)) input |= Buttons.Up;
        return input;
    }

    [UnityTest]
    public IEnumerator KnotPreviewTracksShotAndBothMarkersClearOnCollectionAndReuse()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        var game = new GridSimulation(0);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        var origin = (Vector3)root.GetType().GetField("origin", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(root);
        var shot = GameObject.Find("Shot Knot").GetComponent<SpriteRenderer>();
        var fall = GameObject.Find("Falling Knot").GetComponent<SpriteRenderer>();
        var preview = GameObject.Find("Preview Knot").GetComponent<SpriteRenderer>();
        var notice = GameObject.Find("KnotNotice").GetComponent("TextMeshProUGUI");
        string Text() => (string)notice.GetType().GetProperty("text").GetValue(notice);
        var sound = root.GetComponent<AudioSource>();
        Assert.AreEqual("Time Knot", sound.clip.name);
        Assert.Greater(sound.clip.length, 0.3f);

        for (int tick = 1; tick <= 125; tick++)
        {
            Buttons input = tick == 125 ? Buttons.Up : FirstStage(tick);
            if (tick == 99) input |= Buttons.Right;
            if (tick == 100) input |= Buttons.Left;
            root.SendMessage("Advance", input);
            Assert.AreEqual(tick >= 32 && tick < 42, preview.enabled);
            if (preview.enabled)
            {
                Assert.IsTrue(preview.gameObject.activeInHierarchy);
                Assert.AreEqual(Vector3.zero, preview.transform.localPosition);
                StringAssert.Contains("Next shot", Text());
            }
            Assert.AreEqual(tick >= 42 && tick < 69, shot.enabled);
            Assert.AreEqual(tick >= 21 && tick < 99, fall.enabled);
            foreach (var piece in game.Pieces)
            {
                if (!(piece.Knot is Cell knot) || knot.Y > GridSimulation.GoalRow) continue;
                var marker = piece.Falling ? fall : shot;
                var target = origin + new Vector3(knot.X, knot.Y);
                Assert.Less(Vector3.Distance(target, marker.transform.position), 0.0001f, $"tick {tick}");
            }
            if (tick == 69 || tick == 99) StringAssert.Contains("TIME KNOT   -2s", Text());
            Assert.AreEqual(tick < 69 ? 0 : tick < 99 ? 2000 : 4000, run.Result.BonusMs);
        }
        CollectionAssert.AreEqual(new[] { ("knot:5", -2000), ("knot:1", -2000) }, run.Adjustments);
        Assert.AreEqual(1, run.Result.StagesCleared);
        for (int i = 0; i < 500; i++) root.SendMessage("Advance", Buttons.FireRight);
        Assert.IsFalse(preview.enabled || shot.enabled || fall.enabled);
        Assert.AreEqual(4000, run.Result.BonusMs);
    }

    [UnityTest]
    public IEnumerator FocusShowsSharedStockAndCountsRealTimeAcrossPause()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        var game = (GridSimulation)root.GetType().GetProperty("Game").GetValue(root);
        var label = GameObject.Find("SharedFocus").GetComponent("TextMeshProUGUI");
        string Text() => (string)label.GetType().GetProperty("text").GetValue(label);
        var menu = GameObject.Find("Menu");
        StringAssert.Contains("FOCUS   1/2", Text());
        root.SendMessage("Advance", Buttons.Focus);
        StringAssert.Contains("FOCUS   0/2", Text());
        StringAssert.Contains("Board 50%", Text());
        Assert.AreEqual(1, Time.timeScale);
        double start = Time.unscaledTimeAsDouble;
        long before = run.Result.ElapsedMs;
        yield return new WaitForSecondsRealtime(0.35f);
        menu.SendMessage("Pause");
        Assert.AreEqual((Time.unscaledTimeAsDouble - start) * 1000, run.Result.ElapsedMs - before, 1);
        int remaining = game.Focus.ActiveTicks;
        Assert.That(remaining, Is.InRange(1, 29));
        long paused = run.Result.ElapsedMs;
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(remaining, game.Focus.ActiveTicks);
        Assert.AreEqual(paused, run.Result.ElapsedMs);
        menu.SendMessage("Pause");
        for (int i = 0; i < remaining; i++) root.SendMessage("Advance", Buttons.None);
        StringAssert.Contains("Next +1", Text());
        Canvas.ForceUpdateCanvases();
        Assert.IsFalse((bool)label.GetType().GetProperty("isTextOverflowing").GetValue(label));
        TestContext.WriteLine(game.Recording.ToString());
    }

    [UnityTest]
    public IEnumerator EarnedRescueShowsOnePenaltyAndKeepsTheSwappedRound()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        Assert.IsFalse(SceneRecording().Sequence.SecondChanceEnabled);
        CollectionAssert.AreEqual(StageSequence.InitialStages(), SceneRecording().Sequence.Stages);
        var stages = StageSequence.InitialStages();
        stages[0].GrantSecondChance = true;
        var game = new GridSimulation(0, sequence: new StageSequence(stages, secondChanceEnabled: true));
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        var label = GameObject.Find("SharedFocus").GetComponent("TextMeshProUGUI");
        string Text() => (string)label.GetType().GetProperty("text").GetValue(label);
        for (int tick = 1; tick <= 125; tick++)
            root.SendMessage("Advance", tick == 125 ? Buttons.Up : FirstStage(tick));
        StringAssert.Contains("Second Chance ready", Text());
        StringAssert.Contains("FOCUS   2/2", Text());

        // Wait at the new edge and step onto a falling Row.
        for (int i = 0; i < 600 && game.SupportAt(new Cell(game.Edge - 1, 0)) == 0; i++)
            root.SendMessage("Advance", Buttons.None);
        root.SendMessage("Advance", Buttons.Left);
        Assert.AreNotEqual(0, game.SupportId);
        for (int i = 0; i < 40 && game.HasSecondChance; i++) root.SendMessage("Advance", Buttons.None);
        Assert.AreEqual(Change.Rescued, game.Events.Last().Kind);
        root.SendMessage("ApplyEvents");
        Assert.IsTrue(game.RolesSwapped);
        Assert.AreEqual(1, run.Result.StagesCleared);
        Assert.AreEqual(5000, run.Result.PenaltyMs);
        StringAssert.Contains("Rescued   +5s", Text());
        var timer = GameObject.Find("RunTime").GetComponent("TextMeshProUGUI");
        StringAssert.Contains("Penalty  +5s", (string)timer.GetType().GetProperty("text").GetValue(timer));
        Canvas.ForceUpdateCanvases();
        Assert.IsFalse((bool)label.GetType().GetProperty("isTextOverflowing").GetValue(label));
        TestContext.WriteLine(game.Recording.ToString());
    }

    [UnityTest]
    public IEnumerator OneStageTrialEndsInGameResultsWithoutSwappingAgain()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var sequence = new StageSequence(new[] { StageSequence.InitialStages()[0] }, finiteTrial: true);
        var game = new GridSimulation(0, sequence: sequence);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        for (int tick = 1; tick <= 125; tick++)
            root.SendMessage("Advance", tick == 125 ? Buttons.Up : FirstStage(tick));
        Assert.AreEqual(RoundState.Results, game.State);
        var timer = GameObject.Find("RunTime").GetComponent("TextMeshProUGUI");
        string text = (string)timer.GetType().GetProperty("text").GetValue(timer);
        StringAssert.Contains("TRIAL COMPLETE", text);
        StringAssert.Contains("Stages cleared  1", text);
        StringAssert.Contains("Retry", text);
        yield return null;
        Assert.AreEqual(125, game.Tick);
    }

    [UnityTest]
    public IEnumerator RunClockIgnoresBoardSpeedAndFreezesOnPauseAndDeath()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        var menu = GameObject.Find("Menu");
        var label = GameObject.Find("RunTime").GetComponent("TextMeshProUGUI");
        string Text() => (string)label.GetType().GetProperty("text").GetValue(label);
        menu.SendMessage("Pause");
        long paused = run.Result.ElapsedMs;
        yield return new WaitForSecondsRealtime(0.15f);
        Assert.AreEqual(paused, run.Result.ElapsedMs);
        menu.SendMessage("Pause");
        double start = Time.unscaledTimeAsDouble;
        Time.timeScale = 0.25f; // Model slow motion without introducing a Focus mechanic.
        Assert.IsTrue(run.TryAdjust("cell", -2000));
        Assert.IsFalse(run.TryAdjust("cell", -2000));
        Assert.IsTrue(run.TryAdjust("penalty", 500));
        yield return new WaitForSecondsRealtime(0.4f);
        menu.SendMessage("Pause");
        Assert.AreEqual((Time.unscaledTimeAsDouble - start) * 1000, run.Result.ElapsedMs - paused, 1);
        StringAssert.Contains("Bonus  -2s", Text());
        StringAssert.Contains("Penalty  +0.5s", Text());
        menu.SendMessage("Pause");

        // Ride a falling piece to the bottom. All injected ticks share one frame.
        var game = new GridSimulation(0);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        long before = run.Result.ElapsedMs;
        for (int tick = 1; tick <= 236 && !game.Finished; tick++)
            root.SendMessage("Advance", tick <= 116 ? FirstStage(tick) : Buttons.None);
        Assert.AreEqual(RoundState.Death, game.State);
        yield return new WaitForSecondsRealtime(0.2f);
        Assert.AreEqual(before, run.Result.ElapsedMs);
        StringAssert.Contains("RUN RESULTS", Text());
        StringAssert.Contains("Stages cleared  0", Text());
        StringAssert.Contains("Elapsed", Text());
        StringAssert.Contains("Adjusted", Text());
        Canvas.ForceUpdateCanvases();
        Assert.IsFalse((bool)label.GetType().GetProperty("isTextOverflowing").GetValue(label));
    }

    [UnityTest]
    public IEnumerator GoalWithAnimationDisabledReleasesViewsAndIgnoresDuplicateSignals()
    {
        var keyboard = InputSystem.AddDevice<Keyboard>();
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        var manager = GameObject.Find("GameManager").GetComponent("GameManager");
        var players = GameObject.Find("PlayerManager").GetComponent("PlayersManager");
        var controls = (LocalControls)players.GetType().GetProperty("Controls").GetValue(players);
        SpriteRenderer Actor(string name) =>
            ((Component)players.GetType().GetProperty(name).GetValue(players)).GetComponent<SpriteRenderer>();
        var runner = Actor("Runner");
        var shooter = Actor("Shooter");
        var initialRunner = runner.sprite;
        var initialShooter = shooter.sprite;
        var score = GameObject.Find("Score (TMP)").GetComponent("TextMeshProUGUI");
        string Labels() => (string)score.GetType().GetProperty("text").GetValue(score);
        StringAssert.Contains("WASD/Pad 1  Shooter", Labels());
        StringAssert.Contains("Arrows/Pad 2  Runner", Labels());
        var edge = (Transform)manager.GetType().GetField("rightEdge").GetValue(manager);
        float start = edge.position.x;
        manager.GetType().GetField("switchPlayers").SetValue(manager, null);
        int ActiveViews() => root.GetComponentsInChildren<MonoBehaviour>()
            .Count(view => view.GetType().Name == "BlockManager");

        // Drive the first seed-zero staircase synchronously through the real scene adapter.
        Assert.Zero(ActiveViews());
        var game = new GridSimulation(0);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        for (int tick = 1; tick < 125; tick++)
        {
            root.SendMessage("Advance", FirstStage(tick));
            Assert.AreEqual(game.Pieces.Count, ActiveViews());
        }
        Assert.Greater(ActiveViews(), 0);
        currentTime = Time.realtimeSinceStartupAsDouble;
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W, Key.A, Key.LeftArrow));
        InputSystem.Update();
        root.SendMessage("Advance", Buttons.Up);
        manager.SendMessage("ShowLevel", 1);
        manager.SendMessage("ShowLevel", 1);
        manager.SendMessage("ShowLevel", 2);
        Assert.AreEqual(1, game.Streak);
        var run = (RunScore)root.GetType().GetProperty("Run").GetValue(root);
        Assert.AreEqual(1, run.Result.StagesCleared);
        Assert.AreEqual(start, edge.position.x, 0.001f);
        Assert.AreEqual(initialShooter, runner.sprite);
        Assert.AreEqual(initialRunner, shooter.sprite);
        Assert.IsTrue(controls.Swapped);
        StringAssert.Contains("WASD/Pad 1  Runner", Labels());
        StringAssert.Contains("Arrows/Pad 2  Shooter", Labels());
        Canvas.ForceUpdateCanvases();
        var mesh = (Mesh)score.GetType().GetProperty("mesh").GetValue(score);
        Assert.IsTrue(mesh.uv2.Any(uv => uv.y != 0), "Legacy TMP shader requires glyph scale");
        var corners = new Vector3[4];
        ((RectTransform)score.transform).GetWorldCorners(corners);
        Assert.That(corners[0].x, Is.InRange(0f, (float)Screen.width));
        Assert.That(corners[0].y, Is.InRange(0f, (float)Screen.height));
        Assert.That(corners[2].x, Is.InRange(0f, (float)Screen.width));
        Assert.That(corners[2].y, Is.InRange(0f, (float)Screen.height));
        Assert.Zero(ActiveViews());
        for (int i = 0; i < 21; i++)
        {
            Assert.AreEqual(Buttons.None, controls.ReadNext(game, currentTime));
            root.SendMessage("Advance", Buttons.None);
        }
        Assert.AreEqual(1, ActiveViews());
        root.SendMessage("EndRun");
        Assert.Zero(ActiveViews());
    }

    [UnityTest]
    public IEnumerator ArenaFramesShooterExtremesAndGoalAcrossOneExpansion()
    {
        yield return SceneManager.LoadSceneAsync("Game", LoadSceneMode.Additive);
        scene = SceneManager.GetSceneByName("Game");
        yield return null;
        var root = (MonoBehaviour)GameObject.Find("TetrisRoot").GetComponent("TetrisRoot");
        root.enabled = false; // Advance only recorded inputs while the camera runs normally.
        var game = new GridSimulation(0);
        root.GetType().GetField("game", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(root, game);
        var origin = (Vector3)root.GetType().GetField("origin", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(root);
        var camera = GameObject.Find("Main Camera").GetComponent<Camera>();
        var decorations = new[] { "BlockDisplay", "Logo", "esc button", "restart ui" }
            .SelectMany(name => GameObject.Find(name).GetComponentsInChildren<SpriteRenderer>()).ToArray();
        Assert.IsFalse(GameObject.Find("Block Spawner").GetComponentsInChildren<SpriteRenderer>()
            .Any(marker => marker.enabled));
        var right = GameObject.Find("RightEdge").transform;
        var left = GameObject.Find("LeftEdge").transform;
        float startRight = right.position.x, startLeft = left.position.x;

        void Inside(Vector3 point)
        {
            Vector3 p = camera.WorldToViewportPoint(point);
            Assert.That(p.x, Is.InRange(0f, 1f), point.ToString());
            Assert.That(p.y, Is.InRange(0f, 1f), point.ToString());
        }

        void CheckFrame()
        {
            Inside(origin + new Vector3(-game.Edge - 1.5f, GridSimulation.DeathRow + 0.25f));
            Inside(origin + new Vector3(-game.Edge - 1.5f, GridSimulation.GoalRow + 0.75f));
            Inside(origin + new Vector3(game.Edge + 0.5f, GridSimulation.GoalRow + 0.5f));
            foreach (var sprite in decorations)
            {
                if (!sprite.gameObject.activeInHierarchy) continue;
                Inside(sprite.bounds.min);
                Inside(sprite.bounds.max);
            }
        }

        camera.aspect = 4f / 3;
        yield return null;
        float initial = camera.orthographicSize;
        CheckFrame();
        for (int clear = 1; clear <= 5; clear++)
        {
            foreach (Buttons input in game.StageRoute) root.SendMessage("Advance", input);
            Assert.AreEqual(clear, game.Streak);
            float offset = clear < 3 ? 0 : 3;
            Assert.AreEqual(startRight + offset, right.position.x, 0.001f);
            Assert.AreEqual(startLeft - offset, left.position.x, 0.001f);
            Assert.AreEqual(clear % 2 == 1, game.RolesSwapped);
            CheckFrame();
            if (clear < 3) Assert.AreEqual(initial, camera.orthographicSize);
            if (clear != 3) continue;
            var menu = GameObject.Find("Menu");
            menu.SendMessage("Pause");
            float paused = camera.orthographicSize;
            yield return new WaitForSecondsRealtime(0.1f);
            Assert.AreEqual(paused, camera.orthographicSize);
            menu.SendMessage("Pause");
            float until = Time.time + 0.55f;
            while (Time.time < until)
            {
                float before = camera.orthographicSize;
                yield return null;
                Assert.GreaterOrEqual(camera.orthographicSize, before);
                CheckFrame();
            }
            Assert.Greater(camera.orthographicSize, initial);
        }
        camera.aspect = 16f / 9;
        yield return null;
        CheckFrame();
        Assert.AreEqual(12.5f, camera.orthographicSize, 0.001f);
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
        players.SendMessage("SetRoles", true);
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(recording.Inputs().All(input => input == Buttons.None));
        InputSystem.QueueStateEvent(first, new GamepadState());
        InputSystem.QueueStateEvent(second, new GamepadState());
        PressBoth();
        yield return new WaitForSeconds(0.35f);
        Assert.IsTrue(recording.Inputs().Any(input => (input & Buttons.FireRight) != 0));
        Assert.IsTrue(recording.Inputs().Any(input => (input & Buttons.Left) != 0));
        Assert.IsFalse(recording.Inputs().Any(input => (input & (Buttons.Right | Buttons.FireLeft)) != 0));

        menu.SendMessage("Pause");
        int pausedAt = recording.Ticks;
        yield return null;
        menu.SendMessage("Pause");
        yield return new WaitForSeconds(1.1f);
        Assert.IsTrue(recording.Inputs().Skip(pausedAt).All(input => input == Buttons.None));
        players.SendMessage("SetRoles", false);
        InputSystem.QueueStateEvent(first, new GamepadState());
        InputSystem.QueueStateEvent(second, new GamepadState());
        PressBoth();
        yield return new WaitForSeconds(0.35f);
        var resumed = recording.Inputs().Skip(pausedAt).ToArray();
        Assert.IsTrue(resumed.Any(input => (input & Buttons.FireLeft) != 0));
        Assert.IsTrue(resumed.Any(input => (input & Buttons.Right) != 0));
        Assert.IsFalse(resumed.Any(input => (input & (Buttons.Left | Buttons.FireRight)) != 0));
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
        Assert.IsTrue(menu.transform.Find("PauseImage").gameObject.activeInHierarchy);
        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.D, Key.RightArrow));
        InputSystem.Update();
        Assert.IsTrue(keyboard.sKey.isPressed);
        yield return null;
        yield return null;
        Assert.AreEqual(pausedAt, recording.Ticks);
        menu.SendMessage("Pause");
        Assert.IsFalse(menu.transform.Find("PauseImage").gameObject.activeInHierarchy);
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
        Assert.AreEqual(1, inputs.Count(input => (input & Buttons.FireRight) != 0));
        Assert.AreEqual(1, inputs.Count(input => (input & Buttons.Right) != 0));
    }
}
