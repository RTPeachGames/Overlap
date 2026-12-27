using UnityEngine;

public class PlayingBlock : MonoBehaviour
{
    [SerializeField] private Transform rotationPoint;

    public int currentRotation = 0;
    private int defaultRotation = 90;
    private const string BlockTag = "UnitBlock";

    public void Rotate(int degrees=90, bool clockWise=true, bool inDisplay=false)
    {
        if (inDisplay)
        {
            if (clockWise)
            {
                transform.RotateAround(rotationPoint.position,new Vector3(0,0,1), defaultRotation);
                currentRotation += defaultRotation;
            }
            else
            {
                transform.RotateAround(rotationPoint.position,new Vector3(0,0,1), -defaultRotation);
                currentRotation -= defaultRotation;
            }
        }
        else
        {
            transform.RotateAround(rotationPoint.position,new Vector3(0,0,1), degrees);
        }


    }

    public void ColorBlock(Sprite sprite)
    {
        for (int i = 0; i < transform.childCount; i++)
        {
            Transform child = transform.GetChild(i);
            if (child.gameObject.CompareTag(BlockTag))
            {
                child.GetComponent<SpriteRenderer>().sprite = sprite;
            }
        }
    }

}
