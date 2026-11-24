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
        [Tooltip("Pierwsza burza jest na sztywno (ok. miesiąc po lądowaniu, po przylocie drugiej misji)")]
        [SerializeField, Min(1f)] private float firstStormSol = 35f;
        [Tooltip("Ile soli wcześniej gracz dostaje prognozę (min–max)")]
        [SerializeField] private Vector2 stormWarningSols = new Vector2(2f, 3f);
        [Tooltip("Bez stacji meteo: ile godzin gry przed burzą widać jej front (alarm – załoga rzuca pracę na zewnątrz " +
                 "i biegnie do schronienia). Stacja meteo daje wcześniejszy alarm (ModuleDefinition → stormAlarmHours)")]
        [SerializeField, Min(0f)] private float stormEvacuationHours = 0.5f;
        [Tooltip("Ile soli trwa burza (min–max)")]
        [SerializeField] private Vector2 stormDurationSols = new Vector2(2f, 5f);
        [Tooltip("Odstęp od końca burzy do początku następnej (min–max, soli). 10–16 + czas burzy ≈ 2 razy w miesiącu")]
        [SerializeField] private Vector2 stormIntervalSols = new Vector2(10f, 16f);
        [Tooltip("Ile słońca dociera do paneli w czasie burzy (0 = panele nie dają prądu, 0.1 = 10%)")]
        [SerializeField, Range(0f, 1f)] private float stormSolarFactor = 0f;
        [Tooltip("Ile godzin trwa wyczyszczenie jednych paneli")]
        [SerializeField, Min(0f)] private float cleanHours = 3f;

        [Header("Cyklon piaskowy")]
        [Tooltip("Co ile soli przychodzi cyklon (min–max). 90–180 ≈ co 3–6 miesięcy; pierwszy też w tym przedziale")]
        [SerializeField] private Vector2 cycloneIntervalSols = new Vector2(90f, 180f);
        [Tooltip("Ile soli trwa cyklon (min–max). Stacja meteo skraca, ale nie poniżej minimum")]
        [SerializeField] private Vector2 cycloneDurationSols = new Vector2(5f, 7f);
        [Tooltip("Jaka część budynków psuje się na początku cyklonu")]
        [SerializeField, Range(0f, 1f)] private float cycloneBreakdownFraction = 0.35f;
        [Tooltip("Szansa, że cyklon rozerwie dane połączenie (kabel, rura, tory)")]
        [SerializeField, Range(0f, 1f)] private float cycloneLinkDamageChance = 0.35f;
        [Tooltip("Jaką część rozerwanego połączenia trzeba ułożyć od nowa")]
        [SerializeField, Range(0.05f, 1f)] private float cycloneLinkDamage = 0.5f;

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
        public float StormEvacuationHours => stormEvacuationHours;
        public Vector2 StormIntervalSols => stormIntervalSols;
        public float StormSolarFactor => stormSolarFactor;
        public float CleanHours => cleanHours;
        public Vector2 CycloneIntervalSols => cycloneIntervalSols;
        public Vector2 CycloneDurationSols => cycloneDurationSols;
        public float CycloneBreakdownFraction => cycloneBreakdownFraction;
        public float CycloneLinkDamageChance => cycloneLinkDamageChance;
        public float CycloneLinkDamage => cycloneLinkDamage;
        public float BreakdownChancePerSol => breakdownChancePerSol;
        public float RepairHours => repairHours;
        public float NoBreakdownsBeforeSol => noBreakdownsBeforeSol;
    }
}
