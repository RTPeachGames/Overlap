using Overlap.Simulation;
using UnityEngine;

public class Player2 : MonoBehaviour
{
    [SerializeField] private Sprite whiteBlock;
    [SerializeField] private Transform spawnPoint;
    private KeyCode up, down, leftShot, rightShot;

    public Sprite ShotSprite => whiteBlock;
    public Vector3 Spawn => spawnPoint.position;

    public void SetMovementKeys(KeyCode up, KeyCode down, KeyCode leftShot, KeyCode rightShot)
    {
        this.up = up;
        this.down = down;
        this.leftShot = leftShot;
        this.rightShot = rightShot;
    }

    public Buttons ReadInput()
    {
        Buttons input = Buttons.None;
        if (Input.GetKeyDown(up)) input |= Buttons.ShooterUp;
        if (Input.GetKeyDown(down)) input |= Buttons.ShooterDown;
        if (Input.GetKeyDown(leftShot)) input |= Buttons.FireRight;
        else if (Input.GetKeyDown(rightShot)) input |= Buttons.FireLeft;
        return input;
    }
}
