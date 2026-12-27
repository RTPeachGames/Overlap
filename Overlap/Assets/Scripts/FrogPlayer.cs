using UnityEngine;

public class FrogPlayer : MonoBehaviour
{
    [SerializeField] private Transform spawnPoint;
    public Vector3 Spawn => spawnPoint.position;
}
