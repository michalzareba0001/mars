using System;
using System.Collections;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Events;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.Research;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using MarsColony.Vehicles;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.SaveSystem
{
    /// <summary>
    /// Zapis i wczytanie gry oraz autozapis.
    ///
    /// Zapis: zbiera stan z całej gry (czas, zasoby, budynki, połączenia, załoga, pojazdy, misja, dostawy,
    /// burze, priorytety, kamera) do SaveGame i zapisuje w slocie (SaveStorage → PlayerPrefs).
    ///
    /// Wczytanie: scena ładuje się od nowa (GameSession.LoadGame), a ten skrypt:
    ///  1. w Awake – stawia rakietę w zapisanym miejscu (lądowanie się pomija, załoga startowa się nie pojawia),
    ///  2. po pierwszej klatce (gdy teren, NavMesh i rakieta są gotowe) – odtwarza resztę świata.
    /// Zadania załogi nie są zapisywane: tablica zadań odbudowuje się sama z placów budowy, awarii itd.
    /// Astronauci i pojazdy zaczynają od nowa myśleć, co robić (bieżące czynności nie są zapisywane).
    ///
    /// DefaultExecutionOrder(-1000): Awake przed wszystkimi innymi skryptami (rakieta musi stać, zanim
    /// LandingSequence sprawdzi, czy ma lądować).
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class SaveManager : MonoBehaviour
    {
        [SerializeField] private SaveRegistry registry;

        [Header("Gra")]
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private BuildingPlacer placer;
        [SerializeField] private NetworkManager networks;
        [SerializeField] private CrewManager crew;
        [SerializeField] private Rocket rocket;
        [SerializeField] private LandingSequence landing;
        [SerializeField] private MissionController mission;
        [SerializeField] private DeliveryManager deliveries;
        [SerializeField] private EventManager events;
        [SerializeField] private RobotManager robots;
        [SerializeField] private RoverManager rovers;
        [SerializeField] private TransportManager transports;
        [SerializeField] private IsometricCameraController cameraController;
        [SerializeField] private ResearchManager research;
        [Tooltip("Fabuła – które transmisje już były")]
        [SerializeField] private StoryManager story;

        /// <summary>Zapis się udał (nazwa slotu) – menu odświeża listę.</summary>
        public event Action<string> Saved;
        /// <summary>Wczytany świat jest gotowy (menu chowa ekran „Wczytywanie…”).</summary>
        public event Action Restored;

        /// <summary>Trwa odtwarzanie świata z zapisu.</summary>
        public bool IsRestoring { get; private set; }
        /// <summary>Błąd wczytania (np. uszkodzony zapis) – menu pokazuje go na ekranie początkowym.</summary>
        public string LoadError { get; private set; } = "";

        private SaveGame pending;
        private float autosaveTimer;

        // ---------- Start sceny ----------

        private void Awake()
        {
            switch (GameSession.Mode)
            {
                case LaunchMode.LoadSave:
                    pending = SaveStorage.Read(GameSession.SlotToLoad, out string error);
                    if (pending != null)
                    {
                        IsRestoring = true;
                        // Rakieta stoi od razu – LandingSequence pominie lądowanie, a Rocket.Start zajmie pola.
                        rocket.transform.position = pending.rocketPosition;
                        rocket.gameObject.SetActive(true);
                        break;
                    }

                    LoadError = $"Nie udało się wczytać gry: {error}";
                    GameSession.Mode = LaunchMode.MainMenu;
                    if (!rocket.gameObject.activeSelf) landing.WaitForMenu = true;
                    break;
                case LaunchMode.NewGame:
                    GameSession.Mode = LaunchMode.Playing;
                    break;
                case LaunchMode.MainMenu:
                    // Rakieta włączona na scenie = tryb testowy (bez menu i lądowania).
                    if (rocket.gameObject.activeSelf) GameSession.Mode = LaunchMode.Playing;
                    else landing.WaitForMenu = true;
                    break;
            }
        }

        private IEnumerator Start()
        {
            if (pending == null) yield break;

            // Czas stoi, dopóki świat nie jest gotowy.
            clock.Pause();
            // Złoża od razu – inaczej łaziki wylosowałyby nowe w pierwszej klatce.
            rovers.RestoreDeposits(pending.deposits);
            // Jedna klatka: teren, NavMesh (NavMeshBaker.Start) i rakieta (Rocket.Start) są wtedy gotowe.
            yield return null;

            SaveGame game = pending;
            pending = null;
            string slot = GameSession.SlotToLoad;
            try
            {
                Restore(game);
                if (!game.farDeposits) AddFarDeposits(game);
            }
            catch (Exception e)
            {
                Debug.LogError($"Błąd przy odtwarzaniu zapisu: {e}");
            }
            finally
            {
                MessageLog.Muted = false;
                GameSounds.Muted = false;
                IsRestoring = false;
                GameSession.Mode = LaunchMode.Playing;
            }

            clock.SetNormalSpeed();
            MessageLog.Post($"Wczytano: {SaveStorage.SlotTitle(slot)} – {clock.FormatTime()}.", 5f);
            Restored?.Invoke();
        }

        /// <summary>Starszy zapis miał złoża tylko przy lądowaniu – dokładamy dalekie, omijając budynki, kable, rury i tory.</summary>
        private void AddFarDeposits(SaveGame game)
        {
            var linkCells = new HashSet<Vector2Int>();
            foreach (LinkSave link in game.links)
            {
                for (int c = 0; c + 1 < link.cells.Count; c += 2) linkCells.Add(new Vector2Int(link.cells[c], link.cells[c + 1]));
            }

            rovers.SpawnFarDeposits(linkCells);
        }

        // ---------- Autozapis ----------

        private void Update()
        {
            int minutes = GameSettings.AutosaveMinutes;
            if (minutes <= 0 || GameSession.Mode != LaunchMode.Playing || clock.Speed == GameSpeed.Paused) return;

            // Liczymy prawdziwy czas grania (bez pauzy, niezależnie od ×3).
            autosaveTimer += Time.unscaledDeltaTime;
            if (autosaveTimer < minutes * 60f || !CanSave(out _)) return;
            autosaveTimer = 0f;
            if (Save(SaveStorage.AutoSlot, out _)) MessageLog.Post("Autozapis.", 2f);
        }

        /// <summary>Telefon: gra schodzi w tło (przełączenie aplikacji) – autozapis na wszelki wypadek.</summary>
        private void OnApplicationPause(bool paused)
        {
            if (!paused || !Application.isMobilePlatform || GameSettings.AutosaveMinutes <= 0) return;
            if (CanSave(out _)) Save(SaveStorage.AutoSlot, out _);
        }

        // ---------- Zapis ----------

        /// <summary>Czy teraz można zapisać grę (reason = dlaczego nie, do pokazania graczowi).</summary>
        public bool CanSave(out string reason)
        {
            reason = "";
            if (IsRestoring)
            {
                reason = "Trwa wczytywanie.";
                return false;
            }

            if (!landing.IsFinished || crew.Members.Count == 0)
            {
                reason = "Zapis będzie możliwy po wylądowaniu rakiety.";
                return false;
            }

            if (mission.IsOver)
            {
                reason = "Gra się skończyła – nie ma czego zapisać.";
                return false;
            }

            if (!deliveries.CanSaveNow)
            {
                reason = "Statek właśnie ląduje – zapisz za chwilę.";
                return false;
            }

            return true;
        }

        /// <summary>Zapisuje grę w slocie. Zwraca false (error = powód), gdy się nie udało.</summary>
        public bool Save(string slot, out string error)
        {
            if (!CanSave(out error)) return false;

            SaveGame game;
            try
            {
                game = Capture();
            }
            catch (Exception e)
            {
                Debug.LogError($"Błąd przy zbieraniu stanu gry: {e}");
                error = "Nie udało się zebrać stanu gry.";
                return false;
            }

            var info = new SaveInfo
            {
                savedAt = DateTime.Now.ToBinary(),
                time = clock.FormatTime(),
                population = crew.AliveCount,
                buildings = game.buildings.Count,
                mission = mission.Current != null ? mission.Current.Title : "Wszystkie misje wykonane"
            };
            if (!SaveStorage.Write(slot, game, info, out string storageError))
            {
                error = $"Nie udało się zapisać ({storageError}).";
                return false;
            }

            if (slot != SaveStorage.AutoSlot) autosaveTimer = 0f; // świeży zapis ręczny – autozapis może poczekać
            Saved?.Invoke(slot);
            return true;
        }

        private SaveGame Capture()
        {
            var game = new SaveGame
            {
                totalSols = clock.TotalSols,
                rocketPosition = rocket.transform.position,
                worldSeed = MarsColony.World.WorldSeed.Current,
                mapCells = MarsColony.World.WorldSeed.MapCells
            };
            var ids = new Dictionary<GameObject, int> { [rocket.gameObject] = 0 };
            var keys = new Dictionary<GameObject, string> { [rocket.gameObject] = "b0" };
            int IdOf(ModuleRuntime module) => module != null && ids.TryGetValue(module.gameObject, out int id) ? id : -1;

            ModuleRuntime rocketModule = rocket.GetComponent<ModuleRuntime>();
            if (rocketModule != null) game.rocket = rocketModule.CaptureState();

            foreach (ResourceDefinition resource in resources.Resources)
            {
                if (resource != null) game.resources.Add(new AmountSave { resource = resource.name, amount = resources.GetAmount(resource) });
            }

            // Budynki: gospodarz zawsze przed segmentem do niego podpiętym.
            foreach (PlacedBuilding building in OrderedBuildings())
            {
                GameObject go = building.gameObject;
                var saved = new BuildingSave
                {
                    definition = building.Definition.name,
                    area = new CellRect(building.Area),
                    rotationY = go.transform.eulerAngles.y
                };

                if (building.AttachedTo != null && building.AttachedTo.Owner != null
                                                && ids.TryGetValue(building.AttachedTo.Owner.gameObject, out int host))
                {
                    saved.host = host;
                    saved.hostDirection = building.AttachedTo.Direction;
                    saved.hostCell = building.AttachedTo.Cell;
                    saved.hasHostCell = true;
                }

                var site = go.GetComponent<ConstructionSite>();
                var salvage = go.GetComponent<Salvageable>();
                var module = go.GetComponent<ModuleRuntime>();
                if (salvage != null)
                {
                    saved.phase = BuildingPhase.Demolishing;
                    saved.salvage = salvage.CaptureState();
                }
                else if (site != null && !site.IsComplete)
                {
                    saved.phase = BuildingPhase.Construction;
                    saved.workDone = site.WorkDone;
                }
                else if (module != null)
                {
                    saved.phase = BuildingPhase.Working;
                    saved.module = module.CaptureState();
                }
                else
                {
                    continue; // nie wiadomo, w jakim jest stanie – pomijamy
                }

                var cemetery = go.GetComponent<Cemetery>();
                if (cemetery != null) saved.graves.AddRange(cemetery.Buried);

                game.buildings.Add(saved);
                ids[go] = game.buildings.Count;
                keys[go] = "b" + game.buildings.Count;
            }

            foreach (NetworkLink link in networks.Links)
            {
                if (link == null || !ids.TryGetValue(link.A, out int a) || !ids.TryGetValue(link.B, out int b)) continue;
                var saved = new LinkSave
                {
                    definition = link.Definition.name,
                    a = a,
                    b = b,
                    paidCost = link.PaidCost,
                    workDone = link.WorkDone,
                    workRequired = link.WorkRequired,
                    dismantling = link.IsDismantling
                };
                foreach (Vector2Int cell in link.Cells)
                {
                    saved.cells.Add(cell.x);
                    saved.cells.Add(cell.y);
                }

                keys[link.gameObject] = "l" + game.links.Count;
                game.links.Add(saved);
            }

            foreach (SupplyCapsule capsule in FindObjectsByType<SupplyCapsule>())
            {
                if (capsule == null || capsule.Definition == null) continue;
                var salvage = capsule.GetComponent<Salvageable>();
                var saved = new CapsuleSave
                {
                    look = capsule.Definition.Look.name,
                    displayName = capsule.Definition.DisplayName,
                    packageCount = capsule.Definition.PackageCount,
                    packagesLeft = capsule.PackagesLeft,
                    area = new CellRect(capsule.Area),
                    position = capsule.transform.position,
                    rotation = capsule.transform.rotation,
                    hasSalvage = salvage != null
                };
                foreach (ResourceAmount a in capsule.Definition.Cargo) saved.cargo.Add(ToSave(a));
                if (salvage != null) saved.salvage = salvage.CaptureState();
                else if (capsule.PackagesLeft <= 0) continue; // pusta i bez rozbiórki – nic po niej

                keys[capsule.gameObject] = "c" + game.capsules.Count;
                game.capsules.Add(saved);
            }

            foreach (Salvageable salvage in Salvageable.Active)
            {
                if (salvage == null || !salvage.IsWreck) continue;
                keys[salvage.gameObject] = "w" + game.wrecks.Count;
                game.wrecks.Add(new WreckSave
                {
                    position = salvage.transform.position,
                    rotation = salvage.transform.rotation,
                    area = new CellRect(salvage.Area),
                    salvage = salvage.CaptureState()
                });
            }

            rovers.CaptureDeposits(game.deposits);
            game.farDeposits = true;

            // Ciała niesione na cmentarz zapisujemy przy niosącym (jako leżące w tym miejscu).
            var carriedBodies = new HashSet<Astronaut>();
            foreach (Astronaut a in crew.Members)
            {
                if (a != null && a.CarriedPackage is BodyPackage b && b.Body != null) carriedBodies.Add(b.Body);
            }

            foreach (Astronaut astronaut in crew.Members)
            {
                if (astronaut == null || astronaut.IsBuried || carriedBodies.Contains(astronaut)) continue;
                AstronautSave saved = astronaut.CaptureState();
                saved.workplace = IdOf(astronaut.Workplace);
                game.crew.Add(saved);

                if (astronaut.CarriedPackage is BodyPackage body && body.Body != null)
                {
                    AstronautSave corpse = body.Body.CaptureState();
                    corpse.position = astronaut.transform.position;
                    game.crew.Add(corpse);
                }
            }

            game.childCounter = crew.ChildCounter;
            if (research != null) game.research = research.CaptureState();
            if (story != null) game.storyPlayed = story.CaptureState();
            game.birthPeriod = crew.BirthPeriod;
            game.birthsInPeriod = crew.BirthsInPeriod;
            game.fallen.AddRange(crew.Fallen);
            game.robots = robots.CaptureState(IdOf);
            game.rovers = rovers.CaptureState(IdOf);
            game.transports = transports.CaptureState(IdOf);
            rovers.CaptureFreeRovers(IdOf, game.freeRoverGranted, game.freeRoverBuilds);
            game.missionIndex = mission.MissionIndex;
            game.missionId = mission.MissionId;
            game.delivery = deliveries.CaptureState(IdOf);
            game.events = events.CaptureState();
            foreach (ISaveExtension extension in SaveExtensions.All)
            {
                game.extensions.Add(new ExtensionSave { key = extension.SaveKey, state = extension.Capture(IdOf) });
            }

            foreach (GameObject target in crew.PriorityTargets)
            {
                if (target != null && keys.TryGetValue(target, out string key)) game.priorities.Add(key);
            }

            if (cameraController != null)
            {
                cameraController.GetView(out Vector3 position, out float zoom, out float yaw);
                game.camera = new CameraSave { position = position, zoom = zoom, yaw = yaw };
            }

            return game;
        }

        /// <summary>Budynki w kolejności budowy, z gospodarzami przed podpiętymi do nich segmentami.</summary>
        private List<PlacedBuilding> OrderedBuildings()
        {
            var all = new List<PlacedBuilding>();
            Transform parent = placer.BuildingsParent;
            if (parent != null)
            {
                foreach (Transform child in parent)
                {
                    var building = child.GetComponent<PlacedBuilding>();
                    if (building != null && building.Definition != null) all.Add(building);
                }
            }
            else
            {
                all.AddRange(FindObjectsByType<PlacedBuilding>());
            }

            var ordered = new List<PlacedBuilding>();
            var placed = new HashSet<GameObject> { rocket.gameObject };
            bool progress = true;
            while (all.Count > 0 && progress)
            {
                progress = false;
                for (int i = 0; i < all.Count; i++)
                {
                    PlacedBuilding building = all[i];
                    GameObject host = building.AttachedTo != null && building.AttachedTo.Owner != null
                        ? building.AttachedTo.Owner.gameObject
                        : null;
                    if (host != null && !placed.Contains(host)) continue;
                    ordered.Add(building);
                    placed.Add(building.gameObject);
                    all.RemoveAt(i--);
                    progress = true;
                }
            }

            return ordered;
        }

        // ---------- Wczytanie ----------

        private void Restore(SaveGame game)
        {
            MessageLog.Muted = true;
            GameSounds.Muted = true;

            clock.RestoreTime(game.totalSols);
            var objects = new List<GameObject> { rocket.gameObject };
            var keys = new Dictionary<string, GameObject> { ["b0"] = rocket.gameObject };
            ModuleRuntime ModuleOf(int id) => id >= 0 && id < objects.Count && objects[id] != null
                ? objects[id].GetComponent<ModuleRuntime>()
                : null;

            // Rakieta ma swój poziom jak każdy budynek.
            ModuleRuntime rocketModule = rocket.GetComponent<ModuleRuntime>();
            if (rocketModule != null)
            {
                modules.RestoreLevel(rocketModule, game.rocket.level);
                rocketModule.RestoreState(game.rocket);
            }

            foreach (BuildingSave saved in game.buildings)
            {
                GameObject go = RestoreBuilding(saved, objects);
                objects.Add(go);
                if (go != null) keys["b" + (objects.Count - 1)] = go;
            }

            for (int i = 0; i < game.links.Count; i++)
            {
                LinkSave saved = game.links[i];
                LinkDefinition definition = registry.Link(saved.definition);
                GameObject a = saved.a >= 0 && saved.a < objects.Count ? objects[saved.a] : null;
                GameObject b = saved.b >= 0 && saved.b < objects.Count ? objects[saved.b] : null;
                var path = new List<Vector2Int>();
                for (int c = 0; c + 1 < saved.cells.Count; c += 2) path.Add(new Vector2Int(saved.cells[c], saved.cells[c + 1]));
                // Połączenie gotowe w chwili zapisu zostaje gotowe, nawet gdy zmieniła się cena pracy (dopłata za długie trasy).
                float work = saved.workDone;
                if (definition != null && !saved.dismantling)
                {
                    float required = saved.workRequired > 0f ? saved.workRequired : path.Count * definition.BuildHoursPerCell;
                    if (work >= required - 0.001f) work = float.MaxValue;
                }

                NetworkLink link = networks.RestoreLink(definition, a, b, path, saved.paidCost, work, saved.dismantling);
                if (link != null) keys["l" + i] = link.gameObject;
                else Debug.LogWarning($"Zapis: pominięto połączenie {saved.definition} ({saved.a}–{saved.b}).");
            }

            for (int i = 0; i < game.capsules.Count; i++)
            {
                GameObject go = RestoreCapsule(game.capsules[i]);
                if (go != null) keys["c" + i] = go;
            }

            for (int i = 0; i < game.wrecks.Count; i++)
            {
                WreckSave saved = game.wrecks[i];
                deliveries.RestoreWreck(saved, ToAmounts(saved.salvage.yields));
            }

            // Wraki są „aktywne” w kolejności odtwarzania – klucze nadajemy po wszystkich.
            int wreckIndex = 0;
            foreach (Salvageable salvage in Salvageable.Active)
            {
                if (salvage != null && salvage.IsWreck) keys["w" + wreckIndex++] = salvage.gameObject;
            }

            // Zasoby po budynkach (magazyny już działają) i przed załogą.
            foreach (AmountSave saved in game.resources)
            {
                ResourceDefinition resource = registry.Resource(saved.resource);
                if (resource != null) resources.RestoreAmount(resource, saved.amount);
            }

            foreach (AstronautSave saved in game.crew) RestoreAstronaut(saved, ModuleOf);
            crew.ChildCounter = game.childCounter;
            if (research != null) research.RestoreState(game.research);
            crew.RestoreBirths(game.birthPeriod, game.birthsInPeriod);
            crew.RestoreFallen(game.fallen);

            foreach (VehicleSave vehicle in game.robots.vehicles) vehicle.position = OnNavMesh(vehicle.position);
            foreach (VehicleSave vehicle in game.rovers.vehicles) vehicle.position = OnNavMesh(vehicle.position);
            foreach (VehicleSave vehicle in game.transports.vehicles) vehicle.position = OnNavMesh(vehicle.position);
            robots.RestoreState(game.robots, ModuleOf);
            rovers.RestoreState(game.rovers, ModuleOf, game.freeRoverGranted, game.freeRoverBuilds);
            transports.RestoreState(game.transports, ModuleOf);

            mission.RestoreMission(game.missionIndex, game.missionId);
            if (story != null) story.RestoreState(game.storyPlayed);
            deliveries.RestoreState(game.delivery, ModuleOf);
            events.RestoreState(game.events);
            foreach (ISaveExtension extension in SaveExtensions.All)
            {
                ExtensionSave saved = game.extensions != null ? game.extensions.Find(e => e.key == extension.SaveKey) : null;
                extension.Restore(saved != null ? saved.state : null, ModuleOf);
            }

            var priorities = new List<GameObject>();
            foreach (string key in game.priorities)
            {
                if (keys.TryGetValue(key, out GameObject target) && target != null) priorities.Add(target);
            }

            crew.RestorePriorities(priorities);

            if (cameraController != null && game.camera.zoom > 0f)
            {
                cameraController.SetView(game.camera.position, game.camera.zoom, game.camera.yaw);
            }

            modules.Recalculate();
        }

        private GameObject RestoreBuilding(BuildingSave saved, List<GameObject> objects)
        {
            ModuleDefinition definition = registry.Module(saved.definition);
            if (definition == null)
            {
                Debug.LogWarning($"Zapis: nieznany budynek „{saved.definition}” – pominięto.");
                return null;
            }

            BaseSegment.Connector connector = null;
            if (saved.host >= 0 && saved.host < objects.Count && objects[saved.host] != null)
            {
                var host = objects[saved.host].GetComponent<BaseSegment>();
                if (host != null)
                {
                    foreach (BaseSegment.Connector c in host.Connectors)
                    {
                        if (c.Direction != saved.hostDirection) continue;
                        // Kilka złączy na boku (centrum kolonii) – wybieramy to z zapisanego pola.
                        if (connector == null || (saved.hasHostCell && c.Cell == saved.hostCell)) connector = c;
                    }
                }
            }

            RectInt area = saved.area.ToRect();
            float work = saved.phase == BuildingPhase.Construction ? saved.workDone : definition.BuildHours;
            GameObject go = placer.RestoreBuilding(definition, area, Quaternion.Euler(0f, saved.rotationY, 0f), connector, work);
            if (go == null || saved.phase == BuildingPhase.Construction) return go;

            ModuleRuntime module = go.GetComponent<ModuleRuntime>();
            if (module == null) return go;
            modules.RestoreLevel(module, saved.module.level);
            modules.SetRecipe(module, saved.module.recipe, false);
            module.RestoreState(saved.module);
            var cemetery = go.GetComponent<Cemetery>();
            if (cemetery != null) cemetery.RestoreGraves(saved.graves);
            if (saved.phase != BuildingPhase.Demolishing) return go;

            // Rozbiórka w toku – jak w BuildingDemolisher: segment bez złączy, moduł wyłączony, praca do zrobienia.
            var segment = go.GetComponent<BaseSegment>();
            if (segment != null) segment.Retire();
            modules.RemoveModule(module);
            var salvage = go.AddComponent<Salvageable>();
            salvage.Init(saved.salvage.name, area, new[] { area }, grid, resources, ToAmounts(saved.salvage.yields),
                saved.salvage.hoursTotal, false);
            salvage.Configure(saved.salvage.priority, saved.salvage.label);
            salvage.RestoreProgress(saved.salvage.hoursLeft);
            return go;
        }

        private GameObject RestoreCapsule(CapsuleSave saved)
        {
            CapsuleDefinition look = registry.Capsule(saved.look);
            if (look == null || look.Prefab == null)
            {
                Debug.LogWarning($"Zapis: nieznana kapsuła „{saved.look}” – pominięto.");
                return null;
            }

            CapsuleDefinition definition = CapsuleDefinition.CreateRuntime(saved.displayName, look, ToAmounts(saved.cargo), saved.packageCount);
            RectInt area = saved.area.ToRect();
            GameObject go = Instantiate(definition.Prefab, saved.position, saved.rotation, deliveries.ContainersParent);
            var capsule = go.GetComponent<SupplyCapsule>();
            if (capsule == null) capsule = go.AddComponent<SupplyCapsule>();
            capsule.RestoreLanded(definition, area, saved.position, saved.rotation, saved.packagesLeft);
            grid.Occupy(area, capsule);
            NavObstacle.AddFor(go, grid, area);

            if (saved.hasSalvage)
            {
                var salvage = go.AddComponent<Salvageable>();
                salvage.Init(saved.salvage.name, area, new[] { area }, grid, resources, ToAmounts(saved.salvage.yields),
                    saved.salvage.hoursTotal, false);
                salvage.Configure(saved.salvage.priority, saved.salvage.label);
                salvage.RestoreProgress(saved.salvage.hoursLeft);
            }

            return go;
        }

        private void RestoreAstronaut(AstronautSave saved, Func<int, ModuleRuntime> moduleOf)
        {
            var member = new CrewSettings.CrewMember
            {
                name = saved.name,
                specialization = saved.child ? null : registry.Specialization(saved.specialization)
            };

            // Niepochowane ciało: leży tam, gdzie było (bez komunikatów i spadku morale).
            if (saved.dead)
            {
                crew.RestoreBody(member, OnNavMesh(saved.position), saved.yaw, saved.bodyInside, saved.bodyLaidOut);
                return;
            }

            Astronaut astronaut = crew.AddMember(member, OnNavMesh(saved.position), saved.child);
            if (saved.child && !string.IsNullOrEmpty(saved.specialization))
                astronaut.PlannedSpecialization = registry.Specialization(saved.specialization);
            CargoPackage package = saved.carrying
                ? new CargoPackage(saved.carriedFrom, new List<ResourceAmount>(ToAmounts(saved.carried)))
                : null;
            astronaut.RestoreState(saved, package);
            ConditionDefinition condition = crew.Medical != null ? crew.Medical.Find(saved.condition) : null;
            if (condition != null) astronaut.RestoreCondition(condition, saved.treatmentLeft, saved.treatmentTotal);

            ModuleRuntime workplace = moduleOf(saved.workplace);
            if (workplace != null) crew.AssignWorkplace(astronaut, workplace);
        }

        // ---------- Pomocnicze ----------

        /// <summary>Punkt na NavMesh blisko zapisanej pozycji (w środku budynku albo pod nim może go nie być).</summary>
        private Vector3 OnNavMesh(Vector3 position)
        {
            if (NavMesh.SamplePosition(position, out NavMeshHit hit, 6f, NavMesh.AllAreas)) return hit.position;
            Vector3 nearRocket = grid.GetApproachPoint(rocket.Footprint, position);
            return NavMesh.SamplePosition(nearRocket, out hit, 6f, NavMesh.AllAreas) ? hit.position : nearRocket;
        }

        private static AmountSave ToSave(ResourceAmount amount) =>
            new AmountSave { resource = amount.Resource != null ? amount.Resource.name : "", amount = amount.Amount };

        private ResourceAmount[] ToAmounts(List<AmountSave> list)
        {
            var result = new List<ResourceAmount>();
            foreach (AmountSave saved in list)
            {
                ResourceDefinition resource = registry.Resource(saved.resource);
                if (resource != null) result.Add(new ResourceAmount(resource, saved.amount));
            }

            return result.ToArray();
        }
    }
}
