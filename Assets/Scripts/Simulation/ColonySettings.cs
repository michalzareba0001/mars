using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Ogólne liczby do balansu kolonii: tempo czasu i (tymczasowo) zużycie przez załogę.
    /// Plik: Assets/Data/ColonySettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "ColonySettings", menuName = "Mars Colony/Ustawienia kolonii")]
    public class ColonySettings : ScriptableObject
    {
        [Header("Czas")]
        [Tooltip("Ile sekund prawdziwego czasu trwa jeden sol przy prędkości ×1")]
        [SerializeField, Min(1f)] private float secondsPerSol = 30f;

        [Tooltip("Mnożnik prędkości szybkiej (×3 według GDD)")]
        [SerializeField, Min(1f)] private float fastSpeedMultiplier = 3f;

        [Header("Załoga (tymczasowo – do kroku 5)")]
        [SerializeField, Min(0)] private int crewSize = 3;

        [Tooltip("Zużycie na jedną osobę na sol")]
        [SerializeField] private List<ResourceAmount> consumptionPerPerson = new List<ResourceAmount>();

        public float SecondsPerSol => secondsPerSol;
        public float FastSpeedMultiplier => fastSpeedMultiplier;
        public int CrewSize => crewSize;
        public IReadOnlyList<ResourceAmount> ConsumptionPerPerson => consumptionPerPerson;
    }
}
