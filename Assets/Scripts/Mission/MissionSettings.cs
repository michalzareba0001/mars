using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Łańcuch misji – po kolei, pierwsze to samouczek.
    /// Plik: Assets/Data/Mission/MissionSettings.asset, misje w Assets/Data/Mission/Missions.
    /// </summary>
    [CreateAssetMenu(fileName = "MissionSettings", menuName = "Mars Colony/Ustawienia misji")]
    public class MissionSettings : ScriptableObject
    {
        [Tooltip("Misje w kolejności (pierwsze = samouczek)")]
        [SerializeField] private List<MissionDefinition> missions = new List<MissionDefinition>();

        public IReadOnlyList<MissionDefinition> Missions => missions;
    }
}
