using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Łaziki transportowe:
    ///  - limit = suma „transportCapacity” zbudowanych budynków (fabryka robotów 2),
    ///  - budowa w fabryce robotów (gracz zleca w panelu fabryki, fabryka składa z obsługą),
    ///  - podwózki: astronauta albo robot, który ma iść dalej niż MinTripDistance, prosi o kurs;
    ///    dosiada się do łazika zbierającego pasażerów w tym samym miejscu albo dostaje wolny łazik.
    ///    W burzę piaskową nie ma kursów (łaziki czekają w bazie).
    /// </summary>
    public class TransportManager : MonoBehaviour
    {
        [SerializeField] private TransportSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private CrewManager crew;
        [Tooltip("Rodzic łazików (porządek w Hierarchy)")]
        [SerializeField] private Transform parent;

        public TransportSettings Settings => settings;
        public ResourceManager Resources => resources;
        public IReadOnlyList<TransportRover> Rovers => rovers;
        public bool OutdoorBanned => crew != null && crew.MustTakeShelter;

        private readonly List<TransportRover> rovers = new List<TransportRover>();
        private readonly Dictionary<ModuleRuntime, float> builds = new Dictionary<ModuleRuntime, float>();
        private int nextNumber = 1;

        public int Capacity
        {
            get
            {
                int total = 0;
                foreach (ModuleRuntime module in modules.Modules)
                {
                    if (module != null) total += module.TransportCapacity;
                }

                return total;
            }
        }

        public int CountWithBuilds => rovers.Count + builds.Count;

        private void Update() => AdvanceBuilds();

        // ---------- Podwózki ----------

        /// <summary>
        /// Prośba o podwózkę. Zwraca kurs albo null (blisko, burza, brak wolnego łazika – wtedy pieszo).
        /// </summary>
        public RideRequest RequestRide(IRidePassenger passenger, Vector3 destination)
        {
            if (passenger == null || rovers.Count == 0 || OutdoorBanned) return null;
            Vector3 from = passenger.Transform.position;
            if (Vector3.Distance(from, destination) < settings.MinTripDistance) return null;

            var request = new RideRequest { Passenger = passenger, Destination = destination };
            foreach (TransportRover rover in rovers)
            {
                if (rover != null && rover.CanJoin(from, destination))
                {
                    rover.Join(request);
                    return request;
                }
            }

            TransportRover best = null;
            float bestDistance = float.MaxValue;
            foreach (TransportRover rover in rovers)
            {
                if (rover == null || !rover.IsFree) continue;
                float distance = Vector3.Distance(rover.transform.position, from);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = rover;
                }
            }

            // Łazik musiałby jechać dalej niż sam pasażer idzie – nie ma sensu.
            if (best == null || bestDistance > Vector3.Distance(from, destination) * 1.5f) return null;
            return best.StartTrip(request) ? request : null;
        }

        /// <summary>Pasażer rezygnuje (inne zadanie, potrzeby, burza).</summary>
        public void Cancel(RideRequest request)
        {
            if (request == null || request.Finished) return;
            if (request.Rover != null) request.Rover.Remove(request);
            request.Finished = true;
        }

        /// <summary>Gdzie łazik czeka bez kursu: przy najbliższej fabryce robotów.</summary>
        public Vector3? ParkingPoint(Vector3 from)
        {
            ModuleRuntime best = null;
            float bestDistance = float.MaxValue;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.Definition.TransportCapacity <= 0) continue;
                float distance = Vector3.Distance(from, module.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = module;
                }
            }

            return best != null ? grid.GetApproachPoint(best.Area, from, 1.5f) : (Vector3?)null;
        }

        // ---------- Budowa w fabryce ----------

        public bool IsBuilding(ModuleRuntime factory) => factory != null && builds.ContainsKey(factory);

        public float BuildProgress01(ModuleRuntime factory) =>
            factory != null && builds.TryGetValue(factory, out float done) ? Mathf.Clamp01(done / settings.BuildHours) : 0f;

        public bool CanOrder(ModuleRuntime factory, out string reason)
        {
            reason = "";
            if (factory == null || factory.Definition.TransportCapacity <= 0) return false;
            if (IsBuilding(factory))
            {
                reason = "Fabryka już składa łazik.";
                return false;
            }

            if (CountWithBuilds >= Capacity)
            {
                reason = $"Limit łazików transportowych: {Capacity} – ulepsz fabrykę albo zbuduj kolejną.";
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
            MessageLog.Post($"{factory.Definition.DisplayName}: składanie łazika transportowego – potrzebna obsługa.", 5f);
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

        // ---------- Zapis gry ----------

        public SaveSystem.VehiclesSave CaptureState(System.Func<ModuleRuntime, int> idOf)
        {
            var state = new SaveSystem.VehiclesSave { nextNumber = nextNumber };
            foreach (TransportRover rover in rovers)
            {
                if (rover == null) continue;
                state.vehicles.Add(new SaveSystem.VehicleSave
                {
                    name = rover.DisplayName,
                    position = rover.transform.position,
                    rotationY = rover.transform.eulerAngles.y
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
                var rover = go.GetComponent<TransportRover>();
                if (rover == null) rover = go.AddComponent<TransportRover>();
                rover.Init(this, saved.name);
                rovers.Add(rover);
            }
        }

        private void Spawn(ModuleRuntime factory)
        {
            if (settings.Prefab == null) return;
            Vector3 position = grid.GetApproachPoint(factory.Area, grid.AreaCenter(factory.Area) + Vector3.left * 10f, 1.5f);
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 4f, UnityEngine.AI.NavMesh.AllAreas))
                position = hit.position;

            GameObject go = Instantiate(settings.Prefab, position, Quaternion.identity, parent);
            var rover = go.GetComponent<TransportRover>();
            if (rover == null) rover = go.AddComponent<TransportRover>();
            rover.Init(this, $"Łazik transportowy {nextNumber++}");
            rovers.Add(rover);
            MessageLog.Post($"{rover.DisplayName} gotowy – będzie podwozić ludzi i roboty na dalekie budowy.", 6f);
            GameSounds.Play(GameSound.Complete);
        }
    }
}
