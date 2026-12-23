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
    /// Roboty budowlano-naprawcze:
    ///  - limit = suma „robotCapacity” zbudowanych budynków (fabryka robotów 4),
    ///  - budowa: gracz zleca ją w panelu fabryki (płaci od razu), fabryka składa robota, gdy ma obsługę,
    ///  - przydział pracy: robot bierze z tablicy załogi budowę, ulepszenie, układanie kabla/rury, naprawę
    ///    albo czyszczenie paneli – najbliższe i takie, przy którym pracuje najmniej innych robotów,
    ///  - stanowiska: budynek obsługiwany przez roboty (wiertnia) dostaje wolnego robota na stałe (PickPost).
    /// Liczby: RobotSettings.
    /// </summary>
    public class RobotManager : MonoBehaviour
    {
        [SerializeField] private RobotSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private CrewManager crew;
        [Tooltip("Łaziki transportowe – podwożą roboty na dalekie budowy (może być puste)")]
        [SerializeField] private TransportManager transport;
        [Tooltip("Rodzic robotów (porządek w Hierarchy)")]
        [SerializeField] private Transform parent;

        public RobotSettings Settings => settings;
        public SolClock Clock => clock;
        public ResourceManager Resources => resources;
        public IReadOnlyList<Robot> Robots => robots;
        public TransportManager Transport => transport;
        public BuildGrid Grid => grid;

        private readonly List<Robot> robots = new List<Robot>();
        private readonly Dictionary<ModuleRuntime, float> builds = new Dictionary<ModuleRuntime, float>();
        private readonly Dictionary<CrewTask, int> claims = new Dictionary<CrewTask, int>();
        private int nextNumber = 1;

        public int Capacity
        {
            get
            {
                int total = 0;
                foreach (ModuleRuntime module in modules.Modules)
                {
                    if (module != null) total += module.RobotCapacity;
                }

                return total;
            }
        }

        public int CountWithBuilds => robots.Count + builds.Count;

        private void OnEnable() => MarsColony.Mission.ProgressCounters.Register("robots", () => robots.Count);

        private void OnDisable() => MarsColony.Mission.ProgressCounters.Unregister("robots");

        private void Update() => AdvanceBuilds();

        /// <summary>
        /// Roboty z pierwszej rakiety (RobotSettings.StartingRobots) – wysiadają po lądowaniu obok rakiety.
        /// Tylko w nowej grze: po wczytaniu zapisu roboty odtwarza RestoreState.
        /// </summary>
        public void SpawnStarting(Vector3 near)
        {
            if (settings == null || settings.Prefab == null) return;
            for (int i = 0; i < settings.StartingRobots; i++)
            {
                Vector3 position = near + Quaternion.Euler(0f, 140f + i * 40f, 0f) * Vector3.forward * 6f;
                if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 6f, UnityEngine.AI.NavMesh.AllAreas))
                    position = hit.position;
                GameObject go = Instantiate(settings.Prefab, position, Quaternion.identity, parent);
                var robot = go.GetComponent<Robot>();
                if (robot == null) robot = go.AddComponent<Robot>();
                robot.Init(this, $"Robot {nextNumber++}");
                robots.Add(robot);
            }

            if (settings.StartingRobots > 0)
                MessageLog.Post("Z rakiety wyjechał robot pomocniczy: sam buduje, kładzie kable i rury i naprawia (także w burzy). " +
                                "Ludzi jest mało – niech obsługują budynki, a budowę zostawcie robotom.", 12f);
        }

        // ---------- Budowa robotów ----------

        public bool IsBuilding(ModuleRuntime factory) => factory != null && builds.ContainsKey(factory);

        public float BuildProgress01(ModuleRuntime factory) =>
            factory != null && builds.TryGetValue(factory, out float done) ? Mathf.Clamp01(done / settings.BuildHours) : 0f;

        public bool CanOrder(ModuleRuntime factory, out string reason)
        {
            reason = "";
            if (factory == null || !factory.Definition.BuildsRobots) return false;
            if (IsBuilding(factory))
            {
                reason = "Fabryka już składa robota.";
                return false;
            }

            if (CountWithBuilds >= Capacity)
            {
                reason = $"Limit robotów: {Capacity} – ulepsz fabrykę albo zbuduj kolejną.";
                return false;
            }

            if (!resources.CanAfford(settings.Cost))
            {
                reason = $"Brakuje: {resources.DescribeMissing(settings.Cost)}.";
                return false;
            }

            return true;
        }

        public bool Order(ModuleRuntime factory)
        {
            if (!CanOrder(factory, out string reason))
            {
                if (!string.IsNullOrEmpty(reason)) MessageLog.Post(reason, 4f);
                return false;
            }

            if (!resources.TrySpend(settings.Cost)) return false;
            builds[factory] = 0f;
            MessageLog.Post($"{factory.Definition.DisplayName}: składanie robota – potrzebna obsługa fabryki.", 5f);
            return true;
        }

        private void AdvanceBuilds()
        {
            if (builds.Count == 0) return;
            float hours = clock.DeltaSols * 24f;
            var done = new List<ModuleRuntime>();
            foreach (ModuleRuntime factory in new List<ModuleRuntime>(builds.Keys))
            {
                if (factory == null)
                {
                    builds.Remove(factory);
                    foreach (ResourceAmount a in settings.Cost) resources.Add(a.Resource, a.Amount);
                    MessageLog.Post("Fabryka rozebrana – składanie robota przerwane, materiały wróciły do magazynu.", 5f);
                    continue;
                }

                if (!factory.IsOperational || !factory.IsStaffed) continue;
                builds[factory] += hours * Mathf.Max(0.1f, factory.VehicleBuildSpeed);
                if (builds[factory] >= settings.BuildHours) done.Add(factory);
            }

            foreach (ModuleRuntime factory in done)
            {
                builds.Remove(factory);
                Spawn(factory);
            }
        }

        private void Spawn(ModuleRuntime factory)
        {
            if (settings.Prefab == null) return;
            Vector3 position = grid.GetApproachPoint(factory.Area, grid.AreaCenter(factory.Area) + Vector3.back * 10f, 1f);
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                position = hit.position;

            GameObject go = Instantiate(settings.Prefab, position, Quaternion.identity, parent);
            var robot = go.GetComponent<Robot>();
            if (robot == null) robot = go.AddComponent<Robot>();
            robot.Init(this, $"Robot {nextNumber++}");
            robots.Add(robot);
            MessageLog.Post($"{robot.DisplayName} gotowy – zajmie się budową i naprawami (także w czasie burzy).", 6f);
            GameSounds.Play(GameSound.Complete);
        }

        // ---------- Zapis gry ----------

        public SaveSystem.VehiclesSave CaptureState(System.Func<ModuleRuntime, int> idOf)
        {
            var state = new SaveSystem.VehiclesSave { nextNumber = nextNumber };
            foreach (Robot robot in robots)
            {
                if (robot == null) continue;
                state.vehicles.Add(new SaveSystem.VehicleSave
                {
                    name = robot.DisplayName,
                    position = robot.transform.position,
                    rotationY = robot.transform.eulerAngles.y
                });
            }

            foreach (KeyValuePair<ModuleRuntime, float> build in builds)
            {
                if (build.Key != null) state.builds.Add(new SaveSystem.VehicleBuildSave { building = idOf(build.Key), hours = build.Value });
            }

            return state;
        }

        public void RestoreState(SaveSystem.VehiclesSave state, System.Func<int, ModuleRuntime> moduleOf)
        {
            nextNumber = Mathf.Max(1, state.nextNumber);
            foreach (SaveSystem.VehicleBuildSave build in state.builds)
            {
                ModuleRuntime factory = moduleOf(build.building);
                if (factory != null) builds[factory] = build.hours;
            }

            if (settings.Prefab == null) return;
            foreach (SaveSystem.VehicleSave saved in state.vehicles)
            {
                GameObject go = Instantiate(settings.Prefab, saved.position, Quaternion.Euler(0f, saved.rotationY, 0f), parent);
                var robot = go.GetComponent<Robot>();
                if (robot == null) robot = go.AddComponent<Robot>();
                robot.Init(this, saved.name);
                robots.Add(robot);
            }
        }

        // ---------- Praca ----------

        /// <summary>Czy robot umie wykonać to zadanie (budowa, ulepszenie, kable/rury, naprawa, czyszczenie).</summary>
        public static bool CanDo(CrewTask task) =>
            task is BuildTask || task is UpgradeTask || task is LinkBuildTask || task is RepairTask;

        /// <summary>Najlepsze zadanie dla robota: najbliższe, przy którym pracuje najmniej innych robotów.</summary>
        public CrewTask PickTask(Robot robot)
        {
            CrewTask best = null;
            float bestScore = float.MaxValue;
            Vector3 from = robot.transform.position;
            foreach (CrewTask task in crew.Board)
            {
                if (!CanDo(task) || !task.IsValid || task.IsComplete) continue;
                claims.TryGetValue(task, out int taken);
                if (taken >= 2) continue; // najwyżej dwa roboty przy jednym zadaniu
                float score = Vector3.Distance(from, task.GetWorkPosition(from)) + taken * 25f + task.Workers.Count * 10f
                              - task.BasePriority * 0.2f
                              - (crew.IsPriority(task) ? 500f : 0f); // priorytet gracza – najpierw, nawet z daleka
                if (score < bestScore)
                {
                    bestScore = score;
                    best = task;
                }
            }

            return best;
        }

        internal void Claim(CrewTask task, Robot robot)
        {
            claims.TryGetValue(task, out int taken);
            claims[task] = taken + 1;
        }

        internal void Release(CrewTask task, Robot robot)
        {
            if (!claims.TryGetValue(task, out int taken)) return;
            if (taken <= 1) claims.Remove(task);
            else claims[task] = taken - 1;
        }

        /// <summary>
        /// Stanowisko dla robota: najbliższy budynek obsługiwany przez roboty (np. wiertnia), w którym brakuje obsady.
        /// Robot jedzie tam i zostaje na stałe (Robot.Post). Null – brak wolnych stanowisk.
        /// </summary>
        public ModuleRuntime PickPost(Robot robot)
        {
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || !module.Definition.RobotOperated) continue;
                int taken = 0;
                foreach (Robot other in robots) if (other != null && other != robot && other.Post == module) taken++;
                if (taken >= module.MaxWorkers) continue;
                float distance = Vector3.Distance(robot.transform.position, module.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = module;
                }
            }

            return best;
        }

        /// <summary>Gdzie robot czeka bez pracy: przy najbliższej fabryce robotów.</summary>
        public Vector3? ParkingPoint(Vector3 from)
        {
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.Definition.RobotCapacity <= 0) continue;
                float distance = Vector3.Distance(from, module.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = module;
                }
            }

            return best != null ? grid.GetApproachPoint(best.Area, from, 1f) : (Vector3?)null;
        }

        private void OnDestroy()
        {
            foreach (Robot robot in robots)
            {
                if (robot != null) Destroy(robot.gameObject);
            }
        }
    }
}
