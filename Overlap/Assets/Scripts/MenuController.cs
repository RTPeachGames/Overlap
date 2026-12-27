using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
   [SerializeField] private BlockManager blockImage;
   [SerializeField] private Image PauseImage;
   [SerializeField] private TextMeshProUGUI streaksText;
   private int currentImage;

   private void Awake()
   {
      // Game's screen overlay is serialized under the 14 x 20 world map.
      if (!streaksText) return;
      transform.SetParent(null, false);
      streaksText.OnPreRenderText += SupplyLegacyFontScale;
      // Keep each device and its role together, even in the small Game view.
      var rect = streaksText.rectTransform;
      rect.anchorMin = new Vector2(0.775f, 0.82f);
      rect.anchorMax = new Vector2(0.975f, 0.96f);
      rect.offsetMin = rect.offsetMax = Vector2.zero;
      streaksText.alignment = TextAlignmentOptions.TopRight;
      streaksText.fontStyle = FontStyles.Bold;
      streaksText.textWrappingMode = TextWrappingModes.NoWrap;
      streaksText.enableAutoSizing = true;
      streaksText.fontSizeMin = 10;
      streaksText.fontSizeMax = 36;
      streaksText.outlineWidth = 0.18f;
   }

   private void OnDestroy()
   {
      if (streaksText) streaksText.OnPreRenderText -= SupplyLegacyFontScale;
   }

   // The jam TMP_SDF shader reads TEXCOORD1.y. uGUI 2.7 writes the signed
   // glyph scale to TEXCOORD0.w. Adapt just this label, leaving shared assets intact.
   private static void SupplyLegacyFontScale(TMP_TextInfo text)
   {
      foreach (var mesh in text.meshInfo)
         for (int i = 0; i < mesh.vertexCount; i++)
            mesh.uvs2[i].y = mesh.uvs0[i].w;
   }

   public void RotateBlockImage(bool right)
   {
      if (right)
      {
         blockImage.BlockPrefabs[currentImage].Rotate(clockWise:false,inDisplay:true);
      }
      else
      {
         blockImage.BlockPrefabs[currentImage].Rotate(clockWise:true,inDisplay:true);
      }
   }

   public void SetBlockImage(int prefab)
   {
      blockImage.BlockPrefabs[currentImage].gameObject.SetActive(false);
      blockImage.BlockPrefabs[prefab].gameObject.SetActive(true);
      currentImage = prefab;

   }

   public PlayingBlock GetDisplayBlock()
   {
      blockImage.BlockPrefabs[currentImage].gameObject.SetActive(true);
      return blockImage.BlockPrefabs[currentImage];
   }

   public void Pause() => GameManager.Instance.TogglePause();

   public void ShowPause(bool paused)
   {
      if (PauseImage) PauseImage.gameObject.SetActive(paused);
   }

   public void UpdateMenu()
   {
      if (!streaksText) return; // Tutorial has no score overlay.
      var manager = GameManager.Instance;
      bool swapped = PlayersManager.Instance.Controls.Swapped;
      string first = swapped ? "Runner" : "Shooter";
      string second = swapped ? "Shooter" : "Runner";

      streaksText.text = $"Streaks: {manager.Streak:000}\nWASD/Pad 1  {first}\nArrows/Pad 2  {second}";
   }

   public void RestartGame() => GameManager.Instance.RestartGame();
}
