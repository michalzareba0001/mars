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

        [Header("Morale (0–100)")]
        [SerializeField] private float startMorale = 80f;
        [Tooltip("Jednorazowy spadek morale po śmierci członka załogi")]
        [SerializeField] private float moraleLossOnDeath = 25f;

        public GameObject AstronautPrefab => astronautPrefab;
        public IReadOnlyList<CrewMember> Roster => roster;
        public IReadOnlyList<ResourceAmount> ConsumptionPerPerson => consumptionPerPerson;
        public float DeliverHours => deliverHours;
        public float FatiguePerWorkHour => fatiguePerWorkHour;
        public float FatiguePerWalkHour => fatiguePerWalkHour;
        public float FatiguePerIdleHour => fatiguePerIdleHour;
        public float FatigueRecoveryPerRestHour => fatigueRecoveryPerRestHour;
        public float TiredThreshold => tiredThreshold;
        public float HealthRegenPerRestHour => healthRegenPerRestHour;
        public IReadOnlyList<ShortageEffect> Shortages => shortages;
        public float StartMorale => startMorale;
        public float MoraleLossOnDeath => moraleLossOnDeath;
    }
}
