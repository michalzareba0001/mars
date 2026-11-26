using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Vehicles
{
    public enum RoverState
    {
        /// <summary>Stoi przy bazie (nie ma złóż albo czeka).</summary>
        Idle,
        /// <summary>Jedzie do złoża.</summary>
        Driving,
        /// <summary>Ładuje rudę przy złożu.</summary>
        Loading,
        /// <summary>Wraca z rudą do bazy.</summary>
        Returning,
        /// <summary>Burza piaskowa – czeka przy bazie.</summary>
        Sheltering,
        /// <summary>Brak prądu w bazie – stoi.</summary>
        NoPower
    }

    /// <summary>
    /// Łazik: sam jeździ do najbliższego złoża rudy (omija złoża, na które jadą już inne łaziki),
    /// ładuje rudę, wraca do swojej bazy (warsztat albo garaż) i oddaje ją do magazynu.
    /// W czasie jazdy i ładowania zużywa prąd z sieci bazy; bez prądu staje. W burzę wraca i czeka.
    /// Ruch po NavMesh jak astronauci (prędkość gry działa przez Time.timeScale).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Rover : MonoBehaviour
    {
        private const float ArriveDistance = 0.6f;
        /// <summary>Od tylu jednostek prądu w magazynie łazik rusza znowu po przestoju.</summary>
        private const float ResumeEnergy = 1f;

        public string DisplayName { get; private set; }
        public RoverState State { get; private set; }
        public float CargoTons { get; private set; }
        public ModuleRuntime Home { get; private set; }

        private RoverManager manager;
        private RoverSettings settings;
        private NavMeshAgent agent;
        private OreDeposit target;
        private float loadHours;
        private int flowId = -1;
        private GameObject cargoVisual;
        private float retryTime;
        private RoverState stateBeforeOutage;

        public void Init(RoverManager owner, string displayName, ModuleRuntime home)
        {
            manager = owner;
            settings = owner.Settings;
            DisplayName = displayName;
            Home = home;
            name = displayName;
            agent = GetComponent<NavMeshAgent>();
            agent.speed = settings.Speed;
            agent.acceleration = settings.Speed * 3f;
            agent.angularSpeed = 240f;
            Transform cargo = transform.Find("Cargo");
            cargoVisual = cargo != null ? cargo.gameObject : null;
            if (cargoVisual != null) cargoVisual.SetActive(false);

            ResourceAmount energy = settings.EnergyPerSol;
            if (energy.Resource != null)
            {
                flowId = owner.Resources.AddFlow(displayName, new List<ResourceAmount>(), new List<ResourceAmount> { energy },
                    new List<ResourceAmount>());
                owner.Resources.SetFlowState(flowId, false, 0f);
            }

            State = RoverState.Idle;
        }

        /// <summary>Wczytanie zapisu: ruda na pace (łazik sam pojedzie z nią do bazy).</summary>
        public void RestoreCargo(float tons)
        {
            CargoTons = Mathf.Max(0f, tons);
            if (cargoVisual != null) cargoVisual.SetActive(CargoTons > 0f);
        }

        /// <summary>Opis dla gracza, np. „jedzie do złoża (0,4 t)”.</summary>
        public string StatusText => State switch
        {
            RoverState.Driving => "jedzie do złoża",
            RoverState.Loading => $"ładuje rudę ({Mathf.FloorToInt(loadHours / settings.LoadHours * 100f)}%)",
            RoverState.Returning => $"wiezie {TextOre()} do bazy",
            RoverState.Sheltering => "burza – czeka przy bazie",
            RoverState.NoPower => "brak prądu – stoi",
            _ => OreDeposit.Active.Count == 0 ? "brak złóż rudy w zasięgu"
                : !manager.HasOperator ? "czeka – nikt nie pracuje w warsztacie"
                : IsStorageFull ? "magazyn rudy pełny – czeka (zbuduj magazyn)"
                : "czeka przy bazie"
        };

        private string TextOre() => $"{CargoTons:0.##} t rudy";

        private void Update()
        {
            float hours = manager.Clock.DeltaSols * 24f;
            if (Home == null) Home = manager.FindHome(transform.position);

            if (HandlePower()) return;
            if (HandleStorm()) return;

            switch (State)
            {
                case RoverState.Idle:
                    if (CargoTons > 0f && Home != null)
                    {
                        DriveHome();
                        break;
                    }

                    if (Time.time >= retryTime) TryStartTrip();
                    break;

                case RoverState.Driving:
                    if (target == null)
                    {
                        // Złoże wyczerpał inny łazik – szukamy innego.
                        target = null;
                        State = RoverState.Idle;
                        break;
                    }

                    if (HasArrived()) State = RoverState.Loading;
                    break;

                case RoverState.Loading:
                    if (target == null)
                    {
                        FinishLoading();
                        break;
                    }

                    loadHours += hours;
                    if (loadHours >= settings.LoadHours) FinishLoading();
                    break;

                case RoverState.Returning:
                    if (Home == null)
                    {
                        State = RoverState.Idle;
                        break;
                    }

                    if (HasArrived()) Unload();
                    break;
            }

            UpdateEnergyFlow();
        }

        // ---------- Prąd i burza ----------

        /// <summary>Bez prądu łazik staje (true = nic więcej w tej klatce).</summary>
        private bool HandlePower()
        {
            if (settings.EnergyPerSol.Resource == null) return false;
            float stored = manager.Resources.GetAmount(settings.EnergyPerSol.Resource);
            if (State == RoverState.NoPower)
            {
                if (stored < ResumeEnergy) return true;
                State = stateBeforeOutage;
                agent.isStopped = false;
                return false;
            }

            if (!IsBusy || stored > 0.01f) return false;
            stateBeforeOutage = State;
            State = RoverState.NoPower;
            agent.isStopped = true;
            UpdateEnergyFlow();
            return true;
        }

        /// <summary>Burza piaskowa: wraca do bazy i czeka (true = nic więcej w tej klatce).</summary>
        private bool HandleStorm()
        {
            if (!manager.OutdoorBanned)
            {
                if (State == RoverState.Sheltering) State = RoverState.Idle;
                return false;
            }

            if (State == RoverState.Sheltering)
            {
                UpdateEnergyFlow();
                return true;
            }

            if (State == RoverState.Returning) return false; // i tak jedzie do bazy
            ReleaseTarget();
            if (Home != null && !IsNearHome())
            {
                DriveHome();
                return false;
            }

            State = RoverState.Sheltering;
            agent.ResetPath();
            UpdateEnergyFlow();
            return true;
        }

        private bool IsBusy => State == RoverState.Driving || State == RoverState.Loading || State == RoverState.Returning;

        private void UpdateEnergyFlow()
        {
            if (flowId < 0) return;
            manager.Resources.SetFlowState(flowId, IsBusy, 0f);
        }

        // ---------- Kursy ----------

        /// <summary>Czy w bazie nie ma już miejsca na rudę (nie ma sensu jechać).</summary>
        private bool IsStorageFull =>
            settings.Ore != null && manager.Resources.GetAmount(settings.Ore) >= manager.Resources.GetCapacity(settings.Ore) - settings.CargoTons * 0.5f;

        private void TryStartTrip()
        {
            retryTime = Time.time + 1f;
            if (IsStorageFull) return;
            // Kursy zleca dyspozytor w warsztacie – bez nikogo w środku łazik czeka przy bazie.
            if (!manager.HasOperator) return;
            OreDeposit deposit = manager.PickDeposit(transform.position);
            if (deposit == null) return;
            if (!SetDestination(manager.Grid.GetApproachPoint(deposit.Area, transform.position, 0.9f)))
            {
                retryTime = Time.time + 5f; // nie da się dojechać – spróbujemy później
                return;
            }

            target = deposit;
            target.Claims++;
            loadHours = 0f;
            State = RoverState.Driving;
        }

        private void FinishLoading()
        {
            if (target != null) CargoTons += target.Take(Mathf.Max(0f, settings.CargoTons - CargoTons));
            ReleaseTarget();
            loadHours = 0f;
            if (cargoVisual != null) cargoVisual.SetActive(CargoTons > 0f);
            if (CargoTons > 0f && Home != null) DriveHome();
            else State = RoverState.Idle;
        }

        private void DriveHome()
        {
            if (Home == null || !SetDestination(manager.Grid.GetApproachPoint(Home.Area, transform.position, 1.2f)))
            {
                State = RoverState.Idle;
                return;
            }

            State = RoverState.Returning;
        }

        private void Unload()
        {
            if (CargoTons > 0f && settings.Ore != null) manager.Resources.Add(settings.Ore, CargoTons);
            manager.OnDelivered(this, CargoTons);
            CargoTons = 0f;
            if (cargoVisual != null) cargoVisual.SetActive(false);
            State = RoverState.Idle;
        }

        private void ReleaseTarget()
        {
            if (target != null) target.Claims = Mathf.Max(0, target.Claims - 1);
            target = null;
        }

        // ---------- Ruch ----------

        private bool SetDestination(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas)) point = hit.position;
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

        private bool IsNearHome()
        {
            if (Home == null) return true;
            Vector3 point = manager.Grid.GetApproachPoint(Home.Area, transform.position, 1.2f);
            point.y = transform.position.y;
            return Vector3.Distance(point, transform.position) < 2f;
        }

        private void OnDestroy()
        {
            ReleaseTarget();
            if (flowId >= 0 && manager != null && manager.Resources != null) manager.Resources.RemoveFlow(flowId);
        }
    }
}
