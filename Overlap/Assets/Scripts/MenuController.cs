using Overlap.Simulation;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MenuController : MonoBehaviour
{
   [SerializeField] private BlockManager blockImage;
   [SerializeField] private Image PauseImage;
   [SerializeField] private TextMeshProUGUI streaksText;
   private int currentImage;
   private TextMeshProUGUI timer;
   private TextMeshProUGUI knotLabel;
   private TextMeshProUGUI focusLabel;
   private bool knotPreview;
   private float bonusUntil, rescueUntil;
   private long shownTenth = -1, shownBonus, shownPenalty;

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

      timer = Instantiate(streaksText, transform);
      timer.name = "RunTime";
      timer.raycastTarget = false;
      timer.OnPreRenderText += SupplyLegacyFontScale;
      timer.lineSpacing = 10;
      timer.rectTransform.anchorMin = new Vector2(0.735f, 0.60f);
      timer.rectTransform.anchorMax = new Vector2(0.975f, 0.83f);
      timer.rectTransform.offsetMin = timer.rectTransform.offsetMax = Vector2.zero;
      timer.text = "";

      knotLabel = Instantiate(timer, transform);
      knotLabel.name = "KnotNotice";
      knotLabel.OnPreRenderText += SupplyLegacyFontScale;
      knotLabel.rectTransform.anchorMin = new Vector2(0.735f, 0.53f);
      knotLabel.rectTransform.anchorMax = new Vector2(0.975f, 0.60f);
      knotLabel.rectTransform.offsetMin = knotLabel.rectTransform.offsetMax = Vector2.zero;
      knotLabel.color = new Color32(255, 215, 116, 255);

      focusLabel = Instantiate(timer, transform);
      focusLabel.name = "SharedFocus";
      focusLabel.OnPreRenderText += SupplyLegacyFontScale;
      focusLabel.rectTransform.anchorMin = new Vector2(0.735f, 0.29f);
      focusLabel.rectTransform.anchorMax = new Vector2(0.975f, 0.51f);
      focusLabel.rectTransform.offsetMin = focusLabel.rectTransform.offsetMax = Vector2.zero;
   }

   private void OnDestroy()
   {
      if (streaksText) streaksText.OnPreRenderText -= SupplyLegacyFontScale;
      if (timer) timer.OnPreRenderText -= SupplyLegacyFontScale;
      if (knotLabel) knotLabel.OnPreRenderText -= SupplyLegacyFontScale;
      if (focusLabel) focusLabel.OnPreRenderText -= SupplyLegacyFontScale;
   }

   // The jam TMP_SDF shader reads TEXCOORD1.y. uGUI 2.7 writes the signed
   // glyph scale to TEXCOORD0.w. Adapt the labels, leaving shared assets intact.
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

   // Keep moving digits steady without widening the separators.
   private static string Clock(long ms) =>
      $"<mspace=0.65em>{ms / 60000:00}</mspace>:<mspace=0.65em>{ms / 1000 % 60:00}</mspace>." +
      $"<mspace=0.65em>{ms % 1000:000}</mspace>";

   private static string Seconds(long ms) =>
      System.FormattableString.Invariant($"{ms / 1000.0:+0.###;-0.###;0}s");

   public void ShowRescue() => rescueUntil = Time.time + 2f;

   public void ShowFocus(SharedFocus focus, bool hasSecondChance)
   {
      var settings = focus.Settings;
      bool active = focus.ActiveTicks > 0;
      string status = active
         ? $"<color=#96FFE0>Board {settings.SpeedPercent}%   {focus.ActiveTicks * GridSimulation.ArcadeSeconds:0.0}s</color>"
         : focus.UntilCharge > 0 ? $"Next +1   {focus.UntilCharge * GridSimulation.ArcadeSeconds:0.0}s" : "Ready";
      string rescue = hasSecondChance ? "\nSecond Chance ready" :
         Time.time < rescueUntil ? $"\nRescued   {Seconds(GridSimulation.RescuePenaltyMs)}" : "";
      focusLabel.text = $"FOCUS   {focus.Charges}/{settings.Capacity}\n{status}\n<size=75%>Q / R Shift / Pad South</size>{rescue}";
   }

   public void ShowKnotPreview(bool available)
   {
      if (knotPreview == available && bonusUntil == 0) return;
      knotPreview = available;
      if (Time.time < bonusUntil) return;
      bonusUntil = 0;
      knotLabel.text = available ? $"Next shot   {Seconds(-GridSimulation.KnotBonusMs)}" : "";
   }

   public void ShowKnotBonus(int count)
   {
      bonusUntil = Time.time + 1.2f;
      knotLabel.text = $"TIME KNOT   {Seconds(-GridSimulation.KnotBonusMs * count)}";
   }

   private static string Breakdown(RunResult score) =>
      $"Elapsed  {Clock(score.ElapsedMs)}\nBonus  {Seconds(-score.BonusMs)}\n" +
      $"Penalty  {Seconds(score.PenaltyMs)}\n<color=#96FFE0>Adjusted  {Clock(score.AdjustedMs)}</color>";

   public void ShowTime(RunResult score)
   {
      if (!timer || !streaksText.enabled) return;
      if (shownTenth == score.ElapsedMs / 100 && shownBonus == score.BonusMs && shownPenalty == score.PenaltyMs)
         return;
      shownTenth = score.ElapsedMs / 100;
      shownBonus = score.BonusMs;
      shownPenalty = score.PenaltyMs;
      timer.text = Breakdown(score);
   }

   public void ShowResults(RunResult score, bool cleared)
   {
      focusLabel.enabled = false;
      knotLabel.enabled = false;
      streaksText.enabled = false;
      var panel = new GameObject("RunResults", typeof(RectTransform), typeof(UnityEngine.UI.Image))
         .GetComponent<UnityEngine.UI.Image>();
      panel.transform.SetParent(transform, false);
      panel.color = new Color32(23, 18, 45, 255);
      panel.raycastTarget = false;
      panel.rectTransform.anchorMin = new Vector2(0.23f, 0.16f);
      panel.rectTransform.anchorMax = new Vector2(0.77f, 0.84f);
      panel.rectTransform.offsetMin = panel.rectTransform.offsetMax = Vector2.zero;
      var rect = timer.rectTransform;
      rect.SetParent(panel.transform, false);
      rect.anchorMin = new Vector2(0.05f, 0.07f);
      rect.anchorMax = new Vector2(0.95f, 0.93f);
      rect.offsetMin = rect.offsetMax = Vector2.zero;
      timer.alignment = TextAlignmentOptions.Center;
      timer.fontSizeMax = 48;
      string split = score.StagesCleared == 0 ? "--" : Clock(score.LastClearAdjustedMs);
      string title = cleared ? "TRIAL COMPLETE" : "RUN RESULTS";
      timer.text = $"<size=125%>{title}</size>\nStages cleared  {score.StagesCleared}\n\n" +
                   $"{Breakdown(score)}\n<size=85%><color=#C7C4E1>Last clear (adjusted)  {split}</color></size>\n\n" +
                   "<color=#96FFE0>Space</color>  Retry      <color=#96FFE0>R</color>  Menu";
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
