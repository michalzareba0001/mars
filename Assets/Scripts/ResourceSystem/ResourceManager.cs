using System;
using System.Collections.Generic;
using System.Text;
using MarsColony.Simulation;
using UnityEngine;

namespace MarsColony.ResourceSystem
{
    /// <summary>
    /// Stan wszystkich zasobów kolonii i bilans na sol.
    ///
    /// „Przepływ” (flow) = źródło stałej produkcji i zużycia na sol, np. jeden moduł albo załoga.
    /// Moduł po postawieniu rejestruje swój przepływ (AddFlow), a menedżer w każdej klatce
    /// dolicza do zasobów: (produkcja − zużycie) × ile soli minęło. Zasób nie spada poniżej 0
    /// i nie przekracza pojemności magazynu (jeśli ją ma).
    ///
    /// DefaultExecutionOrder(-90): liczy się zaraz po zegarze.
    /// </summary>
    [DefaultExecutionOrder(-90)]
    public class ResourceManager : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [Tooltip("Zasoby w kolejności wyświetlania")]
        [SerializeField] private List<ResourceDefinition> resources = new List<ResourceDefinition>();

        /// <summary>Wywoływane, gdy zmieni się lista przepływów (nowy moduł itp.) albo coś wydamy.</summary>
        public event Action Changed;
        /// <summary>Zasób nie zmieścił się w magazynie (np. rozładunek przy pełnej spiżarni): ile przepadło.</summary>
        public event Action<ResourceDefinition, float> Overflowed;

        public IReadOnlyList<ResourceDefinition> Resources => resources;

        private class Stock
        {
            public float Amount;
            public float Capacity;
            public float Production;
            public float Consumption;
        }

        private class Flow
        {
            public string Name;
            public ResourceAmount[] Production;
            public ResourceAmount[] Consumption;
            public ResourceAmount[] Storage;
            /// <summary>false = przepływ stoi (np. moduł bez prądu): nie produkuje i nie zużywa.</summary>
            public bool Active = true;
            /// <summary>Mnożnik produkcji (np. panele w nocy = 0, szklarnia przed plonami = 0).</summary>
            public float ProductionMultiplier = 1f;
            /// <summary>Mnożnik zużycia (np. szklarnia z 1 z 3 osób zużywa 1/3 wody).</summary>
            public float ConsumptionMultiplier = 1f;
        }

        private readonly Dictionary<ResourceDefinition, Stock> stocks = new Dictionary<ResourceDefinition, Stock>();
        private readonly Dictionary<int, Flow> flows = new Dictionary<int, Flow>();
        private int nextFlowId = 1;
        private bool totalsDirty;

        private void Awake()
        {
            foreach (ResourceDefinition resource in resources)
            {
                if (resource == null || stocks.ContainsKey(resource)) continue;
                stocks[resource] = new Stock { Amount = resource.StartingAmount };
            }

            Recalculate();
        }

        private void Update()
        {
            if (totalsDirty) Recalculate(false);

            float deltaSols = clock != null ? clock.DeltaSols : 0f;
            if (deltaSols <= 0f) return;

            foreach (KeyValuePair<ResourceDefinition, Stock> pair in stocks)
            {
                Stock stock = pair.Value;
                stock.Amount += (stock.Production - stock.Consumption) * deltaSols;
                stock.Amount = Mathf.Clamp(stock.Amount, 0f, GetCapacity(pair.Key));
            }
        }

        // ---------- Przepływy (moduły, załoga) ----------

        /// <summary>
        /// Rejestruje stałą produkcję/zużycie na sol oraz dodatkowy magazyn.
        /// Zwraca numer, którym można przepływ później usunąć (RemoveFlow).
        /// </summary>
        public int AddFlow(string flowName, IEnumerable<ResourceAmount> production,
            IEnumerable<ResourceAmount> consumption, IEnumerable<ResourceAmount> storage)
        {
            int id = nextFlowId++;
            flows[id] = new Flow
            {
                Name = flowName,
                Production = ToArray(production),
                Consumption = ToArray(consumption),
                Storage = ToArray(storage)
            };
            Recalculate();
            return id;
        }

        public void RemoveFlow(int id)
        {
            if (flows.Remove(id)) Recalculate();
        }

        /// <summary>
        /// Włącza/wyłącza przepływ i ustawia mnożnik produkcji. Wyłączony przepływ nie daje też
        /// magazynu (np. bateria niepodłączona kablem do bazy).
        /// Można wołać co klatkę – sumy przeliczą się tylko, gdy coś się zmieni.
        /// </summary>
        public void SetFlowState(int id, bool active, float productionMultiplier, float consumptionMultiplier = 1f)
        {
            if (!flows.TryGetValue(id, out Flow flow)) return;
            if (flow.Active == active && Mathf.Approximately(flow.ProductionMultiplier, productionMultiplier)
                && Mathf.Approximately(flow.ConsumptionMultiplier, consumptionMultiplier)) return;
            flow.Active = active;
            flow.ProductionMultiplier = productionMultiplier;
            flow.ConsumptionMultiplier = consumptionMultiplier;
            totalsDirty = true;
        }

        /// <summary>Stałe premie do produkcji zasobu (badania naukowe), np. energia ×1,08. Brak wpisu = ×1.</summary>
        private readonly Dictionary<ResourceDefinition, float> productionBonus = new Dictionary<ResourceDefinition, float>();

        /// <summary>Ustawia premię do całej produkcji zasobu (1 = bez premii, 1,18 = +18%).</summary>
        public void SetProductionBonus(ResourceDefinition resource, float multiplier)
        {
            if (resource == null) return;
            productionBonus.TryGetValue(resource, out float current);
            if (current <= 0f) current = 1f;
            if (Mathf.Approximately(current, multiplier)) return;
            productionBonus[resource] = Mathf.Max(0f, multiplier);
            totalsDirty = true;
        }

        public float GetProductionBonus(ResourceDefinition resource) =>
            resource != null && productionBonus.TryGetValue(resource, out float bonus) ? bonus : 1f;

        private void Recalculate(bool notify = true)
        {
            totalsDirty = false;
            foreach (KeyValuePair<ResourceDefinition, Stock> pair in stocks)
            {
                pair.Value.Production = 0f;
                pair.Value.Consumption = 0f;
                pair.Value.Capacity = pair.Key.BaseCapacity;
            }

            foreach (Flow flow in flows.Values)
            {
                if (!flow.Active) continue;
                foreach (ResourceAmount a in flow.Storage) if (TryGetStock(a.Resource, out Stock s)) s.Capacity += a.Amount;
                foreach (ResourceAmount a in flow.Production)
                {
                    if (TryGetStock(a.Resource, out Stock s)) s.Production += a.Amount * flow.ProductionMultiplier * GetProductionBonus(a.Resource);
                }
                foreach (ResourceAmount a in flow.Consumption) if (TryGetStock(a.Resource, out Stock s)) s.Consumption += a.Amount * flow.ConsumptionMultiplier;
            }

            if (notify) Changed?.Invoke();
        }

        // ---------- Odczyt stanu ----------

        public float GetAmount(ResourceDefinition resource) => TryGetStock(resource, out Stock s) ? s.Amount : 0f;

        /// <summary>Pojemność magazynu albo nieskończoność, gdy zasób nie ma limitu.</summary>
        public float GetCapacity(ResourceDefinition resource)
        {
            if (resource == null || !resource.HasCapacity) return float.PositiveInfinity;
            return TryGetStock(resource, out Stock s) ? s.Capacity : 0f;
        }

        public float GetProductionPerSol(ResourceDefinition resource) => TryGetStock(resource, out Stock s) ? s.Production : 0f;
        public float GetConsumptionPerSol(ResourceDefinition resource) => TryGetStock(resource, out Stock s) ? s.Consumption : 0f;
        public float GetBalancePerSol(ResourceDefinition resource) => GetProductionPerSol(resource) - GetConsumptionPerSol(resource);

        /// <summary>Za ile soli zasób się skończy przy obecnym bilansie (nieskończoność, gdy nie maleje).</summary>
        public float SolsUntilEmpty(ResourceDefinition resource)
        {
            float balance = GetBalancePerSol(resource);
            return balance < 0f ? GetAmount(resource) / -balance : float.PositiveInfinity;
        }

        // ---------- Wydawanie (koszt budowy) ----------

        public bool CanAfford(IEnumerable<ResourceAmount> cost)
        {
            foreach (ResourceAmount a in cost)
            {
                if (GetAmount(a.Resource) < a.Amount) return false;
            }

            return true;
        }

        /// <summary>Np. „Materiały budowlane 1,5 t” – czego brakuje do zapłaty.</summary>
        public string DescribeMissing(IEnumerable<ResourceAmount> cost)
        {
            var sb = new StringBuilder();
            foreach (ResourceAmount a in cost)
            {
                float missing = a.Amount - GetAmount(a.Resource);
                if (missing <= 0f || a.Resource == null) continue;
                if (sb.Length > 0) sb.Append(", ");
                sb.Append(a.Resource.DisplayName).Append(' ').Append(FormatNumber(missing)).Append(' ').Append(a.Resource.Unit);
            }

            return sb.ToString();
        }

        /// <summary>Pobiera koszt, jeśli nas na niego stać. Zwraca false i nic nie zabiera, gdy nie stać.</summary>
        public bool TrySpend(IEnumerable<ResourceAmount> cost)
        {
            if (!CanAfford(cost)) return false;
            foreach (ResourceAmount a in cost)
            {
                if (TryGetStock(a.Resource, out Stock s)) s.Amount -= a.Amount;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Dodaje zasób jednorazowo (np. rozpakowanie kapsuły). To, co nie zmieści się w magazynie, przepada
        /// (zdarzenie Overflowed). Zwraca, ile faktycznie przyjęto.
        /// </summary>
        public float Add(ResourceDefinition resource, float amount)
        {
            if (!TryGetStock(resource, out Stock s)) return 0f;
            float before = s.Amount;
            s.Amount = Mathf.Clamp(s.Amount + amount, 0f, GetCapacity(resource));
            float accepted = s.Amount - before;
            if (amount > 0f && amount - accepted > 0.01f) Overflowed?.Invoke(resource, amount - accepted);
            Changed?.Invoke();
            return accepted;
        }

        /// <summary>Wczytanie zapisu: ustawia zapas (nadmiar ponad magazyn obetnie się sam przy następnej klatce).</summary>
        public void RestoreAmount(ResourceDefinition resource, float amount)
        {
            if (!TryGetStock(resource, out Stock s)) return;
            s.Amount = Mathf.Max(0f, amount);
            Changed?.Invoke();
        }

        // ---------- Pomocnicze ----------

        /// <summary>Liczba po polsku: przecinek dziesiętny, max 1 miejsce po przecinku.</summary>
        public static string FormatNumber(float value)
        {
            float rounded = Mathf.Abs(value) >= 100f ? Mathf.Round(value) : Mathf.Round(value * 10f) / 10f;
            return rounded.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',');
        }

        private bool TryGetStock(ResourceDefinition resource, out Stock stock)
        {
            stock = null;
            return resource != null && stocks.TryGetValue(resource, out stock);
        }

        private static ResourceAmount[] ToArray(IEnumerable<ResourceAmount> items)
        {
            return items == null ? Array.Empty<ResourceAmount>() : new List<ResourceAmount>(items).ToArray();
        }
    }
}
