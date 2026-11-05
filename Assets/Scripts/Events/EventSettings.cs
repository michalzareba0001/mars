using UnityEngine;

namespace MarsColony.Events
{
    /// <summary>
    /// Liczby do balansu zdarzeń: burze piaskowe i awarie.
    /// Plik: Assets/Data/Events/EventSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "EventSettings", menuName = "Mars Colony/Ustawienia zdarzeń")]
    public class EventSettings : ScriptableObject
    {
        [Header("Burza piaskowa")]
        [Tooltip("Pierwsza burza jest na sztywno (GDD: ok. połowy etapu)")]
        [SerializeField, Min(1f)] private float firstStormSol = 90f;
        [Tooltip("Ile soli wcześniej gracz dostaje prognozę (min–max)")]
        [SerializeField] private Vector2 stormWarningSols = new Vector2(2f, 3f);
        [Tooltip("Ile soli trwa burza (min–max)")]
        [SerializeField] private Vector2 stormDurationSols = new Vector2(3f, 5f);
        [Tooltip("Odstęp między kolejnymi burzami (min–max, soli)")]
        [SerializeField] private Vector2 stormIntervalSols = new Vector2(35f, 60f);
        [Tooltip("Ile słońca dociera do paneli w czasie burzy (0.1 = 10%)")]
        [SerializeField, Range(0f, 1f)] private float stormSolarFactor = 0.1f;
        [Tooltip("Zapylenie paneli po burzy (0.6 = panele tracą 60% mocy, dopóki ich nie wyczyścisz)")]
        [SerializeField, Range(0f, 1f)] private float dustAfterStorm = 0.6f;
        [Tooltip("Ile godzin trwa wyczyszczenie jednych paneli")]
        [SerializeField, Min(0f)] private float cleanHours = 3f;

        [Header("Awarie")]
        [Tooltip("Szansa na awarię jednego modułu w ciągu sola")]
        [SerializeField, Range(0f, 1f)] private float breakdownChancePerSol = 0.02f;
        [Tooltip("Ile godzin pracy trwa naprawa")]
        [SerializeField, Min(0.5f)] private float repairHours = 5f;
        [Tooltip("Przez ile pierwszych soli nic się nie psuje (czas na rozkręcenie bazy)")]
        [SerializeField, Min(0f)] private float noBreakdownsBeforeSol = 8f;

        public float FirstStormSol => firstStormSol;
        public Vector2 StormWarningSols => stormWarningSols;
        public Vector2 StormDurationSols => stormDurationSols;
        public Vector2 StormIntervalSols => stormIntervalSols;
        public float StormSolarFactor => stormSolarFactor;
        public float DustAfterStorm => dustAfterStorm;
        public float CleanHours => cleanHours;
        public float BreakdownChancePerSol => breakdownChancePerSol;
        public float RepairHours => repairHours;
        public float NoBreakdownsBeforeSol => noBreakdownsBeforeSol;
    }
}
