using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Research
{
    /// <summary>
    /// Jedno badanie w drzewku umiejętności centrum badań naukowych (dane do balansu, bez kodu).
    /// Badanie daje stałą premię do produkcji zasobu (np. energia +3%) i/lub jednorazową nagrodę (np. +500 kg jedzenia).
    /// Nowe badanie: prawy klik w Project → Create → Mars Colony → Badanie, potem dodaj je do listy w ResearchManager.
    /// </summary>
    [CreateAssetMenu(fileName = "Research", menuName = "Mars Colony/Badanie")]
    public class ResearchDefinition : ScriptableObject
    {
        [Tooltip("Nazwa w panelu centrum badań")]
        [SerializeField] private string displayName = "Badanie";
        [Tooltip("Krótki opis dla gracza")]
        [SerializeField, TextArea] private string description;
        [Tooltip("Gałąź drzewka (do grupowania w panelu), np. „Energia”")]
        [SerializeField] private string branch;
        [Tooltip("Poziom w gałęzi (I, II, III) – tylko do wyświetlania")]
        [SerializeField, Min(1)] private int tier = 1;

        [Tooltip("Ile pracy wymaga: osobo-sole. 150 = 30 soli przy 5 osobach (albo 15 soli przy 10)")]
        [SerializeField, Min(1f)] private float workPersonSols = 150f;
        [Tooltip("Badania, które trzeba skończyć wcześniej (np. Energia I przed Energia II)")]
        [SerializeField] private List<ResearchDefinition> prerequisites = new List<ResearchDefinition>();

        [Header("Stała premia")]
        [Tooltip("Zasób, którego produkcja rośnie (pusty = bez premii)")]
        [SerializeField] private ResourceDefinition bonusResource;
        [Tooltip("O ile rośnie produkcja (0.03 = +3%). Premie z jednej gałęzi sumują się")]
        [SerializeField, Range(0f, 1f)] private float bonusPercent;

        [Header("Jednorazowa nagroda")]
        [Tooltip("Zasoby dodawane raz, po skończeniu badania (nadmiar ponad magazyn przepada)")]
        [SerializeField] private List<ResourceAmount> reward = new List<ResourceAmount>();

        public string DisplayName => displayName;
        public string Description => description;
        public string Branch => branch;
        public int Tier => tier;
        public float WorkPersonSols => Mathf.Max(1f, workPersonSols);
        public IReadOnlyList<ResearchDefinition> Prerequisites => prerequisites;
        public ResourceDefinition BonusResource => bonusPercent > 0f ? bonusResource : null;
        public float BonusPercent => bonusPercent;
        public IReadOnlyList<ResourceAmount> Reward => reward;

        /// <summary>Np. „energia +3%” albo „+500 kg jedzenia” – krótki opis efektu.</summary>
        public string DescribeEffect()
        {
            var parts = new List<string>();
            if (BonusResource != null)
                parts.Add($"{BonusResource.DisplayName.ToLowerInvariant()} +{Mathf.RoundToInt(bonusPercent * 100f)}% produkcji");
            foreach (ResourceAmount a in reward)
            {
                if (a.Resource != null)
                    parts.Add($"+{ResourceManager.FormatNumber(a.Amount)} {a.Resource.Unit} {a.Resource.DisplayName.ToLowerInvariant()} (raz)");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "bez efektu";
        }
    }
}
