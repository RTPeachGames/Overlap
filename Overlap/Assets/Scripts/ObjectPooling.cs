using System.Collections.Generic;
using UnityEngine;

public class ObjectPooling : MonoBehaviour
{
    [System.Serializable]
    public class Pool
    {
        public string tag;
        public GameObject prefab;
        public int size;
    }

    public List<Pool> pools;
    private readonly Queue<BlockManager> free = new Queue<BlockManager>();
    private BlockManager prefab;

    public void Initialize()
    {
        Pool blocks = pools.Find(p => p.tag == "Block");
        prefab = blocks.prefab.GetComponent<BlockManager>();
        for (int i = 0; i < blocks.size; i++) Release(Instantiate(prefab, transform));
    }

    public BlockManager Acquire()
    {
        // Never reassign a live view. A larger board can outgrow the jam prewarm count.
        return free.Count == 0 ? Instantiate(prefab, transform) : free.Dequeue();
    }

    public void Release(BlockManager view)
    {
        view.gameObject.SetActive(false);
        free.Enqueue(view);
    }
}
