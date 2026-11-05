using System.Collections.Generic;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony.UI
{
    /// <summary>
    /// TYMCZASOWY górny pasek do testów kroku 3 (docelowy interfejs powstanie w kroku 7):
    /// sol i godzina, przyciski pauza / ×1 / ×3 oraz zasoby ze stanem, bilansem na sol
    /// i ostrzeżeniem, za ile soli się skończą. Skrypt umieść na obiekcie z Canvas.
    /// </summary>
    public class TemporaryResourceBar : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;

        [Header("Wygląd")]
        [SerializeField] private float barHeight = 78f;
        [SerializeField] private float resourceColumnWidth = 270f;
        [SerializeField] private Color barColor = new Color(0.06f, 0.05f, 0.06f, 0.85f);
        [SerializeField] private Color buttonColor = new Color(0.2f, 0.2f, 0.22f, 0.9f);
        [SerializeField] private Color activeButtonColor = new Color(0.85f, 0.45f, 0.2f, 0.95f);
        [Tooltip("Poniżej tylu soli zapasu – kolor ostrzegawczy (żółty)")]
        [SerializeField] private float warningSols = 15f;
        [Tooltip("Poniżej tylu soli zapasu – kolor alarmowy (czerwony)")]
        [SerializeField] private float dangerSols = 5f;

        private Font font;
        private Text timeText;
        private readonly Dictionary<GameSpeed, Image> speedButtons = new Dictionary<GameSpeed, Image>();
        private readonly List<(ResourceDefinition resource, Text text)> resourceTexts = new List<(ResourceDefinition, Text)>();
        private float nextRefreshTime;

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Tło paska na całą szerokość ekranu
            var bar = new GameObject("TopBar", typeof(RectTransform), typeof(Image));
            bar.transform.SetParent(transform, false);
            var barRect = (RectTransform)bar.transform;
            barRect.anchorMin = new Vector2(0f, 1f);
            barRect.anchorMax = new Vector2(1f, 1f);
            barRect.pivot = new Vector2(0.5f, 1f);
            barRect.sizeDelta = new Vector2(0f, barHeight);
            barRect.anchoredPosition = Vector2.zero;
            bar.GetComponent<Image>().color = barColor;

            timeText = CreateText(bar.transform, new Vector2(20f, 0f), new Vector2(230f, barHeight), 26, TextAnchor.MiddleLeft);

            float x = 250f;
            CreateSpeedButton(bar.transform, "II", GameSpeed.Paused, ref x);
            CreateSpeedButton(bar.transform, "×1", GameSpeed.Normal, ref x);
            CreateSpeedButton(bar.transform, "×3", GameSpeed.Fast, ref x);

            x += 20f;
            foreach (ResourceDefinition resource in resources.Resources)
            {
                Text text = CreateText(bar.transform, new Vector2(x, 0f), new Vector2(resourceColumnWidth, barHeight), 20, TextAnchor.MiddleLeft);
                resourceTexts.Add((resource, text));
                x += resourceColumnWidth;
            }

            clock.SpeedChanged += OnSpeedChanged;
            RefreshSpeedButtons();
            Refresh();
        }

        private void OnDestroy()
        {
            if (clock != null) clock.SpeedChanged -= OnSpeedChanged;
        }

        private void OnSpeedChanged(GameSpeed speed) => RefreshSpeedButtons();

        private void Update()
        {
            // Odświeżanie 4 razy na sekundę wystarczy i nie tworzy niepotrzebnie tekstów co klatkę.
            if (Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            timeText.text = clock.FormatTime();

            foreach ((ResourceDefinition resource, Text text) in resourceTexts)
            {
                float amount = resources.GetAmount(resource);
                float balance = resources.GetBalancePerSol(resource);
                float solsLeft = resources.SolsUntilEmpty(resource);

                string amountText = ResourceManager.FormatNumber(amount);
                if (resource.HasCapacity)
                {
                    amountText += "/" + ResourceManager.FormatNumber(resources.GetCapacity(resource));
                }

                string balanceText = (balance >= 0f ? "+" : "-") + ResourceManager.FormatNumber(Mathf.Abs(balance)) + "/sol";
                string color = "#B8B8B8";
                string warning = "";
                if (!float.IsInfinity(solsLeft))
                {
                    int sols = Mathf.FloorToInt(solsLeft);
                    warning = sols < 1 ? " · kończy się!" : $" · na {sols} {SolWord(sols)}";
                    if (solsLeft < dangerSols) color = "#FF5A4A";
                    else if (solsLeft < warningSols) color = "#FFC94A";
                }

                string hex = ColorUtility.ToHtmlStringRGB(resource.Color);
                text.text = $"<color=#{hex}><b>{resource.DisplayName}</b></color> {amountText} {resource.Unit}\n" +
                            $"<color={color}>{balanceText}{warning}</color>";
            }
        }

        private void RefreshSpeedButtons()
        {
            foreach (KeyValuePair<GameSpeed, Image> pair in speedButtons)
            {
                pair.Value.color = pair.Key == clock.Speed ? activeButtonColor : buttonColor;
            }
        }

        /// <summary>Odmiana: 1 sol, 2–4 sole, 5+ soli (ale 12–14 soli).</summary>
        private static string SolWord(int n)
        {
            if (n == 1) return "sol";
            int lastDigit = n % 10, lastTwo = n % 100;
            return lastDigit >= 2 && lastDigit <= 4 && (lastTwo < 12 || lastTwo > 14) ? "sole" : "soli";
        }

        // ---------- Tworzenie elementów UI ----------

        private void CreateSpeedButton(Transform parent, string label, GameSpeed speed, ref float x)
        {
            var go = new GameObject("Speed " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.sizeDelta = new Vector2(64f, 60f); // min. 44 px pod palec (GDD)
            x += 70f;

            var image = go.GetComponent<Image>();
            speedButtons[speed] = image;
            go.GetComponent<Button>().onClick.AddListener(() => clock.SetSpeed(speed));

            Text text = CreateText(go.transform, Vector2.zero, Vector2.zero, 24, TextAnchor.MiddleCenter);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = textRect.offsetMax = Vector2.zero;
            text.text = label;
        }

        private Text CreateText(Transform parent, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 0.5f);
            rect.pivot = new Vector2(0f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }
    }
}
