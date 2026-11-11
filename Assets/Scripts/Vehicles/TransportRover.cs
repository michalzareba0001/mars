using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Łazik transportowy („taksówka”): podjeżdża po astronautę albo robota, który ma daleko do pracy,
    /// zabiera go (i innych czekających w tym samym miejscu, jadących w to samo miejsce), wiezie do celu,
    /// wysadza i wraca do fabryki. Zużywa prąd w czasie jazdy; w burzę nie przyjmuje kursów i wraca.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class TransportRover : MonoBehaviour
    {
        private enum State
        {
            Idle,
            ToPickup,
            ToDropoff,
            Returning
        }

        private const float ArriveDistance = 0.8f;
        /// <summary>Ile sekund (czasu rzeczywistego) łazik czeka na dojazd, zanim odwoła kurs (np. brak drogi).</summary>
        private const float GiveUpSeconds = 40f;

        public string DisplayName { get; private set; }
        public bool IsFree => state == State.Idle || state == State.Returning;
        /// <summary>Kurs w trakcie zbierania pasażerów – można się dosiąść.</summary>
        public bool IsCollecting => state == State.ToPickup;
        public Vector3 Pickup { get; private set; }
        public Vector3 Destination { get; private set; }
        public int Passengers => trip.Count;

        private TransportManager manager;
        private TransportSettings settings;
        private NavMeshAgent agent;
        private State state;
        private readonly List<RideRequest> trip = new List<RideRequest>();
        private int flowId = -1;
        private float stateStartTime;

        public void Init(TransportManager owner, string displayName)
        {
            manager = owner;
            settings = owner.Settings;
            DisplayName = displayName;
            name = displayName;
            agent = GetComponent<NavMeshAgent>();
            agent.speed = settings.Speed;
            agent.acceleration = settings.Speed * 3f;
            agent.angularSpeed = 240f;

            ResourceAmount energy = settings.EnergyPerSol;
            if (energy.Resource != null)
            {
                flowId = owner.Resources.AddFlow(displayName, new List<ResourceAmount>(), new List<ResourceAmount> { energy },
                    new List<ResourceAmount>());
                owner.Resources.SetFlowState(flowId, false, 0f);
            }
        }

        public string StatusText => state switch
        {
            State.ToPickup => $"jedzie po pasażerów ({trip.Count})",
            State.ToDropoff => $"wiezie {trip.Count} {(trip.Count == 1 ? "pasażera" : "pasażerów")}",
            State.Returning => "wraca do fabryki",
            _ => manager.OutdoorBanned ? "burza – czeka w bazie" : "czeka na kurs"
        };

        /// <summary>Nowy kurs: podjazd do pasażera i dalej do celu.</summary>
        public bool StartTrip(RideRequest request)
        {
            if (!IsFree) return false;
            Pickup = request.Passenger.Transform.position;
            Destination = request.Destination;
            if (!MoveTo(Pickup)) return false;
            trip.Clear();
            Join(request);
            SetState(State.ToPickup);
            return true;
        }

        /// <summary>Dosiada się ktoś z tego samego miejsca, jadący w to samo miejsce.</summary>
        public bool CanJoin(Vector3 from, Vector3 to) =>
            IsCollecting && trip.Count < settings.Seats
                         && Vector3.Distance(from, Pickup) < 6f && Vector3.Distance(to, Destination) < 12f;

        public void Join(RideRequest request)
        {
            request.Rover = this;
            trip.Add(request);
        }

        /// <summary>Pasażer zrezygnował (np. poszedł jeść) – jeśli siedział, wysiada tu, gdzie jest łazik.</summary>
        public void Remove(RideRequest request)
        {
            if (!trip.Remove(request)) return;
            if (request.Aboard && !request.Finished)
            {
                request.Finished = true;
                request.Passenger.LeaveRide(DropPoint(trip.Count));
            }

            if (trip.Count == 0 && (state == State.ToPickup || state == State.ToDropoff)) ReturnHome();
        }

        private void Update()
        {
            bool driving = state != State.Idle;
            if (flowId >= 0) manager.Resources.SetFlowState(flowId, driving, 0f);

            switch (state)
            {
                case State.ToPickup:
                    if (HasArrived()) BoardAll();
                    else if (Time.time - stateStartTime > GiveUpSeconds) CancelTrip();
                    break;
                case State.ToDropoff:
                    foreach (RideRequest r in trip)
                        if (r.Aboard) r.Passenger.Transform.position = transform.position;
                    if (HasArrived()) DropAll();
                    else if (Time.time - stateStartTime > GiveUpSeconds * 2f) DropAll(); // utknął – wysadza tu
                    break;
                case State.Returning:
                    if (HasArrived()) SetState(State.Idle);
                    break;
            }
        }

        private void BoardAll()
        {
            // Wsiadają ci, którzy czekają przy łaziku; reszta (np. odeszła) jest pomijana.
            for (int i = trip.Count - 1; i >= 0; i--)
            {
                RideRequest r = trip[i];
                if (Vector3.Distance(r.Passenger.Transform.position, transform.position) > 5f)
                {
                    trip.RemoveAt(i);
                    r.Finished = true;
                    r.Passenger.RideCancelled();
                    continue;
                }

                r.Aboard = true;
                r.Passenger.BoardRide();
            }

            if (trip.Count == 0 || !MoveTo(Destination))
            {
                DropAll();
                return;
            }

            SetState(State.ToDropoff);
        }

        private void DropAll()
        {
            for (int i = 0; i < trip.Count; i++)
            {
                RideRequest r = trip[i];
                if (r.Finished) continue;
                r.Finished = true;
                if (r.Aboard) r.Passenger.LeaveRide(DropPoint(i));
                else r.Passenger.RideCancelled();
            }

            trip.Clear();
            ReturnHome();
        }

        private void CancelTrip()
        {
            foreach (RideRequest r in trip)
            {
                if (r.Finished) continue;
                r.Finished = true;
                if (r.Aboard) r.Passenger.LeaveRide(DropPoint(0));
                else r.Passenger.RideCancelled();
            }

            trip.Clear();
            ReturnHome();
        }

        /// <summary>Miejsce wysiadania obok łazika (kolejni pasażerowie trochę dalej, żeby się nie nakładali).</summary>
        private Vector3 DropPoint(int index)
        {
            Vector3 side = transform.right * (1.1f + 0.5f * index);
            Vector3 point = transform.position + side;
            return NavMesh.SamplePosition(point, out NavMeshHit hit, 3f, NavMesh.AllAreas) ? hit.position : transform.position;
        }

        private void ReturnHome()
        {
            Vector3? home = manager.ParkingPoint(transform.position);
            if (home.HasValue && MoveTo(home.Value)) SetState(State.Returning);
            else SetState(State.Idle);
        }

        private void SetState(State next)
        {
            state = next;
            stateStartTime = Time.time;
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
            foreach (RideRequest r in trip)
            {
                if (r.Finished) continue;
                r.Finished = true;
                if (r.Aboard) r.Passenger.LeaveRide(transform.position);
                else r.Passenger.RideCancelled();
            }

            if (flowId >= 0 && manager != null && manager.Resources != null) manager.Resources.RemoveFlow(flowId);
        }
    }
}
