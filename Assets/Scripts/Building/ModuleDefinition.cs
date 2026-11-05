using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>Jak moduł łączy się z bazą.</summary>
    public enum ModulePlacement
    {
        /// <summary>Dokowany bezpośrednio do portu rakiety.</summary>
        Docked,
        /// <summary>Stoi osobno w dowolnym miejscu na płaskim terenie (panele, ekstraktor).</summary>
        Freestanding
    }

    /// <summary>
    /// Opis jednego typu modułu (dane do balansu, bez kodu).
    /// Nowy moduł: prawy klik w Project → Create → Mars Colony → Moduł.
    /// Koszt, produkcję i zużycie dołożymy w kroku 3.
    /// </summary>
    [CreateAssetMenu(fileName = "Module", menuName = "Mars Colony/Moduł")]
    public class ModuleDefinition : ScriptableObject
    {
        [Tooltip("Nazwa wyświetlana w grze")]
        [SerializeField] private string displayName = "Moduł";

        [Tooltip("Krótki opis dla gracza")]
        [SerializeField, TextArea] private string description;

        [Tooltip("Rozmiar w polach. X = szerokość, Y = głębokość (u dokowanych: w głąb od rakiety)")]
        [SerializeField] private Vector2Int footprint = new Vector2Int(2, 2);

        [SerializeField] private ModulePlacement placement = ModulePlacement.Docked;

        [Tooltip("Model modułu. Punkt zaczepienia (pivot) = środek podstawy")]
        [SerializeField] private GameObject prefab;

        public string DisplayName => displayName;
        public string Description => description;
        public Vector2Int Footprint => new Vector2Int(Mathf.Max(1, footprint.x), Mathf.Max(1, footprint.y));
        public ModulePlacement Placement => placement;
        public GameObject Prefab => prefab;
    }
}
