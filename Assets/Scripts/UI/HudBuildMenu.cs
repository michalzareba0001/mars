using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Prawy dolny róg: przycisk „Budowa”, karty połączeń (kabel, rura, tory) i karty modułów
    /// (koszt, efekty, czas budowy, najlepszy teren).
    /// Dół, środek: pasek akcji w trybie budowy („Zbuduj” / „Anuluj”), przy łączeniu („Połącz”)
    /// i przy lądowaniu („Wyląduj tutaj”),
    /// a poza nimi – informacja o module pod kursorem.
    /// </summary>
    public class HudBuildMenu
    {
        private readonly BuildingPlacer placer;
        private readonly LinkPlacer links;
        private readonly LandingSequence landing;
        private readonly Button toggle;
        private readonly VisualElement menu;
        private readonly VisualElement actionBar;
        private readonly Label actionTitle;
        private readonly Label actionStatus;
        private readonly Button confirmButton;
        private readonly Button cancelButton;
        private readonly Label hoverInfo;
        private readonly List<(ModuleDefinition module, VisualElement card)> cards = new List<(ModuleDefinition, VisualElement)>();

        public HudBuildMenu(VisualElement root, BuildingPlacer placer, LinkPlacer links, LandingSequence landing,
            IEnumerable<LinkDefinition> linkTypes, IEnumerable<ModuleDefinition> modules)
        {
            this.placer = placer;
            this.links = links;
            this.landing = landing;

            toggle = root.Q<Button>("build-toggle");
            menu = root.Q("build-menu");
            actionBar = root.Q("action-bar");
            actionTitle = root.Q<Label>("action-title");
            actionStatus = root.Q<Label>("action-status");
            confirmButton = root.Q<Button>("action-confirm");
            cancelButton = root.Q<Button>("action-cancel");
            hoverInfo = root.Q<Label>("hover-info");

            toggle.clicked += () => SetMenuOpen(menu.ClassListContains("hidden"));
            confirmButton.clicked += OnConfirm;
            cancelButton.clicked += OnCancel;

            VisualElement container = root.Q("build-cards");
            if (links != null)
            {
                foreach (LinkDefinition link in linkTypes)
                {
                    if (link != null) container.Add(CreateLinkCard(link));
                }
            }

            foreach (ModuleDefinition module in modules)
            {
                if (module == null) continue;
                VisualElement card = CreateCard(module);
                container.Add(card);
                cards.Add((module, card));
            }
        }

        private void SetMenuOpen(bool open)
        {
            if (open && placer.Locked) open = false;
            menu.EnableInClassList("hidden", !open);
            toggle.EnableInClassList("build-toggle--open", open);
        }

        private VisualElement CreateCard(ModuleDefinition module)
        {
            var card = new VisualElement();
            card.AddToClassList("module-card");

            var header = new VisualElement();
            header.AddToClassList("module-card__header");
            var name = new Label(module.DisplayName);
            name.AddToClassList("module-card__name");
            header.Add(name);
            var cost = new Label(module.FormatCost());
            cost.AddToClassList("module-card__cost");
            header.Add(cost);
            card.Add(header);

            string kind = module.Placement == ModulePlacement.Docked ? "Segment bazy (wnętrze)" : "Na zewnątrz";
            var tag = new Label($"{kind} · {module.Footprint.x}×{module.Footprint.y} pola");
            tag.AddToClassList("module-card__tag");
            card.Add(tag);

            var effects = new Label(DescribeEffects(module));
            effects.AddToClassList("module-card__effects");
            card.Add(effects);

            card.RegisterCallback<ClickEvent>(_ =>
            {
                if (links != null) links.Cancel();
                placer.StartPlacing(module);
                SetMenuOpen(false);
            });
            return card;
        }

        private VisualElement CreateLinkCard(LinkDefinition link)
        {
            var card = new VisualElement();
            card.AddToClassList("module-card");
            card.AddToClassList("module-card--link");

            var header = new VisualElement();
            header.AddToClassList("module-card__header");
            var name = new Label(link.DisplayName);
            name.AddToClassList("module-card__name");
            header.Add(name);
            string unit = link.CostResource != null ? link.CostResource.Unit : "";
            // Koszt jednego pola jest mały (np. 0,01 t), więc pokazujemy go na 10 pól.
            var cost = new Label($"{TextFormat.Number(link.CostPerCell * 10f)} {unit} / 10 pól");
            cost.AddToClassList("module-card__cost");
            header.Add(cost);
            card.Add(header);

            var tag = new Label("Połączenie · klik źródło → klik cel");
            tag.AddToClassList("module-card__tag");
            card.Add(tag);

            var effects = new Label(link.Description);
            effects.AddToClassList("module-card__effects");
            card.Add(effects);

            card.RegisterCallback<ClickEvent>(_ =>
            {
                links.StartTool(link);
                SetMenuOpen(false);
            });
            return card;
        }

        /// <summary>Np. „Daje: +4 kg Tlen / sol · Zużywa: 14 kWh Energia · Budowa 12 h”.</summary>
        private static string DescribeEffects(ModuleDefinition module)
        {
            var sb = new StringBuilder();
            AppendList(sb, "Daje", module.Production, "+", "/sol");
            AppendList(sb, "Magazyn", module.Storage, "+", "");
            AppendList(sb, "Zużywa", module.Consumption, "", "/sol");

            var extras = new List<string> { $"budowa {TextFormat.Number(module.BuildHours)} h" };
            if (module.NeedsSunlight) extras.Add("tylko w dzień");
            if (module.ProductionDelaySols > 0f) extras.Add($"plony po {TextFormat.Sols((int)module.ProductionDelaySols)}");
            if (module.CareHoursPerSol > 0f) extras.Add($"opieka {TextFormat.Number(module.CareHoursPerSol)} h/sol");
            if (module.QuartersCapacity > 0) extras.Add($"kwatery dla {module.QuartersCapacity} os.");
            if (module.TerrainPreference != TerrainPreference.None) extras.Add(TerrainEfficiency.Describe(module.TerrainPreference));
            var needs = new List<string>();
            if (module.Placement == ModulePlacement.Freestanding)
            {
                if (module.UsesTransport(TransportType.Cable)) needs.Add("kabel");
                if (module.UsesTransport(TransportType.Pipe)) needs.Add("rura");
                if (module.UsesTransport(TransportType.Rail)) needs.Add("tory");
            }

            if (needs.Count > 0) extras.Add("do bazy: " + string.Join(" + ", needs));
            sb.Append(string.Join(" · ", extras));
            return sb.ToString();
        }

        private static void AppendList(StringBuilder sb, string label, IReadOnlyList<ResourceAmount> items, string sign, string suffix)
        {
            if (items.Count == 0) return;
            var parts = new List<string>();
            foreach (ResourceAmount a in items)
            {
                if (a.Resource == null) continue;
                // Np. „+18 kWh/sol energia” – jednostka przy liczbie, nazwa zasobu małą literą.
                parts.Add($"{sign}{TextFormat.Number(a.Amount)} {a.Resource.Unit}{suffix} {a.Resource.DisplayName.ToLowerInvariant()}");
            }

            if (parts.Count == 0) return;
            sb.Append(label).Append(": ").Append(string.Join(", ", parts)).Append('\n');
        }

        public void Refresh()
        {
            toggle.SetEnabled(!placer.Locked);
            bool linking = links != null && links.IsActive;
            if (placer.Locked || placer.IsPlacing || linking) SetMenuOpen(false);

            foreach ((ModuleDefinition module, VisualElement card) in cards)
            {
                card.EnableInClassList("module-card--unaffordable", !placer.CanAfford(module));
            }

            bool landingChoice = landing != null && landing.IsChoosingSite;
            if (landingChoice)
            {
                ShowActionBar("Lądowanie rakiety", landing.StatusText, "Wyląduj tutaj", landing.CanLandHere, false);
            }
            else if (linking)
            {
                ShowActionBar(links.Current.DisplayName, links.StatusMessage, links.ConfirmText, links.CanConfirm, true);
            }
            else if (placer.IsPlacing)
            {
                ShowActionBar(placer.CurrentModule.DisplayName, placer.StatusMessage, "Zbuduj", placer.CanConfirm, true);
            }
            else
            {
                actionBar.AddToClassList("hidden");
            }

            // Informacja o module pod kursorem (gdy nic nie budujemy).
            bool showHover = !landingChoice && !placer.IsPlacing && !linking && !string.IsNullOrEmpty(placer.StatusMessage);
            hoverInfo.EnableInClassList("hidden", !showHover);
            if (showHover) hoverInfo.text = placer.StatusMessage;
        }

        private void ShowActionBar(string title, string status, string confirmText, bool canConfirm, bool canCancel)
        {
            actionBar.RemoveFromClassList("hidden");
            actionTitle.text = title;
            actionStatus.text = status;
            confirmButton.text = confirmText;
            confirmButton.SetEnabled(canConfirm);
            cancelButton.EnableInClassList("hidden", !canCancel);
        }

        private void OnConfirm()
        {
            if (landing != null && landing.IsChoosingSite) landing.ConfirmLanding();
            else if (links != null && links.IsActive) links.Confirm();
            else placer.ConfirmPlacement();
        }

        private void OnCancel()
        {
            if (links != null && links.IsActive) links.Cancel();
            else placer.CancelPlacement();
        }
    }
}
