using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Liczby do balansu łazików transportowych (Assets/Data/Vehicles/TransportSettings.asset).
    /// Łazik z fabryki robotów wozi astronautów i roboty na dalekie budowy i do pracy (automatycznie,
    /// gdy cel jest dalej niż MinTripDistance).
    /// </summary>
    [CreateAssetMenu(fileName = "TransportSettings", menuName = "Mars Colony/Ustawienia łazików transportowych")]
    public class TransportSettings : ScriptableObject
    {
        [Tooltip("Model łazika transportowego (z NavMeshAgent)")]
        [SerializeField] private GameObject prefab;
        [Tooltip("Koszt budowy w fabryce robotów")]
        [SerializeField] private List<ResourceAmount> cost = new List<ResourceAmount>();
        [Tooltip("Ile godzin pracy fabryki (z pełną obsadą) trwa złożenie łazika")]
        [SerializeField, Min(0.5f)] private float buildHours = 14f;
        [Tooltip("Prędkość (m/s przy prędkości gry ×1; astronauta idzie 4)")]
        [SerializeField, Min(0.5f)] private float speed = 7f;
        [Tooltip("Ile osób/robotów zabiera naraz")]
        [SerializeField, Min(1)] private int seats = 3;
        [Tooltip("Od jakiej odległości (m) opłaca się podwózka – bliżej wszyscy chodzą pieszo")]
        [SerializeField, Min(5f)] private float minTripDistance = 25f;
        [Tooltip("Zużycie prądu w czasie jazdy (na sol)")]
        [SerializeField] private ResourceAmount energyPerSol;

        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public float BuildHours => buildHours;
        public float Speed => speed;
        public int Seats => seats;
        public float MinTripDistance => minTripDistance;
        public ResourceAmount EnergyPerSol => energyPerSol;
    }
}
