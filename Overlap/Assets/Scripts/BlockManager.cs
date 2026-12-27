using Overlap.Simulation;
using UnityEngine;

public class BlockManager : MonoBehaviour
{
    public PlayingBlock[] BlockPrefabs;
    public Sprite[] colorBlocks;

    public void Show(Piece piece, Sprite shotSprite)
    {
        foreach (PlayingBlock child in BlockPrefabs) child.gameObject.SetActive(false);
        PlayingBlock block = BlockPrefabs[(int)piece.Shape];
        block.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        block.Rotate(piece.Turns * 90);
        block.ColorBlock(piece.Falling ? colorBlocks[0] : shotSprite);
        block.gameObject.SetActive(true);
        gameObject.SetActive(true);
    }
}
