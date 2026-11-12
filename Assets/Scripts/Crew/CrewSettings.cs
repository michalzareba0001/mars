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
        [Tooltip("Zużycie zasobów na jedną żywą osobę na sol")]
        [SerializeField] private List<ResourceAmount> consumptionPerPerson = new List<ResourceAmount>();
        [Tooltip("Co jedna żywa osoba wytwarza na sol (np. odpady organiczne – do kompostownika i kurnika)")]
        [SerializeField] private List<ResourceAmount> productionPerPerson = new List<ResourceAmount>();
        [Tooltip("Ile godzin trwa złożenie przyniesionej paczki w rakiecie")]
        [SerializeField, Min(0f)] private float deliverHours = 0.25f;

        [Header("Zmęczenie (0–100, na godzinę gry)")]
        [SerializeField] private float fatiguePerWorkHour = 5f;
        [SerializeField] private float fatiguePerWalkHour = 2f;
        [SerializeField] private float fatiguePerIdleHour = 0.5f;
        [SerializeField] private float fatigueRecoveryPerRestHour = 12f;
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
        [Tooltip("Spadek morale na sol za każdą potrzebę poniżej 30")]
        [SerializeField] private float unmetNeedMoralePerSol = 5f;
        [Tooltip("Wzrost morale na sol, gdy wszystkie potrzeby są powyżej 60")]
        [SerializeField] private float metNeedsMoralePerSol = 2f;

        [Header("Naprawy")]
        [Tooltip("Zasób „części zamienne” (robi je centrum badań z materiałów)")]
        [SerializeField] private ResourceDefinition spareParts;
        [Tooltip("Ile części zużywa jedna naprawa awarii")]
        [SerializeField, Min(0f)] private float sparePartsPerRepair = 1f;
        [Tooltip("Szybkość naprawy bez części (prowizorka), np. 0.4 = 2,5 raza dłużej")]
        [SerializeField, Range(0.05f, 1f)] private float repairWithoutPartsSpeed = 0.4f;

        [Header("Morale (0–100)")]
        [SerializeField] private float startMorale = 80f;
        [Tooltip("Jednorazowy spadek morale po śmierci członka załogi")]
        [SerializeField] private float moraleLossOnDeath = 25f;

        [Header("Narodziny i dzieci")]
        [Tooltip("Od ilu żywych mieszkańców w kolonii rodzą się dzieci")]
        [SerializeField, Min(2)] private int birthsFromPopulation = 10;
        [Tooltip("Szansa na narodziny na sol (0.025 = średnio 1 dziecko na 40 soli)")]
        [SerializeField, Range(0f, 1f)] private float birthChancePerSol = 0.025f;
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

        public int BirthsFromPopulation => birthsFromPopulation;
        public float BirthChancePerSol => birthChancePerSol;
        public float BirthMinMorale => birthMinMorale;
        public float ChildGrowSols => childGrowSols;
        public float ChildConsumptionFactor => childConsumptionFactor;
        public float BirthMoraleBoost => birthMoraleBoost;
        public float ChildScale => childScale;
        public IReadOnlyList<string> ChildNames => childNames;

        public GameObject AstronautPrefab => astronautPrefab;
        public IReadOnlyList<CrewMember> Roster => roster;
        public IReadOnlyList<ResourceAmount> ConsumptionPerPerson => consumptionPerPerson;
        public IReadOnlyList<ResourceAmount> ProductionPerPerson => productionPerPerson;
        public float DeliverHours => deliverHours;
        public float FatiguePerWorkHour => fatiguePerWorkHour;
        public float FatiguePerWalkHour => fatiguePerWalkHour;
        public float FatiguePerIdleHour => fatiguePerIdleHour;
        public float FatigueRecoveryPerRestHour => fatigueRecoveryPerRestHour;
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
        public float MetNeedsMoralePerSol => metNeedsMoralePerSol;
        public float MoraleLossOnDeath => moraleLossOnDeath;
        public ResourceDefinition SpareParts => spareParts;
        public float SparePartsPerRepair => sparePartsPerRepair;
        public float RepairWithoutPartsSpeed => repairWithoutPartsSpeed;
    }
}
