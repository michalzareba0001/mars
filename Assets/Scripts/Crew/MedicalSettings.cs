using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>Jedna choroba albo kontuzja (np. „złamana ręka”).</summary>
    [Serializable]
    public class ConditionDefinition
    {
        [Tooltip("Nazwa dla gracza, małą literą, np. „złamana ręka”")]
        public string name = "przeziębienie";
        [Tooltip("Kontuzja (wypadek przy pracy) – inaczej choroba")]
        public bool injury;
        [Tooltip("Poważna: bez ambulatorium nie zdrowieje, tylko słabnie")]
        public bool serious;
        [Tooltip("Jak często trafia się ta, a nie inna (waga losowania)")]
        [Min(0f)] public float weight = 1f;
        [Tooltip("Ile zdrowia ubywa od razu (kontuzja)")]
        [Min(0f)] public float healthLoss;
        [Tooltip("Ile zdrowia ubywa na sol, gdy pacjent nie leży w ambulatorium")]
        [Min(0f)] public float healthLossPerSolUntreated = 2f;
        [Tooltip("Ile godzin leczenia potrzeba (w ambulatorium z obsługą idzie szybciej)")]
        [Min(1f)] public float treatmentHours = 36f;
    }

    /// <summary>
    /// Choroby, kontuzje, leczenie i pochówek – liczby do balansu (Assets/Data/Crew/MedicalSettings).
    ///
    /// Kontuzje zdarzają się przy pracy (budowa, naprawy, rozładunek...) – częściej, gdy astronauta jest zmęczony.
    /// Choroby przychodzą losowo – częściej przy brudzie (niska higiena) i brakach jedzenia, wody czy tlenu.
    /// Chory nie pracuje. W ambulatorium leży w łóżku: potrzeby ma zaspokojone, zdrowie nie spada, a leczenie
    /// idzie szybciej z obsługą (lekarz +40%). Bez łóżka zdrowieje powoli w bazie (lekkie) albo wcale (poważne),
    /// a zdrowie spada – poważna choroba bez leczenia może zabić.
    /// </summary>
    [CreateAssetMenu(fileName = "MedicalSettings", menuName = "Mars Colony/Choroby i leczenie")]
    public class MedicalSettings : ScriptableObject
    {
        [Header("Jak często")]
        [Tooltip("Szansa na kontuzję na godzinę pracy (przy zmęczeniu 0)")]
        [SerializeField, Min(0f)] private float injuryChancePerWorkHour = 0.0015f;
        [Tooltip("Mnożnik szansy na kontuzję przy zmęczeniu 100 (zmęczony = nieuważny)")]
        [SerializeField, Min(1f)] private float exhaustedInjuryMultiplier = 2.5f;
        [Tooltip("Szansa na chorobę na sol (każda osoba)")]
        [SerializeField, Min(0f)] private float illnessChancePerSol = 0.012f;
        [Tooltip("Mnożnik szansy na chorobę przy higienie poniżej 30")]
        [SerializeField, Min(1f)] private float dirtyIllnessMultiplier = 2f;
        [Tooltip("Mnożnik szansy na chorobę, gdy brakuje jedzenia, wody albo tlenu")]
        [SerializeField, Min(1f)] private float shortageIllnessMultiplier = 2f;

        [Header("Leczenie")]
        [Tooltip("Szybkość leczenia w łóżku ambulatorium bez obsługi (1 = godzina leczenia na godzinę)")]
        [SerializeField, Min(0f)] private float bedSpeedUnstaffed = 0.5f;
        [Tooltip("Ile szybciej z pełną obsadą (1 = ×2 przy wydajności obsady 100%; lekarz ma +40%)")]
        [SerializeField, Min(0f)] private float staffSpeedBonus = 1f;
        [Tooltip("Lekka choroba / kontuzja poza ambulatorium (odpoczynek w bazie)")]
        [SerializeField, Min(0f)] private float homeSpeed = 0.3f;
        [Tooltip("Poważna poza ambulatorium (0 = nie zdrowieje, tylko słabnie)")]
        [SerializeField, Min(0f)] private float seriousHomeSpeed;
        [Tooltip("Ile punktów jedzenia, higieny i snu wraca na godzinę w łóżku ambulatorium (opieka)")]
        [SerializeField, Min(0f)] private float bedCarePerHour = 8f;

        [Header("Śmierć i pochówek")]
        [Tooltip("Spadek morale na sol (każdy żywy) za każde niepochowane ciało")]
        [SerializeField, Min(0f)] private float unburiedMoralePerSol = 2f;
        [Tooltip("Najwyżej tyle niepochowanych ciał się liczy")]
        [SerializeField, Min(1)] private int maxUnburiedCounted = 3;
        [Tooltip("Morale dla wszystkich po pogrzebie (pożegnanie)")]
        [SerializeField, Min(0f)] private float burialMoraleBoost = 3f;
        [Tooltip("Godziny: przygotowanie ciała do przeniesienia")]
        [SerializeField, Min(0.1f)] private float pickupHours = 0.5f;
        [Tooltip("Godziny: pochówek na cmentarzu")]
        [SerializeField, Min(0.1f)] private float burialHours = 2f;

        [Header("Choroby i kontuzje")]
        [SerializeField] private List<ConditionDefinition> conditions = new List<ConditionDefinition>
        {
            new ConditionDefinition { name = "skręcona kostka", injury = true, weight = 3f, healthLoss = 10f, healthLossPerSolUntreated = 0f, treatmentHours = 24f },
            new ConditionDefinition { name = "rozcięta dłoń", injury = true, weight = 3f, healthLoss = 8f, healthLossPerSolUntreated = 1f, treatmentHours = 18f },
            new ConditionDefinition { name = "złamana ręka", injury = true, serious = true, weight = 1.5f, healthLoss = 30f, healthLossPerSolUntreated = 2f, treatmentHours = 72f },
            new ConditionDefinition { name = "uraz głowy", injury = true, serious = true, weight = 0.8f, healthLoss = 40f, healthLossPerSolUntreated = 5f, treatmentHours = 96f },
            new ConditionDefinition { name = "przeziębienie", weight = 3f, healthLossPerSolUntreated = 2f, treatmentHours = 36f },
            new ConditionDefinition { name = "zatrucie pokarmowe", weight = 2f, healthLoss = 5f, healthLossPerSolUntreated = 4f, treatmentHours = 30f },
            new ConditionDefinition { name = "zapalenie płuc od pyłu", serious = true, weight = 1f, healthLoss = 5f, healthLossPerSolUntreated = 7f, treatmentHours = 110f }
        };

        public float InjuryChancePerWorkHour => injuryChancePerWorkHour;
        public float ExhaustedInjuryMultiplier => exhaustedInjuryMultiplier;
        public float IllnessChancePerSol => illnessChancePerSol;
        public float DirtyIllnessMultiplier => dirtyIllnessMultiplier;
        public float ShortageIllnessMultiplier => shortageIllnessMultiplier;
        public float BedSpeedUnstaffed => bedSpeedUnstaffed;
        public float StaffSpeedBonus => staffSpeedBonus;
        public float HomeSpeed => homeSpeed;
        public float SeriousHomeSpeed => seriousHomeSpeed;
        public float BedCarePerHour => bedCarePerHour;
        public float UnburiedMoralePerSol => unburiedMoralePerSol;
        public int MaxUnburiedCounted => maxUnburiedCounted;
        public float BurialMoraleBoost => burialMoraleBoost;
        public float PickupHours => pickupHours;
        public float BurialHours => burialHours;
        public IReadOnlyList<ConditionDefinition> Conditions => conditions;

        /// <summary>Losuje kontuzję (injury = true) albo chorobę według wag. Null, gdy lista jest pusta.</summary>
        public ConditionDefinition Pick(bool injury)
        {
            float total = 0f;
            foreach (ConditionDefinition c in conditions) if (c.injury == injury) total += c.weight;
            if (total <= 0f) return null;
            float roll = UnityEngine.Random.value * total;
            foreach (ConditionDefinition c in conditions)
            {
                if (c.injury != injury) continue;
                roll -= c.weight;
                if (roll <= 0f) return c;
            }

            return null;
        }

        public ConditionDefinition Find(string conditionName)
        {
            foreach (ConditionDefinition c in conditions) if (c.name == conditionName) return c;
            return null;
        }
    }
}
