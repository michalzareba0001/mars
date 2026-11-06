using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Events
{
    /// <summary>
    /// Zdarzenia na Marsie:
    ///  - Burza piaskowa: zapowiadana 2–3 sole wcześniej. W czasie burzy panele dają ułamek mocy,
    ///    a załoga nie wychodzi na zewnątrz. Po burzy panele są zapylone i trzeba je wyczyścić.
    ///    Pierwsza burza jest w stałym terminie (GDD), kolejne w losowych odstępach.
    ///  - Awarie: bez ostrzeżenia losowy moduł się psuje i stoi do naprawy.
    /// Liczby są w EventSettings.
    /// </summary>
    public class EventManager : MonoBehaviour
    {
        [SerializeField] private EventSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private CrewManager crew;
        [Tooltip("Światło słońca – w czasie burzy przygasa i robi się pomarańczowe")]
        [SerializeField] private DayNightCycle dayNight;
        [Tooltip("Jak szybko burza narasta i cichnie (w solach) – tylko efekt wizualny")]
        [SerializeField, Min(0.01f)] private float stormFadeSols = 0.15f;

        public bool IsStormActive { get; private set; }
        /// <summary>Czy gracz już zna termin najbliższej burzy (prognoza).</summary>
        public bool IsStormForecast => !IsStormActive && forecastAnnounced;
        public float SolsUntilStorm => (float)(stormStart - clock.TotalSols);
        public float StormSolsLeft => (float)(stormEnd - clock.TotalSols);
        public float StormDurationSols => (float)(stormEnd - stormStart);
        /// <summary>Siła burzy 0–1 do efektów wizualnych (narasta i cichnie płynnie).</summary>
        public float StormIntensity01 { get; private set; }

        private double stormStart;
        private double stormEnd;
        private float warningSols;
        private bool forecastAnnounced;

        private void Start()
        {
            ScheduleStorm(settings.FirstStormSol);
        }

        private void Update()
        {
            double now = clock.TotalSols;
            UpdateStorm(now);
            UpdateBreakdowns(now);

            // Efekt wizualny liczony w czasie gry – na pauzie zostaje bez zmian.
            float target = IsStormActive ? 1f : 0f;
            StormIntensity01 = Mathf.MoveTowards(StormIntensity01, target, clock.DeltaSols / stormFadeSols);
            if (dayNight != null) dayNight.Storm01 = StormIntensity01;
        }

        /// <summary>Do testów: następna burza zacznie się za podaną liczbę soli.</summary>
        public void ForceStormIn(float sols)
        {
            if (IsStormActive) return;
            ScheduleStorm(clock.TotalSols + sols);
        }

        /// <summary>Do testów: awaria losowego modułu, który może się zepsuć.</summary>
        public void ForceRandomBreakdown()
        {
            var candidates = new System.Collections.Generic.List<ModuleRuntime>();
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition.CanBreakDown && !module.IsBroken) candidates.Add(module);
            }

            if (candidates.Count == 0) return;
            ModuleRuntime chosen = candidates[Random.Range(0, candidates.Count)];
            chosen.BreakDown(settings.RepairHours);
            MessageLog.Post($"Awaria: {chosen.Definition.DisplayName} przestał działać. Potrzebna naprawa.", 8f);
        }

        // ---------- Burza piaskowa ----------

        private void ScheduleStorm(double start)
        {
            stormStart = start;
            stormEnd = start + Random.Range(settings.StormDurationSols.x, settings.StormDurationSols.y);
            warningSols = Random.Range(settings.StormWarningSols.x, settings.StormWarningSols.y);
            forecastAnnounced = false;
        }

        private void UpdateStorm(double now)
        {
            if (!IsStormActive)
            {
                if (!forecastAnnounced && now >= stormStart - warningSols)
                {
                    forecastAnnounced = true;
                    int sols = Mathf.Max(1, Mathf.CeilToInt(SolsUntilStorm));
                    MessageLog.Post($"Prognoza: burza piaskowa za {TextFormat.Sols(sols)} (potrwa ok. {TextFormat.Sols(Mathf.RoundToInt(StormDurationSols))}). " +
                                    "Naładuj baterie i zrób zapasy – w czasie burzy panele prawie nie działają.", 12f);
                }

                if (now >= stormStart) BeginStorm();
            }
            else if (now >= stormEnd)
            {
                EndStorm(now);
            }
        }

        private void BeginStorm()
        {
            IsStormActive = true;
            modules.SolarFactor = settings.StormSolarFactor;
            crew.OutdoorBanned = true;
            MessageLog.Post("Burza piaskowa! Panele prawie bez mocy, wyjścia na zewnątrz zabronione.", 10f);
        }

        private void EndStorm(double now)
        {
            IsStormActive = false;
            modules.SolarFactor = 1f;
            crew.OutdoorBanned = false;

            int dusty = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (!module.Definition.NeedsSunlight) continue;
                module.AddDust(settings.DustAfterStorm, settings.CleanHours);
                dusty++;
            }

            MessageLog.Post(dusty > 0
                ? "Burza minęła. Panele są zapylone – trzeba je wyczyścić, żeby odzyskały moc."
                : "Burza minęła.", 10f);

            ScheduleStorm(now + Random.Range(settings.StormIntervalSols.x, settings.StormIntervalSols.y));
        }

        // ---------- Awarie ----------

        private void UpdateBreakdowns(double now)
        {
            float deltaSols = clock.DeltaSols;
            if (deltaSols <= 0f || now < settings.NoBreakdownsBeforeSol) return;

            // Szansa w tej klatce = szansa na sol × ułamek sola, który minął.
            float chance = settings.BreakdownChancePerSol * deltaSols;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (!module.Definition.CanBreakDown || module.IsBroken) continue;
                // Ulepszone moduły psują się rzadziej.
                if (Random.value >= chance * module.BreakdownMultiplier) continue;

                module.BreakDown(settings.RepairHours);
                MessageLog.Post($"Awaria: {module.Definition.DisplayName} przestał działać. Potrzebna naprawa.", 8f);
            }
        }
    }
}
