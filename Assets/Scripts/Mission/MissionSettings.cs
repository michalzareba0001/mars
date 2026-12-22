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

        [Tooltip("Misja z „Dalej, czekając na statek”: kolejna startuje od razu, jeśli do przylotu zostało co najmniej tyle soli")]
        [SerializeField, Min(0)] private int backgroundMinWaitSols = 5;
        [Tooltip("Ile soli misja jest bieżąca, zanim przejdzie w tło (żeby gracz zdążył ją zobaczyć)")]
        [SerializeField, Min(0f)] private float backgroundAfterSols = 0.25f;

        public IReadOnlyList<MissionDefinition> Missions => missions;
        public int BackgroundMinWaitSols => backgroundMinWaitSols;
        public float BackgroundAfterSols => backgroundAfterSols;
    }
}
