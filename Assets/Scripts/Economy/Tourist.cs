using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Economy
{
    /// <summary>
    /// Turysta: spaceruje po bazie od atrakcji do atrakcji (taras, laboratorium, szklarnia, centrum…), chwilę ogląda,
    /// w nocy i w burzę wraca do hotelu (znika w środku), a na koniec pobytu idzie na kosmoport.
    /// Model jak astronauta (animacja chodu), ale skafander w innym kolorze. Nie pracuje.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Tourist : MonoBehaviour
    {
        private enum State { Walking, Looking, Inside, Leaving }

        public string DisplayName { get; private set; }
        public bool IsVip { get; private set; }
        public float StayLeft { get; set; }
        public bool HasLeft { get; private set; }

        private TourismManager manager;
        private NavMeshAgent agent;
        private State state;
        private float lookUntil;
        private Renderer[] renderers;

        public void Init(TourismManager owner, string displayName, bool vip, float stay)
        {
            manager = owner;
            DisplayName = displayName;
            name = $"Gość: {displayName}";
            IsVip = vip;
            StayLeft = stay;
            agent = GetComponent<NavMeshAgent>();
            agent.speed = 1.6f;
            agent.angularSpeed = 300f;
            renderers = GetComponentsInChildren<Renderer>();
            Tint(vip ? new Color(1f, 0.82f, 0.3f) : new Color(0.45f, 0.75f, 1f));
            PickNext();
        }

        /// <summary>
        /// Kolorowy skafander (goście w niebieskim, VIP w złotym). Barwimy tylko tkaninę skafandra i wstawki
        /// (części „…_Suit” i „Accent…”) – szybka hełmu, metal i lampki zostają jak u załogi.
        /// </summary>
        private void Tint(Color color)
        {
            var block = new MaterialPropertyBlock();
            foreach (Renderer r in renderers)
            {
                if (r is ParticleSystemRenderer) continue;
                if (!r.name.EndsWith("_Suit") && !r.name.StartsWith("Accent")) continue;
                r.GetPropertyBlock(block);
                block.SetColor("_BaseColor", Color.Lerp(Color.white, color, 0.7f));
                r.SetPropertyBlock(block);
            }
        }

        private void Update()
        {
            if (HasLeft || manager == null) return;

            if (state == State.Leaving)
            {
                if (Arrived()) Leave();
                return;
            }

            // Noc albo burza: do hotelu.
            bool stayIn = manager.ShouldStayInside;
            if (stayIn && state != State.Inside)
            {
                if (state != State.Walking || !manager.IsHeadingToHotel(agent.destination)) Go(manager.HotelPoint(transform.position));
                if (Arrived() && manager.IsHeadingToHotel(agent.destination)) SetInside(true);
                return;
            }

            if (state == State.Inside)
            {
                if (!stayIn)
                {
                    SetInside(false);
                    PickNext();
                }

                return;
            }

            if (state == State.Walking && Arrived())
            {
                state = State.Looking;
                lookUntil = Time.time + Random.Range(3f, 8f);
            }
            else if (state == State.Looking && Time.time >= lookUntil)
            {
                PickNext();
            }
        }

        /// <summary>Koniec pobytu: idzie na kosmoport (prom zabiera grupę).</summary>
        public void Depart(Vector3 spaceport)
        {
            if (state == State.Inside) SetInside(false);
            state = State.Leaving;
            Go(spaceport);
        }

        private void Leave()
        {
            HasLeft = true;
            gameObject.SetActive(false);
        }

        private void PickNext()
        {
            state = State.Walking;
            Go(manager.AttractionPoint(transform.position));
        }

        private void Go(Vector3 point)
        {
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 4f, NavMesh.AllAreas)) point = hit.position;
            if (agent.isOnNavMesh) agent.SetDestination(point);
        }

        private bool Arrived()
        {
            if (!agent.isOnNavMesh || agent.pathPending) return false;
            if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;
            return agent.remainingDistance <= agent.stoppingDistance + 0.8f;
        }

        private void SetInside(bool inside)
        {
            state = inside ? State.Inside : State.Walking;
            foreach (Renderer r in renderers) r.enabled = !inside;
            agent.isStopped = inside;
        }
    }
}
