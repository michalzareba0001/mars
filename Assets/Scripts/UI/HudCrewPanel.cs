using System.Collections.Generic;
using MarsColony.CameraControl;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Karty załogi po lewej (od dołu do panelu misji, dalej przewijane): imię, specjalizacja,
    /// paski zdrowia / snu (wypoczęcia) / morale (zawsze widoczne; wszystkie: więcej = lepiej) i bieżące zadanie.
    /// Klik = zaznacz, klik w zaznaczonego = pokaż go kamerą.
    /// </summary>
    public class HudCrewPanel
    {
        private class Card
        {
            public Astronaut Astronaut;
            public VisualElement Root;
            public VisualElement HealthFill, SleepFill, MoraleFill;
            public Label HealthValue, SleepValue, MoraleValue;
            public Label HealthLabel, SleepLabel, MoraleLabel;
            public Label Task;
            public Label Role;
        }

        private static readonly Color HealthColor = new Color(0.43f, 0.86f, 0.51f);
        private static readonly Color SleepColor = new Color(0.47f, 0.7f, 1f);
        private static readonly Color MoraleColor = new Color(1f, 0.78f, 0.29f);
        private static readonly Color BadColor = new Color(1f, 0.35f, 0.29f);

        private const float TopGap = 8f;    // odstęp listy od panelu misji
        private const float BottomGap = 12f; // jak „bottom” w .crew

        private readonly VisualElement container;
        private readonly ScrollView scroll;
        private readonly VisualElement objectives;
        private Astronaut lastSelected;
        private bool lastCompact;
        private readonly CrewManager crew;
        private readonly IsometricCameraController cameraController;
        private readonly List<Card> cards = new List<Card>();

        public HudCrewPanel(VisualElement root, CrewManager crew, IsometricCameraController cameraController)
        {
            container = root.Q("crew");
            objectives = root.Q("objectives");
            // Przewijana lista: kółko myszy, przeciąganie palcem albo pasek przewijania.
            scroll = new ScrollView(ScrollViewMode.Vertical)
            {
                horizontalScrollerVisibility = ScrollerVisibility.Hidden,
                verticalScrollerVisibility = ScrollerVisibility.Auto,
                touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped
            };
            scroll.AddToClassList("crew-scroll");
            container.Add(scroll);
            this.crew = crew;
            this.cameraController = cameraController;
        }

        public void Refresh()
        {
            // Załoga pojawia się po lądowaniu, a z dostawami przylatują nowi – dokładamy brakujące karty.
            for (int i = cards.Count; i < crew.Members.Count; i++) cards.Add(CreateCard(crew.Members[i]));

            // Przy większej załodze karty są kompaktowe: paski w jednym wierszu z krótkimi nazwami.
            int visible = 0;
            foreach (Card card in cards) if (!IsGone(card.Astronaut)) visible++;
            bool compact = visible > 3;
            if (compact != lastCompact)
            {
                lastCompact = compact;
                foreach (Card card in cards) SetCompact(card, compact);
            }

            foreach (Card card in cards) RefreshCard(card);
            LimitHeight();

            // Zaznaczony na mapie astronauta – przewijamy listę do jego karty.
            if (crew.Selected != lastSelected)
            {
                lastSelected = crew.Selected;
                Card selected = cards.Find(c => c.Astronaut == lastSelected);
                if (selected != null) scroll.ScrollTo(selected.Root);
            }
        }

        private Card CreateCard(Astronaut astronaut)
        {
            var card = new Card { Astronaut = astronaut, Root = new VisualElement() };
            card.Root.AddToClassList("crew-card");
            if (astronaut.Specialization != null) card.Root.style.borderLeftColor = astronaut.Specialization.Color;

            var header = new VisualElement();
            header.AddToClassList("crew-card__header");
            var name = new Label(astronaut.DisplayName);
            name.AddToClassList("crew-card__name");
            header.Add(name);
            // Rola: specjalizacja albo „Dziecko · dorasta X%” (odświeżana – dziecko dorasta).
            card.Role = new Label();
            card.Role.AddToClassList("crew-card__spec");
            header.Add(card.Role);

            card.Root.Add(header);
            var stats = new VisualElement();
            stats.AddToClassList("crew-card__stats");
            stats.Add(CreateStat(HealthColor, out card.HealthLabel, out card.HealthFill, out card.HealthValue));
            stats.Add(CreateStat(SleepColor, out card.SleepLabel, out card.SleepFill, out card.SleepValue));
            stats.Add(CreateStat(MoraleColor, out card.MoraleLabel, out card.MoraleFill, out card.MoraleValue));
            card.Root.Add(stats);

            card.Task = new Label();
            card.Task.AddToClassList("crew-card__task");
            card.Root.Add(card.Task);

            card.Root.RegisterCallback<ClickEvent>(_ => OnCardClicked(astronaut));
            scroll.Add(card.Root);
            SetCompact(card, lastCompact);
            return card;
        }

        private static VisualElement CreateStat(Color color, out Label name, out VisualElement fill, out Label value)
        {
            var row = new VisualElement();
            row.AddToClassList("stat");
            name = new Label();
            name.AddToClassList("stat__label");
            row.Add(name);

            var bar = new VisualElement();
            bar.AddToClassList("stat__bar");
            fill = new VisualElement();
            fill.AddToClassList("stat__fill");
            fill.style.backgroundColor = color;
            bar.Add(fill);
            row.Add(bar);

            value = new Label();
            value.AddToClassList("stat__value");
            row.Add(value);
            return row;
        }

        /// <summary>Pełne nazwy pasków albo skróty w trybie kompaktowym (paski obok siebie).</summary>
        private static void SetCompact(Card card, bool compact)
        {
            card.Root.EnableInClassList("crew-card--compact", compact);
            card.HealthLabel.text = compact ? "Zdr" : "Zdrowie";
            card.SleepLabel.text = "Sen";
            card.MoraleLabel.text = compact ? "Mor" : "Morale";
        }

        /// <summary>Lista sięga najwyżej do panelu misji – wyżej się przewija.</summary>
        private void LimitHeight()
        {
            VisualElement parent = container.parent;
            if (parent == null || float.IsNaN(parent.layout.height) || parent.layout.height <= 0f) return;
            float top = 106f;
            if (objectives != null && objectives.resolvedStyle.display != DisplayStyle.None
                && !objectives.ClassListContains("hidden") && objectives.layout.height > 0f)
                top = objectives.layout.yMax;
            float max = Mathf.Max(120f, parent.layout.height - top - TopGap - BottomGap);
            if (Mathf.Abs(container.resolvedStyle.maxHeight.value - max) > 0.5f) container.style.maxHeight = max;
        }

        /// <summary>Pochowani na cmentarzu znikają z listy załogi (do pochówku karta zostaje – „nie żyje”).</summary>
        private static bool IsGone(Astronaut a) => a == null || a.IsBuried;

        private void RefreshCard(Card card)
        {
            Astronaut a = card.Astronaut;
            bool gone = IsGone(a);
            card.Root.EnableInClassList("hidden", gone);
            if (gone) return;
            card.Root.EnableInClassList("crew-card--selected", crew.IsSelected(a));
            card.Root.EnableInClassList("crew-card--dead", a.IsDead);

            SetStat(card.HealthFill, card.HealthValue, a.Health, a.Health < 40f ? BadColor : HealthColor);
            // Sen = 100 − zmęczenie (jak w panelu bazy): rośnie, gdy astronauta śpi albo odpoczywa.
            float sleep = a.GetNeed(NeedType.Sleep);
            SetStat(card.SleepFill, card.SleepValue, sleep, sleep < 20f ? BadColor : SleepColor);
            SetStat(card.MoraleFill, card.MoraleValue, a.Morale, a.Morale < 30f ? BadColor : MoraleColor);
            card.Task.text = a.StatusText;
            card.Role.text = a.RoleText;
            card.Role.style.color = a.RoleColor;
            card.Root.style.borderLeftColor = a.RoleColor;
        }

        private static void SetStat(VisualElement fill, Label value, float amount, Color color)
        {
            fill.style.width = Length.Percent(Mathf.Clamp(amount, 0f, 100f));
            fill.style.backgroundColor = color;
            value.text = Mathf.RoundToInt(amount).ToString();
        }

        private void OnCardClicked(Astronaut astronaut)
        {
            if (astronaut.IsDead) return;
            // Shift+klik w kartę: dodaje do zaznaczonych albo usuwa (rozkaz dla grupy).
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.shiftKey.isPressed)
            {
                crew.ToggleSelected(astronaut);
                return;
            }

            if (crew.Selected == astronaut && crew.SelectedAll.Count == 1)
            {
                // Drugi klik w zaznaczonego – kamera pokazuje, gdzie jest.
                if (cameraController != null) cameraController.FocusOn(astronaut.transform.position);
            }
            else
            {
                crew.Select(astronaut);
            }
        }
    }
}
