using System;
using System.Collections.Generic;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>Jak wylądował statek z dostawą.</summary>
    public enum LandingOutcome
    {
        Normal,
        /// <summary>Twarde lądowanie: część ładunku zniszczona.</summary>
        Hard,
        /// <summary>Katastrofa: większość ładunku przepada, mogą zginąć ludzie, lądowisko uszkodzone.</summary>
        Catastrophe
    }

    /// <summary>
    /// Statki z Ziemi: jak często przylatują, co wiozą, kto przylatuje i jak mogą wylądować.
    /// Pierwszy to druga misja (termin w ColonySettings), kolejne to dostawy.
    /// Plik: Assets/Data/Mission/DeliverySettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "DeliverySettings", menuName = "Mars Colony/Ustawienia dostaw")]
    public class DeliverySettings : ScriptableObject
    {
        /// <summary>Szanse na złe lądowanie (0–1).</summary>
        [Serializable]
        public struct LandingChances
        {
            [Range(0f, 1f)] public float hard;
            [Range(0f, 1f)] public float catastrophe;
        }

        [Tooltip("Co ile soli przylatuje kolejna dostawa (90 ≈ 3 miesiące)")]
        [SerializeField, Min(10)] private int intervalSols = 90;

        [Header("Ładunek")]
        [Tooltip("Co przywozi każda dostawa (przed stratami przy lądowaniu)")]
        [SerializeField] private List<ResourceAmount> cargo = new List<ResourceAmount>();
        [Tooltip("Na ile paczek trzeba rozładować kontener z dostawą")]
        [SerializeField, Min(1)] private int cargoPackages = 10;
        [Tooltip("Wygląd kontenera z ładunkiem (prefab kapsuły)")]
        [SerializeField] private CapsuleDefinition containerLook;

        [Header("Nowi ludzie")]
        [Tooltip("Od której dostawy przylatują nowi astronauci (1 = od pierwszej)")]
        [SerializeField, Min(1)] private int newcomersFromDelivery = 2;
        [SerializeField, Min(0)] private int newcomersPerDelivery = 3;
        [Tooltip("Ile osób przylatuje kolejnymi statkami (1. = druga misja, 2. = pierwsza dostawa, 3. …). " +
                 "Dalej – „Newcomers Per Delivery”. Np. 3, 3, 6 = ARES-4 przywozi sześcioro")]
        [SerializeField] private List<int> newcomersByDelivery = new List<int>();
        [Tooltip("Statek z tyloma osobami (i więcej) jest duży – ląduje tylko na kosmoporcie (bez niego: obok bazy, duże ryzyko)")]
        [SerializeField, Min(1)] private int largeShipCrew = 6;
        [Tooltip("Szanse złego lądowania na kosmoporcie (lepiej niż na najlepszym lądowisku)")]
        [SerializeField] private LandingChances spaceportChances = new LandingChances { hard = 0.02f, catastrophe = 0.002f };
        [Tooltip("Kolejni przybysze (brani po kolei)")]
        [SerializeField] private List<CrewSettings.CrewMember> newcomers = new List<CrewSettings.CrewMember>();

        [Header("Lądowanie")]
        [Tooltip("Przebieg pierwszych dostaw (1., 2., 3. …) – dalej losowanie z tabeli")]
        [SerializeField] private List<LandingOutcome> scriptedOutcomes = new List<LandingOutcome>();
        [Tooltip("Szanse bez lądowiska (albo gdy jest uszkodzone)")]
        [SerializeField] private LandingChances withoutPad = new LandingChances { hard = 0.5f, catastrophe = 0.15f };
        [Tooltip("Szanse na lądowisku: element 0 = poziom 1, 1 = poziom 2 …")]
        [SerializeField] private List<LandingChances> perPadLevel = new List<LandingChances>();
        [Tooltip("Jaka część ładunku przepada przy twardym lądowaniu (min–max)")]
        [SerializeField] private Vector2 hardCargoLoss = new Vector2(0.3f, 0.5f);
        [Tooltip("Jaka część ładunku przepada w katastrofie (min–max)")]
        [SerializeField] private Vector2 catastropheCargoLoss = new Vector2(0.7f, 0.9f);
        [Tooltip("Szansa, że przybysz zginie w katastrofie")]
        [SerializeField, Range(0f, 1f)] private float catastropheDeathChance = 0.5f;
        [Tooltip("W katastrofie ginie co najmniej tyle osób (scenariusz: „część załogi ginie”)")]
        [SerializeField, Min(0)] private int catastropheMinDeaths = 1;
        [Tooltip("W katastrofie przeżywa co najmniej tyle osób")]
        [SerializeField, Min(0)] private int catastropheMinSurvivors = 1;
        [Tooltip("Spadek morale załogi po katastrofie (za każdą ofiarę dochodzi spadek jak po śmierci)")]
        [SerializeField, Min(0f)] private float catastropheMoraleLoss = 10f;
        [Tooltip("Ile godzin pracy trwa naprawa lądowiska po katastrofie")]
        [SerializeField, Min(1f)] private float padRepairHours = 30f;
        [Tooltip("Co załoga odzyskuje, rozbierając wrak")]
        [SerializeField] private List<ResourceAmount> wreckYield = new List<ResourceAmount>();
        [Tooltip("Ile godzin pracy trwa rozbiórka wraku")]
        [SerializeField, Min(1f)] private float wreckSalvageHours = 60f;

        [Header("Opóźnienia")]
        [Tooltip("Ile soli przed terminem okazuje się, czy start dostawy się opóźni")]
        [SerializeField, Min(1)] private int delayDecisionSolsBefore = 40;
        [Tooltip("Od którego statku możliwe są opóźnienia (1 = od pierwszego)")]
        [SerializeField, Min(1)] private int delaysFromDelivery = 2;
        [SerializeField, Range(0f, 1f)] private float delayChance = 0.3f;
        [Tooltip("O ile soli dostawa się opóźnia (min–max)")]
        [SerializeField] private Vector2Int delaySols = new Vector2Int(10, 30);

        [Header("Statek")]
        [Tooltip("Czas animacji lądowania (sekundy)")]
        [SerializeField, Min(1f)] private float descentSeconds = 6f;
        [Tooltip("Ile soli statek stoi na Marsie przed powrotem")]
        [SerializeField, Min(0f)] private float stayOnGroundSols = 2f;

        public int IntervalSols => intervalSols;
        public IReadOnlyList<ResourceAmount> Cargo => cargo;
        public int CargoPackages => cargoPackages;
        public CapsuleDefinition ContainerLook => containerLook;
        public int NewcomersFromDelivery => newcomersFromDelivery;
        public int NewcomersPerDelivery => newcomersPerDelivery;

        /// <summary>Ile osób przylatuje statkiem o danym numerze (1 = druga misja). 0 przed „Newcomers From Delivery”.</summary>
        public int NewcomersFor(int number)
        {
            if (number < newcomersFromDelivery) return 0;
            int index = number - 1;
            return index >= 0 && index < newcomersByDelivery.Count ? Mathf.Max(0, newcomersByDelivery[index]) : newcomersPerDelivery;
        }
        public IReadOnlyList<CrewSettings.CrewMember> Newcomers => newcomers;
        public IReadOnlyList<LandingOutcome> ScriptedOutcomes => scriptedOutcomes;
        public Vector2 HardCargoLoss => hardCargoLoss;
        public Vector2 CatastropheCargoLoss => catastropheCargoLoss;
        public float CatastropheDeathChance => catastropheDeathChance;
        public int CatastropheMinDeaths => catastropheMinDeaths;
        public int CatastropheMinSurvivors => catastropheMinSurvivors;
        public float CatastropheMoraleLoss => catastropheMoraleLoss;
        public float PadRepairHours => padRepairHours;
        public IReadOnlyList<ResourceAmount> WreckYield => wreckYield;
        public float WreckSalvageHours => wreckSalvageHours;
        public int DelaysFromDelivery => delaysFromDelivery;
        public int DelayDecisionSolsBefore => delayDecisionSolsBefore;
        public float DelayChance => delayChance;
        public Vector2Int DelaySols => delaySols;
        public float DescentSeconds => descentSeconds;
        public float StayOnGroundSols => stayOnGroundSols;

        /// <summary>Szanse na złe lądowanie: padLevel 0 = bez lądowiska (albo uszkodzone).</summary>
        public int LargeShipCrew => largeShipCrew;
        public LandingChances SpaceportChances => spaceportChances;

        public LandingChances GetChances(int padLevel)
        {
            if (padLevel <= 0 || perPadLevel.Count == 0) return withoutPad;
            return perPadLevel[Mathf.Clamp(padLevel - 1, 0, perPadLevel.Count - 1)];
        }
    }
}
