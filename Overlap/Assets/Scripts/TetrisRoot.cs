using System;
using Overlap.Simulation;
using UnityEngine;

public class TetrisRoot : MonoBehaviour
{
    private const Buttons RunnerKeys = Buttons.Left | Buttons.Right | Buttons.Up | Buttons.Down;
    private const Buttons ShotKeys = Buttons.FireLeft | Buttons.FireRight;
    private FrogPlayer runner;
    private Player2 shooter;
    private BlockSpawner spawner;
    private GridSimulation game;
    private Vector3 origin;
    private double elapsed;
    private Buttons input;

    public Replay Recording => game.Recording;
    public static Replay LastRecording { get; private set; }

    private void Start()
    {
        var manager = GameManager.Instance;
        runner = manager.GetComponentInChildren<FrogPlayer>();
        shooter = manager.GetComponentInChildren<Player2>();
        spawner = GetComponentInChildren<BlockSpawner>();
        spawner.Initialize(GetComponentInChildren<ObjectPooling>(), shooter.ShotSprite);
        game = new GridSimulation(unchecked((uint)Environment.TickCount), spawner.inTutorial);
        origin = new Vector3((runner.Spawn.x + shooter.Spawn.x) / 2, runner.Spawn.y, runner.Spawn.z);
        manager.menu.SetBlockImage((int)game.Preview);
        Draw();
    }

    private void OnDestroy()
    {
        if (game != null) LastRecording = Recording;
    }

    private void Update()
    {
        if (game.Finished || Time.timeScale == 0) return;

        // Retain the first runner press and both vertical shooter flags across render frames.
        if ((input & RunnerKeys) == 0) input |= runner.ReadInput();
        Buttons shooterInput = shooter.ReadInput();
        if ((input & ShotKeys) != 0) shooterInput &= ~ShotKeys;
        input |= shooterInput;
        elapsed += Time.deltaTime;
        while (elapsed >= GridSimulation.TickSeconds && !game.Finished)
        {
            elapsed -= GridSimulation.TickSeconds;
            Advance(input);
            input = Buttons.None;
        }
    }

    private void Advance(Buttons buttons)
    {
        Shape previous = game.Preview;
        game.Step(buttons);
        var manager = GameManager.Instance;
        if (game.Preview != previous) manager.menu.SetBlockImage((int)game.Preview);
        foreach (GridEvent change in game.Events)
        {
            switch (change.Kind)
            {
                case Change.Despawn: spawner.Release(change.PieceId); break;
                case Change.LevelStart: manager.ShowLevel(game.Streak); break;
                case Change.Death: manager.PlayerDied(); break;
                case Change.TutorialComplete: manager.EndTutorial(); break;
            }
        }
        Draw();
    }

    private void Draw()
    {
        runner.transform.position = origin + new Vector3(game.Runner.X, game.Runner.Y);
        shooter.transform.position = origin + new Vector3(game.Shooter.X, game.Shooter.Y);
        spawner.Draw(game.Pieces, origin);
    }
}
