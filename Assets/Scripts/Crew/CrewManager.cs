using MarsColony.Audio;
using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.Networks;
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
    public partial class CrewManager : MonoBehaviour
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
        [Tooltip("Łaziki transportowe – podwożą astronautów na dalekie budowy (może być puste)")]
        [SerializeField] private MarsColony.Vehicles.TransportManager transport;

        /// <summary>Dodatkowe źródła morale na sol od innych systemów (fabuła, kopuły, hotel…).</summary>
        public static readonly List<Func<Astronaut, float>> ExtraMoraleSources = new List<Func<Astronaut, float>>();

        /// <summary>Zadania od innych systemów (np. gaszenie pożaru) – trafiają na tablicę załogi, dopóki są ważne.</summary>
        public static readonly List<Func<IEnumerable<CrewTask>>> ExternalTaskSources = new List<Func<IEnumerable<CrewTask>>>();
        private readonly HashSet<CrewTask> externalTasks = new HashSet<CrewTask>();

        public event Action SelectionChanged;
        /// <summary>Np. śmierć astronauty – do pokazania graczowi.</summary>
        public event Action<string> Announcement;
        /// <summary>Gracz kliknął rakietę – pokaż panel „Co robi załoga”.</summary>
        public event Action BasePanelRequested;
        /// <summary>Gracz kliknął budynek – pokaż panel budynku (poziom, ulepszenie).</summary>
        public event Action<ModuleRuntime> BuildingPanelRequested;
        /// <summary>Zmienił się przydział obsługi (kto pracuje w szklarni, warsztacie...).</summary>
        public event Action WorkplacesChanged;

        public CrewSettings Settings => settings;
        public SolClock Clock => clock;
        public BuildGrid Grid => grid;
        public IReadOnlyList<Astronaut> Members => members;
        /// <summary>Tablica wolnych zadań (budowy, naprawy...) – z niej biorą pracę też roboty.</summary>
        public IReadOnlyList<CrewTask> Board => board;
        /// <summary>Pierwszy z zaznaczonych (panele, skróty testowe) – null, gdy nikt nie jest zaznaczony.</summary>
        public Astronaut Selected => selection.Count > 0 ? selection[0] : null;
        /// <summary>Wszyscy zaznaczeni (ramka, Shift+klik) – rozkaz dostaje cała grupa.</summary>
        public IReadOnlyList<Astronaut> SelectedAll => selection;
        public bool IsSelected(Astronaut astronaut) => astronaut != null && selection.Contains(astronaut);
        /// <summary>Materiał znaczników (zaznaczenie, cel rozkazu).</summary>
        public Material MarkerMaterial => markerMaterial;
        private readonly List<Astronaut> selection = new List<Astronaut>();
        /// <summary>Łaziki transportowe (null, gdy ich nie ma na scenie).</summary>
        public MarsColony.Vehicles.TransportManager Transport => transport;

        /// <summary>
        /// Zakaz wyjść na zewnątrz (burza piaskowa). Załoga robi wtedy tylko prace w środku
        /// albo czeka w kwaterach. Ustawia to system zdarzeń.
        /// </summary>
        public bool OutdoorBanned { get; set; }

        /// <summary>Front burzy nadciąga (kilka godzin przed nią) – załoga już chowa się do schronień. Ustawia system zdarzeń.</summary>
        public bool StormApproaching { get; set; }

        /// <summary>Trzeba się schronić: trwa burza albo właśnie nadciąga. Prace na zewnątrz wstrzymane.</summary>
        public bool MustTakeShelter => OutdoorBanned || StormApproaching || shelterReasons.Count > 0;

        /// <summary>Inne powody schronienia (burza słoneczna, ostrzeżenie przed trzęsieniem) – ustawiają je inne systemy.</summary>
        private readonly HashSet<string> shelterReasons = new HashSet<string>();

        public void SetShelter(string reason, bool active)
        {
            if (active) shelterReasons.Add(reason);
            else shelterReasons.Remove(reason);
        }

        /// <summary>Trwa cyklon (groźniejszy dla osób na zewnątrz niż zwykła burza). Ustawia system zdarzeń.</summary>
        public bool CycloneActive { get; set; }

        private readonly List<Astronaut> members = new List<Astronaut>();
        private readonly Dictionary<Astronaut, int> consumptionFlows = new Dictionary<Astronaut, int>();
        private readonly List<CrewTask> board = new List<CrewTask>();
        private readonly Dictionary<ConstructionSite, BuildTask> buildTasks = new Dictionary<ConstructionSite, BuildTask>();
        private readonly Dictionary<ModuleRuntime, TendTask> tendTasks = new Dictionary<ModuleRuntime, TendTask>();
        private readonly Dictionary<SupplyCapsule, UnloadTask> unloadTasks = new Dictionary<SupplyCapsule, UnloadTask>();
        private readonly Dictionary<ModuleRuntime, RepairTask> repairTasks = new Dictionary<ModuleRuntime, RepairTask>();
        private readonly Dictionary<ModuleRuntime, RepairTask> cleanTasks = new Dictionary<ModuleRuntime, RepairTask>();
        private readonly Dictionary<ModuleRuntime, UpgradeTask> upgradeTasks = new Dictionary<ModuleRuntime, UpgradeTask>();
        private readonly Dictionary<NetworkLink, LinkBuildTask> linkTasks = new Dictionary<NetworkLink, LinkBuildTask>();
        private readonly Dictionary<Salvageable, SalvageTask> salvageTasks = new Dictionary<Salvageable, SalvageTask>();
        private readonly Dictionary<NetworkLink, LinkDismantleTask> dismantleTasks = new Dictionary<NetworkLink, LinkDismantleTask>();
        /// <summary>Praca w budynkach z obsługą – poza tablicą, biorą ją tylko przydzielone osoby.</summary>
        private readonly Dictionary<ModuleRuntime, StaffTask> staffTasks = new Dictionary<ModuleRuntime, StaffTask>();

        /// <summary>Kara w wyborze zadania za każdą osobę, która już przy nim pracuje (najpierw wolne zadania).</summary>
        private const float BusyTaskPenalty = 60f;

        /// <summary>Ile osób najwyżej bierze jedno zadanie samodzielnie (gracz może wysłać więcej).</summary>
        private int AutoWorkerLimit => AliveCount <= 4 ? 2 : 3;

        private void OnEnable() => SupplyCapsule.Emptied += OnCapsuleEmptied;
        private void OnDisable() => SupplyCapsule.Emptied -= OnCapsuleEmptied;

        /// <summary>Pustą kapsułę można rozebrać na materiały.</summary>
        private void OnCapsuleEmptied(SupplyCapsule capsule)
        {
            var salvage = capsule.gameObject.AddComponent<Salvageable>();
            salvage.Init($"Pusta: {capsule.Definition.DisplayName}", capsule.Area, new[] { capsule.Area }, grid, resources,
                capsule.Definition.SalvageYield, capsule.Definition.SalvageHours, false);
        }

        private void Start()
        {
            // Gdy gra zaczyna się od lądowania, rakieta jest jeszcze ukryta – załogę wypuści LandingSequence.
            // Przy wczytaniu zapisu załogę odtwarza SaveManager.
            if (rocket.gameObject.activeInHierarchy && !SaveSystem.GameSession.IsLoadingSave) SpawnCrew();
        }

        private void Update()
        {
            modules.Population = AliveCount;
            modules.ChildrenBorn = childCounter;
            if (members.Count == 0) return;
            UpdateActivityCapacity();
            RefreshBoard();
            UpdateHealth();
            UpdateChildren();
            TryBirth();
        }

        // ---------- Narodziny i dzieci ----------

        private int childCounter;

        /// <summary>Licznik imion dzieci (zapis gry).</summary>
        public int ChildCounter
        {
            get => childCounter;
            set => childCounter = Mathf.Max(0, value);
        }

        /// <summary>Numer bieżącego okresu narodzin (pół roku) i ile dzieci urodziło się w nim – zapis gry.</summary>
        private int birthPeriod = -1;
        private int birthsInPeriod;

        public int BirthPeriod => birthPeriod;
        public int BirthsInPeriod => birthsInPeriod;

        public void RestoreBirths(int period, int births)
        {
            birthPeriod = period;
            birthsInPeriod = Mathf.Max(0, births);
        }

        /// <summary>Ile dzieci może się urodzić w okresie: 1 na każde {PeoplePerBirth} mieszkańców (10 → 1, 20 → 2...).</summary>
        public int BirthQuota => AliveCount / settings.PeoplePerBirth;

        /// <summary>Przełącza licznik na bieżący okres (co pół roku liczymy od nowa).</summary>
        private void UpdateBirthPeriod()
        {
            int period = Mathf.FloorToInt((float)(clock.TotalSols / settings.BirthPeriodSols));
            if (period == birthPeriod) return;
            birthPeriod = period;
            birthsInPeriod = 0;
        }

        /// <summary>
        /// Narodziny: w każdym okresie (pół roku) rodzi się 1 dziecko na każde {PeoplePerBirth} mieszkańców,
        /// w losowym momencie okresu – ale tylko, gdy średnie morale jest dość wysokie i niczego nie brakuje
        /// (jedzenie, woda, tlen). Szansa rośnie pod koniec okresu, więc limit zwykle się wypełnia.
        /// </summary>
        private void TryBirth()
        {
            float sols = clock.DeltaSols;
            if (sols <= 0f) return;
            UpdateBirthPeriod();
            int remaining = BirthQuota - birthsInPeriod;
            if (remaining <= 0) return;
            float periodEnd = (birthPeriod + 1) * settings.BirthPeriodSols;
            // Pozostałe narodziny rozkładamy na resztę okresu (min. 5 soli, żeby nie było „wysypu” na samym końcu).
            float solsLeft = Mathf.Max(5f, periodEnd - (float)clock.TotalSols);
            if (UnityEngine.Random.value >= remaining * sols / solsLeft) return;
            if (AverageMorale < settings.BirthMinMorale) return;
            foreach (CrewSettings.ShortageEffect shortage in settings.Shortages)
            {
                if (IsShortage(shortage.resource)) return;
            }

            SpawnChild();
        }

        /// <summary>Do testów i zdarzeń: nowe dziecko przy rakiecie.</summary>
        public Astronaut SpawnChild()
        {
            string name = PickChildName();
            Vector3 position = grid.GetApproachPoint(rocket.Footprint, rocket.transform.position + Vector3.back * 10f);
            Astronaut child = AddMember(new CrewSettings.CrewMember { name = name }, position, true);
            UpdateBirthPeriod();
            birthsInPeriod++;

            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a != child) a.ChangeMorale(settings.BirthMoraleBoost);
            }

            GameSounds.Play(GameSound.Complete);
            string message = $"Narodziny! Na Marsie przyszło na świat dziecko: {name}. Kolonia liczy {AliveCount} osób.";
            Announcement?.Invoke(message);
            MessageLog.Post(message, 10f, true);
            return child;
        }

        private string PickChildName()
        {
            IReadOnlyList<string> names = settings.ChildNames;
            string name = names.Count > 0 ? names[UnityEngine.Random.Range(0, names.Count)] : "Dziecko";
            childCounter++;
            // Imię już zajęte – dodajemy numer (np. „Ada 2”).
            foreach (Astronaut a in members)
            {
                if (a.DisplayName == name) return $"{name} {childCounter + 1}";
            }

            return name;
        }

        /// <summary>Do testów: wszystkie dzieci starsze o podaną liczbę soli.</summary>
        public void AgeChildren(float sols) => UpdateChildren(sols);

        /// <summary>Dzieci dorastają (szkoła przyspiesza); dorosłe dostaje specjalizację i pełną rację.</summary>
        private void UpdateChildren() => UpdateChildren(clock.DeltaSols * (1f + modules.GetChildGrowthBonus()));

        private void UpdateChildren(float sols)
        {
            if (sols <= 0f) return;
            foreach (Astronaut a in members)
            {
                if (!a.IsChild || !a.Grow(sols)) continue;

                // Zawód wybrany w szkole, a jak nikt nie wybrał – losowy.
                SpecializationDefinition specialization = a.PlannedSpecialization != null ? a.PlannedSpecialization : RandomSpecialization();
                a.GrowUp(specialization);
                SetConsumption(a, false);
                GameSounds.Play(GameSound.Notify);
                string spec = specialization != null ? $" jako {specialization.DisplayName}" : "";
                MessageLog.Post($"{a.DisplayName} dorasta i dołącza do pracy{spec}.", 8f);
            }
        }

        /// <summary>Zawody do wyboru dla dzieci (w szkole): te, które ma załoga startowa.</summary>
        public List<SpecializationDefinition> ChildSpecializationOptions()
        {
            var options = new List<SpecializationDefinition>();
            foreach (CrewSettings.CrewMember member in settings.Roster)
            {
                if (member.specialization != null && !options.Contains(member.specialization)) options.Add(member.specialization);
            }

            return options;
        }

        /// <summary>Losowa specjalizacja spośród tych, które ma załoga startowa.</summary>
        private SpecializationDefinition RandomSpecialization()
        {
            List<SpecializationDefinition> options = ChildSpecializationOptions();
            return options.Count > 0 ? options[UnityEngine.Random.Range(0, options.Count)] : null;
        }

        /// <summary>Zużycie zasobów osoby (dorosły pełna racja, dziecko część) i to, co wytwarza (ProductionPerPerson – teraz puste).</summary>
        private void SetConsumption(Astronaut astronaut, bool child)
        {
            if (consumptionFlows.TryGetValue(astronaut, out int old)) resources.RemoveFlow(old);
            var consumption = new List<ResourceAmount>();
            float factor = child ? settings.ChildConsumptionFactor : 1f;
            foreach (ResourceAmount amount in settings.ConsumptionPerPerson)
            {
                consumption.Add(new ResourceAmount(amount.Resource, amount.Amount * factor));
            }

            var production = new List<ResourceAmount>();
            foreach (ResourceAmount amount in settings.ProductionPerPerson)
            {
                production.Add(new ResourceAmount(amount.Resource, amount.Amount * factor));
            }

            consumptionFlows[astronaut] = resources.AddFlow(astronaut.DisplayName, production, consumption, null);
        }

        public float AverageMorale
        {
            get
            {
                float sum = 0f;
                int count = 0;
                foreach (Astronaut a in members)
                {
                    if (a.IsDead) continue;
                    sum += a.Morale;
                    count++;
                }

                return count > 0 ? sum / count : 0f;
            }
        }

        public int ChildCount
        {
            get
            {
                int count = 0;
                foreach (Astronaut a in members) if (!a.IsDead && a.IsChild) count++;
                return count;
            }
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
        public Astronaut AddMember(CrewSettings.CrewMember member, Vector3 position, bool child = false)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 4f, NavMesh.AllAreas)) position = hit.position;

            GameObject go = Instantiate(settings.AstronautPrefab, position, Quaternion.identity, crewParent);
            var astronaut = go.GetComponent<Astronaut>();
            astronaut.Init(this, member.name, member.specialization, settings.StartMorale, markerMaterial);
            if (child) astronaut.MakeChild(settings.ChildScale);
            members.Add(astronaut);

            // Każdy żywy człowiek oddycha, pije i je (dziecko mniej).
            SetConsumption(astronaut, child);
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

        /// <summary>Zaznacza jedną osobę (null = odznacza wszystkich).</summary>
        public void Select(Astronaut astronaut)
        {
            if (astronaut != null && astronaut.IsDead) astronaut = null;
            if (selection.Count == (astronaut != null ? 1 : 0) && (astronaut == null || selection[0] == astronaut)) return;
            SetSelection(astronaut != null ? new[] { astronaut } : System.Array.Empty<Astronaut>());
        }

        /// <summary>Zaznacza grupę (np. ramką). Zmarli są pomijani.</summary>
        public void SetSelection(IEnumerable<Astronaut> astronauts)
        {
            foreach (Astronaut a in selection) if (a != null) a.SetSelected(false);
            selection.Clear();
            foreach (Astronaut a in astronauts)
            {
                if (a == null || a.IsDead || selection.Contains(a)) continue;
                selection.Add(a);
                a.SetSelected(true);
            }

            SelectionChanged?.Invoke();
        }

        /// <summary>Shift+klik: dodaje osobę do zaznaczonych albo ją z nich usuwa.</summary>
        public void ToggleSelected(Astronaut astronaut)
        {
            if (astronaut == null || astronaut.IsDead) return;
            if (selection.Remove(astronaut)) astronaut.SetSelected(false);
            else
            {
                selection.Add(astronaut);
                astronaut.SetSelected(true);
            }

            SelectionChanged?.Invoke();
        }

        /// <summary>Ktoś został na zewnątrz, gdy zaczęła się burza – ostrzeżenie dla gracza.</summary>
        internal void OnCaughtInStorm(Astronaut astronaut)
        {
            int hours = Mathf.Max(1, Mathf.CeilToInt(astronaut.StormHoursLeft));
            MessageLog.Post($"{astronaut.DisplayName} jest poza bazą w czasie burzy! Traci zdrowie – " +
                            $"bez schronienia zginie za ok. {hours} h.", 10f);
        }

        /// <param name="cause">Przyczyna do komunikatu, np. „burza piaskowa poza bazą” (null = bez przyczyny).</param>
        internal void OnAstronautDied(Astronaut astronaut, string cause = null)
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

            if (selection.Remove(astronaut))
            {
                astronaut.SetSelected(false);
                SelectionChanged?.Invoke();
            }
            if (astronaut.Workplace != null) AssignWorkplace(astronaut, null);
            GameSounds.Play(GameSound.Death);
            string message = string.IsNullOrEmpty(cause)
                ? $"{astronaut.DisplayName} nie żyje."
                : $"{astronaut.DisplayName} nie żyje – {cause}.";
            Announcement?.Invoke(message);
            MessageLog.Post($"{message} {BurialHint(astronaut)}", 12f);
        }

        public void RequestBasePanel() => BasePanelRequested?.Invoke();
        public void RequestBuildingPanel(ModuleRuntime module) => BuildingPanelRequested?.Invoke(module);

        // ---------- Ładunek z kapsuł ----------

        public float DeliverHours => settings.DeliverHours;

        /// <summary>Miejsce, gdzie składa się paczki: przy rakiecie (magazyn).</summary>
        public Vector3 GetStoragePoint(Vector3 from) => grid.GetApproachPoint(rocket.Footprint, from);

        public CrewTask CreateDeliverTask(Astronaut astronaut) =>
            astronaut.CarriedPackage is BodyPackage body ? GetCarriedBurial(body) : new DeliverTask(this, astronaut);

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
                task = new UnloadTask(capsule, grid, this);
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

            foreach (NetworkLink link in NetworkLink.Pending)
            {
                if (!linkTasks.ContainsKey(link)) GetLinkTask(link);
            }

            foreach (Salvageable salvage in Salvageable.Active)
            {
                if (!salvageTasks.ContainsKey(salvage)) GetSalvageTask(salvage);
            }

            foreach (NetworkLink link in NetworkLink.Dismantling)
            {
                if (!dismantleTasks.ContainsKey(link)) GetDismantleTask(link);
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

            RefreshBurials();

            foreach (Func<IEnumerable<CrewTask>> source in ExternalTaskSources)
            {
                foreach (CrewTask task in source())
                {
                    if (task == null || !task.IsValid || task.IsComplete || externalTasks.Contains(task)) continue;
                    externalTasks.Add(task);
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
                if (task is LinkBuildTask linkTask) linkTasks.Remove(linkTask.Link);
                if (task is LinkDismantleTask dismantle) dismantleTasks.Remove(dismantle.Link);
                if (task is SalvageTask salvageTask) salvageTasks.Remove(salvageTask.Salvage);
                externalTasks.Remove(task);
                if (task is UnloadTask unload && unload.Capsule != null) unloadTasks.Remove(unload.Capsule);
                if (task is RepairTask repair && repair.Module != null)
                {
                    if (repair.IsCleaning) cleanTasks.Remove(repair.Module);
                    else repairTasks.Remove(repair.Module);
                }
                CleanupDestroyedKeys();
            }

            ForgetFinishedPriorities();
        }

        // ---------- Priorytety (oznaczone przez gracza) ----------

        /// <summary>Ile punktów ważności dostaje zadanie oznaczone jako priorytet – więcej niż różnica między zwykłymi zadaniami.</summary>
        public const float PriorityBonus = 200f;

        /// <summary>Obiekty (plac budowy, budynek, kabel/rura, wrak), których zadania gracz oznaczył jako priorytet.</summary>
        private readonly HashSet<GameObject> priorityTargets = new HashSet<GameObject>();

        /// <summary>Zmieniła się lista priorytetów (panel zadań i panel budynku odświeżają przyciski).</summary>
        public event Action PrioritiesChanged;

        public bool IsPriority(GameObject target) => target != null && priorityTargets.Contains(target);
        public bool IsPriority(CrewTask task) => task != null && IsPriority(task.PriorityTarget);

        /// <summary>Ważność zadania przy wyborze pracy: podstawowa + premia za priorytet.</summary>
        public float PriorityOf(CrewTask task) => task.BasePriority + (IsPriority(task) ? PriorityBonus : 0f);

        /// <summary>Czy na tablicy jest niezakończone zadanie dotyczące tego obiektu (tylko takie da się oznaczyć).</summary>
        public bool HasTaskFor(GameObject target)
        {
            if (target == null) return false;
            foreach (CrewTask task in board)
            {
                if (task.IsValid && !task.IsComplete && task.PriorityTarget == target) return true;
            }

            return false;
        }

        /// <summary>Oznacza (albo odznacza) zadania obiektu jako priorytet: załoga i roboty zajmą się nimi najpierw.</summary>
        public void SetPriority(GameObject target, bool priority)
        {
            if (target == null) return;
            bool changed = priority ? HasTaskFor(target) && priorityTargets.Add(target) : priorityTargets.Remove(target);
            if (changed) PrioritiesChanged?.Invoke();
        }

        public void TogglePriority(GameObject target) => SetPriority(target, !IsPriority(target));

        /// <summary>Obiekty z priorytetem (do zapisu gry).</summary>
        public IEnumerable<GameObject> PriorityTargets => priorityTargets;

        /// <summary>
        /// Wczytanie zapisu: priorytety bez sprawdzania zadań (tablica zadań jeszcze się nie odświeżyła –
        /// obiekty bez zadania odpadną same przy pierwszym odświeżeniu).
        /// </summary>
        public void RestorePriorities(IEnumerable<GameObject> targets)
        {
            priorityTargets.Clear();
            foreach (GameObject target in targets)
            {
                if (target != null) priorityTargets.Add(target);
            }

            PrioritiesChanged?.Invoke();
        }

        /// <summary>Priorytet dotyczy zadań – gdy obiekt nie ma już żadnego zadania (zbudowany, naprawiony), znacznik znika.</summary>
        private void ForgetFinishedPriorities()
        {
            if (priorityTargets.Count == 0) return;
            List<GameObject> done = null;
            foreach (GameObject target in priorityTargets)
            {
                if (HasTaskFor(target)) continue;
                done ??= new List<GameObject>();
                done.Add(target);
            }

            if (done == null) return;
            foreach (GameObject target in done) priorityTargets.Remove(target);
            PrioritiesChanged?.Invoke();
        }

        private void CleanupDestroyedKeys()
        {
            priorityTargets.RemoveWhere(target => target == null);
            // Plac budowy znika po ukończeniu, moduł – po rozbiórce (komponent jest niszczony),
            // więc usuwamy martwe klucze.
            RemoveDeadKeys(buildTasks);
            RemoveDeadKeys(tendTasks);
            RemoveDeadKeys(repairTasks);
            RemoveDeadKeys(cleanTasks);
            RemoveDeadKeys(upgradeTasks);
            RemoveDeadKeys(linkTasks);
            RemoveDeadKeys(dismantleTasks);
            RemoveDeadKeys(salvageTasks);
            RemoveDeadKeys(staffTasks);
        }

        private static void RemoveDeadKeys<TKey, TValue>(Dictionary<TKey, TValue> tasks) where TKey : UnityEngine.Object
        {
            List<TKey> dead = null;
            foreach (TKey key in tasks.Keys)
            {
                if (key != null) continue;
                dead ??= new List<TKey>();
                dead.Add(key);
            }

            if (dead == null) return;
            foreach (TKey key in dead) tasks.Remove(key);
        }

        /// <summary>Najlepsze wolne zadanie dla astronauty: ważność + bonus specjalizacji − odległość.</summary>
        public CrewTask FindTaskFor(Astronaut astronaut)
        {
            // Bez pracy astronauta siedzi w bazie i robi coś dla siebie (śpi, je, ogląda TV...).
            CrewTask best = FindBoardTaskFor(astronaut);
            return best ?? CreateIdleActivity(astronaut);
        }

        /// <summary>
        /// Najlepsze zadanie z tablicy (bez odpoczynku) albo null, gdy nic nie ma.
        /// Przydzielony do budynku dostaje pracę w nim (albo naprawę, gdy budynek się zepsuł) –
        /// zadań z tablicy (budowy) nie bierze.
        /// </summary>
        public CrewTask FindBoardTaskFor(Astronaut astronaut)
        {
            // Chory nie pracuje: jego „zadanie” to łóżko w ambulatorium (null = brak miejsca, odpoczywa w bazie).
            if (astronaut.IsPatient) return GetTreatmentTask(astronaut);
            if (astronaut.IsChild) return null; // dzieci nie pracują
            // Rozkaz z panelu załogi – przed pracą w budynku i tablicą (w burzę czeka, jeśli jest na zewnątrz).
            if (astronaut.HasActiveOrder && !(MustTakeShelter && astronaut.PersonalOrder.IsOutdoor)) return astronaut.PersonalOrder;
            if (astronaut.Workplace != null) return GetWorkplaceTask(astronaut);

            CrewTask best = null;
            float bestScore = float.MinValue;
            foreach (CrewTask task in board)
            {
                if (!task.IsValid || task.IsComplete) continue;
                // Zadanie z priorytetem może dostać pełną obsadę (np. 3 osoby przy budowie), zwykłe – mniej.
                int limit = IsPriority(task) ? task.MaxWorkers : Mathf.Min(task.MaxWorkers, AutoWorkerLimit);
                if (task.Workers.Count >= limit) continue;
                if (MustTakeShelter && task.IsOutdoor) continue;

                float distance = Vector3.Distance(astronaut.transform.position, task.GetWorkPosition(astronaut.transform.position));
                float bonus = astronaut.Specialization != null ? astronaut.Specialization.GetMultiplier(task.Type) : 1f;
                // Każdy, kto już przy tym pracuje, mocno obniża atrakcyjność – najpierw zajmujemy wolne zadania.
                float score = PriorityOf(task) + (bonus - 1f) * 100f - distance * 0.5f - task.Workers.Count * BusyTaskPenalty;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = task;
                }
            }

            return best;
        }

        /// <summary>
        /// Podział pracy: czy astronauta pracujący sam z siebie powinien przejść do zadania, którym nikt
        /// się nie zajmuje. Tak, gdy przy jego zadaniu jest ktoś jeszcze albo wolne zadanie jest ważniejsze.
        /// </summary>
        public CrewTask FindBetterTaskFor(Astronaut astronaut)
        {
            CrewTask current = astronaut.CurrentTask;
            // Przydzielony do budynku nie zmienia pracy sam z siebie.
            if (astronaut.Workplace != null || astronaut.IsChild || astronaut.IsPatient) return null;
            if (current == null || !board.Contains(current)) return null;

            bool shared = current.Workers.Count >= 2;
            bool currentIsPriority = IsPriority(current);
            CrewTask best = null;
            float bestScore = float.MinValue;
            foreach (CrewTask task in board)
            {
                if (task == current || !task.IsValid || task.IsComplete) continue;
                // Zadanie z priorytetem ściąga ludzi od zwykłej pracy, nawet gdy ktoś już przy nim jest.
                bool pull = IsPriority(task) && !currentIsPriority && task.Workers.Count < task.MaxWorkers;
                if (task.Workers.Count > 0 && !pull) continue;
                if (currentIsPriority && !IsPriority(task)) continue; // od priorytetu nie odchodzi do zwykłej pracy
                if (MustTakeShelter && task.IsOutdoor) continue;
                if (!shared && PriorityOf(task) <= PriorityOf(current)) continue;

                float distance = Vector3.Distance(astronaut.transform.position, task.GetWorkPosition(astronaut.transform.position));
                float bonus = astronaut.Specialization != null ? astronaut.Specialization.GetMultiplier(task.Type) : 1f;
                float score = PriorityOf(task) + (bonus - 1f) * 100f - distance * 0.5f;
                if (score > bestScore)
                {
                    bestScore = score;
                    best = task;
                }
            }

            return best;
        }

        /// <summary>Rozkaz z panelu załogi wykonany – astronauta wraca do swojej pracy.</summary>
        internal void OnPersonalOrderDone(Astronaut astronaut, string title)
        {
            string back = astronaut.Workplace != null ? $"wraca do pracy: {astronaut.Workplace.Definition.DisplayName}" : "wraca do zwykłej pracy";
            MessageLog.Post($"{astronaut.DisplayName}: rozkaz wykonany ({title}) – {back}.", 5f);
        }

        /// <summary>Zadania, które można przydzielić konkretnej osobie z panelu załogi (z tablicy, jeszcze niezrobione).</summary>
        public List<CrewTask> GetAssignableTasks()
        {
            var result = new List<CrewTask>();
            foreach (CrewTask task in board)
            {
                if (task != null && task.IsValid && !task.IsComplete) result.Add(task);
            }

            result.Sort((x, y) => PriorityOf(y).CompareTo(PriorityOf(x)));
            return result;
        }

        public CrewTask GetLinkTask(NetworkLink link)
        {
            if (!linkTasks.TryGetValue(link, out LinkBuildTask task))
            {
                task = new LinkBuildTask(link);
                linkTasks[link] = task;
                board.Add(task);
            }

            return task;
        }

        // ---------- Przydział obsługi ----------

        /// <summary>Ile osób jest przydzielonych do budynku.</summary>
        public int CountAssigned(ModuleRuntime module)
        {
            int count = 0;
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a.Workplace == module) count++;
            }

            return count;
        }

        /// <summary>
        /// Przydziela astronautę do budynku z obsługą (null = zwolnij, wraca do budowania).
        /// Zwraca false, gdy w budynku nie ma już miejsca.
        /// </summary>
        public bool AssignWorkplace(Astronaut astronaut, ModuleRuntime module)
        {
            if (astronaut == null) return false;
            if (module != null)
            {
                if (astronaut.IsDead || astronaut.IsChild || !module.Definition.NeedsStaff || module.Definition.RobotOperated) return false;
                if (astronaut.Workplace != module && CountAssigned(module) >= module.MaxWorkers) return false;
            }

            astronaut.SetWorkplace(module);
            WorkplacesChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Praca dla przydzielonego: w jego budynku, a gdy budynek jest zepsuty – naprawa.
        /// Null, gdy teraz nie może (np. budynek na zewnątrz w czasie burzy).
        /// </summary>
        private CrewTask GetWorkplaceTask(Astronaut astronaut)
        {
            ModuleRuntime workplace = astronaut.Workplace;
            if (workplace == null) return null;
            if (workplace.Definition.RobotOperated)
            {
                // Stary zapis: astronauta przy budynku, który teraz obsługują roboty – wraca do budowania.
                astronaut.SetWorkplace(null);
                WorkplacesChanged?.Invoke();
                return null;
            }

            if (workplace.IsBroken)
            {
                CrewTask repair = GetRepairTask(workplace, false);
                return MustTakeShelter && repair.IsOutdoor ? null : repair;
            }

            if (!staffTasks.TryGetValue(workplace, out StaffTask task))
            {
                task = new StaffTask(workplace, grid, this);
                staffTasks[workplace] = task;
            }

            return MustTakeShelter && task.IsOutdoor ? null : task;
        }

        public CrewTask GetDismantleTask(NetworkLink link)
        {
            if (!dismantleTasks.TryGetValue(link, out LinkDismantleTask task))
            {
                task = new LinkDismantleTask(link);
                dismantleTasks[link] = task;
                board.Add(task);
            }

            return task;
        }

        public CrewTask GetSalvageTask(Salvageable salvage)
        {
            if (!salvageTasks.TryGetValue(salvage, out SalvageTask task))
            {
                task = new SalvageTask(salvage, grid);
                salvageTasks[salvage] = task;
                board.Add(task);
            }

            return task;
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
                if (IsShortage(offer.activity.RequiredResource)) continue; // nie ma z czego zjeść / czym się umyć
                // Np. chusteczki w rakiecie: higiena najwyżej do 50 – wyżej nie ma po co tam iść.
                if (offer.needCap > 0f && astronaut.GetNeed(need) >= offer.needCap - 2f) continue;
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

        /// <summary>
        /// Ucieczka przed burzą: najbliższe schronienie – baza (wtedy od razu czynność w środku: sen, posiłek...)
        /// albo hala na zewnątrz z obsługą (szklarnia, warsztat), w której można przeczekać burzę.
        /// </summary>
        public CrewTask CreateShelterTask(Astronaut astronaut)
        {
            Vector3 from = astronaut.transform.position;
            ModuleRuntime rocket = null, hall = null;
            float hallDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.IsRocket) rocket = module;
                if (module.IsBaseSegment || !module.Definition.NeedsStaff || module.Definition.RobotOperated) continue;
                float distance = Vector3.Distance(from, grid.GetApproachPoint(module.Area, from));
                if (distance < hallDistance)
                {
                    hallDistance = distance;
                    hall = module;
                }
            }

            float baseDistance = rocket != null ? Vector3.Distance(from, GetBaseEntrance(from, rocket)) : float.MaxValue;
            if (hall != null && hallDistance < baseDistance) return new ShelterTask(hall, grid, this);
            if (rocket == null) return null;
            return CreateIdleActivity(astronaut) ?? (CrewTask)new ShelterTask(rocket, grid, this);
        }

        // ---------- Miejsca w budynkach (np. prysznice: 4 osoby na poziom) ----------

        /// <summary>Ile osób obsłużą sprawne budynki z limitem miejsc, osobno dla każdej potrzeby (0 = brak takich budynków).</summary>
        private readonly int[] activityCapacity = new int[Astronaut.AllNeeds.Length];

        private void UpdateActivityCapacity()
        {
            System.Array.Clear(activityCapacity, 0, activityCapacity.Length);
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.Definition == null || !module.IsOperational) continue;
                foreach (ActivityOffer offer in module.Definition.Activities)
                {
                    if (offer.activity == null || offer.usersPerLevel <= 0) continue;
                    activityCapacity[(int)offer.activity.Need] += offer.usersPerLevel * module.Level;
                }
            }
        }

        /// <summary>Ile osób obsłużą sprawne prysznice (4 na poziom). 0 = brak pryszniców.</summary>
        public int ShowerCapacity => activityCapacity[(int)NeedType.Hygiene];

        /// <summary>Mieszkańcy na jedno miejsce (powyżej 1 = za ciasno). 0, gdy nie ma budynków z limitem.</summary>
        public float GetCrowding(NeedType need)
        {
            int capacity = activityCapacity[(int)need];
            return capacity > 0 ? AliveCount / (float)capacity : 0f;
        }

        /// <summary>Tempo czynności w budynku z limitem miejsc: za ciasno → wolniej (np. 2× za dużo osób → połowa tempa).</summary>
        public float GetCrowdedSpeed(NeedType need)
        {
            float crowding = GetCrowding(need);
            return crowding > 1f ? Mathf.Max(0.25f, 1f / crowding) : 1f;
        }

        /// <summary>Za mało pryszniców → higiena spada szybciej (najwyżej ×2).</summary>
        public float HygieneDecayMultiplier
        {
            get
            {
                float crowding = GetCrowding(NeedType.Hygiene);
                return crowding > 1f ? Mathf.Min(settings.MaxCrowdedHygieneDecay, crowding) : 1f;
            }
        }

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

        /// <summary>Czy któregoś zasobu życiowego zostało na mniej niż 3 sole (rozładunek staje się pilny).</summary>
        public bool SuppliesCritical
        {
            get
            {
                foreach (CrewSettings.ShortageEffect shortage in settings.Shortages)
                {
                    if (shortage.resource == null) continue;
                    if (IsShortage(shortage.resource) || resources.SolsUntilEmpty(shortage.resource) < 3f) return true;
                }

                return false;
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

        /// <summary>Jedna premia albo kara do morale (na sol) – do panelu szczegółów astronauty.</summary>
        public struct MoraleModifier
        {
            public string Label;
            public float PerSol;
        }

        /// <summary>
        /// Do czego dąży morale tej osoby: średnia ważona zadowolenia z potrzeb (sen, jedzenie, higiena, rozrywka, praca –
        /// wagi z osobowości) plus premie i kary (kwatery, budynki socjalne, tęsknota, braki...) ÷ tempo dążenia.
        /// modifiers (opcjonalnie) dostaje listę premii i kar na sol z nazwami.
        /// </summary>
        public float GetMoraleTarget(Astronaut astronaut, List<MoraleModifier> modifiers = null)
        {
            modifiers?.Clear();
            float weighted = 0f, totalWeight = 0f;
            foreach (NeedType need in Astronaut.MoraleNeeds)
            {
                if (need == NeedType.Work && astronaut.IsChild) continue; // dzieci nie pracują
                float weight = astronaut.Personality != null ? astronaut.Personality.Weight(need) : 1f;
                weighted += settings.NeedSatisfaction(astronaut.GetNeed(need)) * 100f * weight;
                totalWeight += weight;
            }

            float needs = totalWeight > 0f ? weighted / totalWeight : 50f;
            float perSol = GetMoraleModifiersPerSol(astronaut, modifiers);
            return Mathf.Clamp(needs + perSol / settings.MoraleFollowPerSol, 0f, 100f);
        }

        /// <summary>Średnia ważona zadowolenia z samych potrzeb (bez premii i kar), 0–100.</summary>
        public float GetNeedsMorale(Astronaut astronaut)
        {
            float weighted = 0f, totalWeight = 0f;
            foreach (NeedType need in Astronaut.MoraleNeeds)
            {
                if (need == NeedType.Work && astronaut.IsChild) continue;
                float weight = astronaut.Personality != null ? astronaut.Personality.Weight(need) : 1f;
                weighted += settings.NeedSatisfaction(astronaut.GetNeed(need)) * 100f * weight;
                totalWeight += weight;
            }

            return totalWeight > 0f ? weighted / totalWeight : 50f;
        }

        /// <summary>Zadowolenie z jednej potrzeby 0–100 (powyżej progu – pełne).</summary>
        public float GetNeedSatisfaction(float value) => settings.NeedSatisfaction(value) * 100f;

        /// <summary>Tempo zmiany morale (na sol): dążenie do celu z potrzeb + premie i kary.</summary>
        public float GetMoraleChangePerSol(Astronaut astronaut)
        {
            float target = GetMoraleTarget(astronaut);
            return (target - astronaut.Morale) * settings.MoraleFollowPerSol;
        }

        /// <summary>Suma premii i kar do morale na sol (kary łagodzi lekarz); lista z nazwami do panelu szczegółów.</summary>
        private float GetMoraleModifiersPerSol(Astronaut astronaut, List<MoraleModifier> modifiers)
        {
            float lossMultiplier = GetMoraleLossMultiplier();
            float total = 0f;

            void Add(string label, float perSol)
            {
                if (Mathf.Abs(perSol) < 0.01f) return;
                if (perSol < 0f) perSol *= lossMultiplier;
                total += perSol;
                modifiers?.Add(new MoraleModifier { Label = label, PerSol = perSol });
            }

            ModuleRuntime sleepPlace = astronaut.LastSleepPlace != null ? astronaut.LastSleepPlace : rocket.GetComponent<ModuleRuntime>();
            if (sleepPlace != null) Add($"Spanie: {sleepPlace.Definition.DisplayName}", sleepPlace.Definition.QuartersMoralePerSol);

            // Krytycznie niezaspokojona potrzeba (poniżej 30) – dodatkowa kara ponad średnią.
            foreach (NeedType need in Astronaut.AllNeeds)
            {
                if (astronaut.GetNeed(need) < 30f) Add($"Bardzo brakuje: {NeedName(need)}", -settings.UnmetNeedMoralePerSol);
            }

            // Budynki socjalne (kino, szkoła, pokój relaksu, siłownia) – lepsze życie w bazie dla wszystkich.
            Add("Budynki socjalne", modules.GetMoraleAura());

            // Stałe premie z fabuły (np. pomnik ARES-2 po decyzji D1) i kopuły (akt VII).
            float extra = 0f;
            foreach (Func<Astronaut, float> source in ExtraMoraleSources) extra += source(astronaut);
            Add("Wydarzenia i kopuły", extra);

            // Niepochowane ciała – przygnębiające dla wszystkich.
            Add("Niepochowane ciała", -UnburiedMoralePenalty);

            // Tęsknota za Ziemią – rośnie z każdym solem na Marsie (równoważą ją budynki socjalne).
            Add("Tęsknota za Ziemią", -astronaut.Homesickness);

            foreach (CrewSettings.ShortageEffect shortage in settings.Shortages)
            {
                if (IsShortage(shortage.resource)) Add($"Brak: {shortage.resource.DisplayName}", -shortage.moraleLossPerSol);
            }

            return total;
        }

        /// <summary>Polska nazwa potrzeby (do opisów).</summary>
        public static string NeedName(NeedType need) => need switch
        {
            NeedType.Sleep => "sen",
            NeedType.Food => "jedzenie",
            NeedType.Hygiene => "higiena",
            NeedType.Fun => "rozrywka",
            _ => "praca"
        };

        /// <summary>
        /// Tempo odpoczynku (×1 = bez premii): budynki socjalne (pokój relaksu, siłownia, kino, taras) przyspieszają
        /// znikanie zmęczenia całej załogi – im więcej i im wyższy poziom, tym szybciej (do limitu z ustawień).
        /// </summary>
        public float GetRestMultiplier()
        {
            if (modules == null) return 1f;
            return 1f + Mathf.Min(settings.MaxRestBonus, modules.GetRestBonus());
        }

        public float GetHealingMultiplier()
        {
            float multiplier = 1f;
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a.Specialization != null) multiplier = Mathf.Max(multiplier, a.Specialization.CrewHealingMultiplier);
            }

            // Ambulatorium z obsadą leczy szybciej (np. +150% przy pełnej obsadzie).
            return multiplier * (1f + modules.GetHealingBonus());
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
