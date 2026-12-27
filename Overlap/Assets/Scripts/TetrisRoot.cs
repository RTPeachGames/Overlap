using System;
using Overlap.Controls;
using Overlap.Simulation;
using UnityEngine;

public class TetrisRoot : MonoBehaviour
{
    private LocalControls controls;
    private FrogPlayer runner;
    private Player2 shooter;
    private BlockSpawner spawner;
    private GridSimulation game;
    private Vector3 origin;
    private double elapsed;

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
        game = new GridSimulation(unchecked((uint)Environment.TickCount), spawner.inTutorial);
        origin = new Vector3((runner.Spawn.x + shooter.Spawn.x) / 2, runner.Spawn.y, runner.Spawn.z);
        manager.menu.SetBlockImage((int)game.Preview);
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
        var state = Time.timeScale == 0 && !game.Finished ? RoundState.Paused : game.State;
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
        controls.Clear();
        game.EndRun();
        SampleRun();
        ReleaseViews();
    }

    private void ReleaseViews()
    {
        foreach (GridEvent change in game.Events)
            if (change.Kind == Change.Despawn) spawner.Release(change.PieceId);
    }

    // Process after GameManager.Update so Escape wins over a tick in the same frame.
    private void LateUpdate()
    {
        if (game.Finished) return;
        SampleRun();
        if (game.State == RoundState.Paused || Time.timeScale == 0)
        {
            controls.Clear();
            return;
        }

        elapsed += Time.deltaTime;
        while (elapsed >= GridSimulation.TickSeconds && !game.Finished)
        {
            elapsed -= GridSimulation.TickSeconds;
            Advance(controls.ReadNext(game, Time.realtimeSinceStartupAsDouble));
        }
    }

    private void Advance(Buttons buttons)
    {
        Shape previous = game.Preview;
        game.Step(buttons);
        SampleRun();
        var manager = GameManager.Instance;
        ReleaseViews();
        if (game.Preview != previous) manager.menu.SetBlockImage((int)game.Preview);
        Draw();
        if (game.Finished)
        {
            controls.Clear();
            if (game.State == RoundState.Death) manager.PlayerDied();
            else manager.EndTutorial();
        }
        else if (game.State == RoundState.Ready) manager.ShowLevel(game.Streak);
    }

    private void Draw()
    {
        runner.transform.position = origin + new Vector3(game.Runner.X, game.Runner.Y);
        shooter.transform.position = origin + new Vector3(game.Shooter.X, game.Shooter.Y);
        shooter.ShowCooldown(game.CooldownRemaining);
        spawner.Draw(game.Pieces, origin);
    }
}
