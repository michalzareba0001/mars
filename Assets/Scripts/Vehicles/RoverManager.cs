using MarsColony.Audio;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Łaziki i złoża rudy:
    ///  - po wylądowaniu rakiety rozmieszcza złoża rudy na powierzchni (losowo, ale zawsze tak samo dla ziarna):
    ///    gęsto w okolicy lądowania i rzadziej na całej reszcie mapy (daleki kurs trwa dłużej),
    ///  - limit łazików = suma „roverCapacity” zbudowanych budynków (warsztat 3, garaż +2),
    ///  - budowa łazika: gracz zleca ją w panelu warsztatu (płaci od razu), a warsztat składa łazik,
    ///    gdy ma obsługę – szybciej z pełną obsadą (jak produkcja),
    ///  - podpowiada łazikom bazę (najbliższy warsztat/garaż) i złoże (najbliższe, na które jedzie najmniej łazików).
    /// Liczby: RoverSettings.
    /// </summary>
    public class RoverManager : MonoBehaviour
    {
        [SerializeField] private RoverSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private CrewManager crew;
        [SerializeField] private Rocket rocket;
        [Tooltip("Model złoża rudy (kupka skał)")]
        [SerializeField] private GameObject depositPrefab;
        [Tooltip("Rodzic łazików i złóż (porządek w Hierarchy)")]
        [SerializeField] private Transform parent;

        public RoverSettings Settings => settings;
        public SolClock Clock => clock;
        public ResourceManager Resources => resources;
        public BuildGrid Grid => grid;
        public bool OutdoorBanned => crew != null && crew.MustTakeShelter;
        public IReadOnlyList<Rover> Rovers => rovers;

        private readonly List<Rover> rovers = new List<Rover>();
        /// <summary>Budowa łazika w warsztacie: ile godzin pracy już zrobiono.</summary>
        private readonly Dictionary<ModuleRuntime, float> builds = new Dictionary<ModuleRuntime, float>();
        private readonly List<ModuleRuntime> finished = new List<ModuleRuntime>();
        /// <summary>Budynki, które dostały już darmowego pierwszego łazika (garaże).</summary>
        private readonly HashSet<ModuleRuntime> freeGranted = new HashSet<ModuleRuntime>();
        /// <summary>Budowy za darmo (bez zwrotu materiałów, gdy budynek zostanie rozebrany).</summary>
        private readonly HashSet<ModuleRuntime> freeBuilds = new HashSet<ModuleRuntime>();
        private bool depositsSpawned;
        private int nextNumber = 1;

        /// <summary>Ile łazików może być w sumie (warsztaty i garaże).</summary>
        public int Capacity
        {
            get
            {
                int total = 0;
                foreach (ModuleRuntime module in modules.Modules)
                {
                    if (module != null) total += module.RoverCapacity;
                }

                return total;
            }
        }

        /// <summary>Łaziki istniejące + w budowie.</summary>
        public int CountWithBuilds => rovers.Count + builds.Count;

        private void Update()
        {
            if (!depositsSpawned && rocket != null && rocket.gameObject.activeInHierarchy)
            {
                depositsSpawned = true;
                SpawnDeposits();
                SpawnFarDeposits();
            }

            StartFreeRovers();
            AdvanceBuilds();
        }

        /// <summary>
        /// Pierwszy łazik w cenie garażu: nowo zbudowany garaż sam zaczyna składać jednego łazika za darmo.
        /// Kolejne gracz zleca ręcznie w panelu budynku.
        /// </summary>
        private void StartFreeRovers()
        {
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || !module.Definition.FirstRoverFree || freeGranted.Contains(module)) continue;
                if (IsBuilding(module) || CountWithBuilds >= Capacity) continue; // spróbujemy później
                freeGranted.Add(module);
                freeBuilds.Add(module);
                builds[module] = 0f;
                MessageLog.Post($"{module.Definition.DisplayName}: pierwszy łazik jest w cenie – składa się sam. " +
                                "Kolejne zlecisz w panelu budynku.", 7f);
                break; // lista budów się zmieniła – resztę w następnej klatce
            }
        }

        // ---------- Budowa łazików ----------

        public bool IsBuilding(ModuleRuntime workshop) => workshop != null && builds.ContainsKey(workshop);

        public float BuildProgress01(ModuleRuntime workshop) =>
            workshop != null && builds.TryGetValue(workshop, out float done) ? Mathf.Clamp01(done / settings.BuildHours) : 0f;

        /// <summary>Czy można zlecić łazik w tym warsztacie (reason = dlaczego nie).</summary>
        public bool CanOrder(ModuleRuntime workshop, out string reason)
        {
            reason = "";
            if (workshop == null || !workshop.Definition.BuildsRovers) return false;
            if (IsBuilding(workshop))
            {
                reason = "Ten budynek już składa łazik.";
                return false;
            }

            if (CountWithBuilds >= Capacity)
            {
                reason = $"Limit łazików: {Capacity} – zbuduj kolejny warsztat albo garaż, albo ulepsz garaż.";
                return false;
            }

            if (!resources.CanAfford(settings.Cost))
            {
                reason = $"Brakuje: {resources.DescribeMissing(settings.Cost)}.";
                return false;
            }

            return true;
        }

        /// <summary>Zleca łazik (płaci od razu). Zwraca false, gdy się nie da.</summary>
        public bool Order(ModuleRuntime workshop)
        {
            if (!CanOrder(workshop, out string reason))
            {
                if (!string.IsNullOrEmpty(reason)) MessageLog.Post(reason, 4f);
                return false;
            }

            if (!resources.TrySpend(settings.Cost)) return false;
            builds[workshop] = 0f;
            MessageLog.Post(workshop.Definition.NeedsStaff
                ? $"{workshop.Definition.DisplayName}: składanie łazika – potrzebna obsługa."
                : $"{workshop.Definition.DisplayName}: składanie łazika rozpoczęte.", 5f);
            return true;
        }

        private void AdvanceBuilds()
        {
            if (builds.Count == 0) return;
            float hours = clock.DeltaSols * 24f;
            finished.Clear();
            var keys = new List<ModuleRuntime>(builds.Keys);
            foreach (ModuleRuntime workshop in keys)
            {
                if (workshop == null)
                {
                    // Budynek rozebrany w trakcie – zwracamy koszt (darmowy łazik z garażu przepada bez zwrotu).
                    builds.Remove(workshop);
                    if (freeBuilds.Remove(workshop)) continue;
                    foreach (ResourceAmount a in settings.Cost) resources.Add(a.Resource, a.Amount);
                    MessageLog.Post("Budynek rozebrany – składanie łazika przerwane, materiały wróciły do magazynu.", 5f);
                    continue;
                }

                // Warsztat składa łazik tylko wtedy, gdy działa i ma obsługę (więcej osób = szybciej).
                if (!workshop.IsOperational || !workshop.IsStaffed) continue;
                builds[workshop] += hours * Mathf.Max(0.1f, workshop.VehicleBuildSpeed);
                if (builds[workshop] >= settings.BuildHours) finished.Add(workshop);
            }

            foreach (ModuleRuntime workshop in finished)
            {
                builds.Remove(workshop);
                freeBuilds.Remove(workshop);
                SpawnRover(workshop);
            }
        }

        private void SpawnRover(ModuleRuntime workshop)
        {
            if (settings.Prefab == null) return;
            Vector3 position = grid.GetApproachPoint(workshop.Area, grid.AreaCenter(workshop.Area) + Vector3.forward * 10f, 1.2f);
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                position = hit.position;

            GameObject go = Instantiate(settings.Prefab, position, Quaternion.identity, parent);
            var rover = go.GetComponent<Rover>();
            if (rover == null) rover = go.AddComponent<Rover>();
            rover.Init(this, $"Łazik {nextNumber++}", workshop);
            rovers.Add(rover);
            MessageLog.Post($"{rover.DisplayName} gotowy – rusza po rudę.", 6f);
            GameSounds.Play(GameSound.Complete);
        }

        // ---------- Zapis gry ----------

        public SaveSystem.VehiclesSave CaptureState(System.Func<ModuleRuntime, int> idOf)
        {
            var state = new SaveSystem.VehiclesSave { nextNumber = nextNumber };
            foreach (Rover rover in rovers)
            {
                if (rover == null) continue;
                state.vehicles.Add(new SaveSystem.VehicleSave
                {
                    name = rover.DisplayName,
                    position = rover.transform.position,
                    rotationY = rover.transform.eulerAngles.y,
                    home = rover.Home != null ? idOf(rover.Home) : -1,
                    cargo = rover.CargoTons
                });
            }

            foreach (KeyValuePair<ModuleRuntime, float> build in builds)
            {
                if (build.Key != null) state.builds.Add(new SaveSystem.VehicleBuildSave { building = idOf(build.Key), hours = build.Value });
            }

            return state;
        }

        public void CaptureFreeRovers(System.Func<ModuleRuntime, int> idOf, List<int> granted, List<int> freeBuildList)
        {
            foreach (ModuleRuntime module in freeGranted) if (module != null) granted.Add(idOf(module));
            foreach (ModuleRuntime module in freeBuilds) if (module != null) freeBuildList.Add(idOf(module));
        }

        public void CaptureDeposits(List<SaveSystem.DepositSave> list)
        {
            foreach (OreDeposit deposit in OreDeposit.Active)
            {
                if (deposit == null) continue;
                list.Add(new SaveSystem.DepositSave
                {
                    area = new SaveSystem.CellRect(deposit.Area),
                    position = deposit.transform.position,
                    rotation = deposit.transform.rotation,
                    tonsLeft = deposit.TonsLeft,
                    tonsTotal = deposit.TonsTotal
                });
            }
        }

        /// <summary>Wczytanie zapisu: złoża dokładnie jak w zapisie (zamiast losowania przy pierwszej klatce).</summary>
        public void RestoreDeposits(IEnumerable<SaveSystem.DepositSave> list)
        {
            depositsSpawned = true;
            if (depositPrefab == null) return;
            foreach (SaveSystem.DepositSave saved in list)
            {
                RectInt area = saved.area.ToRect();
                GameObject go = Instantiate(depositPrefab, saved.position, saved.rotation, parent);
                go.name = "Złoże rudy";
                var deposit = go.AddComponent<OreDeposit>();
                deposit.Init(area, saved.tonsTotal, grid);
                deposit.RestoreTons(saved.tonsLeft, saved.tonsTotal);
                NavObstacle.AddFor(go, grid, area);
            }
        }

        public void RestoreState(SaveSystem.VehiclesSave state, System.Func<int, ModuleRuntime> moduleOf,
            IEnumerable<int> granted, IEnumerable<int> freeBuildList)
        {
            nextNumber = Mathf.Max(1, state.nextNumber);
            foreach (int id in granted)
            {
                ModuleRuntime module = moduleOf(id);
                if (module != null) freeGranted.Add(module);
            }

            var free = new HashSet<int>(freeBuildList);
            foreach (SaveSystem.VehicleBuildSave build in state.builds)
            {
                ModuleRuntime workshop = moduleOf(build.building);
                if (workshop == null) continue;
                builds[workshop] = build.hours;
                if (free.Contains(build.building)) freeBuilds.Add(workshop);
            }

            if (settings.Prefab == null) return;
            foreach (SaveSystem.VehicleSave saved in state.vehicles)
            {
                GameObject go = Instantiate(settings.Prefab, saved.position, Quaternion.Euler(0f, saved.rotationY, 0f), parent);
                var rover = go.GetComponent<Rover>();
                if (rover == null) rover = go.AddComponent<Rover>();
                rover.Init(this, saved.name, moduleOf(saved.home));
                rover.RestoreCargo(saved.cargo);
                rovers.Add(rover);
            }
        }

        // ---------- Podpowiedzi dla łazików ----------

        /// <summary>Najbliższy budynek, który obsługuje łaziki (warsztat, garaż).</summary>
        public ModuleRuntime FindHome(Vector3 from)
        {
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.Definition.RoverCapacity <= 0) continue;
                float distance = Vector3.Distance(from, module.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = module;
                }
            }

            return best;
        }

        /// <summary>Złoże dla łazika: blisko i takie, na które jedzie najmniej innych łazików.</summary>
        public OreDeposit PickDeposit(Vector3 from)
        {
            OreDeposit best = null;
            float bestScore = float.MaxValue;
            foreach (OreDeposit deposit in OreDeposit.Active)
            {
                if (deposit == null || deposit.IsEmpty) continue;
                float score = Vector3.Distance(from, deposit.transform.position) + deposit.Claims * 20f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = deposit;
                }
            }

            return best;
        }

        internal void OnDelivered(Rover rover, float tons)
        {
            // Miejsce na statystyki (np. „łaziki przywiozły już 12 t”).
        }

        private void OnDestroy()
        {
            foreach (Rover rover in rovers)
            {
                if (rover != null) Destroy(rover.gameObject);
            }
        }

        // ---------- Złoża ----------

        /// <summary>Rozmieszcza złoża w pierścieniu wokół rakiety, na w miarę płaskim, wolnym terenie, z odstępami.</summary>
        private void SpawnDeposits()
        {
            if (depositPrefab == null || settings.DepositCount <= 0) return;
            // Złoża też inne na każdej mapie (ziarno mapy z bieżącej gry).
            var random = new System.Random(settings.Seed + MarsColony.World.WorldSeed.Current * 31);
            RectInt rocketArea = rocket.Footprint;
            Vector2 center = rocketArea.center;
            var placed = new List<Vector2>();
            int attempts = settings.DepositCount * 60;
            while (placed.Count < settings.DepositCount && attempts-- > 0)
            {
                double angle = random.NextDouble() * Mathf.PI * 2f;
                float distance = Mathf.Lerp(settings.DepositDistance.x, settings.DepositDistance.y, (float)random.NextDouble());
                var cell = new Vector2Int(
                    Mathf.RoundToInt(center.x + Mathf.Cos((float)angle) * distance),
                    Mathf.RoundToInt(center.y + Mathf.Sin((float)angle) * distance));
                var area = new RectInt(cell.x - 1, cell.y - 1, 2, 2);
                if (!grid.CanPlace(area, 1.5f)) continue;

                bool tooClose = false;
                foreach (Vector2 other in placed)
                {
                    if (Vector2.Distance(other, area.center) < 6f) tooClose = true;
                }

                if (tooClose) continue;

                CreateDeposit(area, random);
                placed.Add(area.center);
            }
        }

        /// <summary>
        /// Złoża na reszcie mapy, poza okolicą lądowania: mapa podzielona na kwadraty, w każdym najwyżej jedno złoże,
        /// więc ruda jest wszędzie po równo. Bez gór (mają własne złoże z misji 31, a płaskowyże i podjazdy muszą
        /// zostać wolne) i bez kraterów (miejsce na kopalnie). blocked = pola, których nie wolno zająć (np. kable w zapisie).
        /// </summary>
        public void SpawnFarDeposits(ICollection<Vector2Int> blocked = null)
        {
            int spacing = settings.FarDepositSpacing;
            if (depositPrefab == null || spacing <= 0) return;
            const int attemptsPerSquare = 30;
            const int edge = 4; // margines od krawędzi kwadratu – sąsiednie złoża się nie stykają
            var random = new System.Random(settings.Seed + 7919 + MarsColony.World.WorldSeed.Current * 31);
            Vector2 center = rocket.Footprint.center;
            for (int z = 0; z < grid.Depth; z += spacing)
            {
                for (int x = 0; x < grid.Width; x += spacing)
                {
                    int maxX = Mathf.Min(x + spacing, grid.Width) - edge - 2;
                    int maxZ = Mathf.Min(z + spacing, grid.Depth) - edge - 2;
                    if (maxX <= x + edge || maxZ <= z + edge) continue;
                    for (int attempt = 0; attempt < attemptsPerSquare; attempt++)
                    {
                        var area = new RectInt(random.Next(x + edge, maxX), random.Next(z + edge, maxZ), 2, 2);
                        if (Vector2.Distance(area.center, center) <= settings.DepositDistance.y) continue;
                        if (!grid.CanPlace(area, 1.5f) || IsBlocked(area, blocked)) continue;
                        if (grid.SampleCell(area.position).Crater > 0.1f || grid.MountainFactor(area.position) > 0.05f) continue;
                        CreateDeposit(area, random);
                        break;
                    }
                }
            }
        }

        private static bool IsBlocked(RectInt area, ICollection<Vector2Int> blocked)
        {
            if (blocked == null) return false;
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                if (blocked.Contains(cell)) return true;
            }

            return false;
        }

        private void CreateDeposit(RectInt area, System.Random random)
        {
            float tons = Mathf.Lerp(settings.DepositTons.x, settings.DepositTons.y, (float)random.NextDouble());
            GameObject go = Instantiate(depositPrefab, grid.AreaCenter(area),
                Quaternion.Euler(0f, (float)random.NextDouble() * 360f, 0f), parent);
            go.name = "Złoże rudy";
            var deposit = go.AddComponent<OreDeposit>();
            deposit.Init(area, tons, grid);
            NavObstacle.AddFor(go, grid, area);
        }
    }
}
