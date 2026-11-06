using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Crew
{
    /// <summary>
    /// Załoga: tworzy astronautów przy rakiecie, prowadzi tablicę wolnych zadań
    /// (place budowy, szklarnie bez opieki), liczy zużycie zasobów przez ludzi,
    /// wpływ braków na zdrowie i morale oraz pamięta, kto jest zaznaczony.
    ///
    /// DefaultExecutionOrder(10): Start po rakiecie (potrzebujemy jej pól na siatce).
    /// </summary>
    [DefaultExecutionOrder(10)]
    public class CrewManager : MonoBehaviour
    {
        [SerializeField] private CrewSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private Rocket rocket;
        [SerializeField] private BuildGrid grid;
        [Tooltip("Materiał znacznika zaznaczenia (półprzezroczysty)")]
        [SerializeField] private Material markerMaterial;
        [Tooltip("Rodzic obiektów astronautów (porządek w Hierarchy)")]
        [SerializeField] private Transform crewParent;

        public event Action SelectionChanged;
        /// <summary>Np. śmierć astronauty – do pokazania graczowi.</summary>
        public event Action<string> Announcement;
        /// <summary>Gracz kliknął segment bazy – pokaż panel „Co robi załoga”.</summary>
        public event Action BasePanelRequested;
        /// <summary>Gracz kliknął budynek – pokaż panel budynku (poziom, ulepszenie).</summary>
        public event Action<ModuleRuntime> BuildingPanelRequested;

        public CrewSettings Settings => settings;
        public SolClock Clock => clock;
        public BuildGrid Grid => grid;
        public IReadOnlyList<Astronaut> Members => members;
        public Astronaut Selected { get; private set; }

        /// <summary>
        /// Zakaz wyjść na zewnątrz (burza piaskowa). Załoga robi wtedy tylko prace w środku
        /// albo czeka w kwaterach. Ustawia to system zdarzeń.
        /// </summary>
        public bool OutdoorBanned { get; set; }

        private readonly List<Astronaut> members = new List<Astronaut>();
        private readonly Dictionary<Astronaut, int> consumptionFlows = new Dictionary<Astronaut, int>();
        private readonly List<CrewTask> board = new List<CrewTask>();
        private readonly Dictionary<ConstructionSite, BuildTask> buildTasks = new Dictionary<ConstructionSite, BuildTask>();
        private readonly Dictionary<ModuleRuntime, TendTask> tendTasks = new Dictionary<ModuleRuntime, TendTask>();
        private readonly Dictionary<SupplyCapsule, UnloadTask> unloadTasks = new Dictionary<SupplyCapsule, UnloadTask>();
        private readonly Dictionary<ModuleRuntime, RepairTask> repairTasks = new Dictionary<ModuleRuntime, RepairTask>();
        private readonly Dictionary<ModuleRuntime, RepairTask> cleanTasks = new Dictionary<ModuleRuntime, RepairTask>();
        private readonly Dictionary<ModuleRuntime, UpgradeTask> upgradeTasks = new Dictionary<ModuleRuntime, UpgradeTask>();

        private void Start()
        {
            // Gdy gra zaczyna się od lądowania, rakieta jest jeszcze ukryta – załogę wypuści LandingSequence.
            if (rocket.gameObject.activeInHierarchy) SpawnCrew();
        }

        private void Update()
        {
            if (members.Count == 0) return;
            RefreshBoard();
        }

        // ---------- Załoga ----------

        /// <summary>Tworzy załogę przy rakiecie (po wylądowaniu). Woła się raz.</summary>
        public void SpawnCrew()
        {
            if (members.Count > 0) return;
            RectInt footprint = rocket.Footprint;
            // Astronauci zaczynają przy narożnikach rakiety (porty są na środkach boków).
            Vector2Int[] corners =
            {
                new Vector2Int(footprint.xMin - 1, footprint.yMin - 1),
                new Vector2Int(footprint.xMax, footprint.yMin - 1),
                new Vector2Int(footprint.xMax, footprint.yMax),
                new Vector2Int(footprint.xMin - 1, footprint.yMax)
            };

            for (int i = 0; i < settings.Roster.Count; i++)
            {
                CrewSettings.CrewMember member = settings.Roster[i];
                Vector2Int cell = corners[i % corners.Length];
                AddMember(member, grid.AreaCenter(new RectInt(cell, Vector2Int.one)));
            }
        }

        /// <summary>Nowy członek załogi (np. przylot z dostawą) w podanym miejscu.</summary>
        public Astronaut AddMember(CrewSettings.CrewMember member, Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) position = hit.position;

            GameObject go = Instantiate(settings.AstronautPrefab, position, Quaternion.identity, crewParent);
            var astronaut = go.GetComponent<Astronaut>();
            astronaut.Init(this, member.name, member.specialization, settings.StartMorale, markerMaterial);
            members.Add(astronaut);

            // Każdy żywy astronauta oddycha, pije i je.
            consumptionFlows[astronaut] = resources.AddFlow(member.name, null, settings.ConsumptionPerPerson, null);
            return astronaut;
        }

        /// <summary>Jednorazowy spadek morale całej załogi (np. katastrofa statku), łagodzony przez lekarza.</summary>
        public void MoraleShock(float amount)
        {
            float multiplier = GetMoraleLossMultiplier();
            foreach (Astronaut a in members)
            {
                if (!a.IsDead) a.ChangeMorale(-amount * multiplier);
            }
        }

        /// <summary>Ile łóżek jest w bazie poza rakietą (sprawne sypialnie).</summary>
        public int GetBedCount()
        {
            int beds = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.IsBroken || module.GetComponent<Rocket>() != null) continue;
                beds += module.QuartersCapacity;
            }

            return beds;
        }

        public void Select(Astronaut astronaut)
        {
            if (astronaut != null && astronaut.IsDead) astronaut = null;
            if (Selected == astronaut) return;
            if (Selected != null) Selected.SetSelected(false);
            Selected = astronaut;
            if (Selected != null) Selected.SetSelected(true);
            SelectionChanged?.Invoke();
        }

        internal void OnAstronautDied(Astronaut astronaut)
        {
            if (consumptionFlows.TryGetValue(astronaut, out int flow))
            {
                resources.RemoveFlow(flow);
                consumptionFlows.Remove(astronaut);
            }

            foreach (Astronaut other in members)
            {
                if (!other.IsDead) other.ChangeMorale(-settings.MoraleLossOnDeath * GetMoraleLossMultiplier());
            }

            if (Selected == astronaut) Select(null);
            string message = $"{astronaut.DisplayName} nie żyje.";
            Announcement?.Invoke(message);
            MessageLog.Post(message, 10f);
        }

        public void RequestBasePanel() => BasePanelRequested?.Invoke();
        public void RequestBuildingPanel(ModuleRuntime module) => BuildingPanelRequested?.Invoke(module);

        // ---------- Ładunek z kapsuł ----------

        public float DeliverHours => settings.DeliverHours;

        /// <summary>Miejsce, gdzie składa się paczki: przy rakiecie (magazyn).</summary>
        public Vector3 GetStoragePoint(Vector3 from) => grid.GetApproachPoint(rocket.Footprint, from);

        public CrewTask CreateDeliverTask(Astronaut astronaut) => new DeliverTask(this, astronaut);

        /// <summary>Zawartość paczki trafia do magazynu.</summary>
        public void Deliver(CargoPackage package)
        {
            if (package == null) return;
            foreach (ResourceAmount item in package.Items) resources.Add(item.Resource, item.Amount);
        }

        public CrewTask GetUnloadTask(SupplyCapsule capsule)
        {
            if (!unloadTasks.TryGetValue(capsule, out UnloadTask task))
            {
                task = new UnloadTask(capsule, grid);
                unloadTasks[capsule] = task;
                board.Add(task);
            }

            return task;
        }

        // ---------- Tablica zadań ----------

        /// <summary>Dodaje zadania dla nowych placów budowy i szklarni bez opieki, usuwa zakończone.</summary>
        private void RefreshBoard()
        {
            foreach (ConstructionSite site in ConstructionSite.Active)
            {
                if (!buildTasks.ContainsKey(site))
                {
                    var task = new BuildTask(site, grid);
                    buildTasks[site] = task;
                    board.Add(task);
                }
            }

            foreach (SupplyCapsule capsule in SupplyCapsule.Active)
            {
                if (!unloadTasks.ContainsKey(capsule)) GetUnloadTask(capsule);
            }

            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.IsBroken && !repairTasks.ContainsKey(module)) GetRepairTask(module, false);
                if (module.Dust > 0f && !cleanTasks.ContainsKey(module)) GetRepairTask(module, true);
                if (module.IsUpgrading && !upgradeTasks.ContainsKey(module)) GetUpgradeTask(module);

                if (module.WantsCare && !tendTasks.ContainsKey(module))
                {
                    var task = new TendTask(module, grid);
                    tendTasks[module] = task;
                    board.Add(task);
                }
            }

            for (int i = board.Count - 1; i >= 0; i--)
            {
                CrewTask task = board[i];
                if (task.IsValid && !task.IsComplete) continue;

                board.RemoveAt(i);
                if (task is BuildTask build && build.Site != null) buildTasks.Remove(build.Site);
                if (task is TendTask tend && tend.Module != null) tendTasks.Remove(tend.Module);
                if (task is UpgradeTask upgrade && upgrade.Module != null) upgradeTasks.Remove(upgrade.Module);
                if (task is UnloadTask unload && unload.Capsule != null) unloadTasks.Remove(unload.Capsule);
                if (task is RepairTask repair && repair.Module != null)
                {
                    if (repair.IsCleaning) cleanTasks.Remove(repair.Module);
                    else repairTasks.Remove(repair.Module);
                }
                CleanupDestroyedKeys();
            }
        }

        private void CleanupDestroyedKeys()
        {
            // Plac budowy znika po ukończeniu (komponent jest niszczony) – usuwamy martwe klucze.
            var dead = new List<ConstructionSite>();
            foreach (ConstructionSite site in buildTasks.Keys) if (site == null) dead.Add(site);
            foreach (ConstructionSite site in dead) buildTasks.Remove(site);
        }

        /// <summary>Najlepsze wolne zadanie dla astronauty: ważność + bonus specjalizacji − odległość.</summary>
        public CrewTask FindTaskFor(Astronaut astronaut)
        {
            // Bez pracy astronauta siedzi w bazie i robi coś dla siebie (śpi, je, ogląda TV...).
            CrewTask best = FindBoardTaskFor(astronaut);
            return best ?? CreateIdleActivity(astronaut);
        }

        /// <summary>Najlepsze zadanie z tablicy (bez odpoczynku) albo null, gdy nic nie ma.</summary>
        public CrewTask FindBoardTaskFor(Astronaut astronaut)
        {
            CrewTask best = null;
            float bestScore = float.MinValue;
            foreach (CrewTask task in board)
            {
                if (task.IsFull || !task.IsValid || task.IsComplete) continue;
                if (OutdoorBanned && task.IsOutdoor) continue;

                float distance = Vector3.Distance(astronaut.transform.position, task.GetWorkPosition(astronaut.transform.position));
                float bonus = astronaut.Specialization != null ? astronaut.Specialization.GetMultiplier(task.Type) : 1f;
                // Każdy, kto już przy tym pracuje, obniża atrakcyjność – najpierw zajmujemy wolne zadania.
                float score = task.BasePriority + (bonus - 1f) * 100f - distance * 0.5f - task.Workers.Count * 20f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = task;
                }
            }

            return best;
        }

        /// <summary>Zadanie budowy dla placu (to samo, które jest na tablicy, żeby dwie osoby go nie dublowały).</summary>
        public CrewTask GetBuildTask(ConstructionSite site)
        {
            if (!buildTasks.TryGetValue(site, out BuildTask task))
            {
                task = new BuildTask(site, grid);
                buildTasks[site] = task;
                board.Add(task);
            }

            return task;
        }

        public CrewTask GetUpgradeTask(ModuleRuntime module)
        {
            if (!upgradeTasks.TryGetValue(module, out UpgradeTask task))
            {
                task = new UpgradeTask(module, grid);
                upgradeTasks[module] = task;
                board.Add(task);
            }

            return task;
        }

        public CrewTask GetTendTask(ModuleRuntime module)
        {
            if (!tendTasks.TryGetValue(module, out TendTask task))
            {
                task = new TendTask(module, grid);
                tendTasks[module] = task;
                board.Add(task);
            }

            return task;
        }

        /// <summary>Zadanie naprawy (cleaning = false) albo czyszczenia paneli (cleaning = true).</summary>
        public CrewTask GetRepairTask(ModuleRuntime module, bool cleaning)
        {
            Dictionary<ModuleRuntime, RepairTask> tasks = cleaning ? cleanTasks : repairTasks;
            if (!tasks.TryGetValue(module, out RepairTask task))
            {
                task = new RepairTask(module, grid, cleaning, this);
                tasks[module] = task;
                board.Add(task);
            }

            return task;
        }

        // ---------- Czynności w bazie ----------

        /// <summary>Sen (np. rozkaz gracza na sypialnię albo zmęczenie).</summary>
        public CrewTask CreateRestTask(Astronaut astronaut, ModuleRuntime preferred = null) =>
            CreateActivity(astronaut, NeedType.Sleep, preferred);

        /// <summary>Czynność „z nudów”: zaspokaja najniższą potrzebę.</summary>
        public ActivityTask CreateIdleActivity(Astronaut astronaut)
        {
            // Próbujemy potrzeby od najniższej – jeśli dla jednej nie ma miejsca, bierzemy kolejną.
            var needs = new List<NeedType>(Astronaut.AllNeeds);
            needs.Sort((x, y) => astronaut.GetNeed(x).CompareTo(astronaut.GetNeed(y)));
            foreach (NeedType need in needs)
            {
                ActivityTask task = CreateActivity(astronaut, need);
                if (task != null) return task;
            }

            return null;
        }

        /// <summary>
        /// Najlepsze miejsce w bazie na daną potrzebę: jakość czynności, mniej osób w środku, bliżej.
        /// Segmenty muszą działać (prąd, bez awarii); rakieta zawsze – ma własne zasilanie.
        /// W sypialni śpi najwyżej tyle osób, ile ma łóżek.
        /// </summary>
        public ActivityTask CreateActivity(Astronaut astronaut, NeedType need, ModuleRuntime preferred = null)
        {
            ModuleRuntime bestPlace = null;
            ActivityOffer bestOffer = default;
            float bestScore = float.MinValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (!TryGetOffer(module, need, out ActivityOffer offer)) continue;
                if (!CanUse(module, astronaut, need)) continue;

                float distance = Vector3.Distance(astronaut.transform.position, module.transform.position);
                float score = offer.Quality * 100f - CountUsers(module, astronaut) * 15f - distance * 0.3f;
                if (module == preferred) score += 1000f;
                if (score > bestScore)
                {
                    bestScore = score;
                    bestPlace = module;
                    bestOffer = offer;
                }
            }

            return bestPlace != null ? new ActivityTask(bestPlace, bestOffer, grid, astronaut, this) : null;
        }

        private static bool TryGetOffer(ModuleRuntime module, NeedType need, out ActivityOffer offer)
        {
            offer = default;
            if (module == null || module.Definition == null) return false;
            foreach (ActivityOffer candidate in module.Definition.Activities)
            {
                if (candidate.activity == null || candidate.activity.Need != need) continue;
                offer = candidate;
                return true;
            }

            return false;
        }

        private bool CanUse(ModuleRuntime module, Astronaut astronaut, NeedType need)
        {
            bool isRocket = module.GetComponent<Rocket>() != null;
            if (!isRocket && !module.IsOperational) return false;

            int capacity = module.QuartersCapacity;
            if (need == NeedType.Sleep && capacity > 0 && !isRocket)
            {
                int sleepers = 0;
                foreach (Astronaut other in members)
                {
                    if (other == astronaut || other.IsDead) continue;
                    ActivityTask activity = other.CurrentActivity;
                    if (activity != null && activity.Place == module && activity.Need == NeedType.Sleep) sleepers++;
                }

                if (sleepers >= capacity) return false;
            }

            return true;
        }

        /// <summary>
        /// Najbliższe wejście do bazy (rakieta + segmenty dokowane są połączone w jedną całość).
        /// Gdy baza nie ma jeszcze segmentów – wejście przy wskazanym miejscu.
        /// </summary>
        public Vector3 GetBaseEntrance(Vector3 from, ModuleRuntime fallback)
        {
            Vector3 best = grid.GetApproachPoint(fallback.Area, from);
            float bestDistance = Vector3.Distance(from, best);
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == fallback || !module.IsBaseSegment) continue;
                Vector3 point = grid.GetApproachPoint(module.Area, from);
                float distance = Vector3.Distance(from, point);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = point;
                }
            }

            return best;
        }

        /// <summary>Ile osób (poza tą) jest teraz w segmencie.</summary>
        public int CountUsers(ModuleRuntime module, Astronaut except = null)
        {
            int count = 0;
            foreach (Astronaut other in members)
            {
                if (other == except || other.IsDead) continue;
                if (other.CurrentActivity != null && other.CurrentActivity.Place == module) count++;
            }

            return count;
        }

        public CrewTask CreateMoveTask(Vector3 destination) => new MoveTask(destination);

        // ---------- Kwatery, zdrowie, morale ----------

        public int AliveCount
        {
            get
            {
                int count = 0;
                foreach (Astronaut a in members) if (!a.IsDead) count++;
                return count;
            }
        }

        /// <summary>Utrata zdrowia na godzinę z powodu braków (0, gdy niczego nie brakuje).</summary>
        public float GetHealthLossPerHour()
        {
            float loss = 0f;
            foreach (CrewSettings.ShortageEffect shortage in settings.Shortages)
            {
                if (IsShortage(shortage.resource)) loss += shortage.healthLossPerHour;
            }

            return loss;
        }

        /// <summary>
        /// Zmiana morale na sol: gdzie śpi (ciasna rakieta / sypialnia) + braki zasobów
        /// + potrzeby (niezaspokojone obniżają, wszystkie zaspokojone podnoszą); spadki łagodzi lekarz.
        /// </summary>
        public float GetMoraleChangePerSol(Astronaut astronaut)
        {
            float change = 0f;
            ModuleRuntime sleepPlace = astronaut.LastSleepPlace != null ? astronaut.LastSleepPlace : rocket.GetComponent<ModuleRuntime>();
            if (sleepPlace != null) change += sleepPlace.Definition.QuartersMoralePerSol;

            bool allMet = true;
            foreach (NeedType need in Astronaut.AllNeeds)
            {
                float value = astronaut.GetNeed(need);
                if (value < 30f) change -= settings.UnmetNeedMoralePerSol;
                if (value < 60f) allMet = false;
            }

            if (allMet) change += settings.MetNeedsMoralePerSol;

            foreach (CrewSettings.ShortageEffect shortage in settings.Shortages)
            {
                if (IsShortage(shortage.resource)) change -= shortage.moraleLossPerSol;
            }

            return change < 0f ? change * GetMoraleLossMultiplier() : change;
        }

        public float GetHealingMultiplier()
        {
            float multiplier = 1f;
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a.Specialization != null) multiplier = Mathf.Max(multiplier, a.Specialization.CrewHealingMultiplier);
            }

            return multiplier;
        }

        public float GetMoraleLossMultiplier()
        {
            float multiplier = 1f;
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a.Specialization != null) multiplier = Mathf.Min(multiplier, a.Specialization.CrewMoraleLossMultiplier);
            }

            return multiplier;
        }

        // ---------- Części zamienne ----------

        /// <summary>Czy w magazynie są części na naprawę (albo części w ogóle nie są potrzebne).</summary>
        public bool HasSpareParts => settings.SpareParts == null || resources.GetAmount(settings.SpareParts) >= settings.SparePartsPerRepair;

        /// <summary>Szybkość naprawy: z częściami normalnie, bez nich – prowizorka, dużo wolniej.</summary>
        public float RepairSpeedMultiplier => HasSpareParts ? 1f : settings.RepairWithoutPartsSpeed;

        /// <summary>Zużywa części po zakończonej naprawie (jeśli są).</summary>
        public void UseSpareParts()
        {
            if (settings.SpareParts == null || !HasSpareParts) return;
            resources.TrySpend(new[] { new ResourceAmount(settings.SpareParts, settings.SparePartsPerRepair) });
        }

        public bool IsShortage(ResourceDefinition resource) => resource != null && resources.GetAmount(resource) <= 0.001f;
    }
}
