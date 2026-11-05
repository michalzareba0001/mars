using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>Jak moduł łączy się z bazą.</summary>
    public enum ModulePlacement
    {
        /// <summary>Segment bazy: podpinany do złącza rakiety albo innego segmentu (wnętrze, bez skafandra).</summary>
        Docked,
        /// <summary>Stoi osobno na zewnątrz w dowolnym miejscu na płaskim terenie (panele, ekstraktor, lądowisko).</summary>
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

        [Header("Działanie")]
        [Tooltip("Gdy brakuje prądu/wody, najpierw zasilane są moduły z wyższym priorytetem")]
        [SerializeField] private int priority = 50;

        [Tooltip("Ile soli pracy, zanim moduł zacznie produkować (np. szklarnia: czas do pierwszych plonów)")]
        [SerializeField, Min(0f)] private float productionDelaySols;

        [Tooltip("Produkuje tylko w dzień, najwięcej w południe (panele słoneczne). Produkcja = średnia na sol")]
        [SerializeField] private bool needsSunlight;

        [Header("Załoga")]
        [Tooltip("Ile godzin pracy astronauty potrzeba, żeby zbudować moduł (0 = od razu gotowy)")]
        [SerializeField, Min(0f)] private float buildHours = 8f;

        [Tooltip("Ile godzin opieki na sol potrzebuje moduł (szklarnia). Bez opieki nie produkuje")]
        [SerializeField, Min(0f)] private float careHoursPerSol;

        [Tooltip("Ile osób może tu mieszkać i odpoczywać (0 = to nie są kwatery)")]
        [SerializeField, Min(0)] private int quartersCapacity;

        [Tooltip("Zmiana morale na sol u osób mieszkających tutaj (np. ciasna rakieta −3, habitat +2)")]
        [SerializeField] private float quartersMoralePerSol;

        [Header("Zdarzenia")]
        [Tooltip("Czy moduł może się zepsuć (losowe awarie)")]
        [SerializeField] private bool canBreakDown = true;

        public string DisplayName => displayName;
        public string Description => description;
        public Vector2Int Footprint => new Vector2Int(Mathf.Max(1, footprint.x), Mathf.Max(1, footprint.y));
        public ModulePlacement Placement => placement;
        public GameObject Prefab => prefab;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public IReadOnlyList<ResourceAmount> Production => production;
        public IReadOnlyList<ResourceAmount> Consumption => consumption;
        public IReadOnlyList<ResourceAmount> Storage => storage;
        public int Priority => priority;
        public float ProductionDelaySols => productionDelaySols;
        public bool NeedsSunlight => needsSunlight;
        public float BuildHours => buildHours;
        public float CareHoursPerSol => careHoursPerSol;
        public int QuartersCapacity => quartersCapacity;
        public float QuartersMoralePerSol => quartersMoralePerSol;
        public bool CanBreakDown => canBreakDown;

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
