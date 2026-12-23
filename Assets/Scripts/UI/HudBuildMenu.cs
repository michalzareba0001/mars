using MarsColony.Audio;
using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Prawy dolny róg: przycisk „Budowa”, zakładki kategorii (Energia, Życie, Żywność, Załoga, Produkcja,
    /// Logistyka, Sieci), karty modułów (koszt, efekty, czas budowy, najlepszy teren) i połączeń.
    /// Budynek bez wymaganych budynków jest zablokowany: karta szara z opisem „Wymaga: …”;
    /// gdy wymagania zostaną spełnione, gra ogłasza „Odblokowano: …”.
    /// Budynki odsłaniają się zgodnie ze scenariuszem (ModuleDefinition.RevealedBy): wcześniej karty nie ma,
    /// a gdy się pojawi – komunikat „Nowy budynek w menu budowy”, zielona ramka karty, zakładki i przycisku „Budowa”.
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
        private readonly ModuleSimulation simulation;
        private readonly MissionController mission;
        /// <summary>Budynki odsłonięte przez scenariusz (null = jeszcze nie sprawdzaliśmy).</summary>
        private HashSet<ModuleDefinition> revealed;
        /// <summary>Numer misji przy ostatnim liczeniu odsłoniętych budynków (-1 = trzeba policzyć).</summary>
        private int revealedAtMission = -1;
        private readonly List<(ModuleDefinition module, VisualElement card, Label requires)> cards = new List<(ModuleDefinition, VisualElement, Label)>();
        private readonly List<VisualElement> linkCards = new List<VisualElement>();
        /// <summary>Miniatury na kartach – kolorowa albo szara sylwetka (budynek jeszcze niedostępny).</summary>
        private readonly Dictionary<ModuleDefinition, VisualElement> thumbs = new Dictionary<ModuleDefinition, VisualElement>();
        private readonly Dictionary<ModuleDefinition, bool> thumbLocked = new Dictionary<ModuleDefinition, bool>();
        private readonly Dictionary<string, Button> tabs = new Dictionary<string, Button>();
        /// <summary>Co było odblokowane przy ostatnim odświeżeniu (null = jeszcze nie sprawdzaliśmy).</summary>
        private HashSet<ModuleDefinition> unlocked;
        private string currentTab;

        /// <summary>Zakładki: klucz, napis. „Sieci” to kable, rury i tory.</summary>
        private static readonly (string key, string label)[] TabList =
        {
            (nameof(BuildCategory.Energy), "Energia"),
            (nameof(BuildCategory.LifeSupport), "Życie"),
            (nameof(BuildCategory.Food), "Żywność"),
            (nameof(BuildCategory.Crew), "Załoga"),
            (nameof(BuildCategory.Production), "Produkcja"),
            (nameof(BuildCategory.Logistics), "Logistyka"),
            (LinksTab, "Sieci")
        };

        private const string LinksTab = "Links";

        public HudBuildMenu(VisualElement root, BuildingPlacer placer, LinkPlacer links, LandingSequence landing,
            IEnumerable<LinkDefinition> linkTypes, IEnumerable<ModuleDefinition> modules, ModuleSimulation simulation,
            MissionController mission = null)
        {
            this.simulation = simulation;
            this.mission = mission;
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
            // Kładzenie kabli, rur i torów kończy też klik w dowolny element interfejsu (menu budowy, Zadania,
            // Menu, karty załogi...) – nie tylko Esc / prawy przycisk. Pasek akcji („Połącz”, „Anuluj”) działa normalnie.
            root.RegisterCallback<PointerDownEvent>(OnAnyUiPointerDown, TrickleDown.TrickleDown);

            VisualElement container = root.Q("build-cards");
            foreach (ModuleDefinition module in modules)
            {
                if (module == null) continue;
                (VisualElement card, Label requires) = CreateCard(module);
                container.Add(card);
                cards.Add((module, card, requires));
            }

            if (links != null)
            {
                foreach (LinkDefinition link in linkTypes)
                {
                    if (link == null) continue;
                    VisualElement card = CreateLinkCard(link);
                    container.Add(card);
                    linkCards.Add(card);
                }
            }

            VisualElement tabBar = root.Q("build-tabs");
            foreach ((string key, string label) in TabList)
            {
                var tab = new Button { text = label };
                tab.AddToClassList("build-tab");
                string captured = key;
                tab.clicked += () => ShowTab(captured);
                tabBar.Add(tab);
                tabs[key] = tab;
            }

            ShowTab(TabList[0].key);
        }

        /// <summary>Pokazuje karty jednej kategorii.</summary>
        private void ShowTab(string key)
        {
            currentTab = key;
            foreach (KeyValuePair<string, Button> tab in tabs) tab.Value.EnableInClassList("build-tab--active", tab.Key == key);
            foreach ((ModuleDefinition module, VisualElement card, Label _) in cards)
                card.EnableInClassList("hidden", module.Category.ToString() != key || !IsRevealed(module));
            foreach (VisualElement card in linkCards) card.EnableInClassList("hidden", key != LinksTab);
            ClearTabNew(key);
        }

        private void ClearTabNew(string key)
        {
            if (tabs.TryGetValue(key, out Button tab)) tab.RemoveFromClassList("build-tab--new");
        }

        /// <summary>Czy scenariusz odsłonił już budynek (do tej pory karty w menu nie ma).</summary>
        private bool IsRevealed(ModuleDefinition module) => revealed == null || revealed.Contains(module);

        /// <summary>
        /// Przelicza odsłonięte budynki, gdy zmieni się misja. Zwraca nowo odsłonięte (puste przy pierwszym liczeniu
        /// i przy skoku o kilka misji – wtedy to stan startowy albo wczytany zapis, bez ogłoszeń).
        /// </summary>
        private List<ModuleDefinition> UpdateRevealed()
        {
            var fresh = new List<ModuleDefinition>();
            int now = mission != null ? mission.MissionIndex : 0;
            if (revealed != null && now == revealedAtMission) return fresh;

            // Ogłaszamy tylko przejście do następnej misji; skok (wczytanie zapisu, nowa gra) – bez komunikatów.
            bool announce = revealed != null && now == revealedAtMission + 1;
            var next = new HashSet<ModuleDefinition>();
            foreach ((ModuleDefinition module, VisualElement _, Label _) in cards)
            {
                if (mission != null && !mission.HasReached(module.RevealedBy)) continue;
                next.Add(module);
                if (announce && !revealed.Contains(module)) fresh.Add(module);
            }

            revealed = next;
            revealedAtMission = now;
            // Zakładka bez żadnego odsłoniętego budynku – ukryta (Sieci zawsze widać).
            foreach ((string key, string _) in TabList)
            {
                if (key == LinksTab || !tabs.TryGetValue(key, out Button tab)) continue;
                bool any = false;
                foreach (ModuleDefinition module in next)
                    if (module.Category.ToString() == key) any = true;
                tab.EnableInClassList("hidden", !any);
            }

            if (currentTab != null) ShowTab(currentTab);
            return fresh;
        }

        private bool IsUnlocked(ModuleDefinition module, out string missing)
        {
            missing = "";
            return simulation == null || simulation.MeetsRequirements(module, out missing);
        }

        private bool IsAtLimit(ModuleDefinition module, out string reason)
        {
            reason = "";
            return simulation != null && !simulation.CanBuildMore(module, out reason);
        }

        private void SetMenuOpen(bool open)
        {
            if (open && placer.Locked) open = false;
            menu.EnableInClassList("hidden", !open);
            if (open) toggle.RemoveFromClassList("build-toggle--new");
            toggle.EnableInClassList("build-toggle--open", open);
        }

        private (VisualElement card, Label requires) CreateCard(ModuleDefinition module)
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

            // Pod nagłówkiem: miniatura po lewej, opis po prawej.
            var body = new VisualElement();
            body.AddToClassList("module-card__body");
            card.Add(body);
            if (module.Icon != null)
            {
                var thumb = new VisualElement { pickingMode = PickingMode.Ignore };
                thumb.AddToClassList("module-card__thumb");
                thumb.style.backgroundImage = module.Icon;
                body.Add(thumb);
                thumbs[module] = thumb;
                thumbLocked[module] = false;
            }

            var texts = new VisualElement();
            texts.AddToClassList("module-card__texts");
            body.Add(texts);

            string kind = module.Placement == ModulePlacement.Docked ? "Segment bazy (wnętrze)" : "Na zewnątrz";
            var tag = new Label($"{kind} · {module.Footprint.x}×{module.Footprint.y} pola");
            tag.AddToClassList("module-card__tag");
            texts.Add(tag);

            var effects = new Label(DescribeEffects(module));
            effects.AddToClassList("module-card__effects");
            texts.Add(effects);

            var requires = new Label();
            requires.AddToClassList("module-card__requires");
            texts.Add(requires);

            card.RegisterCallback<ClickEvent>(_ =>
            {
                if (!IsUnlocked(module, out string missing))
                {
                    MessageLog.Post($"{module.DisplayName}: najpierw zbuduj – {missing}.", 4f);
                    GameSounds.Play(GameSound.Deny);
                    return;
                }

                if (IsAtLimit(module, out string limit))
                {
                    MessageLog.Post($"{module.DisplayName}: {limit}.", 4f);
                    GameSounds.Play(GameSound.Deny);
                    return;
                }

                card.RemoveFromClassList("module-card--new");
                if (links != null) links.Cancel();
                placer.StartPlacing(module);
                SetMenuOpen(false);
            });
            return (card, requires);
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

            string far = link.LongRouteCells > 0
                ? $" · ponad {link.LongRouteCells} pól: ×{TextFormat.Number(link.LongRouteCostMultiplier)} koszt, ×{TextFormat.Number(link.LongRouteHoursMultiplier)} praca"
                : "";
            var tag = new Label($"Klik źródło → klik cel · praca {TextFormat.Number(link.BuildHoursPerCell * 10f)} h / 10 pól{far}");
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
            if (module.WindPowered) extras.Add($"dzień i noc, w burzy ×{TextFormat.Number(module.StormPowerBoost)}");
            if (module.ProductionDelaySols > 0f) extras.Add($"plony po {TextFormat.Sols((int)module.ProductionDelaySols)}");
            if (module.CareHoursPerSol > 0f) extras.Add($"opieka {TextFormat.Number(module.CareHoursPerSol)} h/sol");
            if (module.NeedsStaff) extras.Add($"obsługa {module.MinWorkers}–{module.MaxWorkers} os.");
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

            RefreshLocks();

            bool landingChoice = landing != null && landing.IsChoosingSite;
            if (landingChoice)
            {
                ShowActionBar("Lądowanie rakiety", landing.StatusText, "Wyląduj tutaj", landing.CanLandHere, false);
            }
            else if (linking)
            {
                // Na PC (mysz) bez przycisków: klik w cel łączy, prawy przycisk / Esc cofa.
                ShowActionBar(links.Current.DisplayName, links.StatusMessage, links.ConfirmText, links.CanConfirm, true,
                    links.ShowButtons);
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

        /// <summary>Zablokowane / dostępne karty i ogłoszenie nowo odblokowanych budynków.</summary>
        private void RefreshLocks()
        {
            List<ModuleDefinition> fresh = UpdateRevealed();
            var nowUnlocked = new HashSet<ModuleDefinition>();
            var tabsWithNew = new HashSet<string>();
            foreach ((ModuleDefinition module, VisualElement card, Label requires) in cards)
            {
                // Budynek jeszcze nieodsłonięty przez scenariusz – bez karty i bez ogłoszeń.
                if (!IsRevealed(module)) continue;
                bool isFresh = fresh.Contains(module);
                if (isFresh)
                {
                    card.AddToClassList("module-card--new");
                    tabsWithNew.Add(module.Category.ToString());
                }

                bool open = IsUnlocked(module, out string missing);
                string limit = "";
                bool atLimit = open && IsAtLimit(module, out limit);
                if (open) nowUnlocked.Add(module);
                card.EnableInClassList("module-card--locked", !open || atLimit);
                card.EnableInClassList("module-card--unaffordable", open && !atLimit && !placer.CanAfford(module));
                requires.EnableInClassList("hidden", open && !atLimit);
                if (!open) requires.text = $"Wymaga: {missing}";
                else if (atLimit) requires.text = $"Zbudowano – {limit}";
                SetThumbLocked(module, !open);

                // Nowo odblokowany (nie przy pierwszym sprawdzeniu – wtedy to stan startowy;
                // nowo odsłonięty ogłaszamy niżej jednym komunikatem).
                if (open && unlocked != null && !unlocked.Contains(module) && !isFresh)
                {
                    MessageLog.Post($"Odblokowano budynek: {module.DisplayName} (zakładka {TabLabel(module.Category.ToString())}).", 6f);
                    card.AddToClassList("module-card--new");
                    tabsWithNew.Add(module.Category.ToString());
                }
            }

            AnnounceRevealed(fresh);
            foreach (string key in tabsWithNew)
                if (tabs.TryGetValue(key, out Button tab)) tab.AddToClassList("build-tab--new");
            if (tabsWithNew.Count > 0 && menu.ClassListContains("hidden")) toggle.AddToClassList("build-toggle--new");
            if (currentTab != null && tabs.TryGetValue(currentTab, out Button shown)) shown.RemoveFromClassList("build-tab--new");
            unlocked = nowUnlocked;
        }

        /// <summary>„Nowy budynek w menu budowy: …” – przy kilku naraz jeden zbiorczy komunikat.</summary>
        private void AnnounceRevealed(List<ModuleDefinition> fresh)
        {
            if (fresh.Count == 0) return;
            if (fresh.Count == 1)
            {
                ModuleDefinition module = fresh[0];
                MessageLog.Post($"Nowy budynek w menu budowy: {module.DisplayName} (Budowa → {TabLabel(module.Category.ToString())}).", 8f);
            }
            else
            {
                var names = new List<string>();
                foreach (ModuleDefinition module in fresh) names.Add(module.DisplayName);
                MessageLog.Post($"Nowe budynki w menu budowy: {string.Join(", ", names)}. Zajrzyj do „Budowa” – nowe mają zieloną ramkę.", 9f);
            }

            GameSounds.Play(GameSound.Complete);
        }

        /// <summary>Niedostępny budynek: szara sylwetka zamiast kolorowej miniatury (zmieniamy tylko przy zmianie stanu).</summary>
        private void SetThumbLocked(ModuleDefinition module, bool locked)
        {
            if (!thumbs.TryGetValue(module, out VisualElement thumb) || thumbLocked[module] == locked) return;
            thumbLocked[module] = locked;
            UnityEngine.Texture2D texture = locked && module.LockedIcon != null ? module.LockedIcon : module.Icon;
            thumb.style.backgroundImage = texture;
        }

        private static string TabLabel(string key)
        {
            foreach ((string k, string label) in TabList)
                if (k == key) return label;
            return key;
        }

        private void ShowActionBar(string title, string status, string confirmText, bool canConfirm, bool canCancel,
            bool showButtons = true)
        {
            actionBar.RemoveFromClassList("hidden");
            actionTitle.text = title;
            actionStatus.text = status;
            confirmButton.text = confirmText;
            confirmButton.SetEnabled(canConfirm);
            confirmButton.EnableInClassList("hidden", !showButtons);
            cancelButton.EnableInClassList("hidden", !canCancel || !showButtons);
        }

        private void OnAnyUiPointerDown(PointerDownEvent evt)
        {
            if (links == null || !links.IsActive) return;
            if (evt.target is VisualElement target && (target == actionBar || actionBar.Contains(target))) return;
            links.Cancel();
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
