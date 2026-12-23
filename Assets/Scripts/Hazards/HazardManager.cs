using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Landing;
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
    /// Zagrożenia (akty V–VI, Docs/Scenariusz.md):
    ///  - pożary do gaszenia (FireSite) – zadania „Gaszenie pożaru” trafiają na tablicę załogi,
    ///  - akt V: wybuch zbiornika paliwa przy rozładunku dużej rakiety (ARES-5) – ofiary, część ładunku przepada,
    ///    kosmoport uszkodzony, pożary; potem sygnały „fire_out” (zgaszone) i „dead_buried” (zmarli pochowani), decyzja D3.
    /// Trzęsienia, meteoryty i burze słoneczne dochodzą w akcie VI (QuakeManager / SkyEvents).
    /// </summary>
    public class HazardManager : MonoBehaviour, ISaveExtension
    {
        [Tooltip("Który statek wybucha przy rozładunku (4 = ARES-5)")]
        [SerializeField, Min(1)] private int disasterDelivery = 4;
        [Tooltip("Po ilu solach od lądowania wybucha zbiornik (w trakcie rozładunku)")]
        [SerializeField, Min(0.05f)] private float disasterDelaySols = 0.3f;
        [SerializeField, Min(0)] private int newcomerVictims = 2;
        [Tooltip("Ile ładunku przepada w pożarze (0.4 = 40% paczek)")]
        [SerializeField, Range(0f, 1f)] private float cargoLoss = 0.4f;
        [SerializeField, Min(1f)] private float spaceportRepairHours = 60f;
        [SerializeField, Min(1)] private int fireCount = 3;
        [Tooltip("Godziny pracy jednej osoby na ugaszenie jednego ogniska")]
        [SerializeField, Min(1f)] private float fireHours = 12f;
        [SerializeField] private float supportLoss = -6f;

        public static HazardManager Instance { get; private set; }

        public string SaveKey => "hazards";

        private SolClock clock;
        private BuildGrid grid;
        private CrewManager crew;
        private DeliveryManager deliveries;
        private RocketEffects effects;
        private IsometricCameraController cameraController;
        private ResourceManager resources;
        private StoryManager story;
        private double disasterAt = -1;
        private bool disasterDone;
        private bool watchingDisaster;

        private void Awake()
        {
            Instance = this;
            clock = FindAnyObjectByType<SolClock>();
            grid = FindAnyObjectByType<BuildGrid>();
            crew = FindAnyObjectByType<CrewManager>();
            deliveries = FindAnyObjectByType<DeliveryManager>();
            effects = FindAnyObjectByType<RocketEffects>(FindObjectsInactive.Include);
            cameraController = FindAnyObjectByType<IsometricCameraController>();
            resources = FindAnyObjectByType<ResourceManager>();
            story = FindAnyObjectByType<StoryManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            CrewManager.ExternalTaskSources.Add(FireTasks);
            if (deliveries != null) deliveries.Arrived += OnShipArrived;
            DecisionHooks.Register("D3", OnDecisionD3);
            ProgressCounters.Register("fires", () => FireSite.All.Count);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            CrewManager.ExternalTaskSources.Remove(FireTasks);
            if (deliveries != null) deliveries.Arrived -= OnShipArrived;
            if (Instance == this) Instance = null;
        }

        private IEnumerable<CrewTask> FireTasks()
        {
            foreach (FireSite fire in FireSite.All) if (fire != null && !fire.IsOut) yield return fire.Task;
        }

        private void Update()
        {
            if (disasterAt >= 0 && clock.TotalSols >= disasterAt) Explode();
            WatchDisaster();
        }

        // ---------- Pożary ----------

        /// <summary>Wznieca pożar na obszarze (środek – pole), np. po wybuchu albo trzęsieniu.</summary>
        public FireSite StartFire(Vector2Int cell, float hours, float size, string group)
        {
            var area = new RectInt(cell.x - 1, cell.y - 1, 2, 2);
            var go = new GameObject("Pożar");
            go.transform.SetParent(transform, false);
            var fire = go.AddComponent<FireSite>();
            fire.Init(area, hours, size, group, grid, crew, effects);
            return fire;
        }

        public int FiresInGroup(string group)
        {
            int n = 0;
            foreach (FireSite fire in FireSite.All) if (fire != null && !fire.IsOut && fire.Group == group) n++;
            return n;
        }

        // ---------- Akt V: wybuch przy rozładunku ARES-5 ----------

        private void OnShipArrived(int number)
        {
            if (disasterDone || number != disasterDelivery) return;
            disasterAt = clock.TotalSols + disasterDelaySols;
        }

        /// <summary>Tylko do testów: wybuch zbiornika od razu (przy statku albo kosmoporcie).</summary>
        public void DebugExplodeNow() => Explode();

        private void Explode()
        {
            disasterAt = -1;
            disasterDone = true;
            GameObject ship = deliveries.Ship;
            ModuleRuntime pad = deliveries.ShipPad;
            Vector3 point = ship != null ? ship.transform.position : pad != null ? pad.transform.position : Vector3.zero;

            if (effects != null) effects.Explosion(point + Vector3.up * 1.5f, point);
            if (cameraController != null) cameraController.Shake(0.6f, 2f);
            GameSounds.Play(GameSound.Warning);

            // Ofiary: przybysze przy statku i najbliższy z rozładunku.
            var victims = new List<string>();
            var arrived = new List<string>(deliveries.LastArrivedNames);
            int killed = 0;
            for (int i = arrived.Count - 1; i >= 0 && killed < newcomerVictims; i--)
            {
                Astronaut a = null;
                foreach (Astronaut m in crew.Members) if (m != null && !m.IsDead && m.DisplayName == arrived[i]) a = m;
                if (a == null) continue;
                a.Kill("wybuch zbiornika paliwa na kosmoporcie");
                victims.Add(a.DisplayName);
                killed++;
            }

            Astronaut nearest = null;
            float best = 9f;
            foreach (Astronaut a in crew.Members)
            {
                if (a == null || a.IsDead || a.IsInside || a.IsChild || a.IsStoryProtected) continue;
                float d = Vector3.Distance(a.transform.position, point);
                if (d < best)
                {
                    best = d;
                    nearest = a;
                }
            }

            if (nearest != null)
            {
                nearest.Kill("wybuch zbiornika paliwa przy rozładunku");
                victims.Add(nearest.DisplayName);
            }

            // Kontener z ładunkiem płonie – część paczek przepada.
            foreach (SupplyCapsule capsule in SupplyCapsule.Active)
            {
                if (capsule == null || Vector3.Distance(capsule.transform.position, point) > 20f) continue;
                capsule.LosePackages(Mathf.CeilToInt(capsule.PackagesLeft * cargoLoss));
            }

            if (pad != null) pad.BreakDown(spaceportRepairHours);

            Vector2Int center = grid.WorldToCell(point);
            for (int i = 0; i < fireCount; i++)
            {
                float angle = i * Mathf.PI * 2f / fireCount;
                var cell = new Vector2Int(center.x + Mathf.RoundToInt(Mathf.Cos(angle) * 4f), center.y + Mathf.RoundToInt(Mathf.Sin(angle) * 4f));
                StartFire(cell, fireHours, 1.4f, "spaceport");
            }

            ColonyProgram.Instance?.ChangeSupport(supportLoss, "pożar na kosmoporcie");
            crew.MoraleShock(15f);
            watchingDisaster = true;
            story?.RaiseSignal("fire_started");
            MessageLog.Post($"WYBUCH na kosmoporcie! Zbiornik paliwa eksplodował podczas rozładunku. " +
                            (victims.Count > 0 ? $"Zginęli: {string.Join(", ", victims)}. " : "") +
                            "Gaście pożar – zaznacz załogę i wskaż ogień!", 14f, true);
        }

        /// <summary>Po wybuchu: czy pożary zgasły i czy zmarli zostali pochowani (sygnały dla misji i fabuły).</summary>
        private void WatchDisaster()
        {
            if (!watchingDisaster || story == null) return;
            if (!story.HasSignal("fire_out") && FiresInGroup("spaceport") == 0) story.RaiseSignal("fire_out");
            // Pochówek liczymy po decyzji D3 (transmisja o pożarze ma pierwszeństwo przed tą o pogrzebie).
            if (story.HasSignal("fire_out") && story.GetDecision("D3") >= 0 && !story.HasSignal("dead_buried"))
            {
                bool unburied = false;
                foreach (Astronaut a in crew.Members) if (a != null && a.IsDead && !a.IsBuried) unburied = true;
                if (!unburied) story.RaiseSignal("dead_buried");
            }

            if (story.HasSignal("fire_out") && story.HasSignal("dead_buried")) watchingDisaster = false;
        }

        /// <summary>Decyzja D3: A – pomoc Ziemi (Fundusze i części od razu, mniejsze poparcie), B – sami (koszt z zapasów).</summary>
        private void OnDecisionD3(int option, ColonyProgram program)
        {
            ResourceDefinition parts = null, materials = null;
            foreach (ResourceDefinition r in resources.Resources)
            {
                if (r == null) continue;
                if (r.name == "SpareParts") parts = r;
                if (r.name == "Materials") materials = r;
            }

            if (option == 0)
            {
                if (parts != null) resources.Add(parts, 12f);
                MessageLog.Post("Ziemia przysyła pomoc: Fundusze na odbudowę i 12 części zamiennych w kapsule ratunkowej.", 8f);
            }
            else
            {
                if (materials != null) resources.Add(materials, -Mathf.Min(10f, resources.GetAmount(materials)));
                MessageLog.Post("Odbudowa z własnych zapasów: −10 materiałów. Na Ziemi podziwiają waszą zaradność.", 8f);
            }
        }

        // ---------- Zapis ----------

        [Serializable]
        private class FireSave
        {
            public CellRect area;
            public float total, left, size;
            public string group;
        }

        [Serializable]
        private class State
        {
            public double disasterAt = -1;
            public bool disasterDone, watching;
            public List<FireSave> fires = new List<FireSave>();
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var s = new State { disasterAt = disasterAt, disasterDone = disasterDone, watching = watchingDisaster };
            foreach (FireSite fire in FireSite.All)
            {
                if (fire == null || fire.IsOut) continue;
                s.fires.Add(new FireSave { area = new CellRect(fire.Area), total = fire.HoursTotal, left = fire.HoursLeft, size = 1.4f, group = fire.Group });
            }

            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            disasterAt = s.disasterAt;
            disasterDone = s.disasterDone;
            watchingDisaster = s.watching;
            foreach (FireSave saved in s.fires)
            {
                RectInt area = saved.area.ToRect();
                FireSite fire = StartFire(new Vector2Int(area.x + 1, area.y + 1), saved.total, saved.size, saved.group);
                fire.RestoreHours(saved.left);
            }
        }
    }
}
