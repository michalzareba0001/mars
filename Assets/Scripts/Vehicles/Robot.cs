using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Robot budowlano-naprawczy: sam bierze z tablicy zadań załogi budowę, ulepszenie, układanie
    /// kabli/rur, naprawę albo czyszczenie paneli, jedzie na miejsce i pracuje.
    /// Pracuje także w czasie burzy piaskowej (nie ma skafandra, nie męczy się). Zużywa prąd w czasie
    /// jazdy i pracy; bez prądu staje. Gdy nie ma pracy, wraca do fabryki.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Robot : MonoBehaviour, IRidePassenger
    {
        private enum State
        {
            Idle,
            Moving,
            Working,
            NoPower
        }

        private const float ArriveDistance = 0.6f;
        private const float ResumeEnergy = 1f;

        public string DisplayName { get; private set; }
        /// <summary>Zadanie, nad którym robot pracuje albo do którego jedzie.</summary>
        public CrewTask Task { get; private set; }
        /// <summary>Budynek, który robot obsługuje na stałe (np. wiertnia) – null, gdy bierze zwykłe zadania.</summary>
        public ModuleRuntime Post { get; private set; }

        private RobotManager manager;
        private RobotSettings settings;
        private NavMeshAgent agent;
        private State state;
        private State stateBeforeOutage;
        private int flowId = -1;
        private float nextSearch;
        private float nextReposition;
        private bool parked;

        public void Init(RobotManager owner, string displayName)
        {
            manager = owner;
            settings = owner.Settings;
            DisplayName = displayName;
            name = displayName;
            agent = GetComponent<NavMeshAgent>();
            agent.speed = settings.Speed;
            agent.acceleration = settings.Speed * 4f;
            agent.angularSpeed = 300f;

            ResourceAmount energy = settings.EnergyPerSol;
            if (energy.Resource != null)
            {
                flowId = owner.Resources.AddFlow(displayName, new List<ResourceAmount>(), new List<ResourceAmount> { energy },
                    new List<ResourceAmount>());
                owner.Resources.SetFlowState(flowId, false, 0f);
            }
        }

        /// <summary>Opis dla gracza, np. „buduje: Sypialnia (40%)”.</summary>
        public string StatusText
        {
            get
            {
                if (state == State.NoPower) return "brak prądu – stoi";
                if (Post != null) return (state == State.Moving ? "jedzie → obsługa: " : "obsługuje: ") + Post.Definition.DisplayName;
                if (Task == null || !Task.IsValid) return parked ? "czeka w fabryce" : "wraca do fabryki";
                string progress = string.IsNullOrEmpty(Task.Progress) ? "" : $" ({Task.Progress})";
                return (state == State.Moving ? "jedzie → " : "") + Task.Title + progress;
            }
        }

        private void Update()
        {
            if (HandlePower()) return;
            if (UpdatePost())
            {
                if (flowId >= 0) manager.Resources.SetFlowState(flowId, true, 0f);
                return;
            }

            if (Task != null && (!Task.IsValid || Task.IsComplete)) ReleaseTask();

            switch (state)
            {
                case State.Idle:
                    if (Time.time >= nextSearch) FindWork();
                    break;
                case State.Moving:
                    if (ride != null) break; // czeka na łazik albo jedzie
                    if (Task == null)
                    {
                        // Wraca do fabryki – po drodze może dostać nową pracę.
                        if (HasArrived())
                        {
                            parked = true;
                            state = State.Idle;
                        }
                        else if (Time.time >= nextSearch)
                        {
                            FindWork();
                        }

                        break;
                    }

                    if (HasArrived()) BeginWork();
                    break;
                case State.Working:
                    if (Task == null)
                    {
                        state = State.Idle;
                        break;
                    }

                    // Praca „w ruchu” (układanie kabla): gdy odjechała za daleko, podjeżdża bliżej.
                    if (Time.time >= nextReposition && Task.NeedsReposition(transform.position))
                    {
                        nextReposition = Time.time + 2f;
                        MoveTo(Task.GetWorkPosition(transform.position));
                        state = State.Moving;
                        break;
                    }

                    float hours = manager.Clock.DeltaSols * 24f * settings.WorkSpeed;
                    if (hours > 0f) Task.DoWork(null, hours);
                    break;
            }

            if (flowId >= 0) manager.Resources.SetFlowState(flowId, state == State.Working || (state == State.Moving && !parked), 0f);
        }

        private bool HandlePower()
        {
            if (riding || settings.EnergyPerSol.Resource == null) return false; // w łaziku – prąd zużywa łazik
            float stored = manager.Resources.GetAmount(settings.EnergyPerSol.Resource);
            if (state == State.NoPower)
            {
                if (stored < ResumeEnergy) return true;
                state = stateBeforeOutage;
                agent.isStopped = false;
                return false;
            }

            bool busy = state == State.Working || (state == State.Moving && !parked);
            if (!busy || stored > 0.01f) return false;
            stateBeforeOutage = state;
            state = State.NoPower;
            agent.isStopped = true;
            if (flowId >= 0) manager.Resources.SetFlowState(flowId, false, 0f);
            return true;
        }

        /// <summary>
        /// Stała obsługa budynku: dojazd i praca na miejscu (melduje się jako obsada). Zwraca false, gdy robot
        /// nie ma stanowiska (albo jego budynek zniknął).
        /// </summary>
        private bool UpdatePost()
        {
            if (Post == null) return false;
            if (!Post || !Post.Definition.RobotOperated)
            {
                Post = null;
                state = State.Idle;
                return false;
            }

            if (state == State.Moving)
            {
                if (HasArrived())
                {
                    agent.ResetPath();
                    state = State.Working;
                }

                return true;
            }

            state = State.Working;
            float efficiency = settings.WorkSpeed;
            Post.ReportStaffWork(this, efficiency, manager.Clock.TotalSols);
            return true;
        }

        private bool TakePost()
        {
            ModuleRuntime post = manager.PickPost(this);
            if (post == null) return false;
            if (!MoveTo(manager.Grid.GetApproachPoint(post.Area, transform.position, 1f))) return false;
            ReleaseTask();
            Post = post;
            parked = false;
            state = State.Moving;
            MarsColony.UI.MessageLog.Post($"{DisplayName} jedzie obsługiwać: {post.Definition.DisplayName} (zostanie tam na stałe).", 4f);
            return true;
        }

        private void FindWork()
        {
            nextSearch = Time.time + 1f;
            if (TakePost()) return;
            CrewTask task = manager.PickTask(this);
            if (task != null)
            {
                Vector3 target = task.GetWorkPosition(transform.position);
                // Daleka budowa – podwózka łazikiem transportowym, jeśli jest wolny.
                RideRequest request = manager.Transport != null && Time.time >= noRideUntil
                    ? manager.Transport.RequestRide(this, target)
                    : null;
                if (request != null || MoveTo(target))
                {
                    ride = request;
                    if (ride != null && agent.isOnNavMesh) agent.ResetPath();
                    Task = task;
                    manager.Claim(task, this);
                    parked = false;
                    state = State.Moving;
                    return;
                }
            }

            // Nie ma pracy – wraca do fabryki i czeka.
            if (!parked)
            {
                Vector3? home = manager.ParkingPoint(transform.position);
                if (home.HasValue && MoveTo(home.Value)) state = State.Moving;
                else parked = true;
            }
        }

        private void BeginWork()
        {
            agent.ResetPath();
            if (Task.TryGetWorkTarget(out Vector3 target))
            {
                Vector3 look = target - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            }

            state = State.Working;
        }

        private void ReleaseTask()
        {
            if (ride != null)
            {
                RideRequest request = ride;
                ride = null;
                manager.Transport?.Cancel(request);
                if (riding) ((IRidePassenger)this).LeaveRide(transform.position);
            }

            if (Task != null) manager.Release(Task, this);
            Task = null;
            if (state == State.Working) state = State.Idle;
        }

        // ---------- Podwózka łazikiem transportowym ----------

        private RideRequest ride;
        private bool riding;
        private float noRideUntil;

        Transform IRidePassenger.Transform => transform;

        void IRidePassenger.BoardRide()
        {
            riding = true;
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = false;
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false;
        }

        void IRidePassenger.LeaveRide(Vector3 at)
        {
            riding = false;
            ride = null;
            noRideUntil = Time.time + 3f;
            agent.enabled = true;
            agent.Warp(at);
            foreach (Renderer r in GetComponentsInChildren<Renderer>()) r.enabled = true;
            if (Task != null) MoveTo(Task.GetWorkPosition(transform.position));
        }

        void IRidePassenger.RideCancelled()
        {
            ride = null;
            noRideUntil = Time.time + 10f;
            if (Task != null) MoveTo(Task.GetWorkPosition(transform.position));
        }

        private bool MoveTo(Vector3 point)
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

        private void OnDestroy()
        {
            if (Task != null && manager != null) manager.Release(Task, this);
            if (flowId >= 0 && manager != null && manager.Resources != null) manager.Resources.RemoveFlow(flowId);
        }
    }
}
