using System.Collections.Generic;
using MarsColony.ResourceSystem;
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
    /// Koszt, produkcja, zużycie i magazyn są w sekcji „Zasoby” – balans zmieniasz bez kodu.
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

        [Header("Zasoby")]
        [Tooltip("Jednorazowy koszt budowy")]
        [SerializeField] private List<ResourceAmount> cost = new List<ResourceAmount>();

        [Tooltip("Produkcja na sol")]
        [SerializeField] private List<ResourceAmount> production = new List<ResourceAmount>();

        [Tooltip("Zużycie na sol")]
        [SerializeField] private List<ResourceAmount> consumption = new List<ResourceAmount>();

        [Tooltip("Dodatkowa pojemność magazynu (np. bateria: energia)")]
        [SerializeField] private List<ResourceAmount> storage = new List<ResourceAmount>();

        public string DisplayName => displayName;
        public string Description => description;
        public Vector2Int Footprint => new Vector2Int(Mathf.Max(1, footprint.x), Mathf.Max(1, footprint.y));
        public ModulePlacement Placement => placement;
        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public IReadOnlyList<ResourceAmount> Production => production;
        public IReadOnlyList<ResourceAmount> Consumption => consumption;
        public IReadOnlyList<ResourceAmount> Storage => storage;

        /// <summary>Np. „2 t” – koszt w skrócie do menu.</summary>
        public string FormatCost()
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in cost)
            {
                if (a.Resource == null) continue;
                parts.Add($"{ResourceManager.FormatNumber(a.Amount)} {a.Resource.Unit}");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "za darmo";
        }

        /// <summary>Rejestruje produkcję, zużycie i magazyn modułu w menedżerze zasobów.</summary>
        public int RegisterFlow(ResourceManager resources)
        {
            return resources.AddFlow(displayName, production, consumption, storage);
        }
    }
}
