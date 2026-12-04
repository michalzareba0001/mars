using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Exploration
{
    public enum ExpeditionState
    {
        Idle,
        Driving,
        Working,
        Returning
    }

    /// <summary>
    /// Łazik ekspedycyjny: gracz wysyła go z panelu garażu do odkrytego znaleziska (dziwna skała, meteoryt, jaskinia).
    /// Jedzie po NavMesh, przy znalezisku pracuje (wiercenie, pobieranie próbek), wraca i oddaje próbkę do laboratorium.
    /// W czasie wyprawy zużywa prąd; w burzę zawraca do garażu i czeka.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class ExpeditionRover : MonoBehaviour
    {
        private const float ArriveDistance = 0.8f;

        public string DisplayName { get; private set; }
        public ExpeditionState State { get; private set; }
        public ModuleRuntime Home { get; private set; }
        public FindSite Target { get; private set; }
        /// <summary>Próbka na pokładzie (rodzaj znaleziska), null – brak.</summary>
        public FindKind? Sample { get; private set; }
        public float WorkProgress01 => manager.Settings.ExpeditionWorkHours > 0f ? Mathf.Clamp01(workHours / manager.Settings.ExpeditionWorkHours) : 0f;
        public float WorkHours => workHours;

        private ExplorationManager manager;
        private NavMeshAgent agent;
        private float workHours;
        private int flowId = -1;
        private Transform arm;

        /// <summary>Kurs po urobek: wiertnia (null – zwykła wyprawa).</summary>
        private ModuleRuntime haulDrill;
        private float haulCargo;
        private ResourceDefinition haulProduct;
        private const float RoverCargo = 3f;
        private const float HaulLoadHours = 3f;

        public string StatusText => State switch
        {
            ExpeditionState.Driving when haulDrill != null => $"jedzie po urobek: {haulDrill.Definition.DisplayName}",
            ExpeditionState.Working when haulDrill != null => "ładuje urobek",
            ExpeditionState.Returning when haulCargo > 0f => $"wiezie {haulCargo:0.##} {haulProduct?.Unit} urobku do bazy",
            ExpeditionState.Driving => $"jedzie do: {Target?.DisplayName ?? "znaleziska"}",
            ExpeditionState.Working => $"bada: {Target?.DisplayName} ({Mathf.FloorToInt(WorkProgress01 * 100f)}%)",
            ExpeditionState.Returning => Sample.HasValue ? $"wraca z próbką ({FindSite.NameOf(Sample.Value)})" : "wraca do garażu",
            _ => manager.OutdoorBanned ? "burza – czeka w garażu" : "gotowy do wyprawy"
        };

        public bool IsBusy => State != ExpeditionState.Idle;

        public void Init(ExplorationManager owner, string displayName, ModuleRuntime home)
        {
            manager = owner;
            DisplayName = displayName;
            name = displayName;
            Home = home;
            agent = GetComponent<NavMeshAgent>();
            agent.speed = manager.Settings.ExpeditionSpeed;
            agent.acceleration = agent.speed * 3f;
            agent.angularSpeed = 200f;
            arm = transform.Find("Arm");

            ResourceAmount energy = manager.Settings.ExpeditionEnergyPerSol;
            if (energy.Resource != null)
            {
                flowId = manager.Resources.AddFlow(displayName, new List<ResourceAmount>(), new List<ResourceAmount> { energy },
                    new List<ResourceAmount>());
                manager.Resources.SetFlowState(flowId, false, 0f);
            }

            State = ExpeditionState.Idle;
        }

        /// <summary>Wysyła łazik do znaleziska. Zwraca false, gdy nie da się dojechać.</summary>
        public bool Send(FindSite site)
        {
            if (site == null || IsBusy) return false;
            if (!SetDestination(manager.Grid.GetApproachPoint(site.Area, transform.position, 1f))) return false;
            Target = site;
            site.Claimed = true;
            workHours = 0f;
            State = ExpeditionState.Driving;
            return true;
        }

        /// <summary>Kurs po urobek do dalekiej wiertni (akt VI).</summary>
        public bool SendHaul(ModuleRuntime drill)
        {
            if (drill == null || IsBusy) return false;
            if (!SetDestination(manager.Grid.GetApproachPoint(drill.Area, transform.position, 1f))) return false;
            haulDrill = drill;
            workHours = 0f;
            MarsColony.Logistics.FarTransportManager.Instance?.Claim(drill, true);
            State = ExpeditionState.Driving;
            return true;
        }

        /// <summary>Wczytanie zapisu.</summary>
        public void RestoreTrip(ExpeditionState state, FindSite target, FindKind? sample, float work)
        {
            Sample = sample;
            workHours = work;
            Target = target;
            if (target != null) target.Claimed = true;
            State = ExpeditionState.Idle;
            if (state == ExpeditionState.Driving || state == ExpeditionState.Working)
            {
                if (target != null && SetDestination(manager.Grid.GetApproachPoint(target.Area, transform.position, 1f)))
                    State = state == ExpeditionState.Working ? ExpeditionState.Working : ExpeditionState.Driving;
            }
            else if (state == ExpeditionState.Returning || sample.HasValue)
            {
                DriveHome();
            }
        }

        private void Update()
        {
            float hours = manager.Clock.DeltaSols * 24f;
            if (Home == null) Home = manager.FindExpeditionHome(transform.position);

            if (manager.OutdoorBanned && (State == ExpeditionState.Driving || State == ExpeditionState.Working))
            {
                // Burza: wyprawa przerwana – wraca (próbki jeszcze nie ma), znalezisko czeka na kolejną próbę.
                if (Target != null) Target.Claimed = false;
                Target = null;
                if (haulDrill != null) MarsColony.Logistics.FarTransportManager.Instance?.Claim(haulDrill, false);
                haulDrill = null;
                DriveHome();
            }

            switch (State)
            {
                case ExpeditionState.Driving when haulDrill != null:
                    if (HasArrived())
                    {
                        State = ExpeditionState.Working;
                        agent.ResetPath();
                    }

                    break;
                case ExpeditionState.Working when haulDrill != null:
                    workHours += hours;
                    if (workHours >= HaulLoadHours)
                    {
                        var logistics = MarsColony.Logistics.FarTransportManager.Instance;
                        haulProduct = haulDrill.Definition.HaulProduct;
                        haulCargo = logistics != null ? logistics.Load(haulDrill, RoverCargo) : 0f;
                        logistics?.Claim(haulDrill, false);
                        haulDrill = null;
                        DriveHome();
                    }

                    break;
                case ExpeditionState.Driving:
                    if (Target == null)
                    {
                        DriveHome();
                        break;
                    }

                    if (HasArrived())
                    {
                        State = ExpeditionState.Working;
                        agent.ResetPath();
                    }

                    break;
                case ExpeditionState.Working:
                    workHours += hours;
                    if (arm != null) arm.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 2f) * 25f - 20f, 0f, 0f);
                    if (workHours >= manager.Settings.ExpeditionWorkHours)
                    {
                        Sample = Target.Kind;
                        Target.MarkVisited();
                        manager.OnSampleCollected(Target);
                        Target = null;
                        DriveHome();
                    }

                    break;
                case ExpeditionState.Returning:
                    if (HasArrived())
                    {
                        if (Sample.HasValue) manager.DeliverSample(Sample.Value);
                        Sample = null;
                        if (haulCargo > 0f) MarsColony.Logistics.FarTransportManager.Instance?.Deliver(haulProduct, haulCargo, DisplayName);
                        haulCargo = 0f;
                        State = ExpeditionState.Idle;
                    }

                    break;
            }

            if (flowId >= 0) manager.Resources.SetFlowState(flowId, IsBusy, 0f);
        }

        private void DriveHome()
        {
            if (Home == null || !SetDestination(manager.Grid.GetApproachPoint(Home.Area, transform.position, 1.2f)))
            {
                if (Sample.HasValue) manager.DeliverSample(Sample.Value);
                Sample = null;
                State = ExpeditionState.Idle;
                return;
            }

            State = ExpeditionState.Returning;
        }

        private bool SetDestination(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)) point = hit.position;
            if (!agent.isOnNavMesh || !agent.SetDestination(point)) return false;
            agent.isStopped = false;
            return true;
        }

        private bool HasArrived()
        {
            if (agent.pathPending) return false;
            if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;
            return agent.remainingDistance <= agent.stoppingDistance + ArriveDistance;
        }

        private void OnDestroy()
        {
            if (manager != null && flowId >= 0) manager.Resources.RemoveFlow(flowId);
            if (Target != null) Target.Claimed = false;
        }
    }
}
