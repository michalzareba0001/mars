using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;

namespace MarsColony.Building
{
    public enum ModuleState
    {
        /// <summary>Pracuje normalnie.</summary>
        Working,
        /// <summary>Pracuje, ale jeszcze nie produkuje (np. szklarnia przed pierwszymi plonami).</summary>
        Growing,
        /// <summary>Panele w nocy – działają, ale nie ma słońca.</summary>
        NoSunlight,
        /// <summary>Stoi, bo brakuje prądu albo innego zasobu (MissingResource).</summary>
        MissingInput,
        /// <summary>Ma zasilanie, ale nikt się nim nie zajmuje (szklarnia bez opieki).</summary>
        NoCare,
        /// <summary>Zepsuty – stoi, dopóki ktoś go nie naprawi.</summary>
        Broken
    }

    /// <summary>
    /// Stan działającego modułu (dodawany przez ModuleSimulation do rakiety i każdego zbudowanego modułu).
    /// Decyzję „pracuje / stoi” podejmuje ModuleSimulation, tu jest stan, opieka, awarie, kurz
    /// i znacznik nad modułem.
    /// </summary>
    public class ModuleRuntime : MonoBehaviour
    {
        /// <summary>Kolor znacznika awarii nad modułem.</summary>
        private static readonly Color BrokenColor = new Color(1f, 0.25f, 0.2f);

        public ModuleDefinition Definition { get; private set; }
        /// <summary>Pola zajmowane przez moduł (tu podchodzą astronauci).</summary>
        public RectInt Area { get; private set; }
        /// <summary>Numer przepływu zasobów tego modułu w ResourceManager.</summary>
        public int FlowId { get; private set; }
        /// <summary>Czy moduł dostał wszystko, czego potrzebuje (prąd, wodę...).</summary>
        public bool HasInputs { get; private set; } = true;
        /// <summary>Czego brakuje, gdy moduł stoi.</summary>
        public ResourceDefinition MissingResource { get; private set; }
        /// <summary>Ile soli moduł już przepracował (liczy się do opóźnienia produkcji).</summary>
        public float WorkedSols { get; private set; }
        /// <summary>Zapas opieki w godzinach (szklarnia). Maleje z czasem, rośnie, gdy astronauta pracuje.</summary>
        public float CareHours { get; private set; }

        /// <summary>Czy stoi, bo nie jest podłączony do bazy (brak kabla, rury albo torów).</summary>
        public bool IsDisconnected { get; private set; }
        /// <summary>Wydajność w tym miejscu terenu (1 = 100%, np. panele na wzgórzu 1.4).</summary>
        public float TerrainEfficiency { get; private set; } = 1f;
        /// <summary>Poziom modułu (1 = podstawowy).</summary>
        public int Level { get; private set; } = 1;
        /// <summary>Ile osób może tu spać (sypialnia; wyższy poziom = więcej łóżek).</summary>
        public int QuartersCapacity => Definition.QuartersCapacity > 0 ? Definition.QuartersCapacity + LevelData.extraBeds : 0;
        /// <summary>Dane obecnego poziomu.</summary>
        public ModuleLevel LevelData => Definition.GetLevel(Level);
        /// <summary>Szybkość czynności w segmencie (kuchnia poziomu 2 – szybsze posiłki).</summary>
        public float ActivityMultiplier => LevelData.Activity;
        /// <summary>Mnożnik szansy na awarię na obecnym poziomie.</summary>
        public float BreakdownMultiplier => LevelData.Breakdown;

        public bool CanUpgradeFurther => Level < Definition.MaxLevel;
        /// <summary>Trwa ulepszanie (załoga pracuje, moduł działa dalej).</summary>
        public bool IsUpgrading => UpgradeHoursLeft > 0f;
        public float UpgradeHoursLeft { get; private set; }
        public float UpgradeProgress01 => upgradeHoursTotal > 0f ? 1f - UpgradeHoursLeft / upgradeHoursTotal : 0f;
        private float upgradeHoursTotal;

        /// <summary>Rakieta i segmenty dokowane – jedna połączona baza (prąd i woda płyną w środku).</summary>
        public bool IsBaseSegment => GetComponent<Rocket>() != null || Definition.Placement == ModulePlacement.Docked;

        /// <summary>Czy moduł jest zepsuty (stoi do naprawy).</summary>
        public bool IsBroken => RepairHoursLeft > 0f;
        /// <summary>Ile godzin pracy zostało do naprawy.</summary>
        public float RepairHoursLeft { get; private set; }
        /// <summary>Zapylenie paneli po burzy (0 = czyste, 1 = całkiem zasypane).</summary>
        public float Dust { get; private set; }
        /// <summary>Ile godzin czyszczenia zostało.</summary>
        public float CleanHoursLeft { get; private set; }

        public bool IsReady => WorkedSols >= Definition.ProductionDelaySols;
        public bool NeedsCareAtAll => Definition.CareHoursPerSol > 0f;
        /// <summary>Maksymalny zapas opieki = opieka na cały sol.</summary>
        public float CareCapacity => Definition.CareHoursPerSol;
        /// <summary>Czy ma opiekę (albo jej nie potrzebuje).</summary>
        public bool HasCare => !NeedsCareAtAll || CareHours > 0f;
        /// <summary>Czy warto, żeby ktoś się teraz modułem zajął (zapas opieki poniżej połowy).</summary>
        public bool WantsCare => NeedsCareAtAll && !IsBroken && CareHours < CareCapacity * 0.5f;
        public bool IsCareFull => !NeedsCareAtAll || CareHours >= CareCapacity * 0.98f;
        /// <summary>Czy moduł faktycznie pracuje (ma zasilanie i nie jest zepsuty).</summary>
        public bool IsOperational => HasInputs && !IsBroken;

        private ShortageIndicator indicator;
        private ModuleSimulation simulation;
        private float repairHoursTotal;

        public void Init(ModuleDefinition definition, RectInt area, int flowId, Material indicatorMaterial, ModuleSimulation owner)
        {
            Definition = definition;
            Area = area;
            FlowId = flowId;
            simulation = owner;
            CareHours = CareCapacity; // świeżo zbudowany moduł ma zapas opieki na sol
            indicator = ShortageIndicator.Create(transform, indicatorMaterial);
        }

        public ModuleState GetState(SolClock clock)
        {
            if (IsBroken) return ModuleState.Broken;
            if (!HasInputs) return ModuleState.MissingInput;
            if (!HasCare) return ModuleState.NoCare;
            if (!IsReady) return ModuleState.Growing;
            if (Definition.NeedsSunlight && clock.Daylight <= 0f) return ModuleState.NoSunlight;
            return ModuleState.Working;
        }

        /// <summary>
        /// Mnożnik produkcji teraz: 0 gdy stoi, jest zepsuty, nie ma opieki albo jeszcze rośnie;
        /// panele – według słońca, burzy i zapylenia.
        /// </summary>
        public float GetProductionMultiplier(SolClock clock)
        {
            if (!HasInputs || IsBroken || !HasCare || !IsReady) return 0f;
            float level = LevelData.Production;
            if (!Definition.NeedsSunlight) return TerrainEfficiency * level;
            float solarFactor = simulation != null ? simulation.SolarFactor : 1f;
            return clock.SolarMultiplier * solarFactor * DustEfficiency * TerrainEfficiency * level;
        }

        /// <summary>Sprawność paneli przy obecnym zapyleniu (1 = czyste).</summary>
        public float DustEfficiency => 1f - Dust;

        /// <summary>Opis stanu dla gracza, np. „brak prądu” albo „uprawa rośnie (12/30 soli)”.</summary>
        public string GetStatusText(SolClock clock)
        {
            string care = NeedsCareAtAll ? $" · opieka {Mathf.RoundToInt(CareHours / CareCapacity * 100f)}%" : "";
            string dust = Dust > 0f ? $" · zapylone (moc {Mathf.RoundToInt(DustEfficiency * 100f)}%)" : "";
            if (Definition.TerrainPreference != TerrainPreference.None) dust += $" · teren {Mathf.RoundToInt(TerrainEfficiency * 100f)}%";
            if (Definition.MaxLevel > 1) dust += $" · poz. {Level}";
            if (IsUpgrading) dust += $" · ulepszanie {Mathf.FloorToInt(UpgradeProgress01 * 100f)}%";
            switch (GetState(clock))
            {
                case ModuleState.Broken:
                    return $"awaria – potrzebna naprawa ({RepairHoursLeft:0.#} h pracy)";
                case ModuleState.MissingInput:
                    if (IsDisconnected) return DisconnectedLabel(MissingResource);
                    return MissingResource != null ? MissingResource.ShortageLabel : "stoi";
                case ModuleState.NoCare:
                    return "brak opieki – uprawa stoi";
                case ModuleState.Growing:
                    return $"uprawa rośnie ({Mathf.FloorToInt(WorkedSols)}/{Mathf.CeilToInt(Definition.ProductionDelaySols)} soli){care}";
                case ModuleState.NoSunlight:
                    return "noc – brak słońca" + dust;
                default:
                    return "pracuje" + care + dust;
            }
        }

        /// <summary>Np. „niepodłączony – poprowadź kabel do bazy”.</summary>
        private static string DisconnectedLabel(ResourceDefinition resource)
        {
            TransportType type = resource != null ? resource.Transport : TransportType.None;
            string what = type switch
            {
                TransportType.Cable => "kabel",
                TransportType.Pipe => "rurę",
                TransportType.Rail => "tory",
                _ => "połączenie"
            };
            return $"niepodłączony – poprowadź {what} do bazy";
        }

        // ---------- Ulepszenia ----------

        /// <summary>Zaczyna ulepszanie do następnego poziomu (koszt płaci wołający).</summary>
        public void StartUpgrade()
        {
            if (!CanUpgradeFurther || IsUpgrading) return;
            float hours = Definition.GetLevel(Level + 1).buildHours;
            if (hours <= 0f)
            {
                FinishUpgrade();
                return;
            }

            UpgradeHoursLeft = hours;
            upgradeHoursTotal = hours;
        }

        /// <summary>Praca astronauty przy ulepszeniu (godziny już z bonusami).</summary>
        public void AddUpgradeWork(float hours)
        {
            if (!IsUpgrading) return;
            UpgradeHoursLeft = Mathf.Max(0f, UpgradeHoursLeft - hours);
            if (UpgradeHoursLeft <= 0f) FinishUpgrade();
        }

        private void FinishUpgrade()
        {
            UpgradeHoursLeft = 0f;
            Level++;
            if (simulation != null) simulation.OnLevelChanged(this);
        }

        /// <summary>Nowy numer przepływu zasobów (po zmianie poziomu magazyn jest większy).</summary>
        internal void SetFlowId(int flowId) => FlowId = flowId;

        // ---------- Praca załogi ----------

        /// <summary>Praca astronauty przy module (np. uprawa). Godziny pracy już z bonusami.</summary>
        public void AddCare(float hours)
        {
            if (!NeedsCareAtAll) return;
            CareHours = Mathf.Min(CareCapacity, CareHours + hours);
        }

        /// <summary>Awaria: moduł stoi, dopóki ktoś nie przepracuje przy nim repairHours godzin.</summary>
        public void BreakDown(float repairHours)
        {
            if (IsBroken || repairHours <= 0f) return;
            RepairHoursLeft = repairHours;
            repairHoursTotal = repairHours;
            RefreshIndicator();
        }

        public void AddRepair(float hours)
        {
            if (!IsBroken) return;
            RepairHoursLeft = Mathf.Max(0f, RepairHoursLeft - hours);
            RefreshIndicator();
        }

        /// <summary>Postęp naprawy 0..1.</summary>
        public float RepairProgress01 => repairHoursTotal > 0f ? 1f - RepairHoursLeft / repairHoursTotal : 1f;

        /// <summary>Kurz po burzy: panele tracą moc, dopóki ktoś ich nie wyczyści.</summary>
        public void AddDust(float amount, float cleanHours)
        {
            if (!Definition.NeedsSunlight) return;
            Dust = Mathf.Clamp01(Dust + amount);
            CleanHoursLeft = Mathf.Max(CleanHoursLeft, cleanHours);
        }

        public void AddCleaning(float hours)
        {
            if (Dust <= 0f) return;
            CleanHoursLeft = Mathf.Max(0f, CleanHoursLeft - hours);
            if (CleanHoursLeft <= 0f) Dust = 0f;
        }

        // ---------- Wywoływane przez ModuleSimulation ----------

        internal void SetInputs(bool hasInputs, ResourceDefinition missing, bool disconnected = false)
        {
            HasInputs = hasInputs;
            MissingResource = hasInputs ? null : missing;
            IsDisconnected = !hasInputs && disconnected;
            RefreshIndicator();
        }

        internal void SetTerrainEfficiency(float efficiency) => TerrainEfficiency = Mathf.Max(0f, efficiency);

        internal void AdvanceTime(float deltaSols)
        {
            if (!IsOperational) return;

            // Opieka „zużywa się” tylko, gdy moduł pracuje (ma prąd i wodę).
            if (NeedsCareAtAll)
            {
                CareHours = Mathf.Max(0f, CareHours - Definition.CareHoursPerSol * deltaSols);
            }

            if (HasCare) WorkedSols += deltaSols;
        }

        private void RefreshIndicator()
        {
            if (indicator == null) return;
            if (IsBroken) indicator.Show(true, BrokenColor);
            else indicator.Show(!HasInputs, MissingResource != null ? MissingResource.Color : Color.red);
        }
    }
}
