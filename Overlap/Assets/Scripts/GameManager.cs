using System.Collections.Generic;
using Overlap.Simulation;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance;
    public int Score { get; set; }
    public int Streak => board.Game?.Streak ?? 0;

    public MenuController menu;
    public Transform leftEdge;
    public Transform rightEdge;
    public AudioSource switchSound;
    public AudioSource pauseSound;
    public AudioSource gameSound;

    [System.NonSerialized] public Dictionary<string, AudioSource> AudioSources;
    public GameObject[] Blocks;
    public Animator cameraShake;
    public Animator switchPlayers;

    private TetrisRoot board;
    private ArenaView arena;
    private int displayedLevel, displayedEdge = GridSimulation.InitialEdge;
    private bool loading;
    private bool showingResults;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        board = GetComponentInChildren<TetrisRoot>();
        Time.timeScale = 1;
        AudioListener.pause = false;
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        // Also covers the Tutorial skip graph, which loads Game directly.
        Time.timeScale = 1;
        AudioListener.pause = false;
        Instance = null;
    }

    private void Start()
    {
        menu.ShowPause(false);
        menu.UpdateMenu();
        AudioSources = new Dictionary<string, AudioSource>
        {
            {"switch",switchSound},
            {"pause",pauseSound},
            {"background", gameSound}
        };
    }

    public void RestartStageRun() => LoadScene(gameObject.scene.buildIndex);

    public void TogglePause()
    {
        if (loading || board.Game == null || board.Game.Finished) return;
        bool paused = board.Game.State != RoundState.Paused;
        Time.timeScale = paused ? 0 : 1;
        AudioListener.pause = paused;
        board.SetPaused(paused);
        menu.ShowPause(paused);
    }

    public void InitializeArena()
    {
        var view = cameraShake ? cameraShake.GetComponent<Camera>() : Camera.main;
        if (view && view.gameObject.scene == gameObject.scene)
            arena = new ArenaView(view, leftEdge, rightEdge);
    }

    // Escape can pause after Unity has already sampled this frame's delta.
    private void LateUpdate() => arena?.Frame(displayedEdge, Time.timeScale == 0 ? 0 : Time.deltaTime);

    public void ShowLevel(int level)
    {
        // Ignore duplicate or stale notifications, including after scene navigation.
        if (loading || level != Streak || level <= displayedLevel) return;
        int expansion = board.Game.Edge - displayedEdge;
        displayedEdge = board.Game.Edge;
        displayedLevel = level;
        PlayersManager.Instance.SetRoles(board.Game.RolesSwapped);
        leftEdge.Translate(Vector3.left * expansion);
        rightEdge.Translate(Vector3.right * expansion);
        if (expansion != 0) arena?.Frame(displayedEdge, 0);
        menu.UpdateMenu();
        // The jam clips enable a play-on-awake scratch at frame zero.
        // Arcade times the same clip to its own role exchange instead.
        if (!board.Game.Arcade && switchPlayers && switchPlayers.isActiveAndEnabled)
            switchPlayers.SetTrigger(board.Game.RolesSwapped ? "SwitchTime" : "SwitchPlaces");
    }

    public void FinishRun()
    {
        if (loading || showingResults || !board.Game.Finished) return;
        bool cleared = board.Game.State == RoundState.Results;
        showingResults = true;
        if (!cleared && cameraShake && cameraShake.isActiveAndEnabled) cameraShake.SetTrigger("camerashake");
        menu.ShowResults(board.Run.Result, cleared);
    }

    public void RetryRun()
    {
        if (showingResults) LoadScene(gameObject.scene.buildIndex);
    }

    public void RestartGame() => LoadScene(0);
    public void EndTutorial() => LoadScene(2);

    private void LoadScene(int index)
    {
        if (loading) return;
        loading = true;
        board.EndRun();
        Time.timeScale = 1;
        AudioListener.pause = false;
        menu.ShowPause(false);
        SceneManager.LoadScene(index);
    }
}
