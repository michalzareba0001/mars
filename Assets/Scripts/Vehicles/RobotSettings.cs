using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Liczby do balansu robotów (Assets/Data/Vehicles/RobotSettings.asset).
    /// Robot z fabryki robotów sam buduje, ulepsza, układa kable/rury i naprawia budynki –
    /// także w czasie burzy piaskowej. Nie je i nie śpi, potrzebuje tylko prądu.
    /// </summary>
    [CreateAssetMenu(fileName = "RobotSettings", menuName = "Mars Colony/Ustawienia robotów")]
    public class RobotSettings : ScriptableObject
    {
        [Tooltip("Model robota (z NavMeshAgent)")]
        [SerializeField] private GameObject prefab;
        [Tooltip("Koszt budowy robota w fabryce")]
        [SerializeField] private List<ResourceAmount> cost = new List<ResourceAmount>();
        [Tooltip("Ile godzin pracy fabryki (z pełną obsadą) trwa złożenie robota")]
        [SerializeField, Min(0.5f)] private float buildHours = 10f;
        [Tooltip("Prędkość (m/s przy prędkości gry ×1; astronauta idzie 4)")]
        [SerializeField, Min(0.5f)] private float speed = 3f;
        [Tooltip("Szybkość pracy w porównaniu z człowiekiem bez specjalizacji (0.8 = 80%)")]
        [SerializeField, Range(0.1f, 3f)] private float workSpeed = 0.8f;
        [Tooltip("Zużycie prądu w czasie jazdy i pracy (na sol)")]
        [SerializeField] private ResourceAmount energyPerSol;
        [Tooltip("Ile robotów przylatuje z pierwszą rakietą (pojawiają się przy lądowaniu) – mała załoga ma od początku pomoc przy budowie")]
        [SerializeField, Min(0)] private int startingRobots = 1;

        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public float BuildHours => buildHours;
        public float Speed => speed;
        public float WorkSpeed => workSpeed;
        public ResourceAmount EnergyPerSol => energyPerSol;
        public int StartingRobots => startingRobots;
    }
}
