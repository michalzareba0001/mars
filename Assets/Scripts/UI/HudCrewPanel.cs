using System.Collections.Generic;
using MarsColony.CameraControl;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Karty załogi w lewym dolnym rogu: imię, specjalizacja, paski zdrowia / zmęczenia / morale
    /// i bieżące zadanie. Klik = zaznacz, klik w zaznaczonego = pokaż go kamerą.
    /// </summary>
    public class HudCrewPanel
    {
        private class Card
        {
            public Astronaut Astronaut;
            public VisualElement Root;
            public VisualElement HealthFill, FatigueFill, MoraleFill;
            public Label HealthValue, FatigueValue, MoraleValue;
            public Label Task;
            public Label Role;
        }

        private static readonly Color HealthColor = new Color(0.43f, 0.86f, 0.51f);
        private static readonly Color FatigueColor = new Color(0.47f, 0.7f, 1f);
        private static readonly Color MoraleColor = new Color(1f, 0.78f, 0.29f);
        private static readonly Color BadColor = new Color(1f, 0.35f, 0.29f);

        private readonly VisualElement container;
        private readonly CrewManager crew;
        private readonly IsometricCameraController cameraController;
        private readonly List<Card> cards = new List<Card>();

        public HudCrewPanel(VisualElement root, CrewManager crew, IsometricCameraController cameraController)
        {
            container = root.Q("crew");
            this.crew = crew;
            this.cameraController = cameraController;
        }

        public void Refresh()
        {
            // Załoga pojawia się po lądowaniu, a z dostawami przylatują nowi – dokładamy brakujące karty.
            for (int i = cards.Count; i < crew.Members.Count; i++) cards.Add(CreateCard(crew.Members[i]));

            // Przy większej załodze karty są kompaktowe (imię i zadanie), żeby zmieściły się na ekranie.
            bool compact = cards.Count > 3;
            foreach (Card card in cards) card.Root.EnableInClassList("crew-card--compact", compact);

            foreach (Card card in cards) RefreshCard(card);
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
            card.Root.Add(CreateStat("Zdrowie", HealthColor, out card.HealthFill, out card.HealthValue));
            card.Root.Add(CreateStat("Zmęczenie", FatigueColor, out card.FatigueFill, out card.FatigueValue));
            card.Root.Add(CreateStat("Morale", MoraleColor, out card.MoraleFill, out card.MoraleValue));

            card.Task = new Label();
            card.Task.AddToClassList("crew-card__task");
            card.Root.Add(card.Task);

            card.Root.RegisterCallback<ClickEvent>(_ => OnCardClicked(astronaut));
            container.Add(card.Root);
            return card;
        }

        private static VisualElement CreateStat(string label, Color color, out VisualElement fill, out Label value)
        {
            var row = new VisualElement();
            row.AddToClassList("stat");
            var name = new Label(label);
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

        private void RefreshCard(Card card)
        {
            Astronaut a = card.Astronaut;
            card.Root.EnableInClassList("crew-card--selected", a == crew.Selected);
            card.Root.EnableInClassList("crew-card--dead", a.IsDead);

            SetStat(card.HealthFill, card.HealthValue, a.Health, a.Health < 40f ? BadColor : HealthColor);
            SetStat(card.FatigueFill, card.FatigueValue, a.Fatigue, a.Fatigue > 80f ? BadColor : FatigueColor);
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
            if (crew.Selected == astronaut)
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
