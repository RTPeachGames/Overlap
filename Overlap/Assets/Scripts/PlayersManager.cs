using Overlap.Controls;
using UnityEngine;

public class PlayersManager : MonoBehaviour
{
    [SerializeField] private GameObject player1;
    [SerializeField] private GameObject player2;
    [SerializeField] private SpriteRenderer frogger;
    [SerializeField] private SpriteRenderer creator;

    public static PlayersManager Instance { get; private set; }
    public FrogPlayer Runner => player1.GetComponent<FrogPlayer>();
    public Player2 Shooter => player2.GetComponent<Player2>();
    public LocalControls Controls { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Controls = new LocalControls();
    }

    private void OnDestroy()
    {
        Controls?.Dispose();
        if (Instance == this) Instance = null;
    }

    public void SetRoles(bool swapped)
    {
        if (Controls.Swapped == swapped) return;
        Controls.SetRoles(swapped);
        (frogger.sprite, creator.sprite) = (creator.sprite, frogger.sprite);
    }
}
