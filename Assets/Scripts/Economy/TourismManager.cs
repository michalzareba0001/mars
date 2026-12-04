using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Economy
{
    /// <summary>
    /// Hotel Mars (akt V): gdy stoi hotel i działa kosmoport, co kilkanaście soli ląduje prom z turystami (do wolnych miejsc,
    /// najwyżej 4). Goście płacą za przylot i każdy sol, zużywają jedzenie, wodę i tlen, spacerują po bazie i nie pracują.
    /// Po pobycie odlatują. Pierwsza grupa → sygnał „first_guests” (decyzja D4 o VIP-ie). Od drugiej grupy gość może
    /// przywieźć chorobę. Liczniki: guests (teraz), guests_total.
    /// </summary>
    public class TourismManager : MonoBehaviour, ISaveExtension, IBuildingPanelExtension
    {
        [SerializeField] private EconomySettings settings;

        private static readonly string[] Names =
        {
            "Emma Lindqvist", "Hiroshi Mori", "Sofia Rossi", "Jakub Nowicki", "Lucía Fernández", "Ahmed Karimi", "Olga Petrova",
            "Daniel Becker", "Chloé Martin", "Mateusz Kowal", "Yuki Sato", "Grace Okoro", "Lars Nilsson", "Ana Costa", "Tomás Novák"
        };

        public string SaveKey => "tourism";
        public int GuestsNow => guests.Count;
        public int GuestsTotal { get; private set; }
        public int Groups { get; private set; }

        private SolClock clock;
        private ResourceManager resources;
        private ModuleSimulation modules;
        private BuildGrid grid;
        private CrewManager crew;
        private DeliveryManager deliveries;
        private StoryManager story;
        private readonly List<Tourist> guests = new List<Tourist>();
        private double nextArrivalSol = -1;
        private int flowId = -1;
        private int nameIndex;
        private bool vipPending;
        private double lastSols = -1;

        private void Awake()
        {
            clock = FindAnyObjectByType<SolClock>();
            resources = FindAnyObjectByType<ResourceManager>();
            modules = FindAnyObjectByType<ModuleSimulation>();
            grid = FindAnyObjectByType<BuildGrid>();
            crew = FindAnyObjectByType<CrewManager>();
            deliveries = FindAnyObjectByType<DeliveryManager>();
            story = FindAnyObjectByType<StoryManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            BuildingPanelExtensions.Register(this);
            ProgressCounters.Register("guests", () => guests.Count);
            ProgressCounters.Register("guests_total", () => GuestsTotal);
            DecisionHooks.Register("D4", OnDecisionD4);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            BuildingPanelExtensions.Unregister(this);
        }

        private void Start()
        {
            if (settings != null && settings.GuestConsumption.Count > 0)
            {
                flowId = resources.AddFlow("Goście hotelu", new List<ResourceAmount>(), new List<ResourceAmount>(settings.GuestConsumption),
                    new List<ResourceAmount>());
                resources.SetFlowState(flowId, false, 0f);
            }
        }

        // ---------- Gdzie i kiedy ----------

        private int Capacity
        {
            get
            {
                int total = 0;
                foreach (ModuleRuntime m in modules.Modules) if (m != null && m.IsOperational) total += m.GuestCapacity;
                return total;
            }
        }

        private ModuleRuntime Spaceport
        {
            get
            {
                foreach (ModuleRuntime m in modules.Modules)
                    if (m != null && deliveries != null && m.Definition == deliveries.SpaceportModule) return m;
                return null;
            }
        }

        private ModuleRuntime Hotel
        {
            get
            {
                foreach (ModuleRuntime m in modules.Modules) if (m != null && m.GuestCapacity > 0) return m;
                return null;
            }
        }

        /// <summary>Noc albo burza – goście siedzą w hotelu.</summary>
        public bool ShouldStayInside => clock.Daylight <= 0.05f || (crew != null && crew.MustTakeShelter);

        public Vector3 HotelPoint(Vector3 from)
        {
            ModuleRuntime hotel = Hotel;
            return hotel != null ? grid.GetApproachPoint(hotel.Area, from, 0.6f) : from;
        }

        public bool IsHeadingToHotel(Vector3 destination)
        {
            ModuleRuntime hotel = Hotel;
            if (hotel == null) return true;
            return Vector3.Distance(destination, grid.GetApproachPoint(hotel.Area, destination, 0.6f)) < 2.5f;
        }

        /// <summary>Losowa atrakcja: taras, laboratoria, szklarnia, centrum, kosmoport…</summary>
        public Vector3 AttractionPoint(Vector3 from)
        {
            var candidates = new List<ModuleRuntime>();
            foreach (ModuleRuntime m in modules.Modules)
            {
                if (m == null) continue;
                string n = m.Definition.name;
                if (n == "ObservationDeck" || n == "AstrobiologyLab" || n == "Greenhouse" || n == "ColonyCenter" || n == "Spaceport" ||
                    n == "ScienceCenter" || n == "Cinema" || n == "FishFarm" || n == "Dome" || m.GuestCapacity > 0 || m.IsRocket)
                    candidates.Add(m);
            }

            if (candidates.Count == 0) return from + new Vector3(UnityEngine.Random.Range(-6f, 6f), 0f, UnityEngine.Random.Range(-6f, 6f));
            ModuleRuntime pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            Vector3 p = grid.GetApproachPoint(pick.Area, from, 1.2f);
            return p + new Vector3(UnityEngine.Random.Range(-1.5f, 1.5f), 0f, UnityEngine.Random.Range(-1.5f, 1.5f));
        }

        // ---------- Co klatkę ----------

        private void Update()
        {
            if (settings == null) return;
            double sols = clock.TotalSols;
            if (lastSols < 0) lastSols = sols;
            float delta = (float)(sols - lastSols);
            lastSols = sols;

            // Pobyt i opłaty.
            if (delta > 0f && guests.Count > 0)
            {
                ColonyProgram.Instance?.AddFunds(settings.PayPerSol * guests.Count * delta);
                var leaving = new List<Tourist>();
                foreach (Tourist t in guests)
                {
                    if (t == null) continue;
                    t.StayLeft -= delta;
                    if (t.StayLeft <= 0f) leaving.Add(t);
                }

                if (leaving.Count > 0) Depart(leaving);
            }

            guests.RemoveAll(t => t == null || t.HasLeft);
            UpdateConsumption();
            TryArrival(sols);
        }

        private void UpdateConsumption()
        {
            if (flowId < 0) return;
            float weight = 0f;
            foreach (Tourist t in guests) if (t != null && !t.HasLeft) weight += t.IsVip ? settings.VipConsumptionFactor : 1f;
            resources.SetFlowState(flowId, weight > 0f, 0f, weight);
        }

        private void TryArrival(double sols)
        {
            ModuleRuntime hotel = Hotel;
            ModuleRuntime port = Spaceport;
            if (hotel == null || !hotel.IsOperational || port == null || !port.IsOperational || deliveries.Ship != null) return;
            if (nextArrivalSol < 0)
            {
                // Pierwsi goście niedługo po otwarciu hotelu.
                nextArrivalSol = sols + 3;
                MessageLog.Post("Hotel Mars otwarty! Pierwsi turyści przylecą za ok. 3 sole.", 6f);
                return;
            }

            if (sols < nextArrivalSol || ShouldStayInside) return;
            int free = Capacity - guests.Count;
            nextArrivalSol = sols + settings.GuestIntervalSols;
            if (free <= 0) return;
            int count = Mathf.Min(4, free);
            Vector3 pad = port.transform.position + Vector3.up * 0.3f;
            ShuttleFlight.Launch(settings.CapsulePrefab, pad, false, 60f, 5f, () => Arrive(port, count));
            MessageLog.Post("Prom z turystami podchodzi do lądowania na kosmoporcie.", 5f);
        }

        private void Arrive(ModuleRuntime port, int count)
        {
            Vector3 exit = grid.GetApproachPoint(port.Area, port.transform.position + Vector3.forward * 20f, 1f);
            var names = new List<string>();
            for (int i = 0; i < count; i++)
            {
                Tourist t = Spawn(NextName(), false, settings.GuestStaySols, exit + new Vector3(i * 0.8f, 0f, 0f));
                if (t != null) names.Add(t.DisplayName);
            }

            GuestsTotal += names.Count;
            Groups++;
            var program = ColonyProgram.Instance;
            program?.AddFunds(settings.ArrivalFee * names.Count, $"turyści ({names.Count} os.)");
            program?.ChangeSupport(settings.SupportPerGroup, "turyści na Marsie");
            GameSounds.Play(GameSound.Click);
            MessageLog.Post($"Przylecieli turyści: {string.Join(", ", names)}. Zostaną ok. {TextFormat.Sols(Mathf.RoundToInt(settings.GuestStaySols))}.", 7f);
            story?.RaiseSignal("first_guests");
            if (vipPending)
            {
                vipPending = false;
                Spawn("VIP: Richard Vale", true, settings.GuestStaySols, exit + Vector3.back);
            }

            // Od drugiej grupy: ktoś może przywieźć chorobę.
            if (Groups >= 2 && UnityEngine.Random.value < settings.IllnessChance) InfectSomeone();
        }

        private Tourist Spawn(string guestName, bool vip, float stay, Vector3 position)
        {
            if (settings.TouristPrefab == null) return null;
            if (UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 5f, UnityEngine.AI.NavMesh.AllAreas))
                position = hit.position;
            GameObject go = Instantiate(settings.TouristPrefab, position, Quaternion.identity, transform);
            Tourist t = go.GetComponent<Tourist>();
            if (t == null) t = go.AddComponent<Tourist>();
            t.Init(this, guestName, vip, stay);
            guests.Add(t);
            return t;
        }

        private string NextName() => Names[nameIndex++ % Names.Length];

        private void Depart(List<Tourist> leaving)
        {
            ModuleRuntime port = Spaceport;
            Vector3 target = port != null ? grid.GetApproachPoint(port.Area, leaving[0].transform.position, 1f) : leaving[0].transform.position;
            foreach (Tourist t in leaving)
            {
                guests.Remove(t);
                t.Depart(target);
                Destroy(t.gameObject, 60f);
            }

            if (port != null) ShuttleFlight.Launch(settings.CapsulePrefab, port.transform.position + Vector3.up * 0.3f, true, 60f, 6f, null);
            MessageLog.Post($"Turyści odlatują ({leaving.Count} os.) – zachwyceni Marsem.", 5f);
        }

        private void InfectSomeone()
        {
            var healthy = new List<Astronaut>();
            foreach (Astronaut a in crew.Members) if (a != null && !a.IsDead && !a.IsPatient && !a.IsChild) healthy.Add(a);
            if (healthy.Count == 0 || crew.Medical == null) return;
            ConditionDefinition illness = null;
            foreach (ConditionDefinition c in crew.Medical.Conditions) if (!c.injury) { illness = c; break; }
            if (illness == null) return;
            Astronaut victim = healthy[UnityEngine.Random.Range(0, healthy.Count)];
            crew.Afflict(victim, illness);
            story?.RaiseSignal("tourist_illness");
            MessageLog.Post($"Jeden z turystów przywiózł chorobę – {victim.DisplayName} zachorował(a): {illness.name}. Zaprowadź do ambulatorium.", 8f, true);
        }

        /// <summary>D4: A – przyjąć VIP-a ponad limit (Fundusze z decyzji, przyleci z najbliższą grupą, zużywa dużo), B – odmówić.</summary>
        private void OnDecisionD4(int option, ColonyProgram program)
        {
            if (option == 0) vipPending = true;
        }

        // ---------- Panel hotelu ----------

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (module == null || module.GuestCapacity <= 0 || settings == null) return null;
            var info = new BuildingPanelInfo { Title = $"Goście: {guests.Count}/{Capacity} · łącznie {GuestsTotal}" };
            var lines = new List<string>();
            foreach (Tourist t in guests)
                if (t != null) lines.Add($"{t.DisplayName} – jeszcze {TextFormat.Sols(Mathf.Max(1, Mathf.CeilToInt(t.StayLeft)))}");
            ModuleRuntime port = Spaceport;
            if (port == null || !port.IsOperational) lines.Add("Prom z gośćmi potrzebuje działającego kosmoportu.");
            else if (nextArrivalSol > 0)
                lines.Add($"Następny prom za ok. {TextFormat.Sols(Mathf.Max(0, Mathf.CeilToInt((float)(nextArrivalSol - clock.TotalSols))))}.");
            lines.Add($"Gość płaci {TextFormat.Number(settings.ArrivalFee)} mln za przylot i {TextFormat.Number(settings.PayPerSol)} mln za sol, " +
                      "ale je, pije i oddycha jak każdy.");
            info.Text = string.Join("\n", lines);
            return info;
        }

        // ---------- Zapis ----------

        [Serializable]
        private class GuestSave
        {
            public string name;
            public bool vip;
            public float stay;
            public Vector3 position;
        }

        [Serializable]
        private class State
        {
            public List<GuestSave> guests = new List<GuestSave>();
            public double nextArrivalSol = -1;
            public int total, groups, nameIndex;
            public bool vipPending;
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var s = new State { nextArrivalSol = nextArrivalSol, total = GuestsTotal, groups = Groups, nameIndex = nameIndex, vipPending = vipPending };
            foreach (Tourist t in guests)
                if (t != null && !t.HasLeft) s.guests.Add(new GuestSave { name = t.DisplayName, vip = t.IsVip, stay = t.StayLeft, position = t.transform.position });
            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            nextArrivalSol = s.nextArrivalSol;
            GuestsTotal = s.total;
            Groups = s.groups;
            nameIndex = s.nameIndex;
            vipPending = s.vipPending;
            foreach (Tourist t in guests) if (t != null) Destroy(t.gameObject);
            guests.Clear();
            foreach (GuestSave g in s.guests) Spawn(g.name, g.vip, g.stay, g.position);
        }
    }
}
