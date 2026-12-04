using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Exploration;
using MarsColony.Logistics;
using MarsColony.Mission;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Hazards
{
    /// <summary>
    /// Trzęsienia ziemi (akt VI, Docs/Scenariusz.md): wiercenia obudziły aktywność sejsmiczną.
    ///  - pierwsze trzęsienie jest w scenariuszu (misja „Ziemia drży”), jedno z kolejnych odsłania jaskinię (misja „Jaskinia”),
    ///  - potem losowo; im więcej pracujących wiertni, tym częściej (decyzja D5 to wzmacnia albo osłabia),
    ///  - trzęsienie: wstrząs kamery, awarie losowych budynków (wzmocnione rzadko), ranni na zewnątrz, czasem pożar,
    ///  - stacja sejsmiczna ostrzega kilka godzin wcześniej – załoga chowa się do środka,
    ///  - wzmocnienie budynku: przycisk w panelu budynku (po pierwszym trzęsieniu).
    /// Sygnały: quake_first, quake_repaired. Licznik: reinforced.
    /// </summary>
    public class QuakeManager : MonoBehaviour, ISaveExtension, IBuildingPanelExtension
    {
        [Tooltip("Misja, w której przychodzi pierwsze trzęsienie (po kilku solach)")]
        [SerializeField] private string firstQuakeMission = "33_Quake";
        [Tooltip("Misja, w której trzęsienie odsłania jaskinię")]
        [SerializeField] private string caveQuakeMission = "36_Cave";
        [SerializeField, Min(0.5f)] private float scriptedDelaySols = 3f;
        [Tooltip("Średni odstęp między losowymi trzęsieniami (soli) przy jednej wiertni")]
        [SerializeField, Min(5f)] private float baseIntervalSols = 45f;
        [Tooltip("Każda pracująca wiertnia skraca odstęp o tyle (0.3 = o 30%)")]
        [SerializeField, Min(0f)] private float perDrill = 0.3f;
        [SerializeField, Range(0f, 1f)] private float damageChance = 0.3f;
        [SerializeField, Range(0f, 1f)] private float reinforcedDamageChance = 0.05f;
        [SerializeField] private Vector2 repairHours = new Vector2(8f, 18f);
        [SerializeField] private Vector2 outdoorInjury = new Vector2(10f, 25f);
        [SerializeField, Range(0f, 1f)] private float fireChance = 0.35f;
        [SerializeField] private List<ResourceAmount> reinforceCost = new List<ResourceAmount>();

        public static QuakeManager Instance { get; private set; }
        public string SaveKey => "quakes";
        /// <summary>Mnożnik częstości trzęsień (decyzja D5: pełna moc 2, ograniczone 0,5).</summary>
        public float FrequencyFactor { get; private set; } = 1f;
        public int Quakes { get; private set; }

        private SolClock clock;
        private ModuleSimulation modules;
        private CrewManager crew;
        private ResourceManager resources;
        private MissionController mission;
        private StoryManager story;
        private IsometricCameraController cameraController;
        private BuildGrid grid;
        private readonly HashSet<ModuleRuntime> reinforced = new HashSet<ModuleRuntime>();
        private readonly HashSet<ModuleRuntime> firstQuakeDamage = new HashSet<ModuleRuntime>();
        private double nextQuakeSol = -1;
        private bool nextIsCave;
        private bool firstScheduled, caveScheduled, firstDone;
        private bool warned;
        private double shelterUntil = -1;

        private void Awake()
        {
            Instance = this;
            clock = FindAnyObjectByType<SolClock>();
            modules = FindAnyObjectByType<ModuleSimulation>();
            crew = FindAnyObjectByType<CrewManager>();
            resources = FindAnyObjectByType<ResourceManager>();
            mission = FindAnyObjectByType<MissionController>();
            story = FindAnyObjectByType<StoryManager>();
            cameraController = FindAnyObjectByType<IsometricCameraController>();
            grid = FindAnyObjectByType<BuildGrid>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            BuildingPanelExtensions.Register(this);
            ProgressCounters.Register("reinforced", () => reinforced.Count);
            ProgressCounters.Register("quakes", () => Quakes);
            DecisionHooks.Register("D5", OnDecisionD5);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            BuildingPanelExtensions.Unregister(this);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            double sols = clock.TotalSols;
            reinforced.RemoveWhere(m => m == null);
            ScheduleScripted(sols);
            UpdateWarning(sols);
            if (nextQuakeSol >= 0 && sols >= nextQuakeSol) Quake(nextIsCave);
            if (shelterUntil >= 0 && sols >= shelterUntil)
            {
                shelterUntil = -1;
                crew.SetShelter("quake", false);
            }

            WatchRepairs();
        }

        private void ScheduleScripted(double sols)
        {
            string current = mission.Current != null ? mission.Current.name : "";
            if (!firstScheduled && current == firstQuakeMission)
            {
                firstScheduled = true;
                nextQuakeSol = sols + scriptedDelaySols;
                nextIsCave = false;
            }

            if (!caveScheduled && current == caveQuakeMission)
            {
                caveScheduled = true;
                nextQuakeSol = sols + scriptedDelaySols;
                nextIsCave = true;
            }
        }

        private float WarningHours
        {
            get
            {
                float best = 0f;
                foreach (ModuleRuntime m in modules.Modules)
                    if (m != null && m.IsOperational) best = Mathf.Max(best, m.Definition.SeismicWarningHours);
                return best;
            }
        }

        /// <summary>Stacja sejsmiczna: ostrzeżenie i chowanie się kilka godzin przed wstrząsem.</summary>
        private void UpdateWarning(double sols)
        {
            if (nextQuakeSol < 0 || warned) return;
            float hours = WarningHours;
            if (hours <= 0f || (nextQuakeSol - sols) * 24.0 > hours) return;
            warned = true;
            crew.SetShelter("quake", true);
            GameSounds.Play(GameSound.Warning);
            MessageLog.Post($"Stacja sejsmiczna: wstrząs za ok. {Mathf.CeilToInt((float)((nextQuakeSol - sols) * 24.0))} h! Wszyscy do środka.", 10f, true);
        }

        private void Quake(bool revealCave)
        {
            nextQuakeSol = -1;
            warned = false;
            Quakes++;
            if (cameraController != null) cameraController.Shake(0.9f, 6f);
            GameSounds.Play(GameSound.Warning);

            var damaged = new List<string>();
            foreach (ModuleRuntime m in new List<ModuleRuntime>(modules.Modules))
            {
                if (m == null || m.IsRocket || m.IsBroken) continue;
                float chance = reinforced.Contains(m) ? reinforcedDamageChance : damageChance;
                if (MarsColony.Domes.DomeManager.Instance != null) chance *= MarsColony.Domes.DomeManager.Instance.QuakeFactor(m);
                if (UnityEngine.Random.value >= chance) continue;
                m.BreakDown(UnityEngine.Random.Range(repairHours.x, repairHours.y));
                damaged.Add(m.Definition.DisplayName);
                if (!firstDone) firstQuakeDamage.Add(m);
                if (UnityEngine.Random.value < fireChance && HazardManager.Instance != null)
                    HazardManager.Instance.StartFire(grid.WorldToCell(m.transform.position) + new Vector2Int(m.Area.width / 2 + 2, 0), 6f, 1f, "quake");
            }

            int injured = 0;
            foreach (Astronaut a in crew.Members)
            {
                if (a == null || a.IsDead || a.IsInside) continue;
                a.Hurt(UnityEngine.Random.Range(outdoorInjury.x, outdoorInjury.y), "upadek podczas trzęsienia ziemi");
                injured++;
            }

            ColonyProgram.Instance?.ChangeSupport(-2f, "trzęsienie ziemi na Marsie");
            MessageLog.Post("TRZĘSIENIE ZIEMI! " + (damaged.Count > 0 ? $"Uszkodzone: {string.Join(", ", damaged)}. " : "Budynki wytrzymały. ") +
                            (injured > 0 ? $"Ranni na zewnątrz: {injured}." : ""), 12f, true);

            if (!firstDone)
            {
                firstDone = true;
                story?.RaiseSignal("quake_first");
            }

            if (revealCave)
            {
                FindSite cave = ExplorationManager.Instance != null ? ExplorationManager.Instance.RevealCave() : null;
                if (cave != null) MessageLog.Post("Wstrząs odsłonił zapadlisko – to wejście do jaskini lawowej! Wyślij tam wyprawę.", 10f, true);
            }

            // Po wstrząsie chwila na ochłonięcie (ostrzeżenie zdjęte za 2 h), potem następne losowe.
            shelterUntil = clock.TotalSols + 2.0 / 24.0;
            ScheduleRandom();
        }

        private void ScheduleRandom()
        {
            int drills = FarTransportManager.Instance != null ? Mathf.Max(1, FarTransportManager.Instance.ActiveDrills) : 1;
            float interval = baseIntervalSols / (1f + perDrill * (drills - 1)) / Mathf.Max(0.1f, FrequencyFactor);
            nextQuakeSol = clock.TotalSols + interval * UnityEngine.Random.Range(0.7f, 1.3f);
            nextIsCave = false;
        }

        private void WatchRepairs()
        {
            if (!firstDone || story == null || story.HasSignal("quake_repaired")) return;
            firstQuakeDamage.RemoveWhere(m => m == null || !m.IsBroken);
            if (firstQuakeDamage.Count == 0) story.RaiseSignal("quake_repaired");
        }

        /// <summary>D5: A – wiercić pełną mocą (więcej urobku, dwa razy częstsze trzęsienia), B – ograniczyć.</summary>
        private void OnDecisionD5(int option, ColonyProgram program)
        {
            FrequencyFactor = option == 0 ? 2f : 0.5f;
            if (FarTransportManager.Instance != null) FarTransportManager.Instance.OutputMultiplier = option == 0 ? 1.5f : 0.7f;
            if (nextQuakeSol >= 0 && !nextIsCave) ScheduleRandom();
        }

        /// <summary>Tylko do testów: trzęsienie od razu.</summary>
        public void DebugQuakeNow(bool cave = false) => Quake(cave);

        // ---------- Panel: wzmocnienie ----------

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (module == null || module.IsRocket || story == null || !story.HasSignal("quake_first")) return null;
            if (reinforced.Contains(module)) return new BuildingPanelInfo { Title = "Konstrukcja wzmocniona", Text = "Trzęsienia rzadko ją uszkadzają." };
            var info = new BuildingPanelInfo
            {
                Title = "Odporność na trzęsienia",
                Text = $"Niewzmocniony budynek przy wstrząsie psuje się w {Mathf.RoundToInt(damageChance * 100f)}% przypadków, " +
                       $"wzmocniony – w {Mathf.RoundToInt(reinforcedDamageChance * 100f)}%."
            };
            info.Add($"Wzmocnij konstrukcję ({CostText()})", resources.CanAfford(reinforceCost), () =>
            {
                if (!resources.TrySpend(reinforceCost)) return;
                reinforced.Add(module);
                GameSounds.Play(GameSound.Click);
                MessageLog.Post($"{module.Definition.DisplayName}: konstrukcja wzmocniona.", 4f);
            });
            return info;
        }

        private string CostText()
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in reinforceCost)
                if (a.Resource != null) parts.Add($"{TextFormat.Number(a.Amount)} {a.Resource.DisplayName.ToLowerInvariant()}");
            return string.Join(", ", parts);
        }

        // ---------- Zapis ----------

        [Serializable]
        private class State
        {
            public List<int> reinforced = new List<int>();
            public List<int> damaged = new List<int>();
            public double nextQuakeSol = -1;
            public bool nextIsCave, firstScheduled, caveScheduled, firstDone;
            public float frequency = 1f;
            public int quakes;
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var s = new State
            {
                nextQuakeSol = nextQuakeSol, nextIsCave = nextIsCave, firstScheduled = firstScheduled, caveScheduled = caveScheduled,
                firstDone = firstDone, frequency = FrequencyFactor, quakes = Quakes
            };
            foreach (ModuleRuntime m in reinforced) if (m != null) s.reinforced.Add(idOf(m));
            foreach (ModuleRuntime m in firstQuakeDamage) if (m != null) s.damaged.Add(idOf(m));
            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            nextQuakeSol = s.nextQuakeSol;
            nextIsCave = s.nextIsCave;
            firstScheduled = s.firstScheduled;
            caveScheduled = s.caveScheduled;
            firstDone = s.firstDone;
            FrequencyFactor = s.frequency > 0f ? s.frequency : 1f;
            Quakes = s.quakes;
            reinforced.Clear();
            foreach (int id in s.reinforced) { ModuleRuntime m = moduleOf(id); if (m != null) reinforced.Add(m); }
            firstQuakeDamage.Clear();
            foreach (int id in s.damaged) { ModuleRuntime m = moduleOf(id); if (m != null) firstQuakeDamage.Add(m); }
        }
    }
}
