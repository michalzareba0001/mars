using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel budynku (klik w budynek albo w segment na liście w panelu bazy): poziom, stan,
    /// co da następny poziom, koszt i przycisk „Ulepsz”. Ulepszenie opłaca się od razu,
    /// a potem załoga pracuje przy nim jak przy budowie (budynek działa dalej).
    /// </summary>
    public class HudBuildingPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label level;
        private readonly Label status;
        private readonly Label next;
        private readonly Button upgradeButton;
        private readonly CrewManager crew;
        private readonly ResourceManager resources;
        private readonly SolClock clock;
        private readonly DeliveryManager deliveries;
        private ModuleRuntime module;

        public bool IsOpen => !panel.ClassListContains("hidden");

        public HudBuildingPanel(VisualElement root, CrewManager crew, ResourceManager resources, SolClock clock,
            DeliveryManager deliveries)
        {
            this.crew = crew;
            this.resources = resources;
            this.clock = clock;
            this.deliveries = deliveries;
            panel = root.Q("building-panel");
            title = root.Q<Label>("building-title");
            level = root.Q<Label>("building-level");
            status = root.Q<Label>("building-status");
            next = root.Q<Label>("building-next");
            upgradeButton = root.Q<Button>("building-upgrade");
            root.Q<Button>("building-close").clicked += Close;
            upgradeButton.clicked += Upgrade;
            crew.BuildingPanelRequested += Open;
        }

        public void Unsubscribe() => crew.BuildingPanelRequested -= Open;

        public void Open(ModuleRuntime target)
        {
            module = target;
            panel.RemoveFromClassList("hidden");
            Refresh();
        }

        public void Close()
        {
            panel.AddToClassList("hidden");
            module = null;
        }

        public void Refresh()
        {
            if (!IsOpen) return;
            if (module == null)
            {
                Close();
                return;
            }

            ModuleDefinition def = module.Definition;
            title.text = def.DisplayName;
            level.text = def.MaxLevel > 1 ? $"Poziom {module.Level}/{def.MaxLevel}" : "Bez ulepszeń";
            status.text = module.GetStatusText(clock);

            if (!module.CanUpgradeFurther)
            {
                next.text = def.MaxLevel > 1 ? "Najwyższy poziom." : "";
                SetButton("Ulepsz", false);
                return;
            }

            ModuleLevel nextLevel = def.GetLevel(module.Level + 1);
            next.text = $"Poziom {module.Level + 1}: {DescribeEffects(module, nextLevel)}\n" +
                        $"Koszt: {FormatCost(nextLevel.cost)} · praca {TextFormat.Number(nextLevel.buildHours)} h";

            if (module.IsUpgrading) SetButton($"Ulepszanie {Mathf.FloorToInt(module.UpgradeProgress01 * 100f)}%", false);
            else if (module.IsBroken) SetButton("Najpierw napraw", false);
            else if (!CanAfford(nextLevel.cost)) SetButton("Brak zasobów", false);
            else SetButton("Ulepsz", true);
        }

        private void SetButton(string text, bool enabled)
        {
            upgradeButton.text = text;
            upgradeButton.SetEnabled(enabled);
        }

        private void Upgrade()
        {
            if (module == null || !module.CanUpgradeFurther || module.IsUpgrading || module.IsBroken) return;
            ModuleLevel nextLevel = module.Definition.GetLevel(module.Level + 1);
            if (nextLevel.cost != null && !resources.TrySpend(nextLevel.cost)) return;

            module.StartUpgrade();
            if (module.IsUpgrading) crew.GetUpgradeTask(module);
            MessageLog.Post($"{module.Definition.DisplayName}: ulepszanie do poziomu {module.Level + 1} – załoga zabierze się do pracy.", 5f);
            Refresh();
        }

        /// <summary>Np. „produkcja ×1,3 · awarie −25%”.</summary>
        private string DescribeEffects(ModuleRuntime target, ModuleLevel nextLevel)
        {
            ModuleLevel current = target.LevelData;
            var parts = new List<string>();
            if (!Mathf.Approximately(nextLevel.Production, current.Production)) parts.Add($"produkcja ×{TextFormat.Number(nextLevel.Production)}");
            if (!Mathf.Approximately(nextLevel.Storage, current.Storage)) parts.Add($"magazyn ×{TextFormat.Number(nextLevel.Storage)}");
            if (nextLevel.extraBeds != current.extraBeds) parts.Add($"łóżka: {target.Definition.QuartersCapacity + nextLevel.extraBeds}");
            if (!Mathf.Approximately(nextLevel.Activity, current.Activity)) parts.Add($"czynności ×{TextFormat.Number(nextLevel.Activity)} szybciej");
            if (nextLevel.Breakdown < current.Breakdown - 0.001f) parts.Add($"awarie −{Mathf.RoundToInt((1f - nextLevel.Breakdown) * 100f)}%");
            if (deliveries != null && target.Definition == deliveries.LandingPadModule)
            {
                parts.Add(deliveries.DescribeChances(target.Level + 1) + $" (teraz: {deliveries.DescribeChances(target.Level)})");
            }

            return parts.Count > 0 ? string.Join(" · ", parts) : "lepsza wersja";
        }

        private static string FormatCost(List<ResourceAmount> cost)
        {
            if (cost == null || cost.Count == 0) return "za darmo";
            var sb = new StringBuilder();
            foreach (ResourceAmount a in cost)
            {
                if (a.Resource == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append($"{TextFormat.Number(a.Amount)} {a.Resource.Unit} {a.Resource.DisplayName.ToLowerInvariant()}");
            }

            return sb.ToString();
        }

        private bool CanAfford(List<ResourceAmount> cost) => cost == null || resources.CanAfford(cost);
    }
}
