using MarsColony.Audio;
using System.Collections.Generic;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Rozbiórka budynków na polecenie gracza (przycisk „Rozbierz” w panelu budynku).
    ///
    /// Po zleceniu budynek od razu przestaje działać (nie produkuje, nie zużywa, nie daje magazynu),
    /// połączenia do niego (kable, rury, tory) są zwijane od razu z częściowym zwrotem,
    /// a sam budynek staje się obiektem do rozbiórki – załoga rozbiera go jak wrak
    /// i odzyskuje część kosztu (z ulepszeniami). Po rozbiórce pola są wolne.
    ///
    /// Nie da się rozebrać rakiety, segmentu, do którego podpięte są dalsze segmenty
    /// (reszta bazy straciłaby połączenie), ani lądowiska, na którym stoi statek.
    /// Zwrot i czas rozbiórki ustawiasz w ColonySettings.
    /// </summary>
    public class BuildingDemolisher : MonoBehaviour
    {
        [SerializeField] private ColonySettings settings;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private NetworkManager networks;
        [Tooltip("Dostawy – żeby nie rozebrać lądowiska pod statkiem")]
        [SerializeField] private DeliveryManager deliveries;
        [Tooltip("Ważność zadania rozbiórki dla załogi (budowa = 50, wrak = 20)")]
        [SerializeField] private float taskPriority = 47f;

        /// <summary>Jaką część kosztu odzyskujemy (0.5 = połowę).</summary>
        public float RefundShare => settings != null ? settings.DemolishRefund : 0.5f;

        /// <summary>Czy budynek da się rozebrać; jeśli nie – reason mówi dlaczego (do pokazania graczowi).</summary>
        public bool CanDemolish(ModuleRuntime module, out string reason)
        {
            reason = "";
            if (module == null) return false;
            if (module.GetComponent<Rocket>() != null)
            {
                reason = "Rakiety nie da się rozebrać – to centrum bazy.";
                return false;
            }

            if (module.GetComponent<PlacedBuilding>() == null) return false;

            var segment = module.GetComponent<BaseSegment>();
            if (segment != null && segment.HasAttachedSegments)
            {
                reason = "Najpierw rozbierz segmenty podpięte dalej – inaczej stracą połączenie z bazą.";
                return false;
            }

            var cemetery = module.GetComponent<Cemetery>();
            if (cemetery != null && cemetery.Buried.Count > 0)
            {
                reason = "Na cmentarzu są groby – nie można go rozebrać.";
                return false;
            }

            if (module.IsUpgrading)
            {
                reason = "Trwa ulepszanie – poczekaj, aż się skończy.";
                return false;
            }

            if (deliveries != null && deliveries.IsPadInUse(module))
            {
                reason = "Na lądowisku jest statek – poczekaj, aż odleci.";
                return false;
            }

            return true;
        }

        /// <summary>Co odzyskamy: część kosztu budowy i wszystkich opłaconych ulepszeń.</summary>
        public List<ResourceAmount> GetRefund(ModuleRuntime module)
        {
            var totals = new Dictionary<ResourceDefinition, float>();
            var order = new List<ResourceDefinition>();
            Add(totals, order, module.Definition.Cost);
            for (int level = 2; level <= module.Level; level++)
            {
                Add(totals, order, module.Definition.GetLevel(level).cost);
            }

            var result = new List<ResourceAmount>();
            foreach (ResourceDefinition resource in order)
            {
                float amount = totals[resource] * RefundShare;
                if (amount > 0f) result.Add(new ResourceAmount(resource, amount));
            }

            return result;
        }

        /// <summary>Ile godzin pracy zajmie rozbiórka.</summary>
        public float GetHours(ModuleRuntime module)
        {
            float factor = settings != null ? settings.DemolishHoursFactor : 0.5f;
            return Mathf.Max(0.5f, module.Definition.BuildHours * factor);
        }

        /// <summary>Zleca rozbiórkę. Zwraca false (i pokazuje powód), gdy się nie da.</summary>
        public bool Demolish(ModuleRuntime module)
        {
            if (!CanDemolish(module, out string reason))
            {
                if (!string.IsNullOrEmpty(reason)) MessageLog.Post(reason, 4f);
                return false;
            }

            GameObject building = module.gameObject;
            ModuleDefinition definition = module.Definition;
            RectInt area = building.GetComponent<PlacedBuilding>().Area;
            List<ResourceAmount> refund = GetRefund(module);
            float hours = GetHours(module);

            // Połączenia do budynku zwijamy od razu (z częściowym zwrotem) – nie mają już czego łączyć.
            int links = 0;
            if (networks != null)
            {
                foreach (NetworkLink link in networks.LinksOf(building))
                {
                    networks.RemoveLink(link);
                    links++;
                }
            }

            // Segment bazy przestaje oferować złącza; złącze gospodarza zwolni się po rozbiórce.
            var segment = building.GetComponent<BaseSegment>();
            if (segment != null) segment.Retire();

            modules.RemoveModule(module);

            var salvage = building.AddComponent<Salvageable>();
            salvage.Init(definition.DisplayName, area, new[] { area }, grid, resources, refund, hours, false);
            salvage.Configure(taskPriority, "w rozbiórce");

            GameSounds.Play(GameSound.Demolish);
            string linkInfo = links > 0 ? $" Usunięto połączenia: {links}." : "";
            MessageLog.Post($"{definition.DisplayName}: zlecono rozbiórkę – załoga odzyska {FormatAmounts(refund)}.{linkInfo}", 6f);
            return true;
        }

        /// <summary>Np. „1,3 t materiałów, 2 części”.</summary>
        public static string FormatAmounts(IReadOnlyList<ResourceAmount> amounts)
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in amounts)
            {
                if (a.Resource == null) continue;
                parts.Add($"{TextFormat.Number(a.Amount)} {a.Resource.Unit} {a.Resource.DisplayName.ToLowerInvariant()}");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "nic";
        }

        private static void Add(Dictionary<ResourceDefinition, float> totals, List<ResourceDefinition> order,
            IEnumerable<ResourceAmount> amounts)
        {
            if (amounts == null) return;
            foreach (ResourceAmount a in amounts)
            {
                if (a.Resource == null) continue;
                if (!totals.ContainsKey(a.Resource))
                {
                    totals[a.Resource] = 0f;
                    order.Add(a.Resource);
                }

                totals[a.Resource] += a.Amount;
            }
        }
    }
}
