using System;
using System.Collections.Generic;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Górny pasek: nazwa misji, sol i godzina, odliczanie do dostawy, prędkość czasu
    /// oraz kafelki zasobów (stan, bilans na sol, prognoza, pasek magazynu).
    /// </summary>
    public class HudTopBar
    {
        private class Chip
        {
            public ResourceDefinition Resource;
            public VisualElement Root;
            public Label Value;
            public Label Detail;
            public VisualElement Fill;
        }

        private const float WarningSols = 15f;
        private const float DangerSols = 5f;

        private readonly SolClock clock;
        private readonly ResourceManager resources;
        private readonly Func<int> deliverySol;
        private readonly Label solLabel;
        private readonly Label deliveryLabel;
        private readonly Dictionary<GameSpeed, Button> speedButtons = new Dictionary<GameSpeed, Button>();
        private readonly List<Chip> chips = new List<Chip>();

        public HudTopBar(VisualElement root, SolClock clock, ResourceManager resources, ColonySettings colony, Func<int> deliverySol)
        {
            this.clock = clock;
            this.resources = resources;
            this.deliverySol = deliverySol;

            root.Q<Label>("mission-name").text = colony.MissionName;
            solLabel = root.Q<Label>("sol-label");
            deliveryLabel = root.Q<Label>("delivery-label");

            AddSpeedButton(root, "speed-pause", GameSpeed.Paused);
            AddSpeedButton(root, "speed-normal", GameSpeed.Normal);
            AddSpeedButton(root, "speed-fast", GameSpeed.Fast);

            VisualElement container = root.Q("resources");
            foreach (ResourceDefinition resource in resources.Resources)
            {
                chips.Add(CreateChip(container, resource));
            }
        }

        private void AddSpeedButton(VisualElement root, string name, GameSpeed speed)
        {
            var button = root.Q<Button>(name);
            button.clicked += () => clock.SetSpeed(speed);
            speedButtons[speed] = button;
        }

        private static Chip CreateChip(VisualElement container, ResourceDefinition resource)
        {
            var chip = new Chip { Resource = resource, Root = new VisualElement() };
            chip.Root.AddToClassList("resource-chip");
            chip.Root.style.borderLeftColor = resource.Color;

            var body = new VisualElement();
            body.AddToClassList("resource-chip__body");
            chip.Root.Add(body);

            var header = new VisualElement();
            header.AddToClassList("resource-chip__header");
            var name = new Label(resource.DisplayName);
            name.AddToClassList("resource-chip__name");
            name.style.color = resource.Color;
            header.Add(name);
            chip.Value = new Label();
            chip.Value.AddToClassList("resource-chip__value");
            header.Add(chip.Value);
            body.Add(header);

            chip.Detail = new Label();
            chip.Detail.AddToClassList("resource-chip__detail");
            body.Add(chip.Detail);

            // Pasek zapełnienia magazynu – tylko dla zasobów z limitem (energia).
            if (resource.HasCapacity)
            {
                var bar = new VisualElement();
                bar.AddToClassList("resource-chip__bar");
                chip.Fill = new VisualElement();
                chip.Fill.AddToClassList("resource-chip__fill");
                chip.Fill.style.backgroundColor = resource.Color;
                bar.Add(chip.Fill);
                body.Add(bar);
            }

            container.Add(chip.Root);
            return chip;
        }

        public void Refresh()
        {
            solLabel.text = clock.FormatTime();
            int solsToDelivery = Mathf.Max(0, deliverySol() - clock.CurrentSol);
            deliveryLabel.text = solsToDelivery > 0 ? $"dostawa za {TextFormat.Sols(solsToDelivery)}" : "dostawa dziś!";

            foreach (KeyValuePair<GameSpeed, Button> pair in speedButtons)
            {
                pair.Value.EnableInClassList("speed-btn--active", pair.Key == clock.Speed);
                pair.Value.SetEnabled(!clock.IsFrozen);
            }

            foreach (Chip chip in chips) RefreshChip(chip);
        }

        private void RefreshChip(Chip chip)
        {
            ResourceDefinition r = chip.Resource;
            float amount = resources.GetAmount(r);
            float balance = resources.GetBalancePerSol(r);
            float solsLeft = resources.SolsUntilEmpty(r);

            chip.Value.text = r.HasCapacity
                ? $"{TextFormat.Number(amount)}/{TextFormat.Number(resources.GetCapacity(r))} {r.Unit}"
                : $"{TextFormat.Number(amount)} {r.Unit}";

            string detail = TextFormat.Signed(balance) + "/sol";
            bool warn = false, danger = false;
            // „BRAK!” tylko dla zasobu, który coś zużywa (materiałów na zero nikt nie „je”).
            if (amount <= 0.001f && balance <= 0f && resources.GetConsumptionPerSol(r) > 0f)
            {
                detail += " · BRAK!";
                danger = true;
            }
            else if (!float.IsInfinity(solsLeft))
            {
                int sols = Mathf.FloorToInt(solsLeft);
                detail += sols < 1 ? " · kończy się!" : $" · na {TextFormat.Sols(sols)}";
                danger = solsLeft < DangerSols;
                warn = !danger && solsLeft < WarningSols;
            }

            chip.Detail.text = detail;
            chip.Root.EnableInClassList("resource-chip--warn", warn);
            chip.Root.EnableInClassList("resource-chip--danger", danger);

            if (chip.Fill != null)
            {
                float capacity = resources.GetCapacity(r);
                float percent = capacity > 0f && !float.IsInfinity(capacity) ? Mathf.Clamp01(amount / capacity) * 100f : 0f;
                chip.Fill.style.width = Length.Percent(percent);
            }
        }
    }
}
