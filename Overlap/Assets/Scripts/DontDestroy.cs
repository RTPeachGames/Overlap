using UnityEngine;

// The jam audio objects are serialized in several scenes. Keep them local so
// a previous Escape graph or music source cannot outlive its menu.
public class DontDestroy : MonoBehaviour
{
    private void Awake()
    {
        foreach (var source in GetComponents<AudioSource>())
        {
            source.playOnAwake = false;
            source.Stop();
        }
        foreach (var graph in GetComponents<Unity.VisualScripting.ScriptMachine>()) graph.enabled = false;
    }
}
