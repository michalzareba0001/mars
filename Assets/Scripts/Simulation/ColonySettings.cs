using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Ogólne liczby do balansu kolonii: tempo czasu, misja, rozbiórka (dane załogi są w CrewSettings).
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

        [Header("Budowa")]
        [Tooltip("Mnożnik czasu budowy wszystkich budynków (1.5 = o połowę dłużej niż godziny w definicjach modułów). " +
                 "Działa na nowe budowy; ulepszenia mają własne godziny.")]
        [SerializeField, Min(0.1f)] private float buildTimeMultiplier = 1.5f;

        [Header("Rozbiórka budynków")]
        [Tooltip("Jaką część kosztu budowy (i opłaconych ulepszeń) odzyskujemy przy rozbiórce (0.5 = połowę)")]
        [SerializeField, Range(0f, 1f)] private float demolishRefund = 0.5f;
        [Tooltip("Rozbiórka trwa tyle razy czas budowy (0.5 = dwa razy krócej niż budowa)")]
        [SerializeField, Min(0.05f)] private float demolishHoursFactor = 0.5f;

        public float SecondsPerSol => secondsPerSol;
        public float FastSpeedMultiplier => fastSpeedMultiplier;
        public float StartHour => startHour;
        public string MissionName => missionName;

        /// <summary>
        /// Nazwa kolejnego statku programu: 1 = nasza misja („ARES-1”), 2 = druga misja („ARES-2”), 3 = pierwsza dostawa…
        /// Nazwa misji kończąca się liczbą jest numerowana dalej, inna dostaje dopisek („Baza · 3”).
        /// </summary>
        public string ShipName(int index)
        {
            string name = string.IsNullOrEmpty(missionName) ? "Baza" : missionName;
            int digits = name.Length;
            while (digits > 0 && char.IsDigit(name[digits - 1])) digits--;
            if (digits < name.Length) return name.Substring(0, digits) + index;
            return $"{name} · {index}";
        }
        public int DeliverySol => deliverySol;
        public float BuildTimeMultiplier => buildTimeMultiplier;
        public float DemolishRefund => demolishRefund;
        public float DemolishHoursFactor => demolishHoursFactor;
    }
}
