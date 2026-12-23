using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Specjalizacja astronauty (inżynier, botanik, lekarz...): w czym pracuje szybciej.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Specjalizacja.
    /// </summary>
    [CreateAssetMenu(fileName = "Specialization", menuName = "Mars Colony/Specjalizacja")]
    public class SpecializationDefinition : ScriptableObject
    {
        [Serializable]
        public struct TaskBonus
        {
            public TaskType task;
            [Tooltip("Mnożnik szybkości pracy, np. 1.25 = +25%")]
            [Min(0.1f)] public float multiplier;
        }

        [SerializeField] private string displayName = "Specjalista";
        [Tooltip("Kolor pasa na skafandrze i w kartach załogi")]
        [SerializeField] private Color color = Color.white;
        [SerializeField] private List<TaskBonus> bonuses = new List<TaskBonus>();

        [Header("Działanie na całą załogę (gdy ten specjalista żyje)")]
        [Tooltip("Mnożnik leczenia w czasie odpoczynku, np. 1.4 = +40% (lekarz)")]
        [SerializeField, Min(0f)] private float crewHealingMultiplier = 1f;
        [Tooltip("Mnożnik spadków morale, np. 0.75 = morale spada wolniej (lekarz)")]
        [SerializeField, Min(0f)] private float crewMoraleLossMultiplier = 1f;

        public string DisplayName => displayName;
        public Color Color => color;
        public float CrewHealingMultiplier => crewHealingMultiplier;
        public float CrewMoraleLossMultiplier => crewMoraleLossMultiplier;
        /// <summary>W czym jest szybszy – praca „w zawodzie” (do statystyki Praca i panelu szczegółów).</summary>
        public IReadOnlyList<TaskBonus> Bonuses => bonuses;

        /// <summary>Mnożnik szybkości dla rodzaju zadania (1 = bez bonusu).</summary>
        public float GetMultiplier(TaskType task)
        {
            foreach (TaskBonus bonus in bonuses)
            {
                if (bonus.task == task) return bonus.multiplier;
            }

            return 1f;
        }
    }
}
