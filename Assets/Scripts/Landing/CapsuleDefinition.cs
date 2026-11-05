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

        public string DisplayName => displayName;
        public Color Color => color;
        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cargo => cargo;
        public int PackageCount => packageCount;
        public float PickupHours => pickupHours;
    }
}
