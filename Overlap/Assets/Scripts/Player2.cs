using Overlap.Simulation;
using UnityEngine;

public class Player2 : MonoBehaviour
{
    [SerializeField] private Sprite whiteBlock;
    [SerializeField] private Transform spawnPoint;
    // Place the meter outside the lane and within the actor's row, even at either limit.
    private const float MeterX = -1.05f;
    private Transform fill;

    public Sprite ShotSprite => whiteBlock;
    public Vector3 Spawn => spawnPoint.position;

    private void Awake()
    {
        var actor = GetComponent<SpriteRenderer>();
        var track = Bar(actor, "Cooldown", new Color(0.08f, 0.06f, 0.16f), 1);
        track.localPosition = new Vector3(MeterX, 0);
        track.localScale = new Vector3(0.36f, 1.32f, 1);
        fill = Bar(actor, "Charge", Color.white, 2);
    }

    private Transform Bar(SpriteRenderer actor, string label, Color color, int order)
    {
        var bar = new GameObject(label).AddComponent<SpriteRenderer>();
        bar.transform.SetParent(transform, false);
        bar.sprite = whiteBlock;
        bar.sortingLayerID = actor.sortingLayerID;
        bar.sortingOrder = actor.sortingOrder + order;
        bar.color = color;
        return bar.transform;
    }

    public void ShowCooldown(int remaining)
    {
        float charge = 1f - (float)remaining / GridSimulation.CooldownTicks;
        fill.localPosition = new Vector3(MeterX, 0.58f * (charge - 1));
        fill.localScale = new Vector3(0.2f, 1.16f * charge, 1);
    }
}
