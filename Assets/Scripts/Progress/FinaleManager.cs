using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Progress
{
    /// <summary>
    /// Finał gry (akt VII, Docs/Scenariusz.md): licznik samowystarczalności (ile soli z rzędu jedzenie, woda, tlen i prąd
    /// są na plusie), a po ostatniej misji – transmisja pożegnalna (sygnał „finale”), ekran zakończenia ze statystykami
    /// i „Graj dalej” (sygnał „endless_mode”, gra toczy się dalej bez misji).
    /// </summary>
    public class FinaleManager : MonoBehaviour, ISaveExtension
    {
        public static FinaleManager Instance { get; private set; }
        public string SaveKey => "finale";
        /// <summary>Ile soli z rzędu wszystkie podstawowe zasoby są na plusie.</summary>
        public float SelfSufficientSols { get; private set; }
        /// <summary>Ekran zakończenia ma się pokazać (HUD go wyświetla).</summary>
        public bool ScreenRequested { get; private set; }
        public event Action ScreenChanged;

        private SolClock clock;
        private MissionController mission;
        private StoryManager story;
        private ResourceManager resources;
        private CrewManager crew;
        private readonly List<ResourceDefinition> essentials = new List<ResourceDefinition>();
        private int state; // 0 – gra trwa, 1 – sygnał finału, 2 – transmisja na ekranie, 3 – ekran pokazany, 4 – gra dalej
        private double lastSols = -1;

        private void Awake()
        {
            Instance = this;
            clock = FindAnyObjectByType<SolClock>();
            mission = FindAnyObjectByType<MissionController>();
            story = FindAnyObjectByType<StoryManager>();
            resources = FindAnyObjectByType<ResourceManager>();
            crew = FindAnyObjectByType<CrewManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            ProgressCounters.Register("self_sufficient_sols", () => SelfSufficientSols);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            foreach (ResourceDefinition r in resources.Resources)
                if (r != null && (r.name == "Food" || r.name == "Water" || r.name == "Oxygen" || r.name == "Energy")) essentials.Add(r);
        }

        private void Update()
        {
            TrackSelfSufficiency();
            TrackFinale();
        }

        private void TrackSelfSufficiency()
        {
            double sols = clock.TotalSols;
            if (lastSols < 0) lastSols = sols;
            float delta = (float)(sols - lastSols);
            lastSols = sols;
            if (delta <= 0f || crew.Members.Count == 0) return;
            bool ok = true;
            foreach (ResourceDefinition r in essentials) if (resources.GetBalancePerSol(r) < 0f) ok = false;
            SelfSufficientSols = ok ? SelfSufficientSols + delta : 0f;
        }

        private void TrackFinale()
        {
            if (story == null || mission == null) return;
            switch (state)
            {
                case 0:
                    if (mission.Current == null && mission.MissionCount > 0 && mission.MissionIndex >= mission.MissionCount && !mission.IsOver)
                    {
                        state = 1;
                        story.RaiseSignal("finale");
                    }

                    break;
                case 1:
                    if (story.IsShowing) state = 2;
                    break;
                case 2:
                    if (!story.IsShowing)
                    {
                        state = 3;
                        ScreenRequested = true;
                        clock.Pause();
                        clock.InputLocked = true;
                        ScreenChanged?.Invoke();
                    }

                    break;
            }
        }

        /// <summary>„Graj dalej”: ekran znika, gra toczy się bez misji (dostawy, zdarzenia, rozbudowa).</summary>
        public void ContinuePlaying()
        {
            state = 4;
            ScreenRequested = false;
            clock.InputLocked = false;
            clock.SetSpeed(GameSpeed.Normal);
            story?.RaiseSignal("endless_mode");
            ScreenChanged?.Invoke();
        }

        /// <summary>Statystyki na ekran zakończenia.</summary>
        public string Stats()
        {
            int alive = crew.AliveCount, dead = crew.Fallen.Count, children = crew.ChildCounter;
            foreach (Astronaut a in crew.Members) if (a != null && a.IsDead) dead++;
            int buildings = 0;
            var modules = FindAnyObjectByType<ModuleSimulation>();
            if (modules != null) foreach (ModuleRuntime m in modules.Modules) if (m != null) buildings++;
            var program = ColonyProgram.Instance;
            int traces = 0;
            foreach (string s in new[] { "life1_confirmed", "fossils", "lake_found" }) if (story.HasSignal(s)) traces++;
            var lines = new List<string>
            {
                $"Sol {clock.CurrentSol} na Marsie",
                $"Mieszkańcy: {alive} (w tym urodzeni na Marsie: {children})",
                $"Polegli: {dead}",
                $"Budynki: {buildings}",
                $"Ślady życia: {traces} z 3",
                $"Poparcie Ziemi: {Mathf.RoundToInt(program != null ? program.Support : 0f)}%",
                $"Zarobione Fundusze: {TextFormat.Number(program != null ? program.FundsEarned : 0f)} mln",
                $"Wyeksportowane diamenty: {TextFormat.Number(ProgressCounters.Get("exported"))} kg",
                $"Goście hotelu: {TextFormat.Number(ProgressCounters.Get("guests_total"))}"
            };
            return string.Join("\n", lines);
        }

        [Serializable]
        private class State
        {
            public float selfSufficient;
            public int state;
        }

        public string Capture(Func<ModuleRuntime, int> idOf) => JsonUtility.ToJson(new State { selfSufficient = SelfSufficientSols, state = state });

        public void Restore(string saved, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(saved)) return;
            State s = JsonUtility.FromJson<State>(saved);
            SelfSufficientSols = s.selfSufficient;
            // Zapis z ekranu zakończenia – po wczytaniu gra toczy się dalej.
            state = s.state >= 3 ? 4 : s.state;
        }
    }
}
