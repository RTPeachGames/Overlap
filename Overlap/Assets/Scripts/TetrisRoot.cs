using System;
using Overlap.Controls;
using Overlap.Simulation;
using UnityEngine;

public class TetrisRoot : MonoBehaviour
{
    [Header("Shared Focus (Game, 75 ms per tick)")]
    [SerializeField, Min(1)] private int focusCapacity = FocusSettings.Default.Capacity;
    [SerializeField, Min(1)] private int focusDurationTicks = FocusSettings.Default.DurationTicks;
    [SerializeField, Range(1, 99)] private int focusSpeedPercent = FocusSettings.Default.SpeedPercent;
    [SerializeField, Min(1)] private int focusRechargeTicks = FocusSettings.Default.RechargeTicks;

    [Header("Game stages (experimental)")]
    [SerializeField, Range(2, StageSequence.MaxStages)]
    private int expansionStage = StageSequence.DefaultExpansionStage;
    [SerializeField] private bool finiteTrial;
    [SerializeField] private bool enableSecondChance;
    [SerializeField] private Stage[] stages = StageSequence.InitialStages();

    private LocalControls controls;
    private FrogPlayer runner;
    private Player2 shooter;
    private BlockSpawner spawner;
    private TimeKnotView knots;
    private GridSimulation game;
    private Vector3 origin;
    private double elapsed;
    private float transitionSeconds, transitionDuration;

    // The grid has already committed the event. The scene holds the next tick
    // for a fixed time, independent of the renderer or Animator callbacks.
    public const float HandoffSeconds = 3.55f;
    public Change? Transition { get; private set; }
    public float TransitionProgress => Transition.HasValue ? 1-transitionSeconds/transitionDuration : 1;
    public Cell Departure { get; private set; }

    public event Action<GridEvent> Changed;
    public event Action FocusStarted;

    public GridSimulation Game => game;
    public RunScore Run { get; private set; }
    public Replay Recording => game.Recording;
    public static Replay LastRecording { get; private set; }

    private void Start()
    {
        var manager = GameManager.Instance;
        var players = PlayersManager.Instance;
        controls = players.Controls;
        runner = players.Runner;
        shooter = players.Shooter;
        spawner = GetComponentInChildren<BlockSpawner>();
        spawner.Initialize(GetComponentInChildren<ObjectPooling>(), shooter.ShotSprite);
        var focus = new FocusSettings(focusCapacity, focusDurationTicks, focusSpeedPercent, focusRechargeTicks);
        StageSequence sequence = StageSequence.Default;
        if (!spawner.inTutorial)
        {
            try { sequence = new StageSequence(stages, finiteTrial, enableSecondChance, expansionStage); }
            catch (ArgumentException error)
            {
                Debug.LogWarning($"{error.Message} Using default stages with Second Chance off.", this);
            }
        }
        game = new GridSimulation(unchecked((uint)Environment.TickCount), spawner.inTutorial, focus, sequence, arcade: true);
        origin = new Vector3((runner.Spawn.x + shooter.Spawn.x) / 2, runner.Spawn.y, runner.Spawn.z);
        manager.menu.SetBlockImage((int)game.Preview);
        if (!game.Tutorial)
        {
            knots = gameObject.AddComponent<TimeKnotView>();
            manager.InitializeArena();
        }
        Draw();
        if (!game.Tutorial)
        {
            Run = new RunScore();
            SampleRun();
        }
    }

    // Unity supplies a single unscaled, double-precision timestamp for the whole frame.
    private void SampleRun()
    {
        if (Run == null) return;
        var state = !game.Finished && (Time.timeScale == 0 || Transition.HasValue)
            ? RoundState.Paused : game.State;
        Run.Observe(Time.unscaledTimeAsDouble, state, game.Streak);
        GameManager.Instance.menu.ShowTime(Run.Result);
    }

    private void OnDestroy()
    {
        if (game != null) LastRecording = Recording;
    }

    public void SetPaused(bool paused)
    {
        controls.Clear();
        game.SetPaused(paused);
        SampleRun();
    }

    public void EndRun()
    {
        Transition = null;
        controls.Clear();
        game.EndRun();
        if (knots) knots.Draw(game, origin, GameManager.Instance.menu);
        ApplyEvents();
        SampleRun();
    }

    // Credit a goal-cell pickup before Observe snapshots the last clear.
    private void ApplyEvents()
    {
        int collected = 0;
        for (int i = 0; i < game.Events.Count; i++)
        {
            GridEvent change = game.Events[i];
            if (game.Arcade)
            {
                switch (change.Kind)
                {
                    case Change.Damage: case Change.Carry: case Change.Step: Departure = change.Position; break;
                    case Change.Reset: Hold(change.Kind, Departure.Y <= GridSimulation.DeathRow ? 1.45f : .95f); break;
                    case Change.Rescued: Hold(change.Kind, 1.35f); break;
                    case Change.Death: Hold(change.Kind, 1.45f); break;
                    case Change.TutorialComplete: case Change.TrialComplete: Hold(change.Kind, 1.25f); break;
                    case Change.LevelStart: Hold(change.Kind, HandoffSeconds); break;
                }
            }
            Changed?.Invoke(change);
            if (change.Kind == Change.Despawn) spawner.Release(change.PieceId);
            else if (change.Kind == Change.Rescued &&
                     Run.TryAdjust($"rescue:{change.Tick}", GridSimulation.RescuePenaltyMs))
                GameManager.Instance.menu.ShowRescue();
            else if (change.Kind == Change.KnotCollected &&
                     Run.TryAdjust($"knot:{change.PieceId}", -GridSimulation.KnotBonusMs))
                collected++;
        }
        if (collected > 0) knots.Collected(GameManager.Instance.menu, collected);
    }

    // Process after GameManager.Update so Escape wins over a tick in the same frame.
    private void LateUpdate()
    {
        if (Transition.HasValue)
        {
            controls.Clear();
            if (Time.timeScale == 0 || game.State == RoundState.Paused) return;
            transitionSeconds -= Time.deltaTime;
            if (transitionSeconds > 0) return;
            Transition = null;
            SampleRun();
            if (game.Finished) FinishScene();
            return;
        }
        if (game.Finished) return;
        SampleRun();
        if (game.State == RoundState.Paused || Time.timeScale == 0)
        {
            controls.Clear();
            return;
        }

        elapsed += Time.deltaTime;
        while (elapsed >= game.StepSeconds && !game.Finished && !Transition.HasValue)
        {
            elapsed -= game.StepSeconds;
            Advance(controls.ReadNext(game, Time.realtimeSinceStartupAsDouble));
        }
    }

    private void Advance(Buttons buttons)
    {
        Shape previous = game.Preview;
        Departure = game.Runner;
        game.Step(buttons);
        if (game.Focus.ActiveTicks == game.Focus.Settings.DurationTicks) FocusStarted?.Invoke();
        ApplyEvents();
        SampleRun();
        var manager = GameManager.Instance;
        if (game.Preview != previous) manager.menu.SetBlockImage((int)game.Preview);
        Draw();
        if (game.Finished && !Transition.HasValue) FinishScene();
        else if (game.State == RoundState.Ready) manager.ShowLevel(game.Streak);
    }

    private void Hold(Change kind, float seconds)
    {
        Transition = kind;
        transitionSeconds = transitionDuration = seconds;
        elapsed = 0;
        controls.Clear();
    }

    private void FinishScene()
    {
        controls.Clear();
        if (game.Tutorial) GameManager.Instance.EndTutorial();
        else GameManager.Instance.FinishRun();
    }

    private void Draw()
    {
        runner.transform.position = origin + new Vector3(game.Runner.X, game.Runner.Y);
        shooter.transform.position = origin + new Vector3(game.Shooter.X, game.Shooter.Y);
        shooter.ShowCooldown(game.CooldownRemaining);
        if (!game.Tutorial) GameManager.Instance.menu.ShowFocus(game.Focus, game.HasSecondChance);
        spawner.Draw(game.Pieces, origin);
        if (knots) knots.Draw(game, origin, GameManager.Instance.menu);
    }
}
