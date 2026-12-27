using System.Collections;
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

    public Dictionary<string, AudioSource> AudioSources;
    public GameObject[] Blocks;
    public Animator cameraShake;
    public Animator switchPlayers;

    private TetrisRoot board;
    private int displayedLevel;
    private bool loading;
    private Coroutine deathReload;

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
    }

    private void OnDestroy()
    {
        if (Instance != this) return;
        // Also covers the Tutorial skip graph, which loads Game directly.
        Time.timeScale = 1;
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

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) RestartGame();
        else if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
    }

    public void TogglePause()
    {
        if (loading || board.Game == null || board.Game.Finished) return;
        bool paused = board.Game.State != RoundState.Paused;
        board.SetPaused(paused);
        Time.timeScale = paused ? 0 : 1;
        menu.ShowPause(paused);
    }

    public void ShowLevel(int level)
    {
        // Ignore duplicate or stale notifications, including after scene navigation.
        if (loading || level != Streak || level <= displayedLevel) return;
        int expansion = level - displayedLevel;
        displayedLevel = level;
        PlayersManager.Instance.SetRoles(board.Game.RolesSwapped);
        leftEdge.Translate(Vector3.left * expansion);
        rightEdge.Translate(Vector3.right * expansion);
        menu.UpdateMenu();
        if (switchPlayers && switchPlayers.isActiveAndEnabled)
            switchPlayers.SetTrigger(board.Game.RolesSwapped ? "SwitchTime" : "SwitchPlaces");
    }

    public void PlayerDied()
    {
        if (loading || deathReload != null || board.Game.State != RoundState.Death) return;
        menu.UpdateMenu();
        deathReload = StartCoroutine(ReloadAfterDeath());
    }

    private IEnumerator ReloadAfterDeath()
    {
        if (cameraShake && cameraShake.isActiveAndEnabled) cameraShake.SetTrigger("camerashake");
        yield return new WaitForSecondsRealtime(0.1f);
        deathReload = null;
        LoadScene(gameObject.scene.buildIndex);
    }

    public void RestartGame() => LoadScene(0);
    public void EndTutorial() => LoadScene(2);

    private void LoadScene(int index)
    {
        if (loading) return;
        loading = true;
        if (deathReload != null) StopCoroutine(deathReload);
        board.EndRun();
        Time.timeScale = 1;
        menu.ShowPause(false);
        SceneManager.LoadScene(index);
    }
}
