using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Exploration
{
    public enum DroneState
    {
        /// <summary>Na stacji – ładuje baterię albo czeka na zadanie.</summary>
        Docked,
        /// <summary>Leci nad sektor do zeskanowania.</summary>
        Flying,
        /// <summary>Krąży nad sektorem i skanuje.</summary>
        Scanning,
        /// <summary>Wraca na stację.</summary>
        Returning
    }

    /// <summary>
    /// Dron zwiadowczy: startuje ze stacji dronów, leci nad najbliższy niezbadany sektor, krąży nad nim przez czas skanu
    /// (odsłania znaleziska), wraca i ładuje baterię. Lata nad terenem (bez NavMesh), w burzę wraca na stację.
    /// W locie zużywa prąd z sieci bazy. Wirniki to dzieci „Rotor…”.
    /// </summary>
    public class Drone : MonoBehaviour
    {
        public string DisplayName { get; private set; }
        public DroneState State { get; private set; }
        public ModuleRuntime Home { get; private set; }
        /// <summary>Numer skanowanego sektora (-1 = żaden).</summary>
        public int Sector { get; private set; } = -1;
        public float ScanProgress01 => manager != null && manager.Settings.ScanHours > 0f ? Mathf.Clamp01(scanHours / manager.Settings.ScanHours) : 0f;

        private ExplorationManager manager;
        private readonly List<Transform> rotors = new List<Transform>();
        private float scanHours;
        private float chargeHours;
        private float orbitAngle;
        private int flowId = -1;
        private int padSlot;

        /// <summary>Tryb transportu: wiertnia, z której dron zabiera urobek (null – skanowanie).</summary>
        private ModuleRuntime haulDrill;
        private float cargo;
        private MarsColony.ResourceSystem.ResourceDefinition cargoProduct;
        private const float DroneCargo = 0.6f;
        private const float LoadHours = 1f;

        public string StatusText => State switch
        {
            DroneState.Flying when haulDrill != null => $"leci po urobek: {haulDrill.Definition.DisplayName}",
            DroneState.Scanning when haulDrill != null => "ładuje urobek",
            DroneState.Returning when cargo > 0f => $"wiezie {cargo:0.##} {cargoProduct?.Unit} do bazy",
            DroneState.Flying => $"leci nad sektor {manager.SectorName(Sector)}",
            DroneState.Scanning => $"skanuje sektor {manager.SectorName(Sector)} ({Mathf.FloorToInt(ScanProgress01 * 100f)}%)",
            DroneState.Returning => "wraca na stację",
            _ => manager.OutdoorBanned ? "burza – czeka w hangarze"
                : chargeHours > 0f ? "ładuje baterię"
                : manager.IsTransportMode(Home) ? "czeka na urobek z wiertni"
                : manager.AllScanned ? "cała okolica zbadana"
                : "czeka na stacji"
        };

        public void Init(ExplorationManager owner, string displayName, ModuleRuntime home, int slot)
        {
            manager = owner;
            DisplayName = displayName;
            name = displayName;
            Home = home;
            padSlot = slot;
            foreach (Transform child in GetComponentsInChildren<Transform>())
                if (child.name.StartsWith("Rotor")) rotors.Add(child);

            ResourceAmount energy = manager.Settings.DroneEnergyPerSol;
            if (energy.Resource != null)
            {
                flowId = manager.Resources.AddFlow(displayName, new List<ResourceAmount>(), new List<ResourceAmount> { energy },
                    new List<ResourceAmount>());
                manager.Resources.SetFlowState(flowId, false, 0f);
            }

            State = DroneState.Docked;
            transform.position = PadPosition;
        }

        /// <summary>Wczytanie zapisu: stan lotu.</summary>
        public void RestoreFlight(DroneState state, int sector, float scanned, float charge, Vector3 position)
        {
            State = state;
            Sector = sector;
            scanHours = scanned;
            chargeHours = charge;
            transform.position = position;
            if (Sector >= 0) manager.ClaimSector(Sector);
        }

        public float ChargeHours => chargeHours;
        public float ScannedHours => scanHours;

        private Vector3 PadPosition
        {
            get
            {
                if (Home == null) return transform.position;
                // Kilka dronów obok siebie na płycie stacji.
                Vector3 offset = new Vector3((padSlot % 2 == 0 ? -1f : 1f) * 0.8f, 0f, (padSlot / 2 - 0.5f) * 1.2f);
                Vector3 p = Home.transform.position + Home.transform.rotation * offset;
                p.y = manager.Grid.SurfaceHeight(p.x, p.z) + 0.45f;
                return p;
            }
        }

        private void Update()
        {
            float hours = manager.Clock.DeltaSols * 24f;
            if (Home == null)
            {
                Home = manager.FindDroneHome(transform.position, out padSlot);
                if (Home == null) return;
            }

            // Burza: przerywamy skan i wracamy.
            if (manager.OutdoorBanned && (State == DroneState.Flying || State == DroneState.Scanning))
            {
                manager.ReleaseSector(Sector);
                Sector = -1;
                ReleaseDrill();
                State = DroneState.Returning;
            }

            switch (State)
            {
                case DroneState.Docked:
                    transform.position = PadPosition;
                    if (chargeHours > 0f) chargeHours = Mathf.Max(0f, chargeHours - hours);
                    else if (!manager.OutdoorBanned && manager.HasPower) TryStartFlight();
                    break;
                case DroneState.Flying:
                    if (haulDrill != null)
                    {
                        if (MoveTowards(DrillPoint(), true))
                        {
                            State = DroneState.Scanning;
                            scanHours = 0f;
                        }

                        break;
                    }

                    if (MoveTowards(SectorPoint(), true)) State = DroneState.Scanning;
                    break;
                case DroneState.Scanning when haulDrill != null:
                    // Zawis nad wiertnią i ładuje urobek.
                    scanHours += hours;
                    if (scanHours >= LoadHours)
                    {
                        var logistics = MarsColony.Logistics.FarTransportManager.Instance;
                        cargoProduct = haulDrill.Definition.HaulProduct;
                        cargo = logistics != null ? logistics.Load(haulDrill, DroneCargo) : 0f;
                        ReleaseDrill();
                        State = DroneState.Returning;
                    }

                    break;
                case DroneState.Scanning:
                    Orbit();
                    scanHours += hours;
                    if (scanHours >= manager.Settings.ScanHours)
                    {
                        manager.CompleteScan(Sector);
                        Sector = -1;
                        State = DroneState.Returning;
                    }

                    break;
                case DroneState.Returning:
                    if (MoveTowards(PadPosition, false))
                    {
                        State = DroneState.Docked;
                        chargeHours = manager.Settings.RechargeHours;
                        if (cargo > 0f)
                        {
                            MarsColony.Logistics.FarTransportManager.Instance?.Deliver(cargoProduct, cargo, DisplayName);
                            cargo = 0f;
                        }
                    }

                    break;
            }

            // Wirniki kręcą się w powietrzu (na płycie – stoją).
            float spin = State == DroneState.Docked ? 0f : 1800f;
            foreach (Transform rotor in rotors) rotor.Rotate(0f, spin * Time.deltaTime, 0f, Space.Self);
            if (flowId >= 0) manager.Resources.SetFlowState(flowId, State != DroneState.Docked, 0f);
        }

        private void TryStartFlight()
        {
            if (manager.IsTransportMode(Home))
            {
                var logistics = MarsColony.Logistics.FarTransportManager.Instance;
                ModuleRuntime drill = logistics != null ? logistics.PickDrill(transform.position, 0.3f) : null;
                if (drill == null) return;
                haulDrill = drill;
                logistics.Claim(drill, true);
                State = DroneState.Flying;
                return;
            }

            int sector = manager.PickSector(transform.position);
            if (sector < 0) return;
            Sector = sector;
            scanHours = 0f;
            manager.ClaimSector(sector);
            State = DroneState.Flying;
        }

        private Vector3 DrillPoint()
        {
            Vector3 p = haulDrill.transform.position;
            p.y = manager.Grid.SurfaceHeight(p.x, p.z) + 4f;
            return p;
        }

        private void ReleaseDrill()
        {
            if (haulDrill != null) MarsColony.Logistics.FarTransportManager.Instance?.Claim(haulDrill, false);
            haulDrill = null;
        }

        private Vector3 SectorPoint()
        {
            Vector3 center = manager.SectorCenter(Sector);
            center.y = manager.Grid.SurfaceHeight(center.x, center.z) + manager.Settings.DroneAltitude;
            return center;
        }

        /// <summary>Lot: najpierw wznoszenie na wysokość przelotową, potem w poziomie, przy lądowaniu – zniżanie.</summary>
        private bool MoveTowards(Vector3 target, bool climbFirst)
        {
            Vector3 pos = transform.position;
            float step = manager.Settings.DroneSpeed * Time.deltaTime;
            float cruise = Mathf.Max(manager.Grid.SurfaceHeight(pos.x, pos.z), manager.Grid.SurfaceHeight(target.x, target.z))
                           + manager.Settings.DroneAltitude;
            var flat = new Vector3(target.x - pos.x, 0f, target.z - pos.z);
            float distance = flat.magnitude;

            if (distance > 0.3f)
            {
                // W poziomie dopiero po wzniesieniu się (na starcie) – bez szorowania po budynkach.
                if (pos.y < cruise - 0.5f)
                {
                    pos.y = Mathf.MoveTowards(pos.y, cruise, step);
                }
                else
                {
                    pos += flat / distance * Mathf.Min(step, distance);
                    pos.y = Mathf.MoveTowards(pos.y, cruise, step * 0.5f);
                    transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(flat) * Quaternion.Euler(8f, 0f, 0f),
                        Time.deltaTime * 4f);
                }

                transform.position = pos;
                return false;
            }

            pos.x = target.x;
            pos.z = target.z;
            pos.y = Mathf.MoveTowards(pos.y, target.y, step * 0.6f);
            transform.position = pos;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Time.deltaTime * 4f);
            return Mathf.Abs(pos.y - target.y) < 0.05f;
        }

        /// <summary>Krążenie nad sektorem podczas skanu.</summary>
        private void Orbit()
        {
            Vector3 c = SectorPoint();
            float radius = manager.Settings.SectorSize * manager.Grid.CellSize * 0.3f;
            orbitAngle += Time.deltaTime * 0.35f;
            var p = new Vector3(c.x + Mathf.Cos(orbitAngle) * radius, c.y, c.z + Mathf.Sin(orbitAngle) * radius);
            Vector3 tangent = new Vector3(-Mathf.Sin(orbitAngle), 0f, Mathf.Cos(orbitAngle));
            transform.position = Vector3.MoveTowards(transform.position, p, manager.Settings.DroneSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(tangent) * Quaternion.Euler(10f, 0f, 0f), Time.deltaTime * 3f);
        }

        private void OnDestroy()
        {
            if (manager != null && flowId >= 0) manager.Resources.RemoveFlow(flowId);
            if (manager != null && Sector >= 0) manager.ReleaseSector(Sector);
            ReleaseDrill();
        }
    }
}
