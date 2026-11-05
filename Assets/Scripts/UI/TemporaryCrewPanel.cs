using System.Collections.Generic;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UI;

namespace MarsColony.UI
{
    /// <summary>
    /// TYMCZASOWE karty załogi w lewym dolnym rogu (docelowy interfejs w kroku 7):
    /// imię, specjalizacja, zdrowie / zmęczenie / morale i bieżące zadanie.
    /// Kliknięcie w kartę zaznacza astronautę. Skrypt umieść na obiekcie z Canvas.
    /// </summary>
    public class TemporaryCrewPanel : MonoBehaviour
    {
        [SerializeField] private CrewManager crew;

        [Header("Wygląd")]
        [SerializeField] private Vector2 cardSize = new Vector2(420f, 104f);
        [SerializeField] private Color cardColor = new Color(0.08f, 0.07f, 0.08f, 0.85f);
        [SerializeField] private Color selectedColor = new Color(0.2f, 0.45f, 0.3f, 0.95f);
        [SerializeField] private Color deadColor = new Color(0.25f, 0.05f, 0.05f, 0.85f);

        private Font font;
        private readonly List<(Astronaut astronaut, Image background, Text text)> cards = new List<(Astronaut, Image, Text)>();
        private float nextRefreshTime;

        private void Start()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            crew.SelectionChanged += Refresh;
        }

        private void OnDestroy()
        {
            if (crew != null) crew.SelectionChanged -= Refresh;
        }

        private void Update()
        {
            // Astronauci pojawiają się w Start menedżera załogi – karty tworzymy, gdy już są.
            if (cards.Count == 0 && crew.Members.Count > 0) CreateCards();

            if (Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + 0.25f;
            Refresh();
        }

        private void CreateCards()
        {
            for (int i = 0; i < crew.Members.Count; i++)
            {
                Astronaut astronaut = crew.Members[i];
                var go = new GameObject("Card " + astronaut.DisplayName, typeof(RectTransform), typeof(Image), typeof(Button));
                go.transform.SetParent(transform, false);
                var rect = (RectTransform)go.transform;
                rect.anchorMin = rect.anchorMax = Vector2.zero;
                rect.pivot = Vector2.zero;
                rect.sizeDelta = cardSize;
                rect.anchoredPosition = new Vector2(20f, 20f + i * (cardSize.y + 8f));

                var image = go.GetComponent<Image>();
                image.color = cardColor;
                go.GetComponent<Button>().onClick.AddListener(() =>
                    crew.Select(crew.Selected == astronaut ? null : astronaut));

                var textGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
                textGo.transform.SetParent(go.transform, false);
                var textRect = (RectTransform)textGo.transform;
                textRect.anchorMin = Vector2.zero;
                textRect.anchorMax = Vector2.one;
                textRect.offsetMin = new Vector2(14f, 6f);
                textRect.offsetMax = new Vector2(-10f, -6f);
                var text = textGo.GetComponent<Text>();
                text.font = font;
                text.fontSize = 20;
                text.alignment = TextAnchor.MiddleLeft;
                text.color = Color.white;
                text.supportRichText = true;
                text.raycastTarget = false;

                cards.Add((astronaut, image, text));
            }

            Refresh();
        }

        private void Refresh()
        {
            foreach ((Astronaut astronaut, Image background, Text text) in cards)
            {
                string spec = astronaut.Specialization != null ? astronaut.Specialization.DisplayName : "";
                string hex = astronaut.Specialization != null ? ColorUtility.ToHtmlStringRGB(astronaut.Specialization.Color) : "FFFFFF";

                if (astronaut.IsDead)
                {
                    text.text = $"<b>{astronaut.DisplayName}</b> · <color=#{hex}>{spec}</color>\n<color=#FF7A6A>nie żyje</color>";
                    background.color = deadColor;
                    continue;
                }

                text.text =
                    $"<b>{astronaut.DisplayName}</b> · <color=#{hex}>{spec}</color>\n" +
                    $"Zdrowie {Stat(astronaut.Health, false)} · Zmęczenie {Stat(astronaut.Fatigue, true)} · Morale {Stat(astronaut.Morale, false)}\n" +
                    $"<color=#C8C8C8>{astronaut.StatusText}</color>";
                background.color = astronaut == crew.Selected ? selectedColor : cardColor;
            }
        }

        /// <summary>Liczba z kolorem: czerwona, gdy źle (niskie zdrowie/morale albo wysokie zmęczenie).</summary>
        private static string Stat(float value, bool highIsBad)
        {
            float badness = highIsBad ? value : 100f - value;
            string color = badness >= 75f ? "#FF5A4A" : badness >= 50f ? "#FFC94A" : "#FFFFFF";
            return $"<color={color}>{Mathf.RoundToInt(value)}</color>";
        }
    }
}
