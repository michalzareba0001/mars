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
    /// Program kosmiczny (Docs/Scenariusz.md): poparcie Ziemi (od aktu IV) i Fundusze (od aktu V).
    ///  - poparcie rośnie za udane lądowania, odkrycia, narodziny, eksport, turystów; spada po katastrofach i śmierciach,
    ///  - co okres agencja wypłaca budżet zależny od poparcia; od aktu V każdy statek z Ziemi kosztuje Fundusze –
    ///    bez nich start się przesuwa (DeliveryManager pyta CanLaunchShip),
    ///  - stosuje skutki decyzji fabularnych (DecisionDefinition) i stałe premie (np. pomnik ARES-2).
    /// </summary>
    public class ColonyProgram : MonoBehaviour, ISaveExtension
    {
        [SerializeField] private ProgramSettings settings;

        public static ColonyProgram Instance { get; private set; }

        public ProgramSettings Settings => settings;
        /// <summary>Poparcie Ziemi 0–100.</summary>
        public float Support { get; private set; }
        /// <summary>Fundusze w mln.</summary>
        public float Funds { get; private set; }
        /// <summary>Najwyższy osiągnięty akt (misje po ostatnim akcie = 99).</summary>
        public int ActReached { get; private set; } = 1;
        public bool SupportVisible => settings != null && ActReached >= settings.SupportFromAct;
        public bool FundsVisible => settings != null && ActReached >= settings.FundsFromAct;
        /// <summary>Łącznie zarobione Fundusze (eksport, hotel, budżet) – do statystyk końcowych.</summary>
        public float FundsEarned { get; private set; }

        /// <summary>Zmiana poparcia albo Funduszy (odświeżenie paska).</summary>
        public event Action Changed;

        private SolClock clock;
        private MissionController mission;
        private DeliveryManager deliveries;
        private CrewManager crew;
        private ResourceManager resources;
        private StoryManager story;
        private int lastBudgetPeriod = -1;
        private int knownDeaths = -1;
        private int knownBirths = -1;
        private double lastSols = -1;

        public string SaveKey => "program";

        private void Awake()
        {
            Instance = this;
            Support = settings != null ? settings.StartSupport : 60f;
            Funds = settings != null ? settings.StartFunds : 0f;
            clock = FindAnyObjectByType<SolClock>();
            mission = FindAnyObjectByType<MissionController>();
            deliveries = FindAnyObjectByType<DeliveryManager>();
            crew = FindAnyObjectByType<CrewManager>();
            resources = FindAnyObjectByType<ResourceManager>();
            story = FindAnyObjectByType<StoryManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            ProgressCounters.Register("funds", () => Funds);
            ProgressCounters.Register("support", () => Support);
            var research = FindAnyObjectByType<MarsColony.Research.ResearchManager>();
            ProgressCounters.Register("research", () => research != null ? research.CompletedCount : 0);
            ProgressCounters.Register("population", () => crew != null ? crew.AliveCount : 0);
            if (story != null) story.DecisionMade += ApplyDecision;
            if (deliveries != null) deliveries.Arrived += OnShipArrived;
            CrewManager.ExtraMoraleSources.Add(MoraleFor);
        }

        private float MoraleFor(Astronaut astronaut) => MoraleBonusPerSol;

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            if (story != null) story.DecisionMade -= ApplyDecision;
            if (deliveries != null) deliveries.Arrived -= OnShipArrived;
            CrewManager.ExtraMoraleSources.Remove(MoraleFor);
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (mission == null || clock == null) return;
            int act = mission.Current != null ? (mission.Current.Act != null ? mission.Current.Act.Number : ActReached) : 99;
            if (act > ActReached)
            {
                bool fundsBefore = FundsVisible;
                ActReached = act;
                if (!fundsBefore && FundsVisible) Changed?.Invoke();
                Changed?.Invoke();
            }

            WatchCrew();
            PayBudget();
            Drift();
        }

        // ---------- Poparcie ----------

        /// <summary>Zmienia poparcie Ziemi (przed aktem IV – bez komunikatu, ale się liczy).</summary>
        public void ChangeSupport(float delta, string reason = null)
        {
            if (Mathf.Approximately(delta, 0f)) return;
            float before = Support;
            Support = Mathf.Clamp(Support + delta, 0f, 100f);
            if (SupportVisible && !string.IsNullOrEmpty(reason) && Mathf.Abs(Support - before) >= 0.5f)
            {
                MessageLog.Post($"Poparcie Ziemi {(delta > 0 ? "+" : "")}{Mathf.RoundToInt(Support - before)}%: {reason}", 5f);
            }

            Changed?.Invoke();
        }

        /// <summary>Powolny powrót poparcia do 50%.</summary>
        private void Drift()
        {
            double sols = clock.TotalSols;
            if (lastSols < 0) lastSols = sols;
            float delta = (float)(sols - lastSols);
            lastSols = sols;
            if (delta <= 0f || settings == null || !SupportVisible) return;
            float step = settings.SupportDriftPerSol * delta;
            if (Support > 50f) Support = Mathf.Max(50f, Support - step);
            else if (Support < 50f) Support = Mathf.Min(50f, Support + step);
        }

        /// <summary>Śmierci i narodziny wpływają na poparcie.</summary>
        private void WatchCrew()
        {
            if (crew == null || settings == null) return;
            int deaths = crew.Fallen.Count;
            foreach (Astronaut a in crew.Members) if (a != null && a.IsDead) deaths++;
            int births = crew.ChildCounter;
            if (knownDeaths < 0)
            {
                knownDeaths = deaths;
                knownBirths = births;
                return;
            }

            if (deaths > knownDeaths) ChangeSupport(settings.SupportPerDeath * (deaths - knownDeaths), "śmierć w kolonii");
            if (births > knownBirths) ChangeSupport(settings.SupportPerBirth * (births - knownBirths), "narodziny na Marsie");
            knownDeaths = deaths;
            knownBirths = births;
        }

        private void OnShipArrived(int number)
        {
            if (settings == null || deliveries == null) return;
            switch (deliveries.LastOutcome)
            {
                case LandingOutcome.Catastrophe:
                    ChangeSupport(settings.SupportPerCatastrophe, "katastrofa przy lądowaniu");
                    break;
                case LandingOutcome.Hard:
                    ChangeSupport(settings.SupportPerHardLanding, "twarde lądowanie");
                    break;
                default:
                    ChangeSupport(settings.SupportPerSafeLanding, "udane lądowanie");
                    break;
            }
        }

        // ---------- Fundusze ----------

        public void AddFunds(float amount, string reason = null)
        {
            if (Mathf.Approximately(amount, 0f)) return;
            Funds = Mathf.Max(0f, Funds + amount);
            if (amount > 0f) FundsEarned += amount;
            if (FundsVisible && !string.IsNullOrEmpty(reason))
                MessageLog.Post($"Fundusze {(amount > 0 ? "+" : "")}{TextFormat.Number(amount)} mln: {reason}", 5f);
            Changed?.Invoke();
        }

        public bool TrySpendFunds(float amount, string reason = null)
        {
            if (amount <= 0f) return true;
            if (Funds < amount) return false;
            Funds -= amount;
            if (!string.IsNullOrEmpty(reason)) MessageLog.Post($"Fundusze −{TextFormat.Number(amount)} mln: {reason}", 5f);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Budżet agencji co okres (zależny od poparcia) – od aktu V.</summary>
        private void PayBudget()
        {
            if (settings == null || !FundsVisible) return;
            int period = Mathf.FloorToInt((float)(clock.TotalSols / settings.BudgetIntervalSols));
            if (lastBudgetPeriod < 0)
            {
                lastBudgetPeriod = period;
                return;
            }

            if (period <= lastBudgetPeriod) return;
            lastBudgetPeriod = period;
            float budget = Support * settings.BudgetPerSupportPoint;
            AddFunds(budget, $"budżet agencji (poparcie {Mathf.RoundToInt(Support)}%)");
        }

        /// <summary>Czy statek może wystartować z Ziemi (od aktu V kosztuje Fundusze). Pobiera opłatę, gdy tak.</summary>
        public bool TryLaunchShip(string shipName, out string message)
        {
            message = "";
            if (settings == null || !FundsVisible) return true;
            if (TrySpendFunds(settings.ShipCost, $"start {shipName}")) return true;
            message = $"Za mało Funduszy na start {shipName} ({TextFormat.Number(Funds)} z {TextFormat.Number(settings.ShipCost)} mln). " +
                      $"Agencja przesuwa start o {TextFormat.Sols(settings.ShipRetrySols)} – zarabiajcie (eksport, hotel) i dbajcie o poparcie.";
            return false;
        }

        // ---------- Decyzje i premie ----------

        private void ApplyDecision(DecisionDefinition decision, int option)
        {
            DecisionOption chosen = decision.Option(option);
            if (!Mathf.Approximately(chosen.support, 0f)) ChangeSupport(chosen.support, chosen.label);
            if (!Mathf.Approximately(chosen.funds, 0f)) AddFunds(chosen.funds, chosen.label);
            if (!Mathf.Approximately(chosen.morale, 0f) && crew != null)
            {
                foreach (Astronaut a in crew.Members) if (a != null && !a.IsDead) a.ChangeMorale(chosen.morale);
            }

            if (resources != null)
            {
                if (chosen.gain != null) foreach (ResourceAmount a in chosen.gain) if (a.Resource != null) resources.Add(a.Resource, a.Amount);
                if (chosen.cost != null) foreach (ResourceAmount a in chosen.cost)
                        if (a.Resource != null) resources.Add(a.Resource, -Mathf.Min(a.Amount, resources.GetAmount(a.Resource)));
            }

            DecisionHooks.Apply(decision.Id, option, this);
        }

        /// <summary>Stała premia morale na sol z decyzji (np. pomnik ARES-2).</summary>
        public float MoraleBonusPerSol
        {
            get
            {
                float bonus = 0f;
                if (story != null && settings != null && story.HasSignal("d1_memorial")) bonus += settings.MemorialMoralePerSol;
                return bonus;
            }
        }

        // ---------- Zapis ----------

        [Serializable]
        private class State
        {
            public float support;
            public float funds;
            public float fundsEarned;
            public int actReached = 1;
            public int lastBudgetPeriod = -1;
        }

        public string Capture(Func<ModuleRuntime, int> idOf) => JsonUtility.ToJson(new State
        {
            support = Support, funds = Funds, fundsEarned = FundsEarned, actReached = ActReached, lastBudgetPeriod = lastBudgetPeriod
        });

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            Support = s.support;
            Funds = s.funds;
            FundsEarned = s.fundsEarned;
            ActReached = Mathf.Max(1, s.actReached);
            lastBudgetPeriod = s.lastBudgetPeriod;
            knownDeaths = -1;
            lastSols = -1;
            Changed?.Invoke();
        }
    }
}
