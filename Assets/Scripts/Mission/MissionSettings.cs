using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Warunki wygranej etapu 1 i zasady dostawy (GDD: „Wygrana w etapie 1”).
    /// Plik: Assets/Data/Mission/MissionSettings.asset. Termin dostawy jest w ColonySettings.
    /// </summary>
    [CreateAssetMenu(fileName = "MissionSettings", menuName = "Mars Colony/Ustawienia misji")]
    public class MissionSettings : ScriptableObject
    {
        [Header("Cele etapu (w dniu dostawy)")]
        [Tooltip("Ile osób musi się zmieścić w kwaterach (rakieta + habitaty)")]
        [SerializeField, Min(1)] private int requiredQuarters = 6;
        [Tooltip("Moduły, które muszą stać i działać (np. generator tlenu, ekstraktor wody, lądowisko)")]
        [SerializeField] private List<ModuleDefinition> requiredModules = new List<ModuleDefinition>();
        [SerializeField] private ResourceDefinition foodResource;
        [Tooltip("Zapas jedzenia dla powiększonej załogi")]
        [SerializeField, Min(0f)] private float requiredFood = 200f;

        [Header("Dostawa")]
        [Tooltip("Ile soli przed terminem okazuje się, czy start dostawy się opóźni")]
        [SerializeField, Min(1)] private int delayDecisionSolsBefore = 40;
        [Tooltip("Szansa na opóźnienie startu dostawy")]
        [SerializeField, Range(0f, 1f)] private float delayChance = 0.3f;
        [Tooltip("O ile soli dostawa się opóźnia (min–max)")]
        [SerializeField] private Vector2Int delaySols = new Vector2Int(20, 40);
        [Tooltip("Czas animacji lądowania statku z dostawą (sekundy)")]
        [SerializeField, Min(1f)] private float deliveryDescentSeconds = 6f;

        public int RequiredQuarters => requiredQuarters;
        public IReadOnlyList<ModuleDefinition> RequiredModules => requiredModules;
        public ResourceDefinition FoodResource => foodResource;
        public float RequiredFood => requiredFood;
        public int DelayDecisionSolsBefore => delayDecisionSolsBefore;
        public float DelayChance => delayChance;
        public Vector2Int DelaySols => delaySols;
        public float DeliveryDescentSeconds => deliveryDescentSeconds;
    }
}
