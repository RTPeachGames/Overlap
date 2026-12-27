using Overlap.Simulation;
using UnityEngine;

// Two reusable board markers, independent of the lifetime of pooled BlockManagers.
public sealed class TimeKnotView : MonoBehaviour
{
    private Sprite icon;
    private SpriteRenderer falling, shot, preview;
    private AudioSource chime;

    private void Awake()
    {
        icon = CreateIcon();
        falling = Marker("Falling Knot");
        shot = Marker("Shot Knot");
        preview = Marker("Preview Knot");
        chime = gameObject.AddComponent<AudioSource>();
        chime.playOnAwake = false;
        chime.clip = CreateChime();
    }

    private SpriteRenderer Marker(string label)
    {
        var marker = new GameObject(label).AddComponent<SpriteRenderer>();
        marker.transform.SetParent(transform, false);
        marker.sprite = icon;
        marker.sortingOrder = 5; // Default layer, above Blocks and below player.
        marker.enabled = false;
        return marker;
    }

    public void Draw(GridSimulation game, Vector3 origin, MenuController menu)
    {
        falling.enabled = shot.enabled = false;
        for (int i = 0; i < game.Pieces.Count; i++)
        {
            var piece = game.Pieces[i];
            if (!(piece.Knot is Cell cell) || Mathf.Abs(cell.X) >= game.Edge ||
                cell.Y <= GridSimulation.DeathRow || cell.Y > GridSimulation.GoalRow) continue;
            var marker = piece.Falling ? falling : shot;
            marker.transform.position = origin + new Vector3(cell.X, cell.Y);
            marker.enabled = true;
        }

        preview.enabled = game.PreviewHasKnot;
        if (preview.enabled)
        {
            // The display has per-shape offsets. Follow the actual preview's origin.
            preview.transform.SetParent(menu.GetDisplayBlock().transform, false);
            preview.transform.localPosition = Vector3.zero;
        }
        menu.ShowKnotPreview(preview.enabled);
    }

    public void Collected(MenuController menu, int count)
    {
        if (ArcadeSound.EffectsOn) chime.Play();
        menu.ShowKnotBonus(count);
    }

    private void OnDestroy()
    {
        if (icon) Destroy(icon.texture);
        Destroy(icon);
#if !UNITY_WEBGL || UNITY_EDITOR
        if (chime) Destroy(chime.clip);
#endif
    }

    // Two tilted loops alternate over and under. A plum outline separates the
    // luminous cores from both pale tile colours at the smallest board scale.
    private static Sprite CreateIcon()
    {
        const int size = 48;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var mint = new Color32(66, 255, 215, 255);
        var gold = new Color32(255, 187, 67, 255);
        var ink = new Color32(38, 17, 69, 255);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = (x + y + 1 - size) / (float)size;
            float v = (y - x) / (float)size;
            float a = Mathf.Abs(Mathf.Sqrt(3.3f * u * u + 12 * v * v) - 1);
            float b = Mathf.Abs(Mathf.Sqrt(3.3f * v * v + 12 * u * u) - 1);
            bool over = (u * v > 0 && a < 0.34f) || b >= 0.34f;
            float d = over ? a : b;
            Color band = over ? mint : gold;
            Color color = d < 0.18f ? Color.Lerp(Color.white, band, d * 8) : ink;
            if (d >= 0.34f) color = Color.clear;
            texture.SetPixel(x, y, color);
        }
        texture.Apply(false, true);
        return Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size,
            0, SpriteMeshType.FullRect);
    }

    public static AudioClip CreateChime()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        return ArcadeSound.WebClip("Time Knot");
#else
        const int rate = 44100;
        float[] samples = new float[rate / 3];
        for (int i = 0; i < samples.Length; i++)
        {
            float t = (float)i / rate;
            float note = t < 0.1f ? 880 : 1320;
            float age = t < 0.1f ? t : t - 0.1f;
            float left = t < 0.1f ? 0.1f - t : 1f / 3 - t;
            float envelope = Mathf.Clamp01(Mathf.Min(age, left) / 0.005f) * Mathf.Exp(-10 * age);
            samples[i] = 0.45f * envelope * Mathf.Sin(2 * Mathf.PI * note * age);
        }
        var clip = AudioClip.Create("Time Knot", samples.Length, 1, rate, false);
        clip.SetData(samples, 0);
        return clip;
#endif
    }
}
