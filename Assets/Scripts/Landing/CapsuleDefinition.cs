using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>
    /// Opis kapsuły zaopatrzenia: co wiezie i na ile paczek trzeba to rozładować.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Kapsuła.
    /// </summary>
    [CreateAssetMenu(fileName = "Capsule", menuName = "Mars Colony/Kapsuła")]
    public class CapsuleDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Kapsuła";
        [Tooltip("Kolor pasa i spadochronu")]
        [SerializeField] private Color color = Color.white;
        [SerializeField] private GameObject prefab;

        [Header("Ładunek")]
        [Tooltip("Cała zawartość kapsuły")]
        [SerializeField] private List<ResourceAmount> cargo = new List<ResourceAmount>();
        [Tooltip("Na ile paczek dzieli się ładunek (jedna paczka = jeden kurs astronauty)")]
        [SerializeField, Min(1)] private int packageCount = 8;
        [Tooltip("Ile godzin trwa wyjęcie jednej paczki z kapsuły")]
        [SerializeField, Min(0f)] private float pickupHours = 0.5f;

        [Header("Rozbiórka pustej kapsuły")]
        [Tooltip("Co zostaje z pustej kapsuły po rozbiórce")]
        [SerializeField] private List<ResourceAmount> salvageYield = new List<ResourceAmount>();
        [Tooltip("Ile godzin pracy trwa rozbiórka")]
        [SerializeField, Min(0.1f)] private float salvageHours = 8f;

        public IReadOnlyList<ResourceAmount> SalvageYield => salvageYield;
        public float SalvageHours => salvageHours;
        public string DisplayName => displayName;
        public Color Color => color;
        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cargo => cargo;
        public int PackageCount => packageCount;
        public float PickupHours => pickupHours;

        /// <summary>
        /// Kapsuła tworzona w trakcie gry (np. kontener z dostawy – ładunek zależy od przebiegu lądowania).
        /// Żyje tylko w pamięci, nie jest zapisywana jako plik.
        /// </summary>
        /// <summary>Kapsuła-wzór, z której wzięto wygląd (dla kontenerów tworzonych w grze); dla assetu – on sam.</summary>
        public CapsuleDefinition Look => look != null ? look : this;
        [System.NonSerialized] private CapsuleDefinition look;

        public static CapsuleDefinition CreateRuntime(string name, CapsuleDefinition look,
            IEnumerable<ResourceAmount> cargo, int packageCount)
        {
            var definition = CreateInstance<CapsuleDefinition>();
            definition.name = name;
            definition.displayName = name;
            definition.color = look.color;
            definition.prefab = look.prefab;
            definition.cargo = new List<ResourceAmount>(cargo);
            definition.packageCount = Mathf.Max(1, packageCount);
            definition.pickupHours = look.pickupHours;
            definition.salvageYield = new List<ResourceAmount>(look.salvageYield);
            definition.salvageHours = look.salvageHours;
            definition.look = look.Look;
            return definition;
        }
    }
}
