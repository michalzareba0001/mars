using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarsColony.Mission
{
    public enum MissionOutcome
    {
        None,
        Victory,
        Defeat
    }

    /// <summary>Jeden cel misji – spełniony albo nie, z opisem postępu.</summary>
    public struct MissionObjective
    {
        public string Label;
        public bool Met;
        public string Progress;
        public bool Optional;
    }

    /// <summary>
    /// Łańcuch misji (GDD): misje idą po kolei, pierwsze są samouczkiem. Misja kończy się,
    /// gdy spełnione są wszystkie cele obowiązkowe – wtedy zaczyna się następna.
    /// Gra trwa dalej po ostatniej misji; porażka tylko, gdy zginie cała załoga.
    /// Misja z „continueWhileWaiting”, której zostało już tylko czekanie na statek, przechodzi w tło:
    /// następna zaczyna się od razu, a ta kończy się sama po przylocie (i rozładunku).
    /// </summary>
    public class MissionController : MonoBehaviour, SaveSystem.ISaveExtension
    {
        [SerializeField] private MissionSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [SerializeField] private DeliveryManager deliveries;

        /// <summary>Koniec gry (porażka).</summary>
        public event Action Ended;
        /// <summary>Zaczęła się nowa misja.</summary>
        public event Action<MissionDefinition> MissionStarted;

        public MissionDefinition Current => index < settings.Missions.Count ? settings.Missions[index] : null;
        /// <summary>Numer bieżącej misji (1 = pierwsza).</summary>
        public int CurrentNumber => index + 1;
        public int MissionCount => settings.Missions.Count;
        public DeliveryManager Deliveries => deliveries;

        public bool IsOver => Outcome != MissionOutcome.None;
        public MissionOutcome Outcome { get; private set; }
        public string EndTitle { get; private set; } = "";
        public string EndReason { get; private set; } = "";

        private int index;
        private bool announced;
        private readonly List<MissionObjective> objectives = new List<MissionObjective>();

        /// <summary>Misje w tle – czekają już tylko na statek (zwykle jedna).</summary>
        private readonly List<MissionDefinition> background = new List<MissionDefinition>();
        /// <summary>Od kiedy (sol) bieżąca misja jest bieżąca – w tło przechodzi dopiero po chwili.</summary>
        private double currentSinceSol = -1;

        public IReadOnlyList<MissionDefinition> Background => background;

        /// <summary>Misja jest bieżąca albo czeka w tle (np. dla transmisji przypiętych do misji).</summary>
        public bool IsActive(MissionDefinition mission) =>
            mission != null && (Current == mission || background.Contains(mission));

        private void OnEnable() => SaveSystem.SaveExtensions.Register(this);
        private void OnDisable() => SaveSystem.SaveExtensions.Unregister(this);

        private void Update()
        {
            if (IsOver) return;

            if (crew.Members.Count > 0 && crew.AliveCount == 0)
            {
                End(MissionOutcome.Defeat, "Misja zakończona", "Cała załoga zginęła.");
                return;
            }

            // Misje zaczynają się po lądowaniu (gdy załoga jest na Marsie).
            if (crew.Members.Count == 0 || Current == null) return;

            if (!announced)
            {
                announced = true;
                MessageLog.Post($"Nowa misja: {Current.Title}. {Current.Hint}", 12f, true);
                MissionStarted?.Invoke(Current);
            }

            if (currentSinceSol < 0) currentSinceSol = clock.TotalSols;

            UpdateBackground();
            if (AllRequiredMet()) CompleteCurrent();
            else if (CanMoveToBackground()) MoveCurrentToBackground();
        }

        // ---------- Cele ----------

        /// <summary>Stan celów bieżącej misji (do panelu misji).</summary>
        public IReadOnlyList<MissionObjective> EvaluateObjectives() => EvaluateObjectives(Current);

        /// <summary>Stan celów danej misji (bieżącej albo w tle). Lista jest wspólna – odczytaj przed kolejnym wywołaniem.</summary>
        public IReadOnlyList<MissionObjective> EvaluateObjectives(MissionDefinition mission)
        {
            objectives.Clear();
            if (mission == null) return objectives;

            foreach (ObjectiveSpec spec in mission.Objectives) objectives.Add(Evaluate(spec));
            return objectives;
        }

        private MissionObjective Evaluate(ObjectiveSpec spec)
        {
            var result = new MissionObjective { Optional = spec.optional };
            switch (spec.type)
            {
                case ObjectiveType.BuildModule:
                    EvaluateBuild(spec, ref result);
                    break;
                case ObjectiveType.ResourceAtLeast:
                    float amount = spec.resource != null ? resources.GetAmount(spec.resource) : 0f;
                    result.Met = amount >= spec.amount;
                    result.Label = Label(spec, spec.resource != null ? $"Zapas: {spec.resource.DisplayName.ToLowerInvariant()}" : "Zapas");
                    string unit = spec.resource != null ? spec.resource.Unit : "";
                    result.Progress = $"{TextFormat.Number(amount)}/{TextFormat.Number(spec.amount)} {unit}";
                    break;
                case ObjectiveType.ResourceBalanceAtLeast:
                    float balance = spec.resource != null ? resources.GetBalancePerSol(spec.resource) : 0f;
                    result.Met = spec.resource != null && balance >= spec.amount;
                    result.Label = Label(spec, spec.resource != null ? $"Produkcja: {spec.resource.DisplayName.ToLowerInvariant()} pokrywa zużycie" : "Bilans");
                    string balanceUnit = spec.resource != null ? spec.resource.Unit : "";
                    result.Progress = $"{(balance >= 0f ? "+" : "")}{TextFormat.Number(balance)} {balanceUnit}/sol";
                    break;
                case ObjectiveType.CounterAtLeast:
                    float counter = ProgressCounters.Get(spec.key);
                    float target = Mathf.Max(1f, spec.amount);
                    result.Met = counter >= target;
                    result.Label = Label(spec, spec.key);
                    result.Progress = $"{TextFormat.Number(Mathf.Min(counter, target))}/{TextFormat.Number(target)}";
                    break;
                case ObjectiveType.SignalRaised:
                    var story = StoryManager.Instance;
                    result.Met = story != null && story.HasSignal(spec.key);
                    result.Label = Label(spec, spec.key);
                    result.Progress = result.Met ? "gotowe" : "";
                    break;
                case ObjectiveType.WreckSalvaged:
                    Salvageable wreck = null;
                    foreach (Salvageable item in Salvageable.Active)
                    {
                        if (item.IsWreck) wreck = item;
                    }

                    result.Met = wreck == null;
                    result.Label = Label(spec, "Wrak rozebrany");
                    result.Progress = wreck == null ? "gotowe" : $"{Mathf.FloorToInt(wreck.Progress01 * 100f)}%";
                    break;
                case ObjectiveType.BedsAtLeast:
                    int beds = crew.GetBedCount();
                    int bedsNeeded = Mathf.Max(1, spec.count);
                    result.Met = beds >= bedsNeeded;
                    result.Label = Label(spec, $"Łóżka dla {bedsNeeded} osób");
                    result.Progress = $"{beds}/{bedsNeeded}";
                    break;
                case ObjectiveType.DeliveryArrived:
                    int number = Mathf.Max(1, spec.deliveryNumber);
                    result.Met = deliveries.DeliveriesArrived >= number;
                    result.Label = Label(spec, $"Przylot: {deliveries.ShipName(number)}");
                    int sols = deliveries.SolsUntilDelivery(number);
                    bool landingNow = deliveries.ShipInProgress && number == deliveries.NextDeliveryNumber;
                    result.Progress = result.Met ? "wylądował" : landingNow ? "ląduje!" : $"za {TextFormat.Sols(sols)}";
                    break;
                case ObjectiveType.DeliveryUnloaded:
                    int unloadNumber = Mathf.Max(1, spec.deliveryNumber);
                    bool landed = deliveries.DeliveriesArrived >= unloadNumber;
                    bool waiting = deliveries.HasCargoWaiting;
                    result.Met = landed && !waiting;
                    result.Label = Label(spec, $"Rozładunek: {deliveries.ShipName(unloadNumber)}");
                    result.Progress = result.Met ? "gotowe" : landed ? "kontener czeka" : "po przylocie";
                    break;
            }

            return result;
        }

        private void EvaluateBuild(ObjectiveSpec spec, ref MissionObjective result)
        {
            int needed = Mathf.Max(1, spec.count);
            string name = spec.module != null ? spec.module.DisplayName : "?";
            if (spec.minLevel > 1) name += $" (poziom {spec.minLevel})";
            result.Label = Label(spec, needed > 1 ? $"{name} ×{needed}" : name);

            int built = 0, disconnected = 0, broken = 0, lowLevel = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition != spec.module) continue;
                if (spec.mustBeConnected && module.IsDisconnected)
                {
                    disconnected++;
                    continue;
                }

                if (spec.mustWork && !module.IsOperational) // sprawny i z prądem / podłączony
                {
                    broken++;
                    continue;
                }

                if (module.Level < spec.minLevel)
                {
                    lowLevel++;
                    continue;
                }

                built++;
            }

            result.Met = built >= needed;
            if (result.Met) result.Progress = "gotowe";
            else if (broken > 0) result.Progress = "nie działa (naprawa / prąd)";
            else if (lowLevel > 0) result.Progress = "do ulepszenia";
            else if (disconnected > 0) result.Progress = "podłącz do bazy";
            else if (HasConstructionSite(spec.module)) result.Progress = "w budowie";
            else result.Progress = $"{built}/{needed}";
        }

        private static string Label(ObjectiveSpec spec, string fallback) => string.IsNullOrEmpty(spec.label) ? fallback : spec.label;

        private static bool HasConstructionSite(ModuleDefinition definition)
        {
            foreach (ConstructionSite site in ConstructionSite.Active)
            {
                if (site.Definition == definition) return true;
            }

            return false;
        }

        private bool AllRequiredMet() => AllRequiredMet(Current);

        private bool AllRequiredMet(MissionDefinition mission)
        {
            foreach (MissionObjective objective in EvaluateObjectives(mission))
            {
                if (!objective.Optional && !objective.Met) return false;
            }

            return true;
        }

        // ---------- Misje w tle (czekanie na statek) ----------

        /// <summary>
        /// Bieżąca misja może przejść w tło: ma to włączone, jest następna misja, a niespełnione cele
        /// obowiązkowe to wyłącznie przylot / rozładunek statku, który jeszcze nie wylądował i leci dłużej niż próg.
        /// </summary>
        private bool CanMoveToBackground()
        {
            MissionDefinition mission = Current;
            if (mission == null || !mission.ContinueWhileWaiting || index + 1 >= settings.Missions.Count) return false;
            if (clock.TotalSols - currentSinceSol < settings.BackgroundAfterSols) return false;

            bool waiting = false;
            foreach (ObjectiveSpec spec in mission.Objectives)
            {
                if (spec.optional || Evaluate(spec).Met) continue;
                bool shipObjective = spec.type == ObjectiveType.DeliveryArrived || spec.type == ObjectiveType.DeliveryUnloaded;
                int number = Mathf.Max(1, spec.deliveryNumber);
                if (!shipObjective || deliveries.DeliveriesArrived >= number) return false;
                if (number == deliveries.NextDeliveryNumber &&
                    (deliveries.ShipInProgress || deliveries.SolsUntilDelivery(number) < settings.BackgroundMinWaitSols)) return false;
                waiting = true;
            }

            return waiting;
        }

        private void MoveCurrentToBackground()
        {
            MissionDefinition waiting = Current;
            background.Add(waiting);
            index++;
            currentSinceSol = clock.TotalSols;

            int sols = deliveries.SolsUntilDelivery(WaitedDelivery(waiting));
            announced = true;
            MessageLog.Post($"„{waiting.Title}” czeka w tle na statek (za {TextFormat.Sols(sols)}). " +
                            $"W międzyczasie nowa misja: {Current.Title}. {Current.Hint}", 14f, true);
            MissionStarted?.Invoke(Current);
        }

        /// <summary>Numer statku, na który czeka misja (najdalszy z jej celów przylotu / rozładunku).</summary>
        private static int WaitedDelivery(MissionDefinition mission)
        {
            int number = 1;
            foreach (ObjectiveSpec spec in mission.Objectives)
            {
                if (spec.type == ObjectiveType.DeliveryArrived || spec.type == ObjectiveType.DeliveryUnloaded)
                    number = Mathf.Max(number, spec.deliveryNumber);
            }

            return number;
        }

        /// <summary>Misje w tle kończą się same, gdy statek wyląduje (i zostanie rozładowany).</summary>
        private void UpdateBackground()
        {
            for (int i = background.Count - 1; i >= 0; i--)
            {
                MissionDefinition waiting = background[i];
                if (waiting != null && !AllRequiredMet(waiting)) continue;

                background.RemoveAt(i);
                if (waiting != null) MessageLog.Post($"Misja wykonana: {waiting.Title}!", 8f, true);
            }
        }

        private void CompleteCurrent()
        {
            string done = Current.Title;
            index++;
            currentSinceSol = clock.TotalSols;
            if (Current == null)
            {
                MessageLog.Post($"Misja wykonana: {done}! To była ostatnia misja – rozbudowuj bazę dalej.", 10f, true);
                return;
            }

            // Jeden komunikat: co zrobione i co dalej (dwa po sobie zasłaniałyby się nawzajem).
            announced = true;
            MessageLog.Post($"Misja wykonana: {done}! Następna: {Current.Title}. {Current.Hint}", 14f, true);
            MissionStarted?.Invoke(Current);
        }

        // ---------- Koniec ----------

        private void End(MissionOutcome outcome, string title, string reason)
        {
            Outcome = outcome;
            EndTitle = title;
            EndReason = reason;
            clock.Freeze();
            placer.CancelPlacement();
            placer.Locked = true;
            MessageLog.Post("", 0f);
            Ended?.Invoke();
        }

        /// <summary>Statystyki do ekranu końca.</summary>
        public string GetStatsText()
        {
            int built = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition != null && module.GetComponent<Rocket>() == null) built++;
            }

            return $"Sol {clock.CurrentSol} · misje: {index - background.Count}/{MissionCount} · dostawy: {deliveries.DeliveriesArrived} · " +
                   $"zbudowane moduły: {built}";
        }

        /// <summary>Od nowa: ładuje scenę jeszcze raz i od razu zaczyna nową grę (bez ekranu początkowego).</summary>
        public void Restart()
        {
            SaveSystem.GameSession.StartNewGame();
        }

        // ---------- Zapis gry ----------

        /// <summary>Numer bieżącej misji od zera (do zapisu).</summary>
        public int MissionIndex => index;

        /// <summary>
        /// Czy scenariusz doszedł już do tej misji (jest bieżąca albo za nami). Misja spoza listy – tak
        /// (żeby budynek nie zniknął na zawsze); po ostatniej misji (tryb bez końca) – wszystkie tak.
        /// </summary>
        public bool HasReached(MissionDefinition mission)
        {
            if (mission == null) return true;
            for (int i = 0; i < settings.Missions.Count; i++)
                if (settings.Missions[i] == mission) return index >= i;
            return true;
        }

        /// <summary>Nazwa pliku bieżącej misji (do zapisu; pusta po ostatniej misji).</summary>
        public string MissionId => Current != null ? Current.name : "";

        /// <summary>Misje wstawione po kuchni (przed przylotem drugiej misji) – starsze zapisy ich nie znają.</summary>
        private static readonly string[] InsertedAfterKitchen = { "04a_StormPrep", "04b_MedBay" };

        /// <summary>
        /// Wczytanie zapisu: bieżąca misja (komunikat o niej pokaże się jeszcze raz jako przypomnienie).
        /// Najpierw po nazwie; stary zapis (bez nazwy) – po numerze, przesuniętym o misje wstawione po kuchni.
        /// </summary>
        public void RestoreMission(int missionIndex, string missionId = null)
        {
            int found = -1;
            if (!string.IsNullOrEmpty(missionId))
            {
                for (int i = 0; i < settings.Missions.Count; i++)
                    if (settings.Missions[i] != null && settings.Missions[i].name == missionId) found = i;
            }

            if (found < 0)
            {
                found = missionIndex;
                if (string.IsNullOrEmpty(missionId) && missionIndex >= 4)
                {
                    foreach (MissionDefinition m in settings.Missions)
                        if (m != null && System.Array.IndexOf(InsertedAfterKitchen, m.name) >= 0) found++;
                }
            }

            index = Mathf.Clamp(found, 0, settings.Missions.Count);
            announced = false;
            currentSinceSol = -1;
            background.Clear(); // misje w tle wczyta Restore (rozszerzenie zapisu) zaraz potem
        }

        public string SaveKey => "mission_background";

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var names = new List<string>();
            foreach (MissionDefinition m in background)
                if (m != null) names.Add(m.name);
            return string.Join("|", names);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            background.Clear();
            if (string.IsNullOrEmpty(state)) return;

            foreach (string name in state.Split('|'))
            {
                for (int i = 0; i < settings.Missions.Count && i < index; i++)
                {
                    MissionDefinition m = settings.Missions[i];
                    if (m != null && m.name == name && !background.Contains(m)) background.Add(m);
                }
            }
        }
    }
}
