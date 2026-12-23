using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Rodzaj połączenia: kabel, rura albo tory. Koszt liczy się za każde pole trasy.
    /// Nowy: prawy klik w Project → Create → Mars Colony → Połączenie.
    /// </summary>
    [CreateAssetMenu(fileName = "Link", menuName = "Mars Colony/Połączenie")]
    public class LinkDefinition : ScriptableObject
    {
        [SerializeField] private string displayName = "Kabel";
        [SerializeField, TextArea] private string description;
        [Tooltip("Co płynie tym połączeniem")]
        [SerializeField] private TransportType transport = TransportType.Cable;

        [Header("Koszt")]
        [SerializeField] private ResourceDefinition costResource;
        [Tooltip("Koszt jednego pola trasy")]
        [SerializeField, Min(0f)] private float costPerCell = 0.01f;
        [Tooltip("Ile godzin pracy załogi zajmuje ułożenie jednego pola")]
        [SerializeField, Min(0.01f)] private float buildHoursPerCell = 0.2f;
        [Tooltip("Długa trasa: ile pierwszych pól kosztuje normalnie (0 = bez dopłaty). Dalej każde pole jest droższe " +
                 "i buduje się dłużej – np. tory z bazy w góry")]
        [SerializeField, Min(0)] private int longRouteCells;
        [Tooltip("Ile razy droższe jest pole trasy ponad longRouteCells")]
        [SerializeField, Min(1f)] private float longRouteCostMultiplier = 1f;
        [Tooltip("Ile razy dłużej układa się pole trasy ponad longRouteCells")]
        [SerializeField, Min(1f)] private float longRouteHoursMultiplier = 1f;
        [Tooltip("Jaką część kosztu odzyskujemy przy rozebraniu")]
        [SerializeField, Range(0f, 1f)] private float refundOnRemove = 0.5f;
        [Tooltip("Rozbiórka trwa tyle razy czas ułożenia (0.5 = dwa razy szybciej niż układanie)")]
        [SerializeField, Min(0.05f)] private float dismantleHoursFactor = 0.5f;

        [Header("Wygląd")]
        [SerializeField] private Material material;
        [Tooltip("Grubość linii (m)")]
        [SerializeField, Min(0.01f)] private float width = 0.08f;
        [Tooltip("Wysokość nad terenem (m)")]
        [SerializeField, Min(0f)] private float lift = 0.12f;

        [Header("Wagonik (tylko tory)")]
        [Tooltip("Skrzynia wagonika (kolor przemysłowy)")]
        [SerializeField] private Material cartBodyMaterial;
        [Tooltip("Podwozie, koła, zderzaki")]
        [SerializeField] private Material cartFrameMaterial;
        [Tooltip("Lampka na wagoniku (świecąca)")]
        [SerializeField] private Material cartLightMaterial;
        [Tooltip("Ładunek: ruda (bryły)")]
        [SerializeField] private Material oreLoadMaterial;

        [Header("Modele z Blendera (puste = części z prymitywów)")]
        [Tooltip("Podpora rury: dzieci Clamp (obejma), Post (słupek 1 m, skalowany), Foot (stopa na gruncie)")]
        [SerializeField] private GameObject supportModel;
        [Tooltip("Co ile metrów stawiać podporę / znacznik (rura: podpory, kabel: znaczniki trasy)")]
        [SerializeField, Min(0.5f)] private float supportSpacing = 2f;
        [Tooltip("Podkład toru")]
        [SerializeField] private GameObject sleeperModel;
        [Tooltip("Wagonik: dzieci „Koło…” (obracają się) i „Ruda” (ładunek)")]
        [SerializeField] private GameObject cartModel;

        public GameObject SupportModel => supportModel;
        public float SupportSpacing => supportSpacing;
        public GameObject SleeperModel => sleeperModel;
        public GameObject CartModel => cartModel;

        public Material CartBodyMaterial => cartBodyMaterial != null ? cartBodyMaterial : material;
        public Material CartFrameMaterial => cartFrameMaterial != null ? cartFrameMaterial : material;
        public Material CartLightMaterial => cartLightMaterial != null ? cartLightMaterial : material;
        public Material OreLoadMaterial => oreLoadMaterial != null ? oreLoadMaterial : material;

        public string DisplayName => displayName;
        public string Description => description;
        public TransportType Transport => transport;
        public ResourceDefinition CostResource => costResource;
        public float CostPerCell => costPerCell;
        public float BuildHoursPerCell => buildHoursPerCell;
        public float RefundOnRemove => refundOnRemove;
        public float DismantleHoursFactor => dismantleHoursFactor;
        public Material Material => material;
        public float Width => width;
        public float Lift => lift;

        /// <summary>Koszt trasy o danej liczbie pól (zaokrąglony do 0,1).</summary>
        public float GetCost(int cells) => Mathf.Ceil(costPerCell * WeightedCells(cells, longRouteCostMultiplier) * 10f) / 10f;

        /// <summary>Godziny pracy na ułożenie trasy (z dopłatą za długą trasę).</summary>
        public float GetBuildHours(int cells) => buildHoursPerCell * WeightedCells(cells, longRouteHoursMultiplier);

        public int LongRouteCells => longRouteCells;
        public float LongRouteCostMultiplier => longRouteCostMultiplier;
        public float LongRouteHoursMultiplier => longRouteHoursMultiplier;

        /// <summary>Pola trasy „ważone”: te ponad longRouteCells liczą się kilka razy.</summary>
        private float WeightedCells(int cells, float multiplier)
        {
            if (longRouteCells <= 0 || cells <= longRouteCells) return cells;
            return longRouteCells + (cells - longRouteCells) * multiplier;
        }
    }
}
