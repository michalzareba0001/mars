using System;
using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Skład załogi i liczby do balansu: zużycie zasobów, zmęczenie, zdrowie, morale.
    /// Plik: Assets/Data/Crew/CrewSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "CrewSettings", menuName = "Mars Colony/Ustawienia załogi")]
    public class CrewSettings : ScriptableObject
    {
        [Serializable]
        public struct CrewMember
        {
            public string name;
            public SpecializationDefinition specialization;
        }

        [Serializable]
        public struct ShortageEffect
        {
            public ResourceDefinition resource;
            [Tooltip("Utrata zdrowia na godzinę, gdy zasobu nie ma")]
            [Min(0f)] public float healthLossPerHour;
            [Tooltip("Utrata morale na sol, gdy zasobu nie ma")]
            [Min(0f)] public float moraleLossPerSol;
        }

        [Header("Załoga")]
        [SerializeField] private GameObject astronautPrefab;
        [SerializeField] private List<CrewMember> roster = new List<CrewMember>();
        [Tooltip("Postacie fabularne (np. Nora Berg): nie giną, dopóki żyje ktokolwiek inny – fabuła i wstawki na nich polegają")]
        [SerializeField] private List<string> storyCharacters = new List<string> { "Nora Berg" };
        [Tooltip("Zużycie zasobów na jedną żywą osobę na sol")]
        [SerializeField] private List<ResourceAmount> consumptionPerPerson = new List<ResourceAmount>();
        [Tooltip("Co jedna żywa osoba wytwarza na sol (teraz nic – odpadów już nie ma)")]
        [SerializeField] private List<ResourceAmount> productionPerPerson = new List<ResourceAmount>();
        [Tooltip("Ile godzin trwa złożenie przyniesionej paczki w rakiecie")]
        [SerializeField, Min(0f)] private float deliverHours = 0.25f;

        [Header("Zmęczenie (0–100, na godzinę gry)")]
        [SerializeField] private float fatiguePerWorkHour = 5f;
        [SerializeField] private float fatiguePerWalkHour = 2f;
        [SerializeField] private float fatiguePerIdleHour = 0.5f;
        [SerializeField] private float fatigueRecoveryPerRestHour = 12f;
        [Tooltip("Najwyższa łączna premia do odpoczynku z budynków socjalnych (1 = sen najwyżej 2× szybciej)")]
        [SerializeField, Min(0f)] private float maxRestBonus = 1f;
        [Tooltip("Od tego zmęczenia astronauta sam idzie odpocząć (gdy nie ma rozkazu)")]
        [SerializeField] private float tiredThreshold = 75f;

        [Header("Zdrowie (0–100)")]
        [SerializeField] private float healthRegenPerRestHour = 1f;
        [SerializeField] private List<ShortageEffect> shortages = new List<ShortageEffect>();

        [Header("Potrzeby (0–100, spadek na godzinę gry)")]
        [SerializeField] private float foodDecayPerHour = 6f;
        [SerializeField] private float hygieneDecayPerHour = 3.5f;
        [SerializeField] private float funDecayPerHour = 2.5f;
        [Tooltip("Poniżej tej wartości astronauta przerywa pracę, żeby zaspokoić potrzebę (chyba że wykonuje rozkaz)")]
        [SerializeField] private float criticalNeed = 25f;
        [Tooltip("Na zewnątrz (w skafandrze) astronaut wraca do bazy dopiero, gdy potrzeba spadnie poniżej tego progu " +
                 "(zwykłe zmęczenie go nie zawraca, tylko wyczerpanie)")]
        [SerializeField] private float outdoorCriticalNeed = 10f;
        [Tooltip("Przed wyjściem do pracy na zewnątrz astronauta najpierw zaspokaja potrzeby niższe niż ta wartość")]
        [SerializeField] private float prepareBeforeOutdoorNeed = 50f;
        [Tooltip("Najkrótsza czynność w bazie (godziny) – żeby nie skakał co chwilę między pomieszczeniami")]
        [SerializeField] private float minActivityHours = 0.5f;
        [Tooltip("Dodatkowy spadek morale na sol za każdą potrzebę poniżej 30 (krytycznie niezaspokojoną)")]
        [SerializeField] private float unmetNeedMoralePerSol = 5f;

        [Header("Długi pobyt na Marsie (liczony od przylotu każdej osoby)")]
        [Tooltip("O ile rośnie spadek rozrywki za każdy sol na Marsie (0.005 = ×1,5 po 100 solach)")]
        [SerializeField, Min(0f)] private float funDecayGrowthPerSol = 0.005f;
        [Tooltip("Najszybszy spadek rozrywki względem początku (2.5 = po 300 solach)")]
        [SerializeField, Min(1f)] private float maxFunDecayMultiplier = 2.5f;
        [Tooltip("Tęsknota za Ziemią: spadek morale na sol za każdy sol na Marsie (0.01 = −1/sol po 100 solach)")]
        [SerializeField, Min(0f)] private float homesicknessPerSol = 0.01f;
        [Tooltip("Największa tęsknota (spadek morale na sol)")]
        [SerializeField, Min(0f)] private float maxHomesickness = 3f;

        [Header("Higiena i prysznice")]
        [Tooltip("Za mało pryszniców: higiena spada najwyżej tyle razy szybciej (przy 2× za dużej liczbie osób)")]
        [SerializeField, Min(1f)] private float maxCrowdedHygieneDecay = 2f;

        [Header("Burza piaskowa poza bazą")]
        [Tooltip("Utrata zdrowia na godzinę gry dla osoby na zewnątrz w czasie burzy")]
        [SerializeField, Min(0f)] private float stormDamagePerHour = 10f;
        [Tooltip("Po ilu godzinach na zewnątrz w burzy osoba umiera")]
        [SerializeField, Min(0.1f)] private float stormLethalHours = 6f;
        [Tooltip("W cyklonie obrażenia i czas do śmierci liczą się tyle razy szybciej")]
        [SerializeField, Min(1f)] private float cycloneStormMultiplier = 2f;
        [Tooltip("Ile razy szybciej astronauta biegnie do schronienia przed burzą (niż zwykły marsz)")]
        [SerializeField, Min(1f)] private float stormRunSpeedFactor = 1.6f;

        [Header("Naprawy")]
        [Tooltip("Zasób „części zamienne” (robi je centrum badań z materiałów)")]
        [SerializeField] private ResourceDefinition spareParts;
        [Tooltip("Ile części zużywa jedna naprawa awarii")]
        [SerializeField, Min(0f)] private float sparePartsPerRepair = 1f;
        [Tooltip("Szybkość naprawy bez części (prowizorka), np. 0.4 = 2,5 raza dłużej")]
        [SerializeField, Range(0.05f, 1f)] private float repairWithoutPartsSpeed = 0.4f;

        [Header("Morale (0–100)")]
        [SerializeField] private float startMorale = 80f;
        [Tooltip("Morale dąży do średniej ważonej zadowolenia z potrzeb (sen, jedzenie, higiena, rozrywka, praca). " +
                 "Jaką część różnicy nadrabia na sol (0.5 = połowę). Premie i kary (kwatery, budynki socjalne, tęsknota, " +
                 "braki) przesuwają przez to morale o (premia ÷ ta wartość), np. −3/sol → −6 punktów.")]
        [SerializeField, Range(0.05f, 3f)] private float moraleFollowPerSol = 0.5f;
        [Tooltip("Od tej wartości potrzeba liczy się do morale jako w pełni zaspokojona (100%)")]
        [SerializeField, Range(1f, 100f)] private float needSatisfiedAt = 70f;
        [Tooltip("Do tej wartości potrzeba nie daje żadnego zadowolenia (0%)")]
        [SerializeField, Range(0f, 99f)] private float needUnhappyAt = 10f;

        [Header("Praca (zadowolenie z pracy, 0–100)")]
        [Tooltip("Do tej wartości dąży przy pracy zgodnej ze specjalizacją (inżynier buduje, botanik w szklarni)")]
        [SerializeField, Range(0f, 100f)] private float workMatchTarget = 100f;
        [Tooltip("…przy cudzej pracy (np. botanik na budowie, inżynier w ambulatorium)")]
        [SerializeField, Range(0f, 100f)] private float workMismatchTarget = 35f;
        [Tooltip("…przy pracy niczyjej (rozładunek, badania naukowe)")]
        [SerializeField, Range(0f, 100f)] private float workNeutralTarget = 65f;
        [Tooltip("…gdy nie ma żadnej pracy (czeka na zadanie)")]
        [SerializeField, Range(0f, 100f)] private float workIdleTarget = 55f;
        [Tooltip("O ile punktów na godzinę gry zmienia się Praca w stronę celu")]
        [SerializeField, Min(0f)] private float workChangePerHour = 3f;

        [Header("Osobowość (każdy inny)")]
        [Tooltip("Waga potrzeby, na której komuś zależy najbardziej (np. higiena ×1,6 w średniej do morale)")]
        [SerializeField, Min(1f)] private float strongNeedWeight = 1.6f;
        [Tooltip("…i jak szybciej ta potrzeba spada (×1,3)")]
        [SerializeField, Min(1f)] private float strongNeedDecay = 1.3f;
        [Tooltip("Waga potrzeby, na której zależy najmniej (×0,6)")]
        [SerializeField, Range(0.1f, 1f)] private float weakNeedWeight = 0.6f;
        [Tooltip("…i jak wolniej spada (×0,8)")]
        [SerializeField, Range(0.1f, 1f)] private float weakNeedDecay = 0.8f;
        [Tooltip("Jednorazowy spadek morale po śmierci członka załogi")]
        [SerializeField] private float moraleLossOnDeath = 25f;

        [Header("Narodziny i dzieci")]
        [Tooltip("Na ilu mieszkańców przypada 1 dziecko na okres (10 = przy 10 osobach 1 dziecko, przy 20 – 2 itd.)")]
        [SerializeField, Min(2)] private int peoplePerBirth = 10;
        [Tooltip("Długość okresu narodzin w solach (180 ≈ pół roku, miesiąc = 30 soli)")]
        [SerializeField, Min(1f)] private float birthPeriodSols = 180f;
        [Tooltip("Narodziny tylko, gdy średnie morale jest co najmniej takie")]
        [SerializeField, Range(0f, 100f)] private float birthMinMorale = 40f;
        [Tooltip("Po ilu solach dziecko dorasta (szkoła przyspiesza)")]
        [SerializeField, Min(1f)] private float childGrowSols = 360f;
        [Tooltip("Ile zużywa dziecko w porównaniu z dorosłym (0.5 = połowa racji)")]
        [SerializeField, Range(0.1f, 1f)] private float childConsumptionFactor = 0.5f;
        [Tooltip("Jednorazowy wzrost morale wszystkich po narodzinach")]
        [SerializeField, Min(0f)] private float birthMoraleBoost = 5f;
        [Tooltip("Wielkość modelu dziecka względem dorosłego")]
        [SerializeField, Range(0.3f, 1f)] private float childScale = 0.6f;
        [Tooltip("Imiona dla nowo narodzonych (losowane)")]
        [SerializeField] private List<string> childNames = new List<string>
        {
            "Ada", "Jan", "Ola", "Tymon", "Zuza", "Igor", "Nina", "Leon", "Maja", "Kuba",
            "Lena", "Olek", "Hania", "Staś", "Iga", "Tosia", "Wiktor", "Zosia", "Bruno", "Mila"
        };

        [Header("Portrety (okno załogi → szczegóły osoby)")]
        [Tooltip("Zdjęcia postaci: nazwa pliku = imię i nazwisko (np. „Ewa Kowalska”). Kto nie ma swojego – dostaje portret z puli.")]
        [SerializeField] private List<Texture2D> portraits = new List<Texture2D>();
        [Tooltip("Pula portretów dla dzieci i osób bez własnego zdjęcia (wybór stały dla danego imienia)")]
        [SerializeField] private List<Texture2D> portraitPool = new List<Texture2D>();
        [Tooltip("Pula portretów dzieci (urodzonych w kolonii) – wybór stały dla danego imienia")]
        [SerializeField] private List<Texture2D> childPortraitPool = new List<Texture2D>();

        /// <summary>
        /// Portret osoby: własny (nazwa pliku = imię i nazwisko) albo stały wybór z puli (dzieci – z puli dziecięcej).
        /// null, gdy nie ma żadnych portretów – wtedy UI pokazuje inicjały.
        /// </summary>
        public Texture2D GetPortrait(string displayName, bool child)
        {
            if (string.IsNullOrEmpty(displayName)) return null;
            if (!child)
            {
                foreach (Texture2D t in portraits)
                {
                    if (t != null && t.name == displayName) return t;
                }
            }

            List<Texture2D> pool = child && childPortraitPool.Count > 0 ? childPortraitPool : portraitPool;
            if (pool.Count == 0) return null;
            uint hash = 2166136261u;
            foreach (char c in displayName) hash = (hash ^ c) * 16777619u;
            return pool[(int)(hash % (uint)pool.Count)];
        }

        public int PeoplePerBirth => peoplePerBirth;
        public float BirthPeriodSols => birthPeriodSols;
        public float BirthMinMorale => birthMinMorale;
        public float ChildGrowSols => childGrowSols;
        public float ChildConsumptionFactor => childConsumptionFactor;
        public float BirthMoraleBoost => birthMoraleBoost;
        public float ChildScale => childScale;
        public IReadOnlyList<string> ChildNames => childNames;

        public GameObject AstronautPrefab => astronautPrefab;
        public IReadOnlyList<CrewMember> Roster => roster;
        /// <summary>Czy to postać fabularna, która nie ginie (o ile żyje ktoś inny).</summary>
        public bool IsStoryCharacter(string displayName) => !string.IsNullOrEmpty(displayName) && storyCharacters.Contains(displayName);
        public IReadOnlyList<ResourceAmount> ConsumptionPerPerson => consumptionPerPerson;
        public IReadOnlyList<ResourceAmount> ProductionPerPerson => productionPerPerson;
        public float DeliverHours => deliverHours;
        public float FatiguePerWorkHour => fatiguePerWorkHour;
        public float FatiguePerWalkHour => fatiguePerWalkHour;
        public float FatiguePerIdleHour => fatiguePerIdleHour;
        public float FatigueRecoveryPerRestHour => fatigueRecoveryPerRestHour;
        public float MaxRestBonus => maxRestBonus;
        public float TiredThreshold => tiredThreshold;
        public float HealthRegenPerRestHour => healthRegenPerRestHour;
        public IReadOnlyList<ShortageEffect> Shortages => shortages;
        public float StartMorale => startMorale;
        public float FoodDecayPerHour => foodDecayPerHour;
        public float HygieneDecayPerHour => hygieneDecayPerHour;
        public float FunDecayPerHour => funDecayPerHour;
        public float CriticalNeed => criticalNeed;
        public float OutdoorCriticalNeed => outdoorCriticalNeed;
        public float PrepareBeforeOutdoorNeed => prepareBeforeOutdoorNeed;
        public float MinActivityHours => minActivityHours;
        public float UnmetNeedMoralePerSol => unmetNeedMoralePerSol;
        public float MoraleFollowPerSol => moraleFollowPerSol;
        /// <summary>Zadowolenie z potrzeby 0–1: do needUnhappyAt nic, od needSatisfiedAt w pełni.</summary>
        public float NeedSatisfaction(float value) => Mathf.InverseLerp(needUnhappyAt, Mathf.Max(needUnhappyAt + 1f, needSatisfiedAt), value);
        public float WorkMatchTarget => workMatchTarget;
        public float WorkMismatchTarget => workMismatchTarget;
        public float WorkNeutralTarget => workNeutralTarget;
        public float WorkIdleTarget => workIdleTarget;
        public float WorkChangePerHour => workChangePerHour;
        public float StrongNeedWeight => strongNeedWeight;
        public float StrongNeedDecay => strongNeedDecay;
        public float WeakNeedWeight => weakNeedWeight;
        public float WeakNeedDecay => weakNeedDecay;
        public float MoraleLossOnDeath => moraleLossOnDeath;
        public float FunDecayGrowthPerSol => funDecayGrowthPerSol;
        public float MaxFunDecayMultiplier => maxFunDecayMultiplier;
        public float HomesicknessPerSol => homesicknessPerSol;
        public float MaxHomesickness => maxHomesickness;
        public float MaxCrowdedHygieneDecay => maxCrowdedHygieneDecay;
        public float StormDamagePerHour => stormDamagePerHour;
        public float StormLethalHours => stormLethalHours;
        public float CycloneStormMultiplier => cycloneStormMultiplier;
        public float StormRunSpeedFactor => stormRunSpeedFactor;
        public ResourceDefinition SpareParts => spareParts;
        public float SparePartsPerRepair => sparePartsPerRepair;
        public float RepairWithoutPartsSpeed => repairWithoutPartsSpeed;
    }
}
