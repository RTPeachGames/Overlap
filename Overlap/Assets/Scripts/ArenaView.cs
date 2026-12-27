using Overlap.Simulation;
using UnityEngine;

// Game only. The camera clips own position. Fit the original world-space art
// around the playable rows without moving actors, spawn points or the grid.
internal sealed class ArenaView
{
    private readonly Camera camera;
    private readonly Transform preview, logo, leftPanel, rightPanel, pause, restart;
    private readonly Vector3 previewStart, logoStart;
    private float zoom;

    public ArenaView(Camera camera, Transform left, Transform right)
    {
        this.camera = camera;
        preview = left.Find("BlockDisplay");
        logo = left.Find("Logo");
        leftPanel = left.Find("LeftBackground");
        rightPanel = right.Find("RightBackground");
        if (preview) previewStart = preview.position;
        if (logo) logoStart = logo.position;
        foreach (var root in camera.gameObject.scene.GetRootGameObjects())
        {
            if (root.name == "esc button") pause = root.transform;
            if (root.name == "restart ui") restart = root.transform;
        }
        Frame(GridSimulation.InitialEdge, 0);
    }

    public void Frame(int edge, float delta)
    {
        if (!camera) return;
        if (edge == GridSimulation.ExpandedEdge)
            zoom = Mathf.MoveTowards(zoom, 1, delta / 0.45f);
        float t = Mathf.SmoothStep(0, 1, zoom);
        float offset = (GridSimulation.ExpandedEdge - GridSimulation.InitialEdge) * t;
        float size = Mathf.Max(Mathf.Lerp(10.75f, 12.5f, t), (15f + offset) / camera.aspect);
        camera.orthographicSize = size;
        // Both wings inherit the original map's 20-unit height.
        Stretch(leftPanel, size);
        Stretch(rightPanel, size);
        float halfWidth = size * camera.aspect;
        if (preview) preview.position = previewStart + Vector3.left * offset;
        // The logo extends further left than the preview. Keep a margin on 4:3.
        if (logo) logo.position = logoStart + Vector3.left * Mathf.Min(offset, halfWidth - 16.25f);
        float hintX = Mathf.Min(11.5f, camera.transform.position.x + halfWidth - 1);
        if (pause) pause.position = new Vector3(hintX, pause.position.y, pause.position.z);
        if (restart) restart.position = new Vector3(hintX, restart.position.y, restart.position.z);
    }

    private static void Stretch(Transform panel, float size)
    {
        if (!panel) return;
        var scale = panel.localScale;
        scale.y = (size + 0.1f) / 10;
        panel.localScale = scale;
    }
}
