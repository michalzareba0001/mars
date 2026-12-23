using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Logistics
{
    /// <summary>
    /// Daleki transport (akt VI, Docs/Scenariusz.md): wiertnie stoją daleko od bazy. Urobek (np. surowe diamenty) zbiera się
    /// na miejscu; mała winda wiertni sama dowozi tylko część (directShare), resztę trzeba przywieźć:
    ///  - kolej: wiertnia podłączona torami do bazy wysyła wszystko automatycznie (z dworcem – jeszcze więcej),
    ///  - drony w trybie transportu (panel stacji dronów) – mało naraz, ale same.
    /// Licznik „far_delivered” (kg dowiezione transportem). Decyzja D5 zmienia wydajność wierceń (OutputMultiplier).
    /// Wiertnia przy bogatym złożu w górach (ExplorationManager.IsAtMountainDeposit) daje kilka razy więcej, ale jej winda
    /// nie sięga bazy – wszystko trzeba wywieźć; to liczy „mountain_delivered” (misja „Daleki transport”).
    /// </summary>
    public class FarTransportManager : MonoBehaviour, ISaveExtension, IBuildingPanelExtension
    {
        [Tooltip("Część urobku, którą winda wiertni sama dowozi do bazy (bez transportu)")]
        [SerializeField, Range(0f, 1f)] private float directShare = 0.3f;

        public static FarTransportManager Instance { get; private set; }
        public float FarDelivered { get; private set; }
        /// <summary>Urobek wywieziony transportem z wiertni w górach (kg) – licznik misji „Daleki transport”.</summary>
        public float MountainDelivered { get; private set; }
        /// <summary>Mnożnik wydajności wierceń (decyzja D5: pełna moc 1,5 / ograniczone 0,7).</summary>
        public float OutputMultiplier { get; set; } = 1f;
        public string SaveKey => "farTransport";

        private SolClock clock;
        private ResourceManager resources;
        private ModuleSimulation modules;
        private NetworkManager networks;
        private readonly Dictionary<ModuleRuntime, float> buffers = new Dictionary<ModuleRuntime, float>();
        /// <summary>Wiertnie, po które jedzie albo leci transport (żeby nie wysyłać wszystkich w jedno miejsce).</summary>
        private readonly Dictionary<ModuleRuntime, int> claims = new Dictionary<ModuleRuntime, int>();
        private double lastSols = -1;

        private void Awake()
        {
            Instance = this;
            clock = FindAnyObjectByType<SolClock>();
            resources = FindAnyObjectByType<ResourceManager>();
            modules = FindAnyObjectByType<ModuleSimulation>();
            networks = FindAnyObjectByType<NetworkManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            BuildingPanelExtensions.Register(this);
            ProgressCounters.Register("far_delivered", () => FarDelivered);
            ProgressCounters.Register("mountain_delivered", () => MountainDelivered);
            ProgressCounters.Register("drills", () => ActiveDrills);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            BuildingPanelExtensions.Unregister(this);
            if (Instance == this) Instance = null;
        }

        /// <summary>Ile wiertni teraz pracuje (od tego zależy częstość trzęsień).</summary>
        public int ActiveDrills
        {
            get
            {
                int n = 0;
                foreach (ModuleRuntime m in modules.Modules) if (IsDrill(m) && m.IsOperational && m.IsStaffed) n++;
                return n;
            }
        }

        public static bool IsDrill(ModuleRuntime m) => m != null && m.Definition.HaulRate > 0f && m.Definition.HaulProduct != null;

        private bool RailConnected(ModuleRuntime drill) =>
            networks != null && networks.IsConnectedToBase(drill.gameObject, TransportType.Rail);

        private float RailBonus
        {
            get
            {
                float bonus = 0f;
                foreach (ModuleRuntime m in modules.Modules) if (m != null && m.IsOperational) bonus = Mathf.Max(bonus, m.Definition.RailBonus);
                return bonus;
            }
        }

        /// <summary>Wiertnia przy bogatym złożu w górach.</summary>
        public static bool IsMountainDrill(ModuleRuntime drill) =>
            MarsColony.Exploration.ExplorationManager.Instance != null && MarsColony.Exploration.ExplorationManager.Instance.IsAtMountainDeposit(drill);

        private static MarsColony.Exploration.ExplorationSettings ExplorationData =>
            MarsColony.Exploration.ExplorationManager.Instance != null ? MarsColony.Exploration.ExplorationManager.Instance.Settings : null;

        /// <summary>Wiertnia przy diamentach w górach – tylko ten urobek liczy misja „Daleki transport” (ruda nie).</summary>
        private static bool CountsForMountainMission(ModuleRuntime drill) =>
            MarsColony.Exploration.ExplorationManager.Instance != null &&
            MarsColony.Exploration.ExplorationManager.Instance.MountainDepositAt(drill) == MarsColony.Exploration.FindKind.MountainDiamonds;

        private static float YieldOf(ModuleRuntime drill) => IsMountainDrill(drill) && ExplorationData != null ? ExplorationData.MountainYield : 1f;

        private float DirectShareOf(ModuleRuntime drill) => IsMountainDrill(drill) && ExplorationData != null ? ExplorationData.MountainDirectShare : directShare;

        public float Buffer(ModuleRuntime drill) => drill != null && buffers.TryGetValue(drill, out float v) ? v : 0f;

        private void Update()
        {
            double sols = clock.TotalSols;
            if (lastSols < 0) lastSols = sols;
            float delta = (float)(sols - lastSols);
            lastSols = sols;
            if (delta <= 0f) return;

            foreach (ModuleRuntime drill in modules.Modules)
            {
                if (!IsDrill(drill) || !drill.IsOperational || !drill.IsStaffed) continue;
                ModuleDefinition def = drill.Definition;
                bool mountain = CountsForMountainMission(drill);
                float output = def.HaulRate * drill.LevelData.Production * drill.StaffConsumptionFactor * OutputMultiplier * YieldOf(drill) * delta;
                float room = RoomInBase(def.HaulProduct);
                if (RailConnected(drill))
                {
                    // Kolej wozi wszystko od razu (z dworcem – więcej), ale tylko tyle, ile zmieści baza –
                    // reszta czeka w magazynie wiertni (i dopiero gdy on się zapełni, urobek przepada).
                    float fresh = output * (1f + RailBonus);
                    float sent = Mathf.Min(fresh, room);
                    AddToBuffer(drill, fresh - sent);
                    sent += TakeFromBuffer(drill, Mathf.Min(2f * delta, room - sent)); // tory opróżniają też zaległy urobek
                    if (sent > 0f)
                    {
                        resources.Add(def.HaulProduct, sent);
                        FarDelivered += sent;
                        if (mountain) MountainDelivered += sent;
                        if (mountain && MountainDelivered >= 1f) StoryManager.Instance?.RaiseSignal("far_delivery_first");
                    }

                    NoteBaseFull(def.HaulProduct, room);
                    continue;
                }

                float lift = Mathf.Min(output * DirectShareOf(drill), room);
                if (lift > 0f) resources.Add(def.HaulProduct, lift);
                AddToBuffer(drill, output - lift);
                NoteBaseFull(def.HaulProduct, room);
            }
        }

        /// <summary>Ile zasobu zmieści jeszcze magazyn bazy (nieskończoność – bez limitu).</summary>
        public float RoomInBase(ResourceDefinition product)
        {
            if (product == null) return 0f;
            float capacity = resources.GetCapacity(product);
            return float.IsPositiveInfinity(capacity) ? float.PositiveInfinity : Mathf.Max(0f, capacity - resources.GetAmount(product));
        }

        private void AddToBuffer(ModuleRuntime drill, float amount)
        {
            if (amount <= 0f) return;
            buffers[drill] = Mathf.Min(drill.Definition.HaulBuffer, Buffer(drill) + amount);
        }

        /// <summary>Zasoby, dla których magazyn bazy jest pełny (komunikat raz, aż zrobi się miejsce).</summary>
        private readonly HashSet<ResourceDefinition> fullInBase = new HashSet<ResourceDefinition>();

        private void NoteBaseFull(ResourceDefinition product, float roomBefore)
        {
            bool full = roomBefore < 0.01f;
            if (!full)
            {
                fullInBase.Remove(product);
                return;
            }

            if (!fullInBase.Add(product)) return;
            MessageLog.Post($"Magazyn bazy pełny: {product.DisplayName.ToLowerInvariant()} – urobek czeka w wiertni/kopalni. " +
                            "Postaw magazyn albo zużywaj więcej (np. kolejny warsztat).", 8f, true);
        }

        private float TakeFromBuffer(ModuleRuntime drill, float max)
        {
            float stock = Buffer(drill);
            float taken = Mathf.Min(stock, max);
            buffers[drill] = stock - taken;
            return taken;
        }

        // ---------- Dla dronów ----------

        /// <summary>Wiertnia z urobkiem do odebrania, najbliższa punktu i najmniej oblegana (null – brak).</summary>
        public ModuleRuntime PickDrill(Vector3 from, float minLoad)
        {
            ModuleRuntime best = null;
            float bestScore = float.MaxValue;
            foreach (ModuleRuntime drill in modules.Modules)
            {
                if (!IsDrill(drill) || Buffer(drill) < minLoad || RailConnected(drill)) continue;
                if (RoomInBase(drill.Definition.HaulProduct) < minLoad) continue; // baza pełna – nie ma po co lecieć
                claims.TryGetValue(drill, out int claimed);
                float score = Vector3.Distance(from, drill.transform.position) + claimed * 40f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = drill;
                }
            }

            return best;
        }

        public void Claim(ModuleRuntime drill, bool on)
        {
            if (drill == null) return;
            claims.TryGetValue(drill, out int n);
            claims[drill] = Mathf.Max(0, n + (on ? 1 : -1));
        }

        /// <summary>Załadunek urobku (zwraca ile wzięto).</summary>
        public float Load(ModuleRuntime drill, float max)
        {
            float taken = TakeFromBuffer(drill, Mathf.Min(max, RoomInBase(drill.Definition.HaulProduct)));
            // Z gór liczy się już przy załadunku (dron wiezie to prosto do bazy).
            if (CountsForMountainMission(drill)) MountainDelivered += taken;
            return taken;
        }

        /// <summary>Dowiezienie urobku do bazy.</summary>
        public void Deliver(ResourceDefinition product, float amount, string by)
        {
            if (product == null || amount <= 0f) return;
            resources.Add(product, amount);
            FarDelivered += amount;
            MessageLog.Post($"{by}: dowieziono {TextFormat.Number(amount)} {product.Unit} – {product.DisplayName.ToLowerInvariant()}.", 3f);
            if (MountainDelivered >= 1f) StoryManager.Instance?.RaiseSignal("far_delivery_first");
        }

        // ---------- Panel wiertni ----------

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (!IsDrill(module)) return null;
            ModuleDefinition def = module.Definition;
            bool rail = RailConnected(module);
            var info = new BuildingPanelInfo
            {
                Title = $"Urobek na miejscu: {TextFormat.Number(Buffer(module))}/{TextFormat.Number(def.HaulBuffer)} {def.HaulProduct.Unit}",
                Text = (IsMountainDrill(module) ? $"Bogate złoże w górach: wydobycie ×{TextFormat.Number(YieldOf(module))}.\n" : "") + (rail
                    ? $"Tory do bazy: wszystko jedzie koleją{(RailBonus > 0f ? $" (dworzec: +{Mathf.RoundToInt(RailBonus * 100f)}%)" : "")}."
                    : (DirectShareOf(module) > 0f ? $"Winda wiertni dowozi sama {Mathf.RoundToInt(DirectShareOf(module) * 100f)}% urobku. Resztę zabiorą: " : "Z gór winda nie sięga bazy – cały urobek zabiorą: ") + "drony w trybie transportu " +
                      "(panel stacji dronów, mało naraz) albo kolej (tory do bazy – droga w budowie, ale wozi wszystko).")
                       + (Buffer(module) >= def.HaulBuffer - 0.01f ? "\nMagazyn wiertni pełny – urobek przepada!" : "")
                       + (RoomInBase(def.HaulProduct) < 0.01f
                           ? $"\nMagazyn bazy pełny ({def.HaulProduct.DisplayName.ToLowerInvariant()}) – urobek czeka tutaj. Postaw magazyn albo zużywaj więcej."
                           : "")
            };
            if (!Mathf.Approximately(OutputMultiplier, 1f))
                info.Text += $"\nTryb wierceń: ×{TextFormat.Number(OutputMultiplier)} (decyzja D5).";
            return info;
        }

        // ---------- Zapis ----------

        [Serializable]
        private class BufferSave
        {
            public int module;
            public float amount;
        }

        [Serializable]
        private class State
        {
            public float delivered;
            public float mountain;
            public float multiplier = 1f;
            public List<BufferSave> buffers = new List<BufferSave>();
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var s = new State { delivered = FarDelivered, mountain = MountainDelivered, multiplier = OutputMultiplier };
            foreach (KeyValuePair<ModuleRuntime, float> b in buffers)
                if (b.Key != null) s.buffers.Add(new BufferSave { module = idOf(b.Key), amount = b.Value });
            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            FarDelivered = s.delivered;
            MountainDelivered = s.mountain;
            OutputMultiplier = s.multiplier > 0f ? s.multiplier : 1f;
            buffers.Clear();
            foreach (BufferSave b in s.buffers)
            {
                ModuleRuntime m = moduleOf(b.module);
                if (m != null) buffers[m] = b.amount;
            }
        }
    }
}
