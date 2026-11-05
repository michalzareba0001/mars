using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony.UI
{
    /// <summary>
    /// TYMCZASOWE menu budowy do testów kroku 2 (docelowy interfejs powstanie w kroku 7).
    /// Tworzy przyciski z kodu: lista modułów w prawym dolnym rogu,
    /// a na dole na środku podpowiedź oraz przyciski „Zbuduj” i „Anuluj”.
    /// Skrypt umieść na obiekcie z Canvas.
    /// </summary>
    public class TemporaryBuildMenu : MonoBehaviour
    {
        [SerializeField] private BuildingPlacer placer;
        [SerializeField] private List<ModuleDefinition> modules = new List<ModuleDefinition>();

        [Header("Wygląd")]
        [SerializeField] private Vector2 moduleButtonSize = new Vector2(360f, 64f);
        [SerializeField] private Vector2 actionButtonSize = new Vector2(200f, 72f);
        [SerializeField] private Color buttonColor = new Color(0.1f, 0.1f, 0.12f, 0.8f);
        [SerializeField] private Color selectedColor = new Color(0.85f, 0.45f, 0.2f, 0.95f);

        private Font font;
        private readonly Dictionary<ModuleDefinition, Image> moduleButtonImages = new Dictionary<ModuleDefinition, Image>();
        private GameObject confirmButton;
        private GameObject cancelButton;
        private Button confirmButtonComponent;
        private Text statusText;

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Lista modułów od dołu w górę, przy prawej krawędzi.
            for (int i = 0; i < modules.Count; i++)
            {
                ModuleDefinition module = modules[i];
                if (module == null) continue;
                // „port” = moduł dokowany do rakiety; bez dopisku = wolnostojący
                string kind = module.Placement == ModulePlacement.Docked ? " · port" : "";
                var label = $"{module.DisplayName} · {module.FormatCost()}{kind}";
                var position = new Vector2(-20f, 20f + i * (moduleButtonSize.y + 8f));
                Button button = CreateButton(label, new Vector2(1f, 0f), position, moduleButtonSize, 21);
                button.onClick.AddListener(() => placer.StartPlacing(module));
                moduleButtonImages[module] = button.GetComponent<Image>();
            }

            // Zatwierdzenie i anulowanie – na dole na środku.
            confirmButtonComponent = CreateButton("Zbuduj", new Vector2(0.5f, 0f), new Vector2(110f, 20f), actionButtonSize, 28);
            confirmButtonComponent.onClick.AddListener(placer.ConfirmPlacement);
            confirmButton = confirmButtonComponent.gameObject;

            Button cancel = CreateButton("Anuluj", new Vector2(0.5f, 0f), new Vector2(-110f, 20f), actionButtonSize, 28);
            cancel.onClick.AddListener(placer.CancelPlacement);
            cancelButton = cancel.gameObject;
            statusText = CreateText(new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(900f, 50f), 26);

            placer.StateChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            if (placer != null) placer.StateChanged -= Refresh;
        }

        private float nextRefreshTime;

        private void Update()
        {
            // Zasoby zmieniają się z czasem, więc co chwilę odświeżamy np. aktywność „Zbuduj”.
            if (Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void Refresh()
        {
            bool placing = placer.IsPlacing;
            confirmButton.SetActive(placing);
            cancelButton.SetActive(placing);
            confirmButtonComponent.interactable = placer.CanConfirm;
            statusText.text = placer.StatusMessage;

            foreach (KeyValuePair<ModuleDefinition, Image> pair in moduleButtonImages)
            {
                Color color = pair.Key == placer.CurrentModule ? selectedColor : buttonColor;
                // Moduł, na który nas nie stać, ma przygaszony przycisk.
                if (!placer.CanAfford(pair.Key)) color.a *= 0.45f;
                pair.Value.color = color;
            }
        }

        // ---------- Tworzenie elementów UI ----------

        private Button CreateButton(string label, Vector2 anchor, Vector2 position, Vector2 size, int fontSize)
        {
            var go = new GameObject("Button " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(anchor.x, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = buttonColor;

            Text text = CreateText(Vector2.zero, Vector2.zero, Vector2.zero, fontSize, go.transform);
            var textRect = (RectTransform)text.transform;
            textRect.anchorMin = Vector2.zero;
            textRect.anchorMax = Vector2.one;
            textRect.offsetMin = new Vector2(8f, 0f);
            textRect.offsetMax = new Vector2(-8f, 0f);
            text.text = label;
            return go.GetComponent<Button>();
        }

        private Text CreateText(Vector2 anchor, Vector2 position, Vector2 size, int fontSize, Transform parent = null)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent != null ? parent : transform, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;

            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = Color.white;
            text.raycastTarget = false; // tekst nie blokuje kliknięć
            return text;
        }
    }
}
