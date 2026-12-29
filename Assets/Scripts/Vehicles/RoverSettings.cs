using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Liczby do balansu łazików i złóż rudy (Assets/Data/Vehicles/RoverSettings.asset).
    /// Łazik budowany w warsztacie sam jeździ do złóż rudy na powierzchni, zbiera ładunek
    /// i odwozi go do bazy. Złoża się wyczerpują – na dłuższą metę potrzebna jest kopalnia.
    /// </summary>
    [CreateAssetMenu(fileName = "RoverSettings", menuName = "Mars Colony/Ustawienia łazików")]
    public class RoverSettings : ScriptableObject
    {
        [Header("Łazik")]
        [Tooltip("Model łazika (z NavMeshAgent). Dziecko „Cargo” pokazuje się, gdy łazik wiezie rudę")]
        [SerializeField] private GameObject prefab;
        [Tooltip("Koszt budowy łazika w warsztacie")]
        [SerializeField] private List<ResourceAmount> cost = new List<ResourceAmount>();
        [Tooltip("Ile godzin pracy warsztatu (z pełną obsadą) trwa budowa łazika")]
        [SerializeField, Min(0.5f)] private float buildHours = 12f;
        [Tooltip("Ruda w jednym kursie (t)")]
        [SerializeField, Min(0.01f)] private float cargoTons = 0.4f;
        [Tooltip("Ile godzin trwa ładowanie rudy przy złożu")]
        [SerializeField, Min(0.1f)] private float loadHours = 3f;
        [Tooltip("Prędkość jazdy (m/s przy prędkości gry ×1; astronauta idzie 4)")]
        [SerializeField, Min(0.5f)] private float speed = 2.5f;
        [Tooltip("Zużycie prądu w czasie jazdy i ładowania (na sol)")]
        [SerializeField] private ResourceAmount energyPerSol;
        [Tooltip("Ruda (zasób, który łazik przywozi)")]
        [SerializeField] private ResourceDefinition ore;

        [Header("Złoża rudy na powierzchni")]
        [Tooltip("Ile złóż pojawia się w okolicy lądowania")]
        [SerializeField, Min(0)] private int depositCount = 8;
        [Tooltip("Ile rudy (t) jest w jednym złożu (min–max)")]
        [SerializeField] private Vector2 depositTons = new Vector2(4f, 8f);
        [Tooltip("Odległość złóż od rakiety (pola, min–max)")]
        [SerializeField] private Vector2 depositDistance = new Vector2(10f, 32f);
        [Tooltip("Dalekie złoża na reszcie mapy: jedno na kwadrat o takim boku (pola). Mniej = gęściej, 0 = brak")]
        [SerializeField, Min(0)] private int farDepositSpacing = 40;
        [Tooltip("Ziarno losowania złóż (to samo = te same miejsca)")]
        [SerializeField] private int seed = 1234;

        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public float BuildHours => buildHours;
        public float CargoTons => cargoTons;
        public float LoadHours => loadHours;
        public float Speed => speed;
        public ResourceAmount EnergyPerSol => energyPerSol;
        public ResourceDefinition Ore => ore;
        public int DepositCount => depositCount;
        public Vector2 DepositTons => depositTons;
        public Vector2 DepositDistance => depositDistance;
        public int FarDepositSpacing => farDepositSpacing;
        public int Seed => seed;
    }
}
