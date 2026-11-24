using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Events
{
    /// <summary>
    /// Zdarzenia na Marsie:
    ///  - Burza piaskowa: ok. 2 razy w miesiącu, zapowiadana 2–3 sole wcześniej, trwa 2–5 soli. Panele nie dają prądu,
    ///    a załoga nie wychodzi na zewnątrz. Zwykła burza paneli nie niszczy – po niej znów działają;
    ///    turbiny wiatrowe dają w burzy kilka razy więcej prądu.
    ///  - Cyklon piaskowy: rzadszy i dłuższy – psuje część budynków, rwie połączenia i zasypuje panele
    ///    (trzeba je wyczyścić, żeby odzyskały moc).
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
        /// <summary>Czy obecna (albo zapowiedziana) burza to cyklon piaskowy – dłuższy i niszczący.</summary>
        public bool IsCyclone { get; private set; }
        /// <summary>Czy gracz już zna termin najbliższej burzy (prognoza).</summary>
        public bool IsStormForecast => !IsStormActive && forecastAnnounced;
        public float SolsUntilStorm => (float)(stormStart - clock.TotalSols);
        public float StormSolsLeft => (float)(stormEnd - clock.TotalSols);
        public float StormDurationSols => (float)(stormEnd - stormStart);
        /// <summary>Siła burzy 0–1 do efektów wizualnych (narasta i cichnie płynnie).</summary>
        public float StormIntensity01 { get; private set; }

        [Tooltip("Sieci – cyklon rozrywa kable, rury i tory")]
        [SerializeField] private MarsColony.Networks.NetworkManager networks;

        private double nextCycloneSol;
        private double stormStart;
        private double stormEnd;
        private float warningSols;
        private bool forecastAnnounced;

        private void Start()
        {
            nextCycloneSol = Random.Range(settings.CycloneIntervalSols.x, settings.CycloneIntervalSols.y);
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

        // ---------- Zapis gry ----------

        public SaveSystem.EventSave CaptureState() => new SaveSystem.EventSave
        {
            nextCycloneSol = nextCycloneSol,
            stormStart = stormStart,
            stormEnd = stormEnd,
            warningSols = warningSols,
            forecastAnnounced = forecastAnnounced,
            cyclone = IsCyclone,
            stormActive = IsStormActive,
            intensity = StormIntensity01
        };

        /// <summary>Wczytanie zapisu: plan burz, a trwająca burza działa od razu (bez komunikatów i ponownych zniszczeń).</summary>
        public void RestoreState(SaveSystem.EventSave state)
        {
            nextCycloneSol = state.nextCycloneSol;
            stormStart = state.stormStart;
            stormEnd = state.stormEnd;
            warningSols = state.warningSols;
            forecastAnnounced = state.forecastAnnounced;
            IsCyclone = state.cyclone;
            IsStormActive = state.stormActive;
            StormIntensity01 = Mathf.Clamp01(state.intensity);
            modules.SolarFactor = IsStormActive ? settings.StormSolarFactor : 1f;
            modules.StormActive = IsStormActive;
            crew.OutdoorBanned = IsStormActive;
            crew.StormApproaching = !IsStormActive && IsStormFrontNear(clock.TotalSols);
            crew.CycloneActive = IsStormActive && IsCyclone;
            if (dayNight != null) dayNight.Storm01 = StormIntensity01;
        }

        /// <summary>Do testów: następna burza zacznie się za podaną liczbę soli.</summary>
        public void ForceStormIn(float sols)
        {
            if (IsStormActive) return;
            ScheduleStorm(clock.TotalSols + sols);
        }

        /// <summary>Do testów: cyklon piaskowy za podaną liczbę soli.</summary>
        public void ForceCycloneIn(float sols)
        {
            if (IsStormActive) return;
            nextCycloneSol = clock.TotalSols + sols;
            ScheduleStorm(clock.TotalSols + sols, true);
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
            GameSounds.Play(GameSound.Alarm);
        }

        // ---------- Burza piaskowa ----------

        /// <summary>
        /// Planuje następną burzę. Gdy przypada termin cyklonu (albo cyklon wypada przed tą burzą),
        /// zamiast zwykłej burzy przychodzi cyklon – dłuższy i niszczący.
        /// </summary>
        private void ScheduleStorm(double start, bool forced = false)
        {
            IsCyclone = nextCycloneSol <= start;
            // Cyklon nie przychodzi zaraz po burzy (min. 3 sole przerwy), chyba że wymuszony do testów.
            double earliest = clock != null ? clock.TotalSols + (forced ? 0.25 : 3.0) : start;
            if (IsCyclone) start = System.Math.Max(nextCycloneSol, earliest);
            stormStart = start;
            Vector2 duration = IsCyclone ? settings.CycloneDurationSols : settings.StormDurationSols;
            stormEnd = start + Random.Range(duration.x, duration.y);
            warningSols = Random.Range(settings.StormWarningSols.x, settings.StormWarningSols.y);
            forecastAnnounced = false;
        }

        private void UpdateStorm(double now)
        {
            if (!IsStormActive)
            {
                // Stacja meteo daje prognozę kilka soli wcześniej.
                if (!forecastAnnounced && now >= stormStart - warningSols - modules.GetStormWarningBonus())
                {
                    forecastAnnounced = true;
                    GameSounds.Play(GameSound.Warning);
                    int sols = Mathf.Max(1, Mathf.CeilToInt(SolsUntilStorm));
                    float duration = Mathf.Max(MinDuration, StormDurationSols - modules.GetStormShortenBonus());
                    if (IsCyclone)
                        MessageLog.Post($"Prognoza: CYKLON PIASKOWY za {TextFormat.Sols(sols)} (potrwa ok. {TextFormat.Sols(Mathf.RoundToInt(duration))}). " +
                                        "Naładuj baterie, zrób zapasy części – cyklon zniszczy część budynków i połączeń.", 14f, true);
                    else
                        MessageLog.Post($"Prognoza: burza piaskowa za {TextFormat.Sols(sols)} (potrwa ok. {TextFormat.Sols(Mathf.RoundToInt(duration))}). " +
                                        "Naładuj baterie – w czasie burzy panele nie dają prądu, a budowa na zewnątrz stoi.", 12f);
                }

                // Front burzy kilka godzin przed nią: załoga rzuca pracę na zewnątrz i biegnie do schronienia.
                if (!crew.StormApproaching && IsStormFrontNear(now) && now < stormStart)
                {
                    crew.StormApproaching = true;
                    GameSounds.Play(GameSound.Warning);
                    float hours = Mathf.Max(0.5f, (float)(stormStart - now) * 24f);
                    string what = IsCyclone ? "CYKLONU" : "burzy piaskowej";
                    MessageLog.Post((modules.GetStormAlarmHours() > settings.StormEvacuationHours
                                        ? $"Stacja meteo: front {what} za ok. {Mathf.RoundToInt(hours)} h!"
                                        : $"Nadciąga front {what} – już go widać, zostało niewiele czasu!") +
                                    " Załoga rzuca pracę na zewnątrz i biegnie do bazy albo najbliższej hali.", 10f, true);
                }

                if (now >= stormStart) BeginStorm();
            }
            else if (now >= stormEnd)
            {
                EndStorm(now);
            }
        }

        /// <summary>Czy do burzy zostało mniej niż czas ewakuacji (front już widać).</summary>
        /// Bez stacji meteo front widać późno (StormEvacuationHours), stacja ogłasza alarm wcześniej (na wzniesieniu – jeszcze wcześniej).
        private bool IsStormFrontNear(double now) =>
            now >= stormStart - Mathf.Max(settings.StormEvacuationHours, modules.GetStormAlarmHours()) / 24f;

        private void BeginStorm()
        {
            IsStormActive = true;
            crew.StormApproaching = false; // teraz już trwa (OutdoorBanned)
            // Stacja meteo: burza krótsza (np. o 1 sol), ale nie krótsza niż minimum (burza 1 sol, cyklon 5 soli).
            float shorten = modules.GetStormShortenBonus();
            if (shorten > 0f) stormEnd = System.Math.Max(stormStart + MinDuration, stormEnd - shorten);
            GameSounds.Play(GameSound.Alarm);
            modules.SolarFactor = settings.StormSolarFactor;
            modules.StormActive = true;
            crew.OutdoorBanned = true;
            crew.CycloneActive = IsCyclone;
            if (IsCyclone)
            {
                CycloneDamage();
                return;
            }

            MessageLog.Post(settings.StormSolarFactor <= 0f
                ? "Burza piaskowa! Panele nie dają prądu (wiatraki – więcej), wyjścia i budowa na zewnątrz wstrzymane."
                : "Burza piaskowa! Panele prawie bez mocy (wiatraki – więcej), wyjścia i budowa na zewnątrz wstrzymane.", 10f);
        }

        private void EndStorm(double now)
        {
            IsStormActive = false;
            modules.SolarFactor = 1f;
            modules.StormActive = false;
            crew.OutdoorBanned = false;
            crew.StormApproaching = false;
            crew.CycloneActive = false;

            bool wasCyclone = IsCyclone;
            int dusty = 0;
            // Zwykła burza paneli nie niszczy. Dopiero cyklon zasypuje je całkiem – trzeba je wyczyścić.
            if (wasCyclone)
            {
                foreach (ModuleRuntime module in modules.Modules)
                {
                    if (!module.Definition.NeedsSunlight) continue;
                    module.AddDust(1f, settings.CleanHours * 2f);
                    dusty++;
                }
            }

            string what = wasCyclone ? "Cyklon" : "Burza";
            MessageLog.Post(dusty > 0
                ? $"{what} minęła. Panele są zapylone – trzeba je wyczyścić, żeby odzyskały moc."
                : $"{what} minęła.", 10f);

            if (wasCyclone) nextCycloneSol = now + Random.Range(settings.CycloneIntervalSols.x, settings.CycloneIntervalSols.y);
            ScheduleStorm(now + Random.Range(settings.StormIntervalSols.x, settings.StormIntervalSols.y));
        }

        /// <summary>Najkrótsza możliwa burza (stacja meteo nie skróci poniżej): zwykła 1 sol, cyklon – minimum z ustawień.</summary>
        private float MinDuration => IsCyclone ? settings.CycloneDurationSols.x : 1f;

        // ---------- Cyklon ----------

        /// <summary>Szkody cyklonu: część budynków się psuje, część połączeń zostaje rozerwana.</summary>
        private void CycloneDamage()
        {
            var candidates = new System.Collections.Generic.List<ModuleRuntime>();
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module != null && module.Definition.CanBreakDown && !module.IsBroken) candidates.Add(module);
            }

            int broken = 0;
            int toBreak = candidates.Count == 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(candidates.Count * settings.CycloneBreakdownFraction));
            for (int i = 0; i < toBreak && candidates.Count > 0; i++)
            {
                int pick = Random.Range(0, candidates.Count);
                candidates[pick].BreakDown(settings.RepairHours * 1.5f);
                candidates.RemoveAt(pick);
                broken++;
            }

            int torn = 0;
            if (networks != null)
            {
                foreach (MarsColony.Networks.NetworkLink link in new System.Collections.Generic.List<MarsColony.Networks.NetworkLink>(networks.Links))
                {
                    if (Random.value < settings.CycloneLinkDamageChance && link.Damage(settings.CycloneLinkDamage)) torn++;
                }
            }

            MessageLog.Post($"CYKLON PIASKOWY! Panele bez prądu, wyjścia zabronione. Zniszczenia: {broken} budynków do naprawy, " +
                            $"{torn} rozerwanych połączeń (trzeba je ułożyć od nowa). Roboty mogą naprawiać mimo cyklonu.", 14f, true);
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
                GameSounds.Play(GameSound.Alarm);
            }
        }
    }
}
