using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Exploration
{
    /// <summary>
    /// Eksploracja Marsa (akt IV, Docs/Scenariusz.md):
    ///  - mapa podzielona na sektory; znaleziska (dziwne skały, meteoryty, złoża diamentów i aresytu, jaskinia) są ukryte,
    ///    dopóki dron nie zeskanuje ich sektora,
    ///  - drony buduje stacja dronów (panel stacji), same wybierają najbliższy niezbadany sektor,
    ///  - łazik ekspedycyjny (garaż łazików od poziomu 2) jedzie po próbki do odkrytych znalezisk,
    ///  - laboratorium astrobiologiczne bada próbki (obsada) – dziwna skała to ślad życia #1 (sygnał „life1”, decyzja D2).
    /// Liczniki dla misji: drones, sectors, expeditions, samples. Zapis: SaveExtensions („exploration”).
    /// </summary>
    public class ExplorationManager : MonoBehaviour, ISaveExtension, IBuildingPanelExtension
    {
        [SerializeField] private ExplorationSettings settings;
        [Tooltip("Rodzic dronów, łazików i znalezisk (porządek w Hierarchy)")]
        [SerializeField] private Transform parent;

        public static ExplorationManager Instance { get; private set; }

        public ExplorationSettings Settings => settings;
        public SolClock Clock { get; private set; }
        public ResourceManager Resources { get; private set; }
        public BuildGrid Grid { get; private set; }
        public bool OutdoorBanned => crew != null && crew.MustTakeShelter;
        public bool HasPower => energy == null || Resources.GetAmount(energy) > 0.5f;
        public IReadOnlyList<Drone> Drones => drones;
        public int SectorsX { get; private set; }
        public int SectorsZ { get; private set; }
        public int SectorCount => SectorsX * SectorsZ;
        /// <summary>Sektory zeskanowane przez drony (bez znanych od początku).</summary>
        public int ScannedByDrones { get; private set; }
        public bool AllScanned => scannedTotal >= SectorCount;
        public int ExpeditionsDone { get; private set; }
        public int SamplesAnalyzed { get; private set; }
        public int SamplesWaiting => samples.Count;

        private ModuleSimulation modules;
        private CrewManager crew;
        private Rocket rocket;
        private StoryManager story;
        private MissionController missions;
        private ResourceDefinition energy;
        private bool[] scanned;
        private bool[] claimed;
        private int scannedTotal;
        private bool generated;
        private int nextDrone = 1;
        private int nextRover = 1;

        private readonly List<Drone> drones = new List<Drone>();
        private readonly List<ExpeditionRover> rovers = new List<ExpeditionRover>();
        private readonly Dictionary<ModuleRuntime, float> droneBuilds = new Dictionary<ModuleRuntime, float>();
        private readonly Dictionary<ModuleRuntime, float> roverBuilds = new Dictionary<ModuleRuntime, float>();
        private readonly List<FindKind> samples = new List<FindKind>();
        /// <summary>Stacje dronów w trybie transportu (drony wożą urobek z wiertni zamiast skanować).</summary>
        private readonly HashSet<ModuleRuntime> transportStations = new HashSet<ModuleRuntime>();

        public bool IsTransportMode(ModuleRuntime station) => station != null && transportStations.Contains(station);
        private float sampleHours;
        /// <summary>Decyzja D2: sol, kiedy rozstrzyga się „ogłoszone od razu” (fałszywy alarm?) albo „potwierdzone” (-1 = brak).</summary>
        private double d2ResolveSol = -1;
        private int d2Option = -1;

        public string SaveKey => "exploration";

        // ---------- Start ----------

        private void Awake()
        {
            Instance = this;
            Clock = FindAnyObjectByType<SolClock>();
            Resources = FindAnyObjectByType<ResourceManager>();
            Grid = FindAnyObjectByType<BuildGrid>();
            modules = FindAnyObjectByType<ModuleSimulation>();
            crew = FindAnyObjectByType<CrewManager>();
            rocket = FindAnyObjectByType<Rocket>(FindObjectsInactive.Include);
            story = FindAnyObjectByType<StoryManager>();
            missions = FindAnyObjectByType<MissionController>();
            if (settings != null && settings.DroneEnergyPerSol.Resource != null) energy = settings.DroneEnergyPerSol.Resource;
            if (parent == null) parent = transform;
            // Wyprawy piesze (akt I) – osobny komponent obok, dokładany tutaj, żeby nie zmieniać sceny.
            if (GetComponent<FootExpeditions>() == null) gameObject.AddComponent<FootExpeditions>();
        }

        /// <summary>Sektory liczymy, gdy siatka jest gotowa (BuildGrid ustawia się w swoim Awake).</summary>
        private void EnsureSectors()
        {
            if (scanned != null) return;
            int size = settings != null ? settings.SectorSize : 24;
            SectorsX = Mathf.CeilToInt(Grid.Width / (float)size);
            SectorsZ = Mathf.CeilToInt(Grid.Depth / (float)size);
            scanned = new bool[SectorCount];
            claimed = new bool[SectorCount];
        }

        private void Start() => EnsureSectors();

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            BuildingPanelExtensions.Register(this);
            ProgressCounters.Register("drones", () => drones.Count);
            ProgressCounters.Register("sectors", () => ScannedByDrones);
            ProgressCounters.Register("expeditions", () => ExpeditionsDone);
            ProgressCounters.Register("samples", () => SamplesAnalyzed);
            ProgressCounters.Register("expedition_rovers", () => rovers.Count);
            DecisionHooks.Register("D2", OnDecisionD2);
            BuildingPlacer.PlacementRules.Add(NearFindRule);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            BuildingPanelExtensions.Unregister(this);
            BuildingPlacer.PlacementRules.Remove(NearFindRule);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (settings == null) return;
            EnsureSectors();
            if (!generated && rocket != null && rocket.gameObject.activeInHierarchy && rocket.IsReady)
            {
                generated = true;
                GenerateFinds();
            }

            float hours = Clock.DeltaSols * 24f;
            AdvanceBuilds(droneBuilds, settings.DroneBuildHours, hours, SpawnDrone);
            AdvanceBuilds(roverBuilds, settings.ExpeditionBuildHours, hours, SpawnRover);
            AdvanceSamples(hours);
            ResolveD2();
            if (generated && Time.frameCount % 30 == 0)
            {
                CheckMountainFind(FindKind.MountainDiamonds);
                CheckMountainFind(FindKind.MountainOre);
            }
        }

        // ---------- Diamenty w górach (akt VI) ----------

        /// <summary>
        /// Od misji „Daleki transport” bogate złoże w górach jest na mapie. Tworzone dopiero wtedy (nie przy starcie gry),
        /// więc pojawia się też w starych zapisach. Stoi na płaskowyżu; na mapie bez gór – jak najdalej od rakiety.
        /// </summary>
        private void CheckMountainFind(FindKind kind)
        {
            if (missions == null || settings.MountainMission == null || !missions.HasReached(settings.MountainMission)) return;
            foreach (FindSite site in FindSite.All)
            {
                if (site.Kind != kind) continue;
                if (!site.Revealed) RevealMountain(site);
                return;
            }

            RectInt? area = MountainArea(kind);
            if (!area.HasValue) return;
            int id = 0;
            foreach (FindSite site in FindSite.All) id = Mathf.Max(id, site.Id + 1);
            RevealMountain(CreateSite(id, kind, area.Value));
        }

        private void RevealMountain(FindSite site)
        {
            site.Reveal();
            OnFindRevealed(site);
            GameSounds.Play(GameSound.Warning);
            MessageLog.Post(site.Kind == FindKind.MountainOre
                ? "Geolodzy znaleźli też bogate złoże rudy na innym płaskowyżu w górach. Kopalnia górska wydobędzie tam dużo – " +
                  "ale rudę trzeba wywieźć dronami albo koleją."
                : "Geolodzy wskazali bogate złoże diamentów na płaskowyżu w górach. Wiertnia tam da kilka razy więcej – " +
                  "ale urobek trzeba wywieźć dronami albo koleją.", 12f, true);
        }

        /// <summary>
        /// Wolne miejsce 3×3 na płaskowyżu (diamenty – najbliższy bazy, ruda – inny płaskowyż niż diamenty);
        /// bez gór – najdalej od rakiety.
        /// </summary>
        private RectInt? MountainArea(FindKind kind)
        {
            Vector2 home = rocket != null ? rocket.Footprint.center : new Vector2(Grid.Width / 2f, Grid.Depth / 2f);
            var ground = FindAnyObjectByType<MarsColony.World.GroundGrid>();
            var candidates = new List<Vector2Int>();
            if (ground != null)
                foreach (Vector3 c in ground.PlateauCenters()) candidates.Add(Grid.WorldToCell(c));
            candidates.Sort((a, b) => Vector2.Distance(a, home).CompareTo(Vector2.Distance(b, home)));
            // Ruda: płaskowyż bez złoża diamentów (jeśli są inne); diamenty: płaskowyż bez rudy.
            var taken = new List<Vector2>();
            foreach (FindSite site in FindSite.All)
                if (site.IsMountainDeposit && site.Kind != kind) taken.Add(site.Area.center);
            if (candidates.Count > taken.Count)
                candidates.RemoveAll(c => taken.Exists(t => Vector2.Distance(t, c) < 20f));

            foreach (Vector2Int c in candidates)
            {
                RectInt? spot = FreeSpotNear(c, 6);
                if (spot.HasValue) return spot;
            }

            // Mapa bez gór (stary zapis 192 m): najdalszy wolny punkt w stronę środka mapy.
            var random = new System.Random(settings.Seed + 991 + (int)kind);
            RectInt? best = null;
            float bestDistance = 0f;
            for (int attempt = 0; attempt < 300; attempt++)
            {
                var cell = new Vector2Int(random.Next(4, Grid.Width - 7), random.Next(4, Grid.Depth - 7));
                var area = new RectInt(cell, new Vector2Int(3, 3));
                if (!Grid.CanPlace(area, 2.5f)) continue;
                float d = Vector2.Distance(area.center, home);
                if (d > bestDistance)
                {
                    bestDistance = d;
                    best = area;
                }
            }

            return best;
        }

        private RectInt? FreeSpotNear(Vector2Int center, int radius)
        {
            for (int r = 0; r <= radius; r++)
            for (int dx = -r; dx <= r; dx++)
            for (int dz = -r; dz <= r; dz++)
            {
                if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                var area = new RectInt(center.x + dx - 1, center.y + dz - 1, 3, 3);
                if (!Grid.InBounds(area.position) || !Grid.InBounds(area.max - Vector2Int.one)) continue;
                if (Grid.CanPlace(area, 1.5f)) return area;
            }

            return null;
        }

        /// <summary>Czy wiertnia (albo kopalnia górska) stoi przy bogatym złożu w górach – wydajność ×3, wszystko trzeba wywieźć.</summary>
        public bool IsAtMountainDeposit(ModuleRuntime drill) => MountainDepositAt(drill).HasValue;

        /// <summary>Rodzaj bogatego złoża w górach przy budynku (null – nie stoi przy żadnym).</summary>
        public FindKind? MountainDepositAt(ModuleRuntime drill)
        {
            if (drill == null) return null;
            foreach (FindSite site in FindSite.All)
            {
                if (!site.IsMountainDeposit || !site.Revealed) continue;
                if (Vector3.Distance(site.transform.position, drill.transform.position) <= 12f) return site.Kind;
            }

            return null;
        }

        // ---------- Sektory ----------

        public int SectorOf(Vector2Int cell)
        {
            int size = settings.SectorSize;
            int sx = Mathf.Clamp(cell.x / size, 0, SectorsX - 1);
            int sz = Mathf.Clamp(cell.y / size, 0, SectorsZ - 1);
            return sz * SectorsX + sx;
        }

        public Vector3 SectorCenter(int sector)
        {
            int size = settings.SectorSize;
            int sx = sector % SectorsX, sz = sector / SectorsX;
            var area = new RectInt(sx * size, sz * size, Mathf.Min(size, Grid.Width - sx * size), Mathf.Min(size, Grid.Depth - sz * size));
            return Grid.AreaCenter(area);
        }

        /// <summary>Nazwa sektora jak na mapie: litera kolumny i numer wiersza, np. „C4”.</summary>
        public string SectorName(int sector)
        {
            if (sector < 0) return "?";
            return $"{(char)('A' + sector % SectorsX)}{sector / SectorsX + 1}";
        }

        public bool IsScanned(int sector) => sector >= 0 && sector < scanned.Length && scanned[sector];

        /// <summary>Najbliższy niezbadany i niezajęty sektor (-1 = brak).</summary>
        public int PickSector(Vector3 from)
        {
            int best = -1;
            float bestDistance = float.MaxValue;
            for (int s = 0; s < SectorCount; s++)
            {
                if (scanned[s] || claimed[s]) continue;
                float d = Vector3.Distance(from, SectorCenter(s));
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = s;
                }
            }

            return best;
        }

        public void ClaimSector(int sector)
        {
            if (sector >= 0 && sector < claimed.Length) claimed[sector] = true;
        }

        public void ReleaseSector(int sector)
        {
            if (sector >= 0 && sector < claimed.Length) claimed[sector] = false;
        }

        /// <summary>Dron skończył skan: sektor zbadany, znaleziska w nim się odsłaniają.</summary>
        public void CompleteScan(int sector)
        {
            if (sector < 0 || sector >= scanned.Length) return;
            claimed[sector] = false;
            if (scanned[sector]) return;
            scanned[sector] = true;
            scannedTotal++;
            ScannedByDrones++;
            story?.RaiseSignal("scan_first");

            var found = new List<string>();
            foreach (FindSite site in FindSite.All)
            {
                if (site.Revealed || site.HiddenFromDrones) continue;
                if (SectorOf(site.Area.position) != sector) continue;
                site.Reveal();
                found.Add(site.DisplayName.ToLowerInvariant());
                OnFindRevealed(site);
            }

            if (found.Count > 0)
            {
                GameSounds.Play(GameSound.Warning);
                MessageLog.Post($"Dron zeskanował sektor {SectorName(sector)}: {string.Join(", ", found)}!", 7f, true);
            }
            else
            {
                MessageLog.Post($"Dron zeskanował sektor {SectorName(sector)} – nic ciekawego. ({ScannedByDrones} zbadanych)", 3f);
            }

            if (AllScanned) MessageLog.Post("Drony zbadały całą okolicę.", 6f);
        }

        private void OnFindRevealed(FindSite site)
        {
            var program = ColonyProgram.Instance;
            switch (site.Kind)
            {
                case FindKind.StrangeRock:
                    story?.RaiseSignal("strange_rock_found");
                    program?.ChangeSupport(2f, "dron znalazł dziwną skałę");
                    break;
                case FindKind.Meteorite:
                    story?.RaiseSignal("meteorite_found");
                    program?.ChangeSupport(1f, "znaleziono meteoryt");
                    break;
                case FindKind.DiamondDeposit:
                    story?.RaiseSignal("diamonds_found");
                    program?.ChangeSupport(5f, "złoże diamentów na Marsie");
                    break;
                case FindKind.MountainDiamonds:
                    story?.RaiseSignal("mountain_diamonds_found");
                    program?.ChangeSupport(3f, "bogate złoże diamentów w górach");
                    break;
                case FindKind.MountainOre:
                    story?.RaiseSignal("mountain_ore_found");
                    program?.ChangeSupport(1f, "bogate złoże rudy w górach");
                    break;
                case FindKind.ElementDeposit:
                    story?.RaiseSignal("element_found");
                    program?.ChangeSupport(5f, "nieznany pierwiastek");
                    break;
            }
        }

        /// <summary>Jaskinia lawowa (akt VI): odsłania ją trzęsienie ziemi. Zwraca jaskinię albo null.</summary>
        public FindSite RevealCave()
        {
            foreach (FindSite site in FindSite.All)
            {
                if (site.Kind != FindKind.Cave || site.Revealed) continue;
                site.Reveal();
                story?.RaiseSignal("cave_found");
                return site;
            }

            return null;
        }

        /// <summary>Odkryte złoże danego rodzaju (najbliższe punktu), null – brak.</summary>
        public FindSite FindRevealed(FindKind kind, Vector3 near)
        {
            FindSite best = null;
            float bestDistance = float.MaxValue;
            foreach (FindSite site in FindSite.All)
            {
                if (site.Kind != kind || !site.Revealed) continue;
                float d = Vector3.Distance(near, site.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = site;
                }
            }

            return best;
        }

        /// <summary>Reguła stawiania: wiertnia tylko przy odkrytym złożu (ModuleDefinition.RequiredFind).</summary>
        private string NearFindRule(ModuleDefinition definition, RectInt area)
        {
            if (definition.RequiredFind < 0) return null;
            var kind = (FindKind)definition.RequiredFind;
            int r = definition.RequiredFindRadius;
            foreach (FindSite site in FindSite.All)
            {
                bool match = site.Kind == kind || (kind == FindKind.DiamondDeposit && site.IsDiamondDeposit);
                if (!match || !site.Revealed) continue;
                var zone = new RectInt(site.Area.x - r, site.Area.y - r, site.Area.width + 2 * r, site.Area.height + 2 * r);
                if (zone.Overlaps(area)) return null;
            }

            return $"trzeba postawić przy odkrytym złożu ({FindSite.NameOf(kind).ToLowerInvariant()}) – szukaj go dronami";
        }

        // ---------- Znaleziska ----------

        private void GenerateFinds()
        {
            if (FindSite.All.Count > 0) return; // wczytany zapis już je odtworzył
            var random = new System.Random(settings.Seed + MarsColony.World.WorldSeed.Current * 17);
            Vector2 center = rocket.Footprint.center;
            var placed = new List<Vector2>();
            int id = 0;
            foreach (FindSpawn spawn in settings.Finds)
            {
                for (int i = 0; i < spawn.count; i++)
                {
                    for (int attempt = 0; attempt < 400; attempt++)
                    {
                        double angle = random.NextDouble() * Mathf.PI * 2f;
                        float distance = Mathf.Lerp(spawn.distance.x, spawn.distance.y, (float)random.NextDouble());
                        int size = Mathf.Max(1, spawn.size);
                        var cell = new Vector2Int(Mathf.RoundToInt(center.x + Mathf.Cos((float)angle) * distance) - size / 2,
                            Mathf.RoundToInt(center.y + Mathf.Sin((float)angle) * distance) - size / 2);
                        var area = new RectInt(cell, new Vector2Int(size, size));
                        if (!Grid.InBounds(area.position) || !Grid.InBounds(area.max - Vector2Int.one)) continue;
                        if (!Grid.CanPlace(area, 2.5f)) continue;
                        bool tooClose = false;
                        foreach (Vector2 other in placed) if (Vector2.Distance(other, area.center) < 10f) tooClose = true;
                        if (tooClose) continue;

                        CreateSite(id++, spawn.kind, area);
                        placed.Add(area.center);
                        break;
                    }
                }
            }

            // Sektory przy rakiecie są znane od początku (bez liczenia do misji).
            int home = SectorOf(new Vector2Int(Mathf.RoundToInt(center.x), Mathf.RoundToInt(center.y)));
            int r = settings.KnownRadius;
            for (int dz = -r; dz <= r; dz++)
                for (int dx = -r; dx <= r; dx++)
                {
                    int sx = home % SectorsX + dx, sz = home / SectorsX + dz;
                    if (sx < 0 || sz < 0 || sx >= SectorsX || sz >= SectorsZ) continue;
                    int s = sz * SectorsX + sx;
                    if (scanned[s]) continue;
                    scanned[s] = true;
                    scannedTotal++;
                }
        }

        private FindSite CreateSite(int id, FindKind kind, RectInt area)
        {
            GameObject prefab = settings.PrefabFor(kind);
            GameObject go = prefab != null ? Instantiate(prefab, Grid.AreaCenter(area), Quaternion.Euler(0f, id * 73f % 360f, 0f), parent)
                : new GameObject();
            go.transform.SetParent(parent, true);
            go.name = FindSite.NameOf(kind);
            var site = go.AddComponent<FindSite>();
            site.Init(id, kind, area, Grid);
            return site;
        }

        // ---------- Drony ----------

        public ModuleRuntime FindDroneHome(Vector3 from, out int slot)
        {
            slot = 0;
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.DroneCapacity <= 0) continue;
                float d = Vector3.Distance(from, module.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = module;
                }
            }

            if (best != null) slot = CountHomed(best);
            return best;
        }

        private int CountHomed(ModuleRuntime station)
        {
            int n = 0;
            foreach (Drone d in drones) if (d != null && d.Home == station) n++;
            return n;
        }

        private int DroneCapacity
        {
            get
            {
                int total = 0;
                foreach (ModuleRuntime module in modules.Modules) if (module != null) total += module.DroneCapacity;
                return total;
            }
        }

        private void SpawnDrone(ModuleRuntime station)
        {
            if (settings.DronePrefab == null) return;
            GameObject go = Instantiate(settings.DronePrefab, station.transform.position, Quaternion.identity, parent);
            Drone drone = go.GetComponent<Drone>();
            if (drone == null) drone = go.AddComponent<Drone>();
            drone.Init(this, $"Dron {nextDrone++}", station, CountHomed(station));
            drones.Add(drone);
            story?.RaiseSignal("drone_built");
            MessageLog.Post($"{drone.DisplayName} gotowy – sam poleci skanować najbliższe sektory.", 5f);
        }

        // ---------- Wyprawy ----------

        public ModuleRuntime FindExpeditionHome(Vector3 from)
        {
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (!CanHostExpedition(module)) continue;
                float d = Vector3.Distance(from, module.transform.position);
                if (d < bestDistance)
                {
                    bestDistance = d;
                    best = module;
                }
            }

            return best;
        }

        private static bool CanHostExpedition(ModuleRuntime module) =>
            module != null && module.Definition.ExpeditionFromLevel > 0 && module.Level >= module.Definition.ExpeditionFromLevel;

        private void SpawnRover(ModuleRuntime garage)
        {
            if (settings.ExpeditionPrefab == null) return;
            Vector3 position = Grid.GetApproachPoint(garage.Area, rocket.transform.position, 1.2f);
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                position = hit.position;
            GameObject go = Instantiate(settings.ExpeditionPrefab, position, Quaternion.identity, parent);
            ExpeditionRover rover = go.GetComponent<ExpeditionRover>();
            if (rover == null) rover = go.AddComponent<ExpeditionRover>();
            rover.Init(this, $"Łazik ekspedycyjny {nextRover++}", garage);
            rovers.Add(rover);
            story?.RaiseSignal("expedition_rover_built");
            MessageLog.Post($"{rover.DisplayName} gotowy. Wyślij go do odkrytego znaleziska w panelu garażu.", 6f);
        }

        public void OnSampleCollected(FindSite site)
        {
            ExpeditionsDone++;
            story?.RaiseSignal("expedition_done");
            MessageLog.Post($"Wyprawa pobrała próbkę: {site.DisplayName.ToLowerInvariant()}. Łazik wraca do bazy.", 6f);
        }

        public void DeliverSample(FindKind kind)
        {
            samples.Add(kind);
            bool hasLab = false;
            foreach (ModuleRuntime module in modules.Modules) if (module != null && module.Definition.IsSampleLab) hasLab = true;
            MessageLog.Post(hasLab
                ? $"Próbka ({FindSite.NameOf(kind).ToLowerInvariant()}) trafiła do laboratorium astrobiologicznego."
                : $"Próbka ({FindSite.NameOf(kind).ToLowerInvariant()}) czeka – zbuduj laboratorium astrobiologiczne, żeby ją zbadać.", 6f);
        }

        // ---------- Laboratorium ----------

        private void AdvanceSamples(float hours)
        {
            if (samples.Count == 0 || hours <= 0f) return;
            float work = 0f;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || !module.Definition.IsSampleLab || !module.IsOperational || module.StaffPresent <= 0) continue;
                work += hours * module.StaffConsumptionFactor * module.LevelData.Production;
            }

            if (work <= 0f) return;
            sampleHours += work;
            if (sampleHours < settings.SampleHours) return;
            sampleHours = 0f;
            FindKind kind = samples[0];
            samples.RemoveAt(0);
            SamplesAnalyzed++;
            OnSampleAnalyzed(kind);
        }

        public float SampleProgress01 => settings.SampleHours > 0f ? Mathf.Clamp01(sampleHours / settings.SampleHours) : 0f;

        private void OnSampleAnalyzed(FindKind kind)
        {
            GameSounds.Play(GameSound.Warning);
            var program = ColonyProgram.Instance;
            switch (kind)
            {
                case FindKind.StrangeRock:
                    // Ślad życia #1 – transmisja z decyzją D2.
                    story?.RaiseSignal("life1");
                    MessageLog.Post("Laboratorium: w dziwnej skale są struktury, które mogą być śladem dawnego życia!", 8f, true);
                    break;
                case FindKind.Meteorite:
                    program?.ChangeSupport(4f, "badania meteorytu");
                    MessageLog.Post("Laboratorium zbadało meteoryt – dane poleciały na Ziemię.", 6f);
                    break;
                case FindKind.Cave:
                    // Ślad życia #2 – skamieniałości z jaskini (akt VI).
                    story?.RaiseSignal("fossils");
                    program?.ChangeSupport(15f, "skamieniałości z jaskini lawowej");
                    MessageLog.Post("Laboratorium: w próbkach z jaskini są skamieniałości mikroorganizmów!", 8f, true);
                    break;
            }
        }

        // ---------- Decyzja D2 (dziwna skała) ----------

        private void OnDecisionD2(int option, ColonyProgram program)
        {
            d2Option = option;
            // A – ogłoszone od razu: po 20 solach weryfikacja (50% – fałszywy alarm). B – czekamy 15 soli na potwierdzenie.
            d2ResolveSol = Clock.TotalSols + (option == 0 ? 20 : 15);
        }

        private void ResolveD2()
        {
            if (d2ResolveSol < 0 || Clock.TotalSols < d2ResolveSol) return;
            d2ResolveSol = -1;
            var program = ColonyProgram.Instance;
            if (d2Option == 0)
            {
                bool falseAlarm = UnityEngine.Random.value < 0.5f;
                if (falseAlarm)
                {
                    program?.ChangeSupport(-25f, "„ślad życia” okazał się fałszywym alarmem");
                    story?.RaiseSignal("life1_false");
                }
                else
                {
                    program?.ChangeSupport(5f, "niezależne laboratoria potwierdziły odkrycie");
                    story?.RaiseSignal("life1_confirmed");
                }
            }
            else
            {
                program?.ChangeSupport(12f, "potwierdzony ślad dawnego życia");
                story?.RaiseSignal("life1_confirmed");
            }
        }

        // ---------- Budowa ----------

        private void AdvanceBuilds(Dictionary<ModuleRuntime, float> builds, float total, float hours, Action<ModuleRuntime> spawn)
        {
            if (builds.Count == 0 || hours <= 0f) return;
            var done = new List<ModuleRuntime>();
            var keys = new List<ModuleRuntime>(builds.Keys);
            foreach (ModuleRuntime module in keys)
            {
                if (module == null)
                {
                    builds.Remove(module);
                    continue;
                }

                if (!module.IsOperational) continue;
                builds[module] += hours;
                if (builds[module] >= total) done.Add(module);
            }

            foreach (ModuleRuntime module in done)
            {
                builds.Remove(module);
                spawn(module);
            }
        }

        private static string CostText(IReadOnlyList<ResourceAmount> cost)
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in cost) if (a.Resource != null) parts.Add($"{TextFormat.Number(a.Amount)} {a.Resource.DisplayName.ToLowerInvariant()}");
            return parts.Count > 0 ? string.Join(", ", parts) : "za darmo";
        }

        // ---------- Panel budynku ----------

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (module == null || settings == null) return null;
            if (module.DroneCapacity > 0) return DescribeStation(module);
            if (module.Definition.ExpeditionFromLevel > 0) return DescribeGarage(module);
            if (module.Definition.IsSampleLab) return DescribeLab();
            return null;
        }

        private BuildingPanelInfo DescribeStation(ModuleRuntime station)
        {
            var info = new BuildingPanelInfo { Title = $"Drony: {CountHomed(station)}/{station.DroneCapacity} · zbadane sektory: {scannedTotal}/{SectorCount}" };
            var lines = new List<string>();
            foreach (Drone d in drones) if (d != null && d.Home == station) lines.Add($"{d.DisplayName}: {d.StatusText}");
            if (droneBuilds.TryGetValue(station, out float done))
                lines.Add($"Składanie drona: {Mathf.FloorToInt(done / settings.DroneBuildHours * 100f)}%" + (station.IsOperational ? "" : " (stacja stoi)"));
            if (lines.Count == 0) lines.Add("Brak dronów. Dron sam lata skanować sektory i odsłania znaleziska.");
            info.Text = string.Join("\n", lines);

            bool transport = IsTransportMode(station);
            info.Add(transport ? "Tryb: transport urobku → przełącz na skanowanie" : "Tryb: skanowanie → przełącz na transport urobku", true, () =>
            {
                if (!transportStations.Remove(station)) transportStations.Add(station);
                GameSounds.Play(GameSound.Click);
            });

            bool full = CountHomed(station) + (droneBuilds.ContainsKey(station) ? 1 : 0) >= station.DroneCapacity;
            bool canPay = Resources.CanAfford(settings.DroneCost);
            info.Add($"Zbuduj drona ({CostText(settings.DroneCost)})", !full && !droneBuilds.ContainsKey(station) && canPay, () =>
            {
                if (!Resources.TrySpend(settings.DroneCost)) return;
                droneBuilds[station] = 0f;
                GameSounds.Play(GameSound.Click);
            });
            return info;
        }

        private BuildingPanelInfo DescribeGarage(ModuleRuntime garage)
        {
            var info = new BuildingPanelInfo { Title = "Łazik ekspedycyjny" };
            if (garage.Level < garage.Definition.ExpeditionFromLevel)
            {
                info.Text = $"Ulepsz garaż do poziomu {garage.Definition.ExpeditionFromLevel}, żeby zbudować łazik ekspedycyjny " +
                            "(wyprawy po próbki do znalezisk odkrytych przez drony).";
                return info;
            }

            ExpeditionRover rover = rovers.Find(r => r != null && r.Home == garage);
            if (rover == null)
            {
                if (roverBuilds.TryGetValue(garage, out float done))
                {
                    info.Text = $"Składanie łazika: {Mathf.FloorToInt(done / settings.ExpeditionBuildHours * 100f)}%" + (garage.IsOperational ? "" : " (garaż stoi)");
                    return info;
                }

                info.Text = "Łazik jedzie do odkrytego znaleziska, pobiera próbki i wraca z nimi do bazy.";
                info.Add($"Zbuduj łazik ekspedycyjny ({CostText(settings.ExpeditionCost)})", Resources.CanAfford(settings.ExpeditionCost), () =>
                {
                    if (!Resources.TrySpend(settings.ExpeditionCost)) return;
                    roverBuilds[garage] = 0f;
                    GameSounds.Play(GameSound.Click);
                });
                return info;
            }

            info.Text = $"{rover.DisplayName}: {rover.StatusText} · wyprawy: {ExpeditionsDone}";
            if (rover.IsBusy) return info;

            int targets = 0;
            foreach (FindSite site in FindSite.All)
            {
                if (!site.Revealed || !site.NeedsExpedition || site.Visited || site.Claimed) continue;
                float distance = Vector3.Distance(rover.transform.position, site.transform.position);
                FindSite target = site;
                info.Add($"Wyprawa: {site.DisplayName} ({Mathf.RoundToInt(distance)} m)", !OutdoorBanned, () =>
                {
                    if (rover.Send(target)) MessageLog.Post($"{rover.DisplayName} wyrusza: {target.DisplayName.ToLowerInvariant()}.", 4f);
                    else MessageLog.Post("Nie da się tam dojechać.", 4f);
                });
                if (++targets >= 6) break;
            }

            if (targets == 0) info.Text += "\nBrak znalezisk do zbadania – drony muszą przeskanować więcej sektorów.";
            return info;
        }

        private BuildingPanelInfo DescribeLab()
        {
            var info = new BuildingPanelInfo { Title = "Badanie próbek" };
            info.Text = samples.Count == 0
                ? $"Brak próbek. Przywozi je łazik ekspedycyjny. Zbadane: {SamplesAnalyzed}."
                : $"Bada: {FindSite.NameOf(samples[0]).ToLowerInvariant()} – {Mathf.FloorToInt(SampleProgress01 * 100f)}%" +
                  (samples.Count > 1 ? $" · w kolejce: {samples.Count - 1}" : "") + " (praca obsady laboratorium)";
            return info;
        }

        // ---------- Zapis ----------

        [Serializable]
        private class SiteSave
        {
            public int id;
            public FindKind kind;
            public CellRect area;
            public bool revealed, visited;
        }

        [Serializable]
        private class DroneSave
        {
            public string name;
            public int home = -1;
            public DroneState state;
            public int sector = -1;
            public float scan, charge;
            public Vector3 position;
        }

        [Serializable]
        private class RoverSave
        {
            public string name;
            public int home = -1;
            public ExpeditionState state;
            public int target = -1;
            public int sample = -1;
            public float work;
            public Vector3 position;
        }

        [Serializable]
        private class BuildSave
        {
            public int module;
            public float hours;
        }

        [Serializable]
        private class State
        {
            public bool generated;
            public List<SiteSave> sites = new List<SiteSave>();
            public List<int> scanned = new List<int>();
            public int scannedByDrones;
            public List<DroneSave> drones = new List<DroneSave>();
            public List<RoverSave> rovers = new List<RoverSave>();
            public List<BuildSave> droneBuilds = new List<BuildSave>();
            public List<BuildSave> roverBuilds = new List<BuildSave>();
            public List<int> samples = new List<int>();
            public float sampleHours;
            public int expeditionsDone, samplesAnalyzed;
            public double d2ResolveSol = -1;
            public int d2Option = -1;
            public int nextDrone = 1, nextRover = 1;
            public List<int> transportStations = new List<int>();
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            EnsureSectors();
            var s = new State
            {
                generated = generated, scannedByDrones = ScannedByDrones, sampleHours = sampleHours,
                expeditionsDone = ExpeditionsDone, samplesAnalyzed = SamplesAnalyzed, d2ResolveSol = d2ResolveSol, d2Option = d2Option,
                nextDrone = nextDrone, nextRover = nextRover
            };
            foreach (FindSite site in FindSite.All)
                s.sites.Add(new SiteSave { id = site.Id, kind = site.Kind, area = new CellRect(site.Area), revealed = site.Revealed, visited = site.Visited });
            for (int i = 0; i < scanned.Length; i++) if (scanned[i]) s.scanned.Add(i);
            foreach (Drone d in drones)
            {
                if (d == null) continue;
                s.drones.Add(new DroneSave
                {
                    name = d.DisplayName, home = idOf(d.Home), state = d.State, sector = d.Sector, scan = d.ScannedHours,
                    charge = d.ChargeHours, position = d.transform.position
                });
            }

            foreach (ExpeditionRover r in rovers)
            {
                if (r == null) continue;
                s.rovers.Add(new RoverSave
                {
                    name = r.DisplayName, home = idOf(r.Home), state = r.State, target = r.Target != null ? r.Target.Id : -1,
                    sample = r.Sample.HasValue ? (int)r.Sample.Value : -1, work = r.WorkHours, position = r.transform.position
                });
            }

            foreach (KeyValuePair<ModuleRuntime, float> b in droneBuilds) s.droneBuilds.Add(new BuildSave { module = idOf(b.Key), hours = b.Value });
            foreach (KeyValuePair<ModuleRuntime, float> b in roverBuilds) s.roverBuilds.Add(new BuildSave { module = idOf(b.Key), hours = b.Value });
            foreach (FindKind k in samples) s.samples.Add((int)k);
            foreach (ModuleRuntime m in transportStations) if (m != null) s.transportStations.Add(idOf(m));
            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            EnsureSectors();
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);

            foreach (FindSite site in new List<FindSite>(FindSite.All)) site.Dispose();
            var sites = new Dictionary<int, FindSite>();
            foreach (SiteSave saved in s.sites)
            {
                FindSite site = CreateSite(saved.id, saved.kind, saved.area.ToRect());
                site.RestoreState(saved.revealed, saved.visited, saved.area.ToRect());
                sites[saved.id] = site;
            }

            generated = s.generated || s.sites.Count > 0;
            Array.Clear(scanned, 0, scanned.Length);
            Array.Clear(claimed, 0, claimed.Length);
            scannedTotal = 0;
            foreach (int i in s.scanned)
            {
                if (i < 0 || i >= scanned.Length) continue;
                scanned[i] = true;
                scannedTotal++;
            }

            ScannedByDrones = s.scannedByDrones;
            ExpeditionsDone = s.expeditionsDone;
            SamplesAnalyzed = s.samplesAnalyzed;
            sampleHours = s.sampleHours;
            d2ResolveSol = s.d2ResolveSol;
            d2Option = s.d2Option;
            nextDrone = Mathf.Max(1, s.nextDrone);
            nextRover = Mathf.Max(1, s.nextRover);

            foreach (Drone d in drones) if (d != null) Destroy(d.gameObject);
            drones.Clear();
            foreach (DroneSave saved in s.drones)
            {
                ModuleRuntime home = moduleOf(saved.home);
                if (settings.DronePrefab == null) break;
                GameObject go = Instantiate(settings.DronePrefab, saved.position, Quaternion.identity, parent);
                Drone drone = go.GetComponent<Drone>();
            if (drone == null) drone = go.AddComponent<Drone>();
                drone.Init(this, saved.name, home, home != null ? CountHomed(home) : 0);
                drone.RestoreFlight(saved.state, saved.sector, saved.scan, saved.charge, saved.position);
                drones.Add(drone);
            }

            foreach (ExpeditionRover r in rovers) if (r != null) Destroy(r.gameObject);
            rovers.Clear();
            foreach (RoverSave saved in s.rovers)
            {
                if (settings.ExpeditionPrefab == null) break;
                Vector3 position = saved.position;
                if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                    position = hit.position;
                GameObject go = Instantiate(settings.ExpeditionPrefab, position, Quaternion.identity, parent);
                ExpeditionRover rover = go.GetComponent<ExpeditionRover>();
            if (rover == null) rover = go.AddComponent<ExpeditionRover>();
                rover.Init(this, saved.name, moduleOf(saved.home));
                sites.TryGetValue(saved.target, out FindSite target);
                rover.RestoreTrip(saved.state, target, saved.sample >= 0 ? (FindKind?)saved.sample : null, saved.work);
                rovers.Add(rover);
            }

            droneBuilds.Clear();
            foreach (BuildSave b in s.droneBuilds) { ModuleRuntime m = moduleOf(b.module); if (m != null) droneBuilds[m] = b.hours; }
            roverBuilds.Clear();
            foreach (BuildSave b in s.roverBuilds) { ModuleRuntime m = moduleOf(b.module); if (m != null) roverBuilds[m] = b.hours; }
            samples.Clear();
            foreach (int k in s.samples) samples.Add((FindKind)k);
            transportStations.Clear();
            foreach (int id in s.transportStations) { ModuleRuntime m = moduleOf(id); if (m != null) transportStations.Add(m); }
        }
    }
}
