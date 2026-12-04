using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Progress;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Hazards
{
    /// <summary>
    /// Zdarzenia dodatkowe (Docs/Scenariusz.md):
    ///  - koniunkcja słoneczna – ok. 14 soli bez łączności z Ziemią (transmisje czekają; sygnały conjunction_start/_end),
    ///  - burza słoneczna – promieniowanie: wszyscy do środka na kilkanaście godzin, kto zostanie na zewnątrz, traci zdrowie,
    ///  - meteoryt – rzadko; spada na budynek (awaria i pożar) albo obok,
    ///  - pierwsze dziecko na Marsie (sygnał first_birth) i rocznica katastrofy ARES-2 (sygnał ares2_anniversary).
    /// </summary>
    public class SkyEvents : MonoBehaviour, ISaveExtension
    {
        [Header("Koniunkcja słoneczna")]
        [SerializeField] private Vector2 conjunctionSol = new Vector2(420f, 470f);
        [SerializeField, Min(1f)] private float conjunctionSols = 14f;
        [Header("Burza słoneczna")]
        [SerializeField, Min(0f)] private float solarStormFromSol = 220f;
        [SerializeField] private Vector2 solarStormInterval = new Vector2(90f, 150f);
        [SerializeField, Min(1f)] private float solarStormHours = 14f;
        [SerializeField, Min(0f)] private float solarWarningHours = 5f;
        [SerializeField, Min(0f)] private float radiationPerHour = 4f;
        [Header("Meteoryty")]
        [SerializeField, Min(0f)] private float meteorFromSol = 160f;
        [SerializeField] private Vector2 meteorInterval = new Vector2(120f, 200f);
        [Header("Rocznica")]
        [Tooltip("Długość roku marsjańskiego w solach")]
        [SerializeField, Min(1f)] private float marsYearSols = 668f;

        public string SaveKey => "skyEvents";
        public bool SolarStormActive { get; private set; }

        private SolClock clock;
        private CrewManager crew;
        private StoryManager story;
        private ModuleSimulation modules;
        private BuildGrid grid;
        private ColonySettings colony;
        private IsometricCameraController cameraController;
        private RocketEffects effects;
        private double conjunctionStart = -1, conjunctionEnd = -1;
        private bool conjunctionAnnounced, conjunctionOver;
        private double nextSolarStorm = -1, solarStormEnd = -1;
        private bool solarWarned;
        private double nextMeteor = -1;

        private void Awake()
        {
            clock = FindAnyObjectByType<SolClock>();
            crew = FindAnyObjectByType<CrewManager>();
            story = FindAnyObjectByType<StoryManager>();
            modules = FindAnyObjectByType<ModuleSimulation>();
            grid = FindAnyObjectByType<BuildGrid>();
            cameraController = FindAnyObjectByType<IsometricCameraController>();
            effects = FindAnyObjectByType<RocketEffects>(FindObjectsInactive.Include);
            colony = AssetDatabaseFreeColony();
        }

        /// <summary>Ustawienia kolonii (termin drugiej misji – do rocznicy katastrofy) z dowolnego komponentu, który je zna.</summary>
        private ColonySettings AssetDatabaseFreeColony()
        {
            var deliveries = FindAnyObjectByType<DeliveryManager>();
            return deliveries != null ? deliveries.Colony : null;
        }

        private void OnEnable() => SaveExtensions.Register(this);
        private void OnDisable() => SaveExtensions.Unregister(this);

        private void Start()
        {
            if (conjunctionStart < 0) conjunctionStart = UnityEngine.Random.Range(conjunctionSol.x, conjunctionSol.y);
            if (nextSolarStorm < 0) nextSolarStorm = solarStormFromSol + UnityEngine.Random.Range(0f, solarStormInterval.x);
            if (nextMeteor < 0) nextMeteor = meteorFromSol + UnityEngine.Random.Range(0f, meteorInterval.x);
        }

        private void Update()
        {
            if (crew == null || crew.Members.Count == 0) return;
            double sols = clock.TotalSols;
            UpdateConjunction(sols);
            UpdateSolarStorm(sols);
            if (sols >= nextMeteor) Meteor();
            WatchMilestones(sols);
        }

        // ---------- Koniunkcja ----------

        private void UpdateConjunction(double sols)
        {
            if (conjunctionOver || story == null) return;
            if (!conjunctionAnnounced && sols >= conjunctionStart - 1.0)
            {
                conjunctionAnnounced = true;
                story.RaiseSignal("conjunction_start");
            }

            if (conjunctionEnd < 0 && sols >= conjunctionStart && !story.IsShowing)
            {
                conjunctionEnd = sols + conjunctionSols;
                story.CommsBlackout = true;
                MessageLog.Post($"Koniunkcja słoneczna: Słońce zasłania Ziemię. Brak łączności przez ok. {TextFormat.Sols(Mathf.RoundToInt(conjunctionSols))}.", 10f, true);
            }

            if (conjunctionEnd >= 0 && sols >= conjunctionEnd)
            {
                conjunctionOver = true;
                story.CommsBlackout = false;
                story.RaiseSignal("conjunction_end");
                MessageLog.Post("Łączność z Ziemią wróciła.", 6f);
            }
            else if (conjunctionEnd >= 0) story.CommsBlackout = true;
        }

        // ---------- Burza słoneczna ----------

        private void UpdateSolarStorm(double sols)
        {
            if (!SolarStormActive && !solarWarned && sols >= nextSolarStorm - solarWarningHours / 24.0)
            {
                solarWarned = true;
                crew.SetShelter("solar", true);
                GameSounds.Play(GameSound.Warning);
                MessageLog.Post($"Rozbłysk na Słońcu! Za ok. {Mathf.RoundToInt(solarWarningHours)} h burza słoneczna – wszyscy do środka bazy.", 10f, true);
            }

            if (!SolarStormActive && sols >= nextSolarStorm)
            {
                SolarStormActive = true;
                solarStormEnd = sols + solarStormHours / 24.0;
                story?.RaiseSignal("solar_storm_first");
            }

            if (SolarStormActive)
            {
                float hours = clock.DeltaSols * 24f;
                foreach (Astronaut a in crew.Members)
                    if (a != null && !a.IsDead && !a.IsInside) a.Hurt(radiationPerHour * hours, "promieniowanie burzy słonecznej");
                if (sols >= solarStormEnd)
                {
                    SolarStormActive = false;
                    solarWarned = false;
                    crew.SetShelter("solar", false);
                    nextSolarStorm = sols + UnityEngine.Random.Range(solarStormInterval.x, solarStormInterval.y);
                    MessageLog.Post("Burza słoneczna minęła – można wychodzić.", 5f);
                }
            }
        }

        // ---------- Meteoryt ----------

        private void Meteor()
        {
            nextMeteor = clock.TotalSols + UnityEngine.Random.Range(meteorInterval.x, meteorInterval.y);
            var targets = new List<ModuleRuntime>();
            foreach (ModuleRuntime m in modules.Modules) if (m != null && !m.IsRocket) targets.Add(m);
            bool hit = targets.Count > 0 && UnityEngine.Random.value < 0.5f;
            Vector3 point;
            string text;
            if (hit)
            {
                ModuleRuntime target = targets[UnityEngine.Random.Range(0, targets.Count)];
                point = target.transform.position;
                target.BreakDown(24f);
                HazardManager.Instance?.StartFire(grid.WorldToCell(point) + new Vector2Int(target.Area.width / 2 + 2, 0), 8f, 1.2f, "meteor");
                text = $"METEORYT uderzył w budynek: {target.Definition.DisplayName}! Awaria i pożar.";
            }
            else
            {
                Vector3 c = crew.Members[0].transform.position;
                point = c + new Vector3(UnityEngine.Random.Range(-40f, 40f), 0f, UnityEngine.Random.Range(-40f, 40f));
                point.y = grid.SurfaceHeight(point.x, point.z);
                text = "Meteoryt spadł niedaleko bazy – nikomu nic się nie stało. Drony mogą obejrzeć krater.";
            }

            if (effects != null) effects.Explosion(point + Vector3.up, point);
            if (cameraController != null) cameraController.Shake(0.4f, 1.5f);
            GameSounds.Play(GameSound.Warning);
            MessageLog.Post(text, 10f, true);
            story?.RaiseSignal("meteor_first");
        }

        // ---------- Kamienie milowe ----------

        private void WatchMilestones(double sols)
        {
            if (story == null) return;
            if (!story.HasSignal("first_birth") && crew.ChildCounter > 0)
            {
                story.RaiseSignal("first_birth");
                ColonyProgram.Instance?.ChangeSupport(8f, "pierwsze dziecko urodzone na Marsie");
            }

            float crashSol = colony != null ? colony.DeliverySol : 30f;
            if (!story.HasSignal("ares2_anniversary") && sols >= crashSol + marsYearSols) story.RaiseSignal("ares2_anniversary");
        }

        /// <summary>Tylko do testów.</summary>
        public void DebugMeteorNow() => Meteor();
        public void DebugSolarStormSoon() => nextSolarStorm = clock.TotalSols + 0.3;

        // ---------- Zapis ----------

        [Serializable]
        private class State
        {
            public double conjunctionStart = -1, conjunctionEnd = -1, nextSolarStorm = -1, solarStormEnd = -1, nextMeteor = -1;
            public bool conjunctionAnnounced, conjunctionOver, solarActive, solarWarned;
        }

        public string Capture(Func<ModuleRuntime, int> idOf) => JsonUtility.ToJson(new State
        {
            conjunctionStart = conjunctionStart, conjunctionEnd = conjunctionEnd, nextSolarStorm = nextSolarStorm, solarStormEnd = solarStormEnd,
            nextMeteor = nextMeteor, conjunctionAnnounced = conjunctionAnnounced, conjunctionOver = conjunctionOver,
            solarActive = SolarStormActive, solarWarned = solarWarned
        });

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            conjunctionStart = s.conjunctionStart;
            conjunctionEnd = s.conjunctionEnd;
            nextSolarStorm = s.nextSolarStorm;
            solarStormEnd = s.solarStormEnd;
            nextMeteor = s.nextMeteor;
            conjunctionAnnounced = s.conjunctionAnnounced;
            conjunctionOver = s.conjunctionOver;
            SolarStormActive = s.solarActive;
            solarWarned = s.solarWarned;
            if (story != null) story.CommsBlackout = conjunctionEnd >= 0 && !conjunctionOver;
            crew.SetShelter("solar", SolarStormActive || solarWarned);
        }
    }
}
