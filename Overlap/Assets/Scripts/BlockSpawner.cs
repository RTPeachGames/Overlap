using System;
using System.Collections.Generic;
using Overlap.Simulation;
using UnityEngine;

// Binds live simulation IDs to views. Scene lanes remain serialized for parity checks.
public class BlockSpawner : MonoBehaviour
{
    public bool inTutorial;
    [Serializable]
    public class Levels
    {
        public Transform[] spawnPoints;
    }
    [SerializeField] private List<Levels> spawnPoints;

    private readonly Dictionary<int, BlockManager> views = new Dictionary<int, BlockManager>();
    private ObjectPooling pool;
    private Sprite shotSprite;

    public void Initialize(ObjectPooling pool, Sprite shotSprite)
    {
        this.pool = pool;
        this.shotSprite = shotSprite;
        // The zoom exposes the jam's unused spawn markers above the goal.
        if (!inTutorial)
            foreach (var marker in GetComponentsInChildren<SpriteRenderer>()) marker.enabled = false;
        pool.Initialize();
    }

    public void Draw(IReadOnlyList<Piece> pieces, Vector3 origin)
    {
        for (int i = 0; i < pieces.Count; i++)
        {
            Piece piece = pieces[i];
            if (!views.TryGetValue(piece.Id, out BlockManager view))
            {
                view = pool.Acquire();
                views.Add(piece.Id, view);
                view.Show(piece, shotSprite);
            }
            view.transform.position = origin + new Vector3(piece.Origin.X, piece.Origin.Y);
        }
    }

    public void Release(int id)
    {
        // A shot spawned and cleared by a win on the same tick never needed a view.
        if (!views.TryGetValue(id, out BlockManager view)) return;
        views.Remove(id);
        pool.Release(view);
    }
}
