using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.Research;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.Vehicles;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel budynku (klik w budynek albo w segment na liście w panelu bazy): poziom, stan,
    /// co da następny poziom, koszt i przycisk „Ulepsz”. Ulepszenie opłaca się od razu,
    /// a potem załoga pracuje przy nim jak przy budowie (budynek działa dalej).
    /// Niżej: połączenia budynku (kable, rury, tory) z przyciskiem rozbiórki każdego z nich
    /// i przycisk „Rozbierz” dla całego budynku (wymaga drugiego kliknięcia jako potwierdzenia).
    /// </summary>
    public class HudBuildingPanel
    {
        private readonly VisualElement panel;
        private readonly Label title;
        private readonly Label level;
        private readonly Label status;
        private readonly Label next;
        private readonly Button upgradeButton;
        private readonly Button demolishButton;
        private readonly Button priorityButton;
        private readonly VisualElement linksContainer;
        private readonly VisualElement recipeSection;
        private readonly VisualElement recipeList;
        private readonly List<Button> recipeButtons = new List<Button>();
        private ModuleRuntime recipeModule;
        private readonly ResearchManager research;
        private readonly VisualElement researchSection;
        /// <summary>Sekcje innych systemów (BuildingPanelExtensions): drony, wyprawy, laboratorium, eksport, hotel…</summary>
        private readonly VisualElement extras;
        private readonly List<BuildingPanelInfo> extraInfos = new List<BuildingPanelInfo>();
        private readonly List<(Label title, Label text, List<Button> buttons)> extraViews = new List<(Label, Label, List<Button>)>();
        private string extraSignature = "";
        private readonly Label researchStatus;
        private readonly VisualElement researchList;
        /// <summary>Przyciski badań (przebudowa tylko, gdy zmieni się lista dostępnych badań).</summary>
        private readonly List<(ResearchDefinition research, Button button)> researchRows = new List<(ResearchDefinition, Button)>();
        private readonly VisualElement childrenSection;
        private readonly VisualElement childrenList;
        /// <summary>Przyciski dzieci w szkole (przebudowa tylko, gdy zmieni się lista dzieci).</summary>
        private readonly List<(Astronaut child, Button button)> childRows = new List<(Astronaut, Button)>();
        private readonly VisualElement staffSection;
        private readonly Label staffTitle;
        private readonly VisualElement staffList;
        /// <summary>Przyciski załogi w sekcji „Obsługa” (przebudowa tylko, gdy zmieni się skład załogi).</summary>
        private readonly List<(Astronaut astronaut, Button button)> staffRows = new List<(Astronaut, Button)>();
        private readonly NetworkManager networks;
        private readonly RoverManager rovers;
        private readonly RobotManager robots;
        private readonly TransportManager transports;
        private readonly VisualElement transportSection;
        private readonly Label transportTitle;
        private readonly Label transportList;
        private readonly Button transportButton;
        private readonly VisualElement robotSection;
        private readonly Label robotTitle;
        private readonly Label robotList;
        private readonly Button robotButton;
        private readonly VisualElement roverSection;
        private readonly Label roverTitle;
        private readonly Label roverList;
        private readonly Button roverButton;
        private readonly BuildingDemolisher demolisher;
        /// <summary>Wiersze połączeń – przebudowujemy je tylko, gdy zmieni się lista (żeby kliknięcie nie ginęło).</summary>
        private readonly List<(NetworkLink link, Label label, Button button)> linkRows = new List<(NetworkLink, Label, Button)>();
        /// <summary>Do kiedy drugie kliknięcie „Rozbierz” potwierdza rozbiórkę.</summary>
        private float demolishConfirmUntil;
        private const float DemolishConfirmSeconds = 3f;
        private readonly CrewManager crew;
        private readonly ResourceManager resources;
        private readonly SolClock clock;
        private readonly DeliveryManager deliveries;
        private ModuleRuntime module;

        public bool IsOpen => !panel.ClassListContains("hidden");

        public HudBuildingPanel(VisualElement root, CrewManager crew, ResourceManager resources, SolClock clock,
            DeliveryManager deliveries, NetworkManager networks, BuildingDemolisher demolisher, RoverManager rovers,
            RobotManager robots, TransportManager transports, ResearchManager research)
        {
            this.research = research;
            this.robots = robots;
            this.transports = transports;
            this.rovers = rovers;
            this.networks = networks;
            this.demolisher = demolisher;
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
            demolishButton = root.Q<Button>("building-demolish");
            priorityButton = root.Q<Button>("building-priority");
            priorityButton.clicked += TogglePriority;
            linksContainer = root.Q("building-links");
            recipeSection = root.Q("building-recipes");
            recipeList = root.Q("building-recipes-list");
            extras = root.Q("building-extras");
            researchSection = root.Q("building-research");
            researchStatus = root.Q<Label>("building-research-status");
            researchList = root.Q("building-research-list");
            childrenSection = root.Q("building-children");
            childrenList = root.Q("building-children-list");
            staffSection = root.Q("building-staff");
            staffTitle = root.Q<Label>("building-staff-title");
            staffList = root.Q("building-staff-list");
            roverSection = root.Q("building-rovers");
            roverTitle = root.Q<Label>("building-rovers-title");
            roverList = root.Q<Label>("building-rovers-list");
            roverButton = root.Q<Button>("building-rovers-build");
            roverButton.clicked += OrderRover;
            robotSection = root.Q("building-robots");
            robotTitle = root.Q<Label>("building-robots-title");
            robotList = root.Q<Label>("building-robots-list");
            robotButton = root.Q<Button>("building-robots-build");
            robotButton.clicked += OrderRobot;
            transportSection = root.Q("building-transports");
            transportTitle = root.Q<Label>("building-transports-title");
            transportList = root.Q<Label>("building-transports-list");
            transportButton = root.Q<Button>("building-transports-build");
            transportButton.clicked += OrderTransport;
            root.Q<Button>("building-close").clicked += Close;
            upgradeButton.clicked += Upgrade;
            demolishButton.clicked += Demolish;
            crew.BuildingPanelRequested += Open;
        }

        public void Unsubscribe() => crew.BuildingPanelRequested -= Open;

        public void Open(ModuleRuntime target)
        {
            if (target != module) demolishConfirmUntil = 0f;
            module = target;
            panel.RemoveFromClassList("hidden");
            Refresh();
        }

        public void Close()
        {
            panel.AddToClassList("hidden");
            module = null;
            demolishConfirmUntil = 0f;
            ClearLinkRows();
            ClearStaffRows();
            ClearChildRows();
            ClearResearchRows();
        }

        /// <summary>
        /// Odstęp panelu od górnej krawędzi: górny pasek kończy się na 94 px (top 10 + wysokość 84) + 10 px przerwy.
        /// Panel nie może wyjść poza ekran ani schować nagłówka (×) pod paskiem.
        /// </summary>
        private const float TopGap = 104f;

        /// <summary>
        /// Panel jest przyklejony do dołu ekranu i rośnie w górę – przy długiej treści (warsztat, centrum badań)
        /// ograniczamy jego wysokość, a treść pod nagłówkiem przewija się (ScrollView „building-scroll”).
        /// </summary>
        private void LimitHeight()
        {
            VisualElement parent = panel.parent;
            if (parent == null || float.IsNaN(parent.layout.height) || parent.layout.height <= 0f) return;
            if (float.IsNaN(panel.layout.height) || panel.layout.height <= 0f) return; // jeszcze nie rozłożony
            // Odstęp od dołu liczymy z faktycznego położenia panelu – resolvedStyle.bottom potrafi zwrócić
            // wartość ujemną (np. -120), a wtedy limit wychodził większy niż ekran i panel uciekał w górę.
            float bottom = parent.layout.height - panel.layout.yMax;
            if (float.IsNaN(bottom) || bottom < 0f) bottom = 0f;
            float max = Mathf.Max(200f, parent.layout.height - bottom - TopGap);
            if (Mathf.Abs(panel.resolvedStyle.maxHeight.value - max) > 0.5f) panel.style.maxHeight = max;
        }

        public void Refresh()
        {
            if (!IsOpen) return;
            if (module == null)
            {
                Close();
                return;
            }

            LimitHeight();
            ModuleDefinition def = module.Definition;
            title.text = def.DisplayName;
            level.text = (def.MaxLevel > 1 ? $"Poziom {module.Level}/{def.MaxLevel}" : "Bez ulepszeń") +
                         (def.BedsPerFloor > 0 ? $" · {module.Floors} pięter, {module.QuartersCapacity} miejsc" : "");
            status.text = module.GetStatusText(clock) + crew.DescribeBuilding(module);
            RefreshPriority();
            RefreshRecipes();
            RefreshChildren();
            RefreshResearch();
            RefreshStaff();
            RefreshRovers();
            RefreshRobots();
            RefreshTransports();
            RefreshExtras();
            RefreshLinks();
            RefreshDemolish();
            RefreshUpgrade(def);
        }

        /// <summary>
        /// Sekcje dokładane przez inne systemy. Przyciski przebudowujemy tylko, gdy zmieni się ich układ
        /// (inaczej odświeżanie co 0,2 s „zjadałoby” kliknięcia) – kliknięcie wywołuje aktualną akcję.
        /// </summary>
        private void RefreshExtras()
        {
            if (extras == null) return;
            extraInfos.Clear();
            foreach (IBuildingPanelExtension extension in BuildingPanelExtensions.All)
            {
                BuildingPanelInfo info = extension.Describe(module);
                if (info != null) extraInfos.Add(info);
            }

            var signature = new System.Text.StringBuilder();
            foreach (BuildingPanelInfo info in extraInfos)
            {
                signature.Append(info.Actions.Count).Append('|');
            }

            if (signature.ToString() != extraSignature || extraViews.Count != extraInfos.Count)
            {
                extraSignature = signature.ToString();
                extras.Clear();
                extraViews.Clear();
                for (int s = 0; s < extraInfos.Count; s++)
                {
                    int sectionIndex = s;
                    var section = new VisualElement();
                    section.AddToClassList("building-extra");
                    var title = new Label();
                    title.AddToClassList("building-panel__section");
                    var text = new Label();
                    text.AddToClassList("building-extra__text");
                    var row = new VisualElement();
                    row.AddToClassList("building-extra__actions");
                    var buttons = new List<Button>();
                    for (int a = 0; a < extraInfos[s].Actions.Count; a++)
                    {
                        int actionIndex = a;
                        var button = new Button(() =>
                        {
                            if (sectionIndex >= extraInfos.Count || actionIndex >= extraInfos[sectionIndex].Actions.Count) return;
                            BuildingPanelAction action = extraInfos[sectionIndex].Actions[actionIndex];
                            if (!action.Enabled || action.Run == null) return;
                            action.Run();
                            Refresh();
                        });
                        button.AddToClassList("btn");
                        button.AddToClassList("building-extra__btn");
                        button.focusable = false;
                        row.Add(button);
                        buttons.Add(button);
                    }

                    section.Add(title);
                    section.Add(text);
                    section.Add(row);
                    extras.Add(section);
                    extraViews.Add((title, text, buttons));
                }
            }

            for (int s = 0; s < extraInfos.Count; s++)
            {
                BuildingPanelInfo info = extraInfos[s];
                (Label title, Label text, List<Button> buttons) view = extraViews[s];
                view.title.text = info.Title;
                view.title.EnableInClassList("hidden", string.IsNullOrEmpty(info.Title));
                view.text.text = info.Text;
                view.text.EnableInClassList("hidden", string.IsNullOrEmpty(info.Text));
                for (int a = 0; a < view.buttons.Count && a < info.Actions.Count; a++)
                {
                    view.buttons[a].text = info.Actions[a].Label;
                    view.buttons[a].SetEnabled(info.Actions[a].Enabled);
                }
            }
        }

        /// <summary>Każdy budynek (także segment bazy) ulepsza się osobno.</summary>
        private ModuleRuntime UpgradeTarget => module;

        private void RefreshUpgrade(ModuleDefinition def)
        {
            ModuleRuntime target = UpgradeTarget;
            if (!target.CanUpgradeFurther)
            {
                next.text = def.MaxLevel > 1 ? "Najwyższy poziom." : "";
                SetButton("Ulepsz", false);
                return;
            }

            ModuleLevel nextLevel = target.Definition.GetLevel(target.Level + 1);
            next.text = $"Poziom {target.Level + 1}: {DescribeEffects(target, nextLevel)}\n" +
                        $"Koszt: {FormatCost(nextLevel.cost)} · praca {TextFormat.Number(nextLevel.buildHours)} h";

            if (target.IsUpgrading) SetButton($"Ulepszanie {Mathf.FloorToInt(target.UpgradeProgress01 * 100f)}%", false);
            else if (target.IsBroken) SetButton("Najpierw napraw", false);
            else if (!CanAfford(nextLevel.cost)) SetButton("Brak zasobów", false);
            else SetButton("Ulepsz", true);
        }

        // ---------- Przepisy (budynki z kilkoma wariantami produkcji) ----------

        private void RefreshRecipes()
        {
            IReadOnlyList<ProductionRecipe> recipes = module.Definition.Recipes;
            // Jeden przepis = nie ma czego wybierać, więc sekcję „Co produkuje” chowamy.
            recipeSection.EnableInClassList("hidden", recipes.Count <= 1);
            if (recipes.Count <= 1) return;

            // Przyciski tworzymy raz na budynek (przebudowa co odświeżenie „gubi” kliknięcia).
            if (recipeModule != module || recipeButtons.Count != recipes.Count)
            {
                recipeModule = module;
                recipeList.Clear();
                recipeButtons.Clear();
                for (int i = 0; i < recipes.Count; i++)
                {
                    int index = i;
                    var button = new Button(() =>
                    {
                        if (module != null && module.Simulation != null) module.Simulation.SetRecipe(module, index);
                        Refresh();
                    });
                    button.AddToClassList("building-staff__person");
                    recipeList.Add(button);
                    recipeButtons.Add(button);
                }
            }

            for (int i = 0; i < recipes.Count; i++)
            {
                ProductionRecipe recipe = recipes[i];
                recipeButtons[i].text = $"{recipe.name}: {DescribeAmounts(recipe.consumption)} → {DescribeAmounts(recipe.production)} /sol";
                recipeButtons[i].EnableInClassList("building-staff__person--assigned", i == module.RecipeIndex);
            }
        }

        private static string DescribeAmounts(List<ResourceAmount> items)
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in items)
            {
                if (a.Resource != null) parts.Add($"{TextFormat.Number(a.Amount)} {a.Resource.Unit} {a.Resource.DisplayName.ToLowerInvariant()}");
            }

            return parts.Count > 0 ? string.Join(" + ", parts) : "nic";
        }

        // ---------- Centrum badań naukowych: drzewko badań ----------

        private void RefreshResearch()
        {
            bool show = research != null && module.Definition.IsResearchCenter;
            researchSection.EnableInClassList("hidden", !show);
            if (!show) return;

            ResearchDefinition current = research.Current;
            string now;
            if (current == null) now = "Teraz: nic – wybierz badanie poniżej (bez wyboru centrum nie bada).";
            else
            {
                float left = research.SolsLeft(current);
                string eta = float.IsInfinity(left) ? "stoi – brak obsady" : $"ok. {TextFormat.Sols(Mathf.CeilToInt(left))} przy obecnej obsadzie";
                now = $"Teraz: {current.DisplayName} – {Mathf.FloorToInt(research.GetProgress01(current) * 100f)}% ({eta}).";
            }

            researchStatus.text = $"{now}\nBadacze: {TextFormat.Number(research.Workforce)} os. · ukończone {research.CompletedCount}/{research.All.Count} · " +
                                  $"premie: {research.DescribeBonuses()}";

            var available = new List<ResearchDefinition>();
            foreach (ResearchDefinition r in research.All)
            {
                if (research.IsAvailable(r)) available.Add(r);
            }

            bool same = available.Count == researchRows.Count;
            for (int i = 0; same && i < available.Count; i++) same = researchRows[i].research == available[i];
            if (!same || researchList.childCount == 0)
            {
                ClearResearchRows();
                foreach (ResearchDefinition r in available)
                {
                    ResearchDefinition target = r;
                    var button = new Button(() =>
                    {
                        research.Select(target);
                        Refresh();
                    });
                    button.AddToClassList("building-staff__person");
                    researchList.Add(button);
                    researchRows.Add((r, button));
                }

                if (available.Count == 0) researchList.Add(new Label("Wszystkie badania ukończone."));
            }

            foreach ((ResearchDefinition r, Button button) in researchRows)
            {
                int percent = Mathf.FloorToInt(research.GetProgress01(r) * 100f);
                string started = percent > 0 ? $" · {percent}%" : "";
                button.text = $"{r.DisplayName}: {r.DescribeEffect()}{started}";
                button.tooltip = r.Description;
                button.EnableInClassList("building-staff__person--assigned", r == current);
            }
        }

        private void ClearResearchRows()
        {
            researchRows.Clear();
            researchList.Clear();
        }

        // ---------- Szkoła: zawód dla dzieci ----------

        private void RefreshChildren()
        {
            // Sekcja tylko w szkole (budynek, który przyspiesza dorastanie dzieci).
            bool show = module.Definition.ChildGrowthBonus > 0f;
            childrenSection.EnableInClassList("hidden", !show);
            if (!show) return;

            var children = new List<Astronaut>();
            foreach (Astronaut a in crew.Members)
            {
                if (!a.IsDead && a.IsChild) children.Add(a);
            }

            bool same = children.Count == childRows.Count;
            for (int i = 0; same && i < children.Count; i++) same = childRows[i].child == children[i];
            if (!same || childrenList.childCount == 0)
            {
                ClearChildRows();
                foreach (Astronaut child in children)
                {
                    Astronaut target = child;
                    var button = new Button(() => CycleProfession(target));
                    button.AddToClassList("building-staff__person");
                    childrenList.Add(button);
                    childRows.Add((child, button));
                }

                if (children.Count == 0) childrenList.Add(new Label("W kolonii nie ma teraz dzieci."));
            }

            foreach ((Astronaut child, Button button) in childRows)
            {
                int growth = Mathf.FloorToInt(child.GrowthSols / crew.Settings.ChildGrowSols * 100f);
                string job = child.PlannedSpecialization != null ? child.PlannedSpecialization.DisplayName : "losowy zawód";
                button.text = $"{child.DisplayName} · dorasta {growth}% → {job}";
                button.EnableInClassList("building-staff__person--assigned", child.PlannedSpecialization != null);
            }
        }

        /// <summary>Kolejny zawód z listy; po ostatnim wraca „losowy”.</summary>
        private void CycleProfession(Astronaut child)
        {
            if (child == null || !child.IsChild) return;
            List<SpecializationDefinition> options = crew.ChildSpecializationOptions();
            int index = child.PlannedSpecialization != null ? options.IndexOf(child.PlannedSpecialization) : -1;
            index++;
            child.PlannedSpecialization = index < options.Count ? options[index] : null;
            string job = child.PlannedSpecialization != null ? child.PlannedSpecialization.DisplayName : "losowy zawód";
            MessageLog.Post($"{child.DisplayName}: przyszły zawód – {job}.", 3f);
            Refresh();
        }

        private void ClearChildRows()
        {
            childRows.Clear();
            childrenList.Clear();
        }

        // ---------- Priorytet zadań budynku ----------

        /// <summary>
        /// Czego dotyczy priorytet: zadań tego budynku (naprawa, czyszczenie, ulepszenie).
        /// null = nic do zrobienia, przycisk ukryty.
        /// </summary>
        private GameObject PriorityKey => module != null && crew.HasTaskFor(module.gameObject) ? module.gameObject : null;

        private void RefreshPriority()
        {
            GameObject key = PriorityKey;
            priorityButton.EnableInClassList("hidden", key == null);
            if (key == null) return;
            bool on = crew.IsPriority(key);
            priorityButton.EnableInClassList("building-panel__priority--on", on);
            priorityButton.text = on ? "! Priorytet – załoga zajmie się tym najpierw" : "Oznacz jako priorytet";
        }

        private void TogglePriority()
        {
            GameObject key = PriorityKey;
            if (key == null) return;
            crew.TogglePriority(key);
            if (crew.IsPriority(key))
                MessageLog.Post($"Priorytet: {module.Definition.DisplayName} – załoga i roboty zajmą się tym najpierw.", 4f);
            Refresh();
        }

        private void SetButton(string text, bool enabled)
        {
            upgradeButton.text = text;
            upgradeButton.SetEnabled(enabled);
        }

        private void Upgrade()
        {
            ModuleRuntime target = UpgradeTarget;
            if (target == null || !target.CanUpgradeFurther || target.IsUpgrading || target.IsBroken) return;
            ModuleLevel nextLevel = target.Definition.GetLevel(target.Level + 1);
            if (nextLevel.cost != null && !resources.TrySpend(nextLevel.cost)) return;

            target.StartUpgrade();
            if (target.IsUpgrading) crew.GetUpgradeTask(target);
            MessageLog.Post($"{target.Definition.DisplayName}: ulepszanie do poziomu {target.Level + 1} – załoga zabierze się do pracy.", 5f);
            Refresh();
        }

        // ---------- Rozbiórka budynku ----------

        private void RefreshDemolish()
        {
            if (demolisher == null)
            {
                demolishButton.AddToClassList("hidden");
                return;
            }

            bool allowed = demolisher.CanDemolish(module, out string reason);
            // Rakieta – w ogóle nie pokazujemy przycisku.
            bool isRocket = module.GetComponent<Rocket>() != null;
            demolishButton.EnableInClassList("hidden", isRocket);
            demolishButton.SetEnabled(allowed);
            demolishButton.tooltip = reason;

            bool confirming = allowed && Time.unscaledTime < demolishConfirmUntil;
            demolishButton.EnableInClassList("building-panel__demolish--confirm", confirming);
            if (!allowed) demolishButton.text = "Nie można rozebrać";
            else if (confirming) demolishButton.text = "Na pewno? Kliknij ponownie";
            else demolishButton.text = $"Rozbierz (zwrot: {BuildingDemolisher.FormatAmounts(demolisher.GetRefund(module))})";

            // Powód blokady pokazujemy pod spodem – na dotyku nie ma podpowiedzi po najechaniu.
            if (!allowed && !string.IsNullOrEmpty(reason)) status.text += $"\n{reason}";
        }

        private void Demolish()
        {
            if (module == null || demolisher == null) return;
            if (Time.unscaledTime >= demolishConfirmUntil)
            {
                // Pierwsze kliknięcie – prosimy o potwierdzenie.
                demolishConfirmUntil = Time.unscaledTime + DemolishConfirmSeconds;
                Refresh();
                return;
            }

            demolishConfirmUntil = 0f;
            if (demolisher.Demolish(module)) Close();
            else Refresh();
        }

        // ---------- Obsługa (przydział załogi) ----------

        private void RefreshStaff()
        {
            ModuleDefinition def = module.Definition;
            if (!def.NeedsStaff)
            {
                staffSection.AddToClassList("hidden");
                return;
            }

            staffSection.RemoveFromClassList("hidden");
            if (def.RobotOperated)
            {
                if (staffRows.Count > 0) ClearStaffRows();
                staffTitle.text = $"Obsługa: robot · na miejscu {module.StaffPresent}/{module.MaxWorkers}. " +
                                  "Wolny robot sam tu przyjedzie i zostanie na stałe (nie bierze wtedy innych prac). " +
                                  "Brak wolnego robota? Zbuduj go w fabryce robotów.";
                return;
            }

            int assigned = crew.CountAssigned(module);
            staffTitle.text = $"Obsługa: {assigned}/{module.MaxWorkers} przydzielonych · na miejscu {module.StaffPresent} · " +
                              $"min. {def.MinWorkers}, żeby działało. Kliknij osobę, żeby ją przydzielić lub zwolnić. " +
                              "Nieprzydzieleni budują.";

            var alive = new List<Astronaut>();
            foreach (Astronaut a in crew.Members)
            {
                if (!a.IsDead && !a.IsChild) alive.Add(a); // dzieci nie pracują
            }

            bool same = alive.Count == staffRows.Count;
            for (int i = 0; same && i < alive.Count; i++) same = staffRows[i].astronaut == alive[i];
            if (!same) RebuildStaffRows(alive);

            foreach ((Astronaut astronaut, Button button) in staffRows)
            {
                bool here = astronaut.Workplace == module;
                string spec = astronaut.Specialization != null ? $" · {astronaut.Specialization.DisplayName}" : "";
                string elsewhere = !here && astronaut.Workplace != null ? $" ({astronaut.Workplace.Definition.DisplayName})" : "";
                button.text = astronaut.DisplayName + spec + elsewhere;
                button.EnableInClassList("building-staff__person--assigned", here);
                // Pełna obsada – nowych osób już nie dodamy (przydzielonych można zwolnić).
                button.SetEnabled(here || assigned < module.MaxWorkers);
            }
        }

        private void RebuildStaffRows(List<Astronaut> alive)
        {
            ClearStaffRows();
            foreach (Astronaut astronaut in alive)
            {
                var button = new Button();
                button.AddToClassList("btn");
                button.AddToClassList("building-staff__person");
                Astronaut captured = astronaut;
                button.clicked += () => ToggleStaff(captured);
                staffList.Add(button);
                staffRows.Add((astronaut, button));
            }
        }

        private void ClearStaffRows()
        {
            staffRows.Clear();
            staffList.Clear();
        }

        private void ToggleStaff(Astronaut astronaut)
        {
            if (module == null || astronaut == null) return;
            string name = module.Definition.DisplayName;
            if (astronaut.Workplace == module)
            {
                crew.AssignWorkplace(astronaut, null);
                MessageLog.Post($"{astronaut.DisplayName} zwolniony z pracy: {name} – wraca do budowania.", 4f);
            }
            else if (crew.AssignWorkplace(astronaut, module))
            {
                MessageLog.Post($"{astronaut.DisplayName} przydzielony do pracy: {name}.", 4f);
            }

            Refresh();
        }

        // ---------- Łaziki (warsztat) ----------

        private void RefreshRovers()
        {
            bool show = rovers != null && module.Definition.BuildsRovers;
            roverSection.EnableInClassList("hidden", !show);
            if (!show) return;

            roverTitle.text = $"Łaziki: {rovers.Rovers.Count}/{rovers.Capacity} · zbierają rudę ze złóż na powierzchni i wożą ją do bazy";
            var lines = new StringBuilder();
            foreach (Rover rover in rovers.Rovers)
            {
                if (rover == null) continue;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append($"{rover.DisplayName}: {rover.StatusText}");
            }

            roverList.text = lines.Length > 0 ? lines.ToString() : "Brak łazików – zbuduj pierwszy.";

            if (rovers.IsBuilding(module))
            {
                string why = !module.IsOperational ? " – stoi (brak prądu albo awaria)"
                    : module.IsStaffed ? "" : " – czeka na obsługę";
                roverButton.text = $"Składanie łazika {Mathf.FloorToInt(rovers.BuildProgress01(module) * 100f)}%{why}";
                roverButton.SetEnabled(false);
                return;
            }

            bool can = rovers.CanOrder(module, out string reason);
            roverButton.text = can || string.IsNullOrEmpty(reason)
                ? $"Zbuduj łazik ({BuildingDemolisher.FormatAmounts(rovers.Settings.Cost)} · {TextFormat.Number(rovers.Settings.BuildHours)} h pracy)"
                : reason;
            roverButton.SetEnabled(can);
        }

        private void OrderRover()
        {
            if (module == null || rovers == null) return;
            rovers.Order(module);
            Refresh();
        }

        // ---------- Roboty (fabryka robotów) ----------

        private void RefreshRobots()
        {
            bool show = robots != null && module.Definition.BuildsRobots;
            robotSection.EnableInClassList("hidden", !show);
            if (!show) return;

            robotTitle.text = $"Roboty: {robots.Robots.Count}/{robots.Capacity} · budują i naprawiają, także w czasie burzy";
            var lines = new StringBuilder();
            foreach (Robot robot in robots.Robots)
            {
                if (robot == null) continue;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append($"{robot.DisplayName}: {robot.StatusText}");
            }

            robotList.text = lines.Length > 0 ? lines.ToString() : "Brak robotów – zbuduj pierwszego.";

            if (robots.IsBuilding(module))
            {
                string why = module.IsStaffed ? "" : " – czeka na obsługę fabryki";
                robotButton.text = $"Składanie robota {Mathf.FloorToInt(robots.BuildProgress01(module) * 100f)}%{why}";
                robotButton.SetEnabled(false);
                return;
            }

            bool can = robots.CanOrder(module, out string reason);
            robotButton.text = can || string.IsNullOrEmpty(reason)
                ? $"Zbuduj robota ({BuildingDemolisher.FormatAmounts(robots.Settings.Cost)} · {TextFormat.Number(robots.Settings.BuildHours)} h pracy)"
                : reason;
            robotButton.SetEnabled(can);
        }

        private void OrderRobot()
        {
            if (module == null || robots == null) return;
            robots.Order(module);
            Refresh();
        }

        // ---------- Łaziki transportowe (fabryka robotów) ----------

        private void RefreshTransports()
        {
            bool show = transports != null && module.Definition.TransportCapacity > 0;
            transportSection.EnableInClassList("hidden", !show);
            if (!show) return;

            transportTitle.text = $"Łaziki transportowe: {transports.Rovers.Count}/{transports.Capacity} · same podwożą ludzi i roboty na dalekie budowy";
            var lines = new StringBuilder();
            foreach (TransportRover rover in transports.Rovers)
            {
                if (rover == null) continue;
                if (lines.Length > 0) lines.Append('\n');
                lines.Append($"{rover.DisplayName}: {rover.StatusText}");
            }

            transportList.text = lines.Length > 0 ? lines.ToString() : "Brak łazików transportowych.";

            if (transports.IsBuilding(module))
            {
                string why = module.IsStaffed ? "" : " – czeka na obsługę fabryki";
                transportButton.text = $"Składanie łazika {Mathf.FloorToInt(transports.BuildProgress01(module) * 100f)}%{why}";
                transportButton.SetEnabled(false);
                return;
            }

            bool can = transports.CanOrder(module, out string reason);
            transportButton.text = can || string.IsNullOrEmpty(reason)
                ? $"Zbuduj łazik transportowy ({BuildingDemolisher.FormatAmounts(transports.Settings.Cost)} · {TextFormat.Number(transports.Settings.BuildHours)} h)"
                : reason;
            transportButton.SetEnabled(can);
        }

        private void OrderTransport()
        {
            if (module == null || transports == null) return;
            transports.Order(module);
            Refresh();
        }

        // ---------- Połączenia budynku ----------

        private void RefreshLinks()
        {
            List<NetworkLink> links = networks != null ? networks.LinksOf(module.gameObject) : new List<NetworkLink>();

            bool same = links.Count == linkRows.Count;
            for (int i = 0; same && i < links.Count; i++) same = linkRows[i].link == links[i];
            if (!same) RebuildLinkRows(links);

            foreach ((NetworkLink link, Label label, Button button) in linkRows)
            {
                if (link == null) continue;
                string other = NetworkManager.GetName(link.Other(module.gameObject));
                string state = link.IsDismantling ? $" · rozbiórka {Mathf.FloorToInt((1f - link.Progress01) * 100f)}%"
                    : !link.IsBuilt ? $" · układanie {Mathf.FloorToInt(link.Progress01 * 100f)}%"
                    : "";
                label.text = $"{link.Definition.DisplayName} → {other}{state}";

                if (link.IsDismantling)
                {
                    button.text = "W rozbiórce";
                    button.SetEnabled(false);
                }
                else
                {
                    button.text = link.IsBuilt ? "Rozbierz" : "Anuluj";
                    button.SetEnabled(true);
                }
            }
        }

        private void RebuildLinkRows(List<NetworkLink> links)
        {
            ClearLinkRows();
            foreach (NetworkLink link in links)
            {
                var row = new VisualElement();
                row.AddToClassList("building-link");
                var label = new Label();
                label.AddToClassList("building-link__label");
                var button = new Button { text = "Rozbierz" };
                button.AddToClassList("btn");
                button.AddToClassList("building-link__button");
                NetworkLink captured = link;
                button.clicked += () => DismantleLink(captured);
                row.Add(label);
                row.Add(button);
                linksContainer.Add(row);
                linkRows.Add((link, label, button));
            }

            linksContainer.EnableInClassList("hidden", links.Count == 0);
        }

        private void ClearLinkRows()
        {
            linkRows.Clear();
            linksContainer.Clear();
            linksContainer.AddToClassList("hidden");
        }

        private void DismantleLink(NetworkLink link)
        {
            if (link == null || networks == null) return;
            bool wasBuilt = link.IsBuilt;
            string names = $"{link.Definition.DisplayName} {NetworkManager.GetName(link.A)} – {NetworkManager.GetName(link.B)}";
            networks.OrderDismantle(link);
            MessageLog.Post(wasBuilt
                ? $"Zlecono rozbiórkę: {names} – załoga zwinie połączenie (zwrot {Mathf.RoundToInt(link.Definition.RefundOnRemove * 100f)}%)."
                : $"Anulowano: {names} (pełny zwrot).", 4f);
            Refresh();
        }

        /// <summary>Np. „produkcja ×1,3 · awarie −25%”.</summary>
        private string DescribeEffects(ModuleRuntime target, ModuleLevel nextLevel)
        {
            ModuleLevel current = target.LevelData;
            var parts = new List<string>();
            if (!Mathf.Approximately(nextLevel.Production, current.Production)) parts.Add($"produkcja ×{TextFormat.Number(nextLevel.Production)}");
            if (!Mathf.Approximately(nextLevel.Storage, current.Storage)) parts.Add($"magazyn ×{TextFormat.Number(nextLevel.Storage)}");
            ModuleDefinition def = target.Definition;
            if (def.BedsPerFloor > 0)
            {
                int floors = Mathf.Clamp(target.Level + 1, 1, def.MaxFloors);
                parts.Add($"{floors} pięter po {def.BedsPerFloor} os. ({floors * def.BedsPerFloor} miejsc)");
            }
            else if (nextLevel.extraBeds != current.extraBeds) parts.Add($"łóżka: {def.QuartersCapacity + nextLevel.extraBeds}");
            if (def.NeedsStaff && nextLevel.extraWorkers != current.extraWorkers)
                parts.Add($"obsada do {def.MaxWorkers + nextLevel.extraWorkers} os.{(def.IsResearchCenter ? " (kolejne piętro)" : "")}");
            if (def.PatientBeds > 0) parts.Add($"łóżka dla chorych: {def.PatientBeds + target.Level * def.PatientBedsPerLevel}");
            if (def.Prefab != null && def.Prefab.GetComponent<Cemetery>() != null)
                parts.Add($"miejsca: {Cemetery.GravesPerLevel * (target.Level + 1)} ({(target.Level + 1 == 2 ? "kolumbarium" : "pawilon pamięci")})");
            if (!Mathf.Approximately(nextLevel.Activity, current.Activity)) parts.Add($"czynności ×{TextFormat.Number(nextLevel.Activity)} szybciej");
            if (!Mathf.Approximately(nextLevel.Effect, current.Effect))
            {
                float e = nextLevel.Effect;
                if (def.MoraleAuraPerSol > 0f) parts.Add($"morale kolonii +{TextFormat.Number(def.MoraleAuraPerSol * e)}/sol");
                if (def.RestBonus > 0f) parts.Add($"odpoczynek załogi +{Mathf.RoundToInt(def.RestBonus * e * 100f)}%");
                if (def.HealingBonus > 0f && def.PatientBeds <= 0) parts.Add($"leczenie +{Mathf.RoundToInt(def.HealingBonus * e * 100f)}%");
                if (def.PatientBeds > 0) parts.Add($"leczenie w łóżku ×{TextFormat.Number(e)}");
                if (def.ChildGrowthBonus > 0f) parts.Add($"dzieci dorastają +{Mathf.RoundToInt(def.ChildGrowthBonus * e * 100f)}% szybciej");
                if (def.StormWarningBonusSols > 0f) parts.Add($"prognoza {TextFormat.Number(def.StormWarningBonusSols * e)} sola wcześniej");
                if (def.StormShortenSols > 0f) parts.Add($"burza krótsza o {TextFormat.Number(def.StormShortenSols * e)} sola");
            }

            if (nextLevel.extraVehicles != current.extraVehicles)
            {
                int extra = nextLevel.extraVehicles;
                if (def.RoverCapacity > 0) parts.Add($"łaziki: {def.RoverCapacity + extra}");
                if (def.RobotCapacity > 0) parts.Add($"roboty: {def.RobotCapacity + extra}");
                if (def.TransportCapacity > 0) parts.Add($"łaziki transportowe: {def.TransportCapacity + extra}");
            }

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
