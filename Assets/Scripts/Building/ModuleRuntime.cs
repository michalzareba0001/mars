using System.Collections.Generic;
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
        /// <summary>Za mało przydzielonych osób na miejscu (szklarnia, warsztat).</summary>
        NoStaff,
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
        /// <summary>Czy dostaje wzmocnienie (np. szklarnia z kompostownikiem – więcej plonów).</summary>
        public bool IsBoosted { get; private set; }
        internal void SetBoosted(bool boosted) => IsBoosted = boosted;
        /// <summary>Wybrany przepis; bez przepisów – 0 (warsztat ma jeden: materiały).</summary>
        public int RecipeIndex { get; private set; }
        /// <summary>Wybrany przepis albo null (budynek bez wyboru).</summary>
        public ProductionRecipe Recipe => Definition.Recipes.Count > 0 ? Definition.Recipes[Mathf.Clamp(RecipeIndex, 0, Definition.Recipes.Count - 1)] : null;
        /// <summary>Produkcja na sol (stała + z przepisu).</summary>
        public IReadOnlyList<ResourceAmount> Production => Definition.GetProduction(RecipeIndex);
        /// <summary>Zużycie na sol (stałe + z przepisu).</summary>
        public IReadOnlyList<ResourceAmount> Consumption => Definition.GetConsumption(RecipeIndex);
        /// <summary>Ile osób może tu spać (sypialnia; wyższy poziom = więcej łóżek).</summary>
        public int QuartersCapacity => Definition.BedsPerFloor > 0
            ? Definition.BedsPerFloor * Floors
            : Definition.QuartersCapacity > 0 ? Definition.QuartersCapacity + LevelData.extraBeds : 0;
        /// <summary>Łóżka dla pacjentów (ambulatorium): na poziomie 1 – PatientBeds, potem więcej z każdym poziomem.</summary>
        public int PatientBeds => Definition.PatientBeds > 0 ? Definition.PatientBeds + (Level - 1) * Definition.PatientBedsPerLevel : 0;
        /// <summary>Piętra wieżowca (sypialnia): tyle, ile jej poziom (do maxFloors). Inne budynki: 1.</summary>
        public int Floors => Definition.BedsPerFloor > 0 ? Mathf.Clamp(Level, 1, Definition.MaxFloors) : 1;
        /// <summary>Rakieta – centrum bazy (ma swój poziom jak każdy budynek).</summary>
        public bool IsRocket => GetComponent<Rocket>() != null;
        /// <summary>Dane obecnego poziomu.</summary>
        public ModuleLevel LevelData => Definition.GetLevel(Level);
        /// <summary>Szybkość czynności w segmencie (kuchnia poziomu 2 – szybsze posiłki).</summary>
        public float ActivityMultiplier => LevelData.Activity;
        /// <summary>Mnożnik szansy na awarię na obecnym poziomie.</summary>
        public float BreakdownMultiplier => LevelData.Breakdown;

        // Efekty specjalne z poprawką na poziom (kino poz. 3 daje więcej morale niż poz. 1).
        public float MoraleAuraPerSol => Definition.MoraleAuraPerSol * LevelData.Effect;
        /// <summary>Premia do tempa odpoczynku całej załogi (rośnie z poziomem, jak morale kolonii).</summary>
        public float RestBonus => Definition.RestBonus * LevelData.Effect;
        public float HealingBonus => Definition.HealingBonus * LevelData.Effect;
        public float ChildGrowthBonus => Definition.ChildGrowthBonus * LevelData.Effect;
        public float StormWarningBonusSols => Definition.StormWarningBonusSols * LevelData.Effect;
        /// <summary>Stacja meteo: alarm przed burzą (godziny) – na wzniesieniu wcześniej, w dolinie później.</summary>
        public float StormAlarmHours => Definition.StormAlarmHours * LevelData.Effect * Mathf.Min(TerrainEfficiency, 1.35f);
        public float StormShortenSols => Definition.StormShortenSols * LevelData.Effect;
        /// <summary>Hotel: miejsca dla gości (+3 na każdy poziom powyżej 1).</summary>
        public int GuestCapacity => Definition.GuestCapacity > 0 ? Definition.GuestCapacity + (Level - 1) * 3 : 0;
        public int DroneCapacity => Definition.DroneCapacity > 0 ? Definition.DroneCapacity + LevelData.extraVehicles : 0;
        public int RoverCapacity => Definition.RoverCapacity > 0 ? Definition.RoverCapacity + LevelData.extraVehicles : 0;
        public int RobotCapacity => Definition.RobotCapacity > 0 ? Definition.RobotCapacity + LevelData.extraVehicles : 0;
        public int TransportCapacity => Definition.TransportCapacity > 0 ? Definition.TransportCapacity + LevelData.extraVehicles : 0;
        /// <summary>Tempo składania pojazdów (obsada × poziom).</summary>
        public float VehicleBuildSpeed => StaffProductionFactor * LevelData.Production;

        /// <summary>
        /// Wygląd poziomu: prefab ma wyłączone części „Level2”, „Level3”... (anteny, klimatyzatory, światła).
        /// Włączamy wszystkie do obecnego poziomu.
        /// </summary>
        public void ApplyLevelVisual()
        {
            var tower = GetComponent<BedroomTower>();
            if (tower != null) tower.SetFloors(Floors);

            foreach (Transform child in transform)
            {
                if (!child.name.StartsWith("Level") || !int.TryParse(child.name.Substring(5), out int level)) continue;
                child.gameObject.SetActive(level <= Level);
            }
        }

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

        // ---------- Obsługa ----------

        /// <summary>
        /// Obsada = przydzieleni, którzy pracowali tu w ciągu ostatniego sola. Sen, posiłki i prysznic
        /// nie wyłączają budynku (inaczej szklarnia stałaby całą noc), ale trzeba przychodzić do pracy.
        /// </summary>
        private const double StaffTimeoutSols = 1.0;

        /// <summary>Kto ostatnio pracował na miejscu: kiedy (w solach) i z jaką wydajnością (bonusy, zmęczenie).</summary>
        private readonly Dictionary<Object, (double time, float efficiency)> staffWork = new Dictionary<Object, (double, float)>();
        private readonly List<Object> staffExpired = new List<Object>();

        /// <summary>Ilu przydzielonych pracowało tu w ciągu ostatniego sola.</summary>
        public int StaffPresent { get; private set; }
        /// <summary>Suma wydajności osób na miejscu / maks. obsada (1 = pełna obsada bez bonusów).</summary>
        public float StaffEfficiency { get; private set; }
        /// <summary>Czy na miejscu jest minimalna obsada (albo budynek jej nie potrzebuje).</summary>
        public bool IsStaffed => !Definition.NeedsStaff || StaffPresent >= Definition.MinWorkers;
        /// <summary>Mnożnik produkcji od obsady (1 dla budynków bez obsługi).</summary>
        public float StaffProductionFactor => Definition.NeedsStaff ? StaffEfficiency : 1f;
        /// <summary>Mnożnik zużycia od obsady: liczy się liczba osób, nie ich bonusy (1 dla budynków bez obsługi).</summary>
        public float StaffConsumptionFactor => Definition.NeedsStaff ? (float)StaffPresent / MaxWorkers : 1f;

        /// <summary>Ile osób najwyżej pracuje tu na obecnym poziomie (np. centrum badań: 5 → 8 → 12).</summary>
        public int MaxWorkers => Definition.MaxWorkers + (Definition.NeedsStaff ? Mathf.Max(0, LevelData.extraWorkers) : 0);

        /// <summary>
        /// Meldunek z pracy przydzielonego astronauty (co klatkę, gdy pracuje na miejscu).
        /// efficiency = szybkość jego pracy (1 = normalnie, botanik w szklarni 1,3, zmęczony mniej).
        /// </summary>
        public void ReportStaffWork(Object worker, float efficiency, double now)
        {
            if (worker == null || !Definition.NeedsStaff) return;
            staffWork[worker] = (now, Mathf.Max(0f, efficiency));
        }

        /// <summary>Liczy obsadę na podstawie meldunków (woła ModuleSimulation co klatkę).</summary>
        internal void UpdateStaff(double now)
        {
            if (!Definition.NeedsStaff) return;
            staffExpired.Clear();
            int present = 0;
            float efficiency = 0f;
            foreach (KeyValuePair<Object, (double time, float efficiency)> pair in staffWork)
            {
                // Zwolniony z przydziału (albo martwy) przestaje się liczyć od razu.
                bool stillAssigned = !(pair.Key is MarsColony.Crew.Astronaut astronaut) || (!astronaut.IsDead && astronaut.Workplace == this);
                if (pair.Key == null || !stillAssigned || now - pair.Value.time > StaffTimeoutSols)
                {
                    staffExpired.Add(pair.Key);
                    continue;
                }

                present++;
                efficiency += pair.Value.efficiency;
            }

            foreach (Object key in staffExpired) staffWork.Remove(key);
            bool wasStaffed = IsStaffed;
            StaffPresent = Mathf.Min(present, MaxWorkers);
            StaffEfficiency = efficiency / MaxWorkers;
            if (wasStaffed != IsStaffed || !staffIndicatorChecked)
            {
                staffIndicatorChecked = true;
                RefreshIndicator();
            }
        }

        /// <summary>Symulacja, do której należy moduł (zegar, mnożniki).</summary>
        public ModuleSimulation Simulation => simulation;

        private ShortageIndicator indicator;
        private StaffIndicator staffIndicator;
        private bool staffIndicatorChecked;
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
            // Ikonka „brak obsady” – tylko budynki, które potrzebują pracowników (szklarnia, warsztat...).
            if (definition.NeedsStaff) staffIndicator = StaffIndicator.Create(transform, indicatorMaterial, indicator.BaseHeight);
            ApplyLevelVisual();
        }

        public ModuleState GetState(SolClock clock)
        {
            if (IsBroken) return ModuleState.Broken;
            if (!HasInputs) return ModuleState.MissingInput;
            if (!HasCare) return ModuleState.NoCare;
            if (!IsStaffed) return ModuleState.NoStaff;
            if (!IsReady) return ModuleState.Growing;
            if (Definition.NeedsSunlight && clock.Daylight <= 0f) return ModuleState.NoSunlight;
            return ModuleState.Working;
        }

        /// <summary>
        /// Mnożnik produkcji teraz: 0 gdy stoi, jest zepsuty, nie ma opieki albo jeszcze rośnie;
        /// panele – według słońca, burzy i zapylenia; wiatrak – stale, w burzy mocniej.
        /// </summary>
        public float GetProductionMultiplier(SolClock clock)
        {
            if (!HasInputs || IsBroken || !HasCare || !IsStaffed || !IsReady) return 0f;
            float level = LevelData.Production * StaffProductionFactor * (IsBoosted ? Definition.BoostMultiplier : 1f);
            if (Definition.WindPowered)
            {
                // Wiatrak kręci się dzień i noc; w burzy piaskowej wieje mocno – produkcja kilka razy większa.
                bool storm = simulation != null && simulation.StormActive;
                return TerrainEfficiency * level * (storm ? Definition.StormPowerBoost : 1f);
            }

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
            if (Definition.NeedsStaff) care += $" · obsada {StaffPresent}/{MaxWorkers}, wydajność {Mathf.RoundToInt(StaffEfficiency * 100f)}%";
            string dust = Dust > 0f ? $" · zapylone (moc {Mathf.RoundToInt(DustEfficiency * 100f)}%)" : "";
            if (Definition.TerrainPreference != TerrainPreference.None) dust += $" · teren {Mathf.RoundToInt(TerrainEfficiency * 100f)}%";
            if (Definition.BoostProvider != null)
            {
                int percent = Mathf.RoundToInt((Definition.BoostMultiplier - 1f) * 100f);
                string provider = Definition.BoostProvider.DisplayName.ToLowerInvariant();
                dust += IsBoosted ? $" · {provider} +{percent}%" : $" · bez: {provider} (+{percent}%)";
            }
            if (Definition.MaxLevel > 1) dust += $" · poz. {Level}";
            if (IsUpgrading) dust += $" · ulepszanie {Mathf.FloorToInt(UpgradeProgress01 * 100f)}%";
            switch (GetState(clock))
            {
                case ModuleState.Broken:
                    return $"awaria – potrzebna naprawa ({RepairHoursLeft:0.#} h pracy)";
                case ModuleState.MissingInput:
                    if (IsDisconnected)
                        return string.IsNullOrEmpty(missingLinks) ? DisconnectedLabel(MissingResource) : $"niepodłączony – poprowadź {missingLinks}";
                    return MissingResource != null ? MissingResource.ShortageLabel : "stoi";
                case ModuleState.NoCare:
                    return "brak opieki – uprawa stoi";
                case ModuleState.NoStaff:
                    if (Definition.RobotOperated)
                        return "czeka na robota – wolny robot sam tu przyjedzie (zbuduj go w fabryce robotów)";
                    return StaffPresent > 0
                        ? $"za mało obsługi na miejscu ({StaffPresent}/{Definition.MinWorkers}) – stoi"
                        : $"brak obsługi – przydziel astronautę (min. {Definition.MinWorkers})";
                case ModuleState.Growing:
                    return $"rozruch – pierwsze plony za {MarsColony.UI.TextFormat.Sols(Mathf.Max(1, Mathf.CeilToInt(Definition.ProductionDelaySols - WorkedSols)))}{care}";
                case ModuleState.NoSunlight:
                    return "noc – brak słońca" + dust;
                default:
                    // Budynek bez produkcji, zużycia i obsługi (np. cmentarz) – po prostu stoi.
                    bool passive = Production.Count == 0 && Consumption.Count == 0
                                   && Definition.Storage.Count == 0 && !Definition.NeedsStaff;
                    return (passive ? "gotowy" : "pracuje") + care + dust;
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
            ApplyLevelVisual();
            if (simulation != null) simulation.OnLevelChanged(this);
        }

        /// <summary>Poziom ustawiony z zewnątrz (koniec ulepszenia, wczytanie zapisu).</summary>
        /// <summary>Zmiana przepisu (przepływ zasobów przelicza ModuleSimulation.SetRecipe).</summary>
        internal void SetRecipeIndex(int index) => RecipeIndex = Definition.Recipes.Count > 0 ? Mathf.Clamp(index, 0, Definition.Recipes.Count - 1) : 0;

        internal void SetLevel(int level)
        {
            Level = Mathf.Max(1, level);
            ApplyLevelVisual();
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

        /// <summary>Np. „kabel i rurę” – czego brakuje, żeby budynek był podłączony do bazy.</summary>
        private string missingLinks = "";

        internal void SetMissingLinks(string links) => missingLinks = links ?? "";

        internal void SetTerrainEfficiency(float efficiency) => TerrainEfficiency = Mathf.Max(0f, efficiency);

        internal void AdvanceTime(float deltaSols)
        {
            if (!IsOperational) return;

            // Opieka „zużywa się” tylko, gdy moduł pracuje (ma prąd i wodę).
            if (NeedsCareAtAll)
            {
                CareHours = Mathf.Max(0f, CareHours - Definition.CareHoursPerSol * deltaSols);
            }

            // Uprawa rośnie tylko, gdy ktoś się nią zajmuje.
            if (HasCare && IsStaffed) WorkedSols += deltaSols;
        }

        // ---------- Zapis gry ----------

        /// <summary>Stan do zapisu (poziom, uprawa, awaria, kurz, ulepszanie).</summary>
        public SaveSystem.ModuleSave CaptureState() => new SaveSystem.ModuleSave
        {
            level = Level,
            workedSols = WorkedSols,
            careHours = CareHours,
            repairLeft = RepairHoursLeft,
            repairTotal = repairHoursTotal,
            dust = Dust,
            cleanLeft = CleanHoursLeft,
            upgradeLeft = UpgradeHoursLeft,
            upgradeTotal = upgradeHoursTotal,
            recipe = RecipeIndex
        };

        /// <summary>Odtwarza stan z zapisu (poziom ustawia osobno ModuleSimulation.RestoreLevel).</summary>
        public void RestoreState(SaveSystem.ModuleSave state)
        {
            if (state == null) return;
            WorkedSols = state.workedSols;
            CareHours = Mathf.Clamp(state.careHours, 0f, CareCapacity);
            RepairHoursLeft = state.repairLeft;
            repairHoursTotal = Mathf.Max(state.repairTotal, state.repairLeft);
            Dust = Mathf.Clamp01(state.dust);
            CleanHoursLeft = state.cleanLeft;
            UpgradeHoursLeft = CanUpgradeFurther ? state.upgradeLeft : 0f;
            upgradeHoursTotal = Mathf.Max(state.upgradeTotal, UpgradeHoursLeft);
            RefreshIndicator();
        }

        private void OnDestroy()
        {
            // Znacznik braku nad modułem jest osobnym obiektem – sprzątamy go razem z modułem.
            if (indicator != null) Destroy(indicator.gameObject);
            if (staffIndicator != null) Destroy(staffIndicator.gameObject);
        }

        private void RefreshIndicator()
        {
            if (indicator == null) return;
            if (IsBroken) indicator.Show(true, BrokenColor);
            else indicator.Show(!HasInputs, MissingResource != null ? MissingResource.Color : Color.red);
            // Brak obsady pokazujemy, gdy to jedyny powód przestoju (inaczej romb braku/awarii ma pierwszeństwo).
            if (staffIndicator != null) staffIndicator.Show(!IsBroken && HasInputs && !IsStaffed);
        }
    }
}
