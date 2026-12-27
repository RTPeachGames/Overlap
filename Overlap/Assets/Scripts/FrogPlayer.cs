using Overlap.Simulation;
using UnityEngine;

public class FrogPlayer : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    private KeyCode up, down, left, right;

    public Vector3 Spawn => spawnPoint.position;

    public void SetMovementKeys(KeyCode up, KeyCode down, KeyCode left, KeyCode right)
    {
        this.up = up;
        this.down = down;
        this.left = left;
        this.right = right;
    }

    public Buttons ReadInput()
    {
        if (Input.GetKeyDown(left)) return Buttons.Left;
        if (Input.GetKeyDown(right)) return Buttons.Right;
        if (Input.GetKeyDown(up)) return Buttons.Up;
        if (Input.GetKeyDown(down)) return Buttons.Down;
        return Buttons.None;
    }
}
