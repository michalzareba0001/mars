using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Ogólne liczby do balansu kolonii: tempo czasu (dane załogi są w CrewSettings).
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

        [Tooltip("O której godzinie sola 0 zaczyna się gra (dzień trwa 6:00–18:00)")]
        [SerializeField, Range(0f, 23.9f)] private float startHour = 7f;

        [Header("Misja")]
        [Tooltip("Nazwa misji na górnym pasku (robocza)")]
        [SerializeField] private string missionName = "ARES-1";
        [Tooltip("W którym solu przylatuje dostawa z Ziemi z drugą ekipą")]
        [SerializeField, Min(1)] private int deliverySol = 180;

        public float SecondsPerSol => secondsPerSol;
        public float FastSpeedMultiplier => fastSpeedMultiplier;
        public float StartHour => startHour;
        public string MissionName => missionName;
        public int DeliverySol => deliverySol;
    }
}
