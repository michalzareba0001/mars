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
        NoCare
    }

    /// <summary>
    /// Stan działającego modułu (dodawany przez ModuleSimulation do rakiety i każdego zbudowanego modułu).
    /// Decyzję „pracuje / stoi” podejmuje ModuleSimulation, tu jest stan, opieka i znacznik nad modułem.
    /// </summary>
    public class ModuleRuntime : MonoBehaviour
    {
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

        public bool IsReady => WorkedSols >= Definition.ProductionDelaySols;
        public bool NeedsCareAtAll => Definition.CareHoursPerSol > 0f;
        /// <summary>Maksymalny zapas opieki = opieka na cały sol.</summary>
        public float CareCapacity => Definition.CareHoursPerSol;
        /// <summary>Czy ma opiekę (albo jej nie potrzebuje).</summary>
        public bool HasCare => !NeedsCareAtAll || CareHours > 0f;
        /// <summary>Czy warto, żeby ktoś się teraz modułem zajął (zapas opieki poniżej połowy).</summary>
        public bool WantsCare => NeedsCareAtAll && CareHours < CareCapacity * 0.5f;
        public bool IsCareFull => !NeedsCareAtAll || CareHours >= CareCapacity * 0.98f;

        private ShortageIndicator indicator;

        public void Init(ModuleDefinition definition, RectInt area, int flowId, Material indicatorMaterial)
        {
            Definition = definition;
            Area = area;
            FlowId = flowId;
            CareHours = CareCapacity; // świeżo zbudowany moduł ma zapas opieki na sol
            indicator = ShortageIndicator.Create(transform, indicatorMaterial);
        }

        public ModuleState GetState(SolClock clock)
        {
            if (!HasInputs) return ModuleState.MissingInput;
            if (!HasCare) return ModuleState.NoCare;
            if (!IsReady) return ModuleState.Growing;
            if (Definition.NeedsSunlight && clock.Daylight <= 0f) return ModuleState.NoSunlight;
            return ModuleState.Working;
        }

        /// <summary>Mnożnik produkcji teraz: 0 gdy stoi, nie ma opieki albo jeszcze rośnie; panele – według słońca.</summary>
        public float GetProductionMultiplier(SolClock clock)
        {
            if (!HasInputs || !HasCare || !IsReady) return 0f;
            return Definition.NeedsSunlight ? clock.SolarMultiplier : 1f;
        }

        /// <summary>Opis stanu dla gracza, np. „brak prądu” albo „uprawa rośnie (12/30 soli)”.</summary>
        public string GetStatusText(SolClock clock)
        {
            string care = NeedsCareAtAll ? $" · opieka {Mathf.RoundToInt(CareHours / CareCapacity * 100f)}%" : "";
            switch (GetState(clock))
            {
                case ModuleState.MissingInput:
                    return MissingResource != null ? MissingResource.ShortageLabel : "stoi";
                case ModuleState.NoCare:
                    return "brak opieki – uprawa stoi";
                case ModuleState.Growing:
                    return $"uprawa rośnie ({Mathf.FloorToInt(WorkedSols)}/{Mathf.CeilToInt(Definition.ProductionDelaySols)} soli){care}";
                case ModuleState.NoSunlight:
                    return "noc – brak słońca";
                default:
                    return "pracuje" + care;
            }
        }

        /// <summary>Praca astronauty przy module (np. uprawa). Godziny pracy już z bonusami.</summary>
        public void AddCare(float hours)
        {
            if (!NeedsCareAtAll) return;
            CareHours = Mathf.Min(CareCapacity, CareHours + hours);
        }

        // ---------- Wywoływane przez ModuleSimulation ----------

        internal void SetInputs(bool hasInputs, ResourceDefinition missing)
        {
            HasInputs = hasInputs;
            MissingResource = hasInputs ? null : missing;
            indicator.Show(!hasInputs, missing != null ? missing.Color : Color.red);
        }

        internal void AdvanceTime(float deltaSols)
        {
            if (!HasInputs) return;

            // Opieka „zużywa się” tylko, gdy moduł pracuje (ma prąd i wodę).
            if (NeedsCareAtAll)
            {
                CareHours = Mathf.Max(0f, CareHours - Definition.CareHoursPerSol * deltaSols);
            }

            if (HasCare) WorkedSols += deltaSols;
        }
    }
}
