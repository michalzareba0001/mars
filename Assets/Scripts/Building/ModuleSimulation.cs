using System.Collections.Generic;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Prosta sieć energii (i innych zasobów, np. wody) dla wszystkich modułów.
    ///
    /// Co „godzinę” gry rozdziela zasoby:
    ///  1. moduły, które niczego nie zużywają (panele, bateria), pracują zawsze – ich produkcję doliczamy do puli;
    ///  2. pozostałe moduły po kolei według priorytetu: jeśli w puli starczy wszystkiego, czego potrzebują
    ///     na tę godzinę, pracują (zabierają swoje zużycie z puli i dokładają swoją produkcję),
    ///     a jeśli nie – STOJĄ: nic nie zużywają i nic nie produkują.
    /// Pula = obecny zapas zasobu + to, co wyprodukują w tej godzinie moduły już włączone.
    /// Dlatego woda z ekstraktora może w tej samej godzinie zasilić generator tlenu.
    ///
    /// Budynek na zewnątrz bazy musi być do niej podłączony (kabel – energia, rura – woda, tory – ruda).
    /// Niepodłączony stoi, a bateria bez kabla nie daje magazynu. Segmenty bazy są połączone w środku.
    ///
    /// Co klatkę ustawia też mnożnik produkcji (panele według słońca, szklarnia przed plonami = 0).
    /// DefaultExecutionOrder(-95): po zegarze (-100), przed menedżerem zasobów (-90).
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public class ModuleSimulation : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [Tooltip("Kable, rury i tory – kto jest podłączony do bazy")]
        [SerializeField] private NetworkManager networks;
        [Tooltip("Siatka budowy – wydajność modułu zależy od terenu")]
        [SerializeField] private BuildGrid grid;
        [Tooltip("Materiał znacznika braku nad modułem (półprzezroczysty, kolor ustawiany z kodu)")]
        [SerializeField] private Material indicatorMaterial;
        [Tooltip("Co ile soli przeliczać, które moduły mają zasilanie (1/24 = co marsjańską godzinę)")]
        [SerializeField, Min(0.001f)] private float tickIntervalSols = 1f / 24f;

        private readonly List<ModuleRuntime> modules = new List<ModuleRuntime>();
        private readonly List<ModuleRuntime> sorted = new List<ModuleRuntime>();
        private readonly Dictionary<ResourceDefinition, float> pool = new Dictionary<ResourceDefinition, float>();
        /// <summary>Ile budynków danego typu może jeszcze wzmocnić działający wzmacniacz (np. kompostowniki → szklarnie).</summary>
        private readonly Dictionary<ModuleDefinition, int> boostSlots = new Dictionary<ModuleDefinition, int>();
        private float sinceLastTick;

        public IReadOnlyList<ModuleRuntime> Modules => modules;
        public SolClock Clock => clock;
        /// <summary>Ilu mieszkańców ma baza (żywi astronauci) – ustawia CrewManager; odblokowuje np. hodowlę ryb.</summary>
        public int Population { get; set; }
        /// <summary>Ile dzieci urodziło się w kolonii od początku gry (szkoła odblokowuje się od pierwszego).</summary>
        public int ChildrenBorn { get; set; }

        /// <summary>
        /// Ile słońca dociera do paneli (1 = normalnie, np. 0.1 w czasie burzy piaskowej).
        /// Ustawia to system zdarzeń.
        /// </summary>
        public float SolarFactor { get; set; } = 1f;

        /// <summary>Czy trwa burza piaskowa albo cyklon (ustawia system zdarzeń) – turbiny wiatrowe dają wtedy więcej prądu.</summary>
        public bool StormActive { get; set; }

        /// <summary>Dodaje moduł do symulacji: rejestruje jego zasoby i od razu sprawdza zasilanie.</summary>
        public ModuleRuntime AddModule(GameObject moduleObject, ModuleDefinition definition, RectInt area)
        {
            var module = moduleObject.AddComponent<ModuleRuntime>();
            module.Init(definition, area, definition.RegisterFlow(resources), indicatorMaterial, this);
            if (grid != null) module.SetTerrainEfficiency(grid.GetTerrainEfficiency(area, definition.TerrainPreference));
            modules.Add(module);
            Tick();
            return module;
        }

        /// <summary>
        /// Wyłącza moduł na stałe (rozbiórka): znika z rozdziału zasobów, jego produkcja, zużycie
        /// i magazyn przestają się liczyć. Komponent ModuleRuntime jest niszczony.
        /// </summary>
        public void RemoveModule(ModuleRuntime module)
        {
            if (module == null || !modules.Remove(module)) return;
            resources.RemoveFlow(module.FlowId);
            Destroy(module);
            Tick();
        }

        private void Update()
        {
            float deltaSols = clock.DeltaSols;

            double now = clock.TotalSols;
            foreach (ModuleRuntime module in modules)
            {
                module.UpdateStaff(now);
                module.AdvanceTime(deltaSols);
            }

            sinceLastTick += deltaSols;
            if (sinceLastTick >= tickIntervalSols)
            {
                sinceLastTick = 0f;
                Tick();
            }

            foreach (ModuleRuntime module in modules)
            {
                // Zepsuty moduł (albo bez obsady) nic nie produkuje i nic nie zużywa.
                resources.SetFlowState(module.FlowId, module.IsOperational && module.IsStaffed,
                    module.GetProductionMultiplier(clock), module.StaffConsumptionFactor);
            }
        }

        /// <summary>Rakieta – centrum bazy.</summary>
        public ModuleRuntime RocketModule
        {
            get
            {
                foreach (ModuleRuntime module in modules)
                {
                    if (module != null && module.IsRocket) return module;
                }

                return null;
            }
        }

        /// <summary>Moduł wszedł na wyższy poziom: magazyn (np. bateria) rośnie – rejestrujemy przepływ od nowa.</summary>
        internal void OnLevelChanged(ModuleRuntime module)
        {
            resources.RemoveFlow(module.FlowId);
            module.SetFlowId(module.Definition.RegisterFlow(resources, module.Level, module.RecipeIndex));
            Tick();
            string towers = module.Definition.BedsPerFloor > 0
                ? $" {module.Floors} pięter, {module.QuartersCapacity} miejsc do spania."
                : module.PatientBeds > 0 ? $" Łóżka dla chorych: {module.PatientBeds}." : "";
            MarsColony.UI.MessageLog.Post($"{module.Definition.DisplayName}: ulepszono do poziomu {module.Level}.{towers}", 5f);
        }

        /// <summary>Gracz wybrał inny przepis (budynek z kilkoma przepisami).</summary>
        public void SetRecipe(ModuleRuntime module, int index, bool announce = true)
        {
            if (module == null || module.Definition.Recipes.Count == 0) return;
            int before = module.RecipeIndex;
            module.SetRecipeIndex(index);
            if (module.RecipeIndex == before) return;
            resources.RemoveFlow(module.FlowId);
            module.SetFlowId(module.Definition.RegisterFlow(resources, module.Level, module.RecipeIndex));
            Tick();
            if (announce) MarsColony.UI.MessageLog.Post($"{module.Definition.DisplayName}: teraz produkuje – {module.Recipe.name}.", 4f);
        }

        /// <summary>Wczytanie zapisu: ustawia poziom bez komunikatów (najwyżej do maksymalnego poziomu budynku).</summary>
        public void RestoreLevel(ModuleRuntime module, int level)
        {
            if (module == null) return;
            level = Mathf.Clamp(level, 1, module.Definition.MaxLevel);
            if (module.Level == level) return;
            module.SetLevel(level);
            resources.RemoveFlow(module.FlowId);
            module.SetFlowId(module.Definition.RegisterFlow(resources, module.Level, module.RecipeIndex));
        }

        // ---------- Efekty specjalne ----------

        /// <summary>Ile godzin przed burzą działająca stacja meteo ogłasza alarm (0 = brak stacji).</summary>
        public float GetStormAlarmHours()
        {
            float hours = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.IsOperational) hours = Mathf.Max(hours, module.StormAlarmHours);
            }

            return hours;
        }

        /// <summary>O ile soli wcześniej gracz dostaje prognozę burzy (największa premia z działających stacji meteo).</summary>
        public float GetStormWarningBonus()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.IsOperational) bonus = Mathf.Max(bonus, module.StormWarningBonusSols);
            }

            return bonus;
        }

        /// <summary>O ile soli krótsza jest burza (największa premia z działających stacji meteo).</summary>
        public float GetStormShortenBonus()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.IsOperational) bonus = Mathf.Max(bonus, module.StormShortenSols);
            }

            return bonus;
        }

        /// <summary>Premia do morale wszystkich mieszkańców (na sol) z działających budynków socjalnych.</summary>
        public float GetMoraleAura()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module == null || module.Definition.MoraleAuraPerSol == 0f || !module.IsOperational || !module.IsStaffed) continue;
                bonus += module.MoraleAuraPerSol;
            }

            return bonus;
        }

        /// <summary>
        /// Premia do tempa odpoczynku (suma z działających budynków socjalnych: 0.3 = sen o 30% szybciej).
        /// Im więcej i im lepsze budynki socjalne, tym szybciej znika zmęczenie.
        /// </summary>
        public float GetRestBonus()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module == null || module.Definition.RestBonus <= 0f || !module.IsOperational || !module.IsStaffed) continue;
                bonus += module.RestBonus;
            }

            return bonus;
        }

        /// <summary>Premia do tempa dorastania dzieci (szkoła).</summary>
        public float GetChildGrowthBonus()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.IsOperational) bonus = Mathf.Max(bonus, module.ChildGrowthBonus);
            }

            return bonus;
        }

        /// <summary>Premia do leczenia załogi z budynków medycznych (suma: premia × wydajność obsady).</summary>
        public float GetHealingBonus()
        {
            float bonus = 0f;
            foreach (ModuleRuntime module in modules)
            {
                if (module == null || module.Definition.HealingBonus <= 0f || !module.IsOperational || !module.IsStaffed) continue;
                bonus += module.HealingBonus * (module.Definition.NeedsStaff ? Mathf.Min(1.5f, module.StaffEfficiency) : 1f);
            }

            return bonus;
        }

        // ---------- Odblokowywanie budynków ----------

        /// <summary>Czy stoi (zbudowany, nie w rozbiórce) moduł tego typu na co najmniej podanym poziomie.</summary>
        public bool HasBuilt(ModuleDefinition definition, int minLevel = 1)
        {
            if (definition == null) return true;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.Definition == definition && module.Level >= minLevel) return true;
            }

            return false;
        }

        /// <summary>Ile budynków tego typu stoi albo jest w budowie.</summary>
        public int CountOf(ModuleDefinition definition)
        {
            int count = 0;
            foreach (ModuleRuntime module in modules)
            {
                if (module != null && module.Definition == definition) count++;
            }

            foreach (ConstructionSite site in ConstructionSite.Active)
            {
                if (site != null && site.Definition == definition) count++;
            }

            return count;
        }

        /// <summary>Czy można postawić jeszcze jeden taki budynek (limit sztuk, np. jedna kuchnia).</summary>
        public bool CanBuildMore(ModuleDefinition definition, out string reason)
        {
            reason = "";
            if (definition == null || definition.MaxCount <= 0 || CountOf(definition) < definition.MaxCount) return true;
            reason = definition.MaxCount == 1 ? "już stoi (można mieć tylko jeden)" : $"limit {definition.MaxCount} szt.";
            return false;
        }

        /// <summary>
        /// Czy wszystkie wymagane budynki już stoją. missing = czego brakuje, np. „Sypialnia, Warsztat poz. 2”.
        /// </summary>
        public bool MeetsRequirements(ModuleDefinition definition, out string missing)
        {
            missing = "";
            if (definition == null) return false;
            var parts = new List<string>();
            foreach (ModuleRequirement requirement in definition.Requirements)
            {
                if (requirement.module == null || HasBuilt(requirement.module, requirement.MinLevel)) continue;
                parts.Add(requirement.MinLevel > 1
                    ? $"{requirement.module.DisplayName} poz. {requirement.MinLevel}"
                    : requirement.module.DisplayName);
            }

            if (definition.MinPopulation > 0 && Population < definition.MinPopulation)
                parts.Add($"{definition.MinPopulation} mieszkańców (teraz {Population})");
            if (definition.RequiresChild && ChildrenBorn <= 0)
                parts.Add("narodziny pierwszego dziecka");

            missing = string.Join(", ", parts);
            return parts.Count == 0;
        }

        /// <summary>Przelicza od razu, kto ma zasilanie (np. po położeniu kabla).</summary>
        public void Recalculate() => Tick();

        /// <summary>
        /// Zasób, którego moduł nie może wymienić z bazą, bo brakuje połączenia (null = wszystko podłączone).
        /// </summary>
        /// <summary>
        /// Budynek zasilany przez kopułę (stoi w środku podłączonej kopuły) – nie potrzebuje własnych kabli i rur.
        /// Ustawia to DomeManager (akt VII).
        /// </summary>
        public static System.Func<ModuleRuntime, bool> SuppliedByDome;

        private ResourceDefinition FindDisconnected(ModuleRuntime module)
        {
            if (networks == null || module.IsBaseSegment) return null;
            if (SuppliedByDome != null && SuppliedByDome(module)) return null;
            ModuleDefinition def = module.Definition;
            if (def.OverrideConnections)
            {
                foreach (TransportType type in def.RequiredConnections)
                {
                    if (type == TransportType.None || IsLinked(module, type)) continue;
                    return ResourceFor(def, type);
                }

                return null;
            }

            ResourceDefinition missing = FindDisconnected(module, module.Consumption);
            if (missing == null) missing = FindDisconnected(module, module.Production);
            if (missing == null) missing = FindDisconnected(module, def.Storage);
            // Wyższy poziom może wymagać rury (np. lądowisko poz. 2).
            if (missing == null && NeedsPipeForLevel(module) && !IsLinked(module, TransportType.Pipe))
                missing = ResourceFor(def, TransportType.Pipe);
            return missing;
        }

        /// <summary>
        /// Czy moduł ma połączenie danego rodzaju. Tory budynku z „partnerami” (kopalnia → warsztat)
        /// muszą prowadzić do gotowego partnera; wszystko inne – do bazy.
        /// </summary>
        private bool IsLinked(ModuleRuntime module, TransportType type)
        {
            if (type == TransportType.Cable || type == TransportType.Pipe)
                return networks.IsConnectedToBase(module.gameObject, type) || HasLocalNetwork(module, type);
            IReadOnlyList<ModuleDefinition> partners = module.Definition.RailPartners;
            if (type != TransportType.Rail || partners.Count == 0) return networks.IsConnectedToBase(module.gameObject, type);
            return networks.IsConnectedTo(module.gameObject, type, other =>
            {
                var target = other.GetComponent<ModuleRuntime>();
                if (target == null) return false;
                foreach (ModuleDefinition partner in partners)
                {
                    if (partner == target.Definition) return true;
                }

                return false;
            });
        }

        private readonly List<GameObject> localNetwork = new List<GameObject>();

        /// <summary>
        /// Lokalna sieć kabli albo rur z dala od bazy (np. posterunek w górach): wystarczy, że w tej samej sieci jest
        /// źródło (panele, studnia) i odbiorca (wiertnia) danego zasobu. Samotny panel bez kabla się nie liczy.
        /// </summary>
        private bool HasLocalNetwork(ModuleRuntime module, TransportType type)
        {
            networks.CollectNetwork(module.gameObject, type, localNetwork);
            bool source = false, user = false;
            foreach (GameObject go in localNetwork)
            {
                var other = go.GetComponent<ModuleRuntime>();
                if (other == null) continue;
                if (Carries(other.Production, type)) source = true;
                if (Carries(other.Consumption, type)) user = true;
                if (source && user) return true;
            }

            return false;
        }

        private static bool Carries(IReadOnlyList<ResourceAmount> items, TransportType type)
        {
            foreach (ResourceAmount a in items)
                if (a.Resource != null && a.Resource.Transport == type && a.Amount > 0f) return true;
            return false;
        }

        /// <summary>Czy obecny poziom modułu wymaga rury do bazy (ModuleLevel.needsPipe).</summary>
        private static bool NeedsPipeForLevel(ModuleRuntime module) => module.Level > 1 && module.LevelData.needsPipe;

        /// <summary>Brakujące połączenia z celem, np. „kabel do bazy i tory do: Warsztat” (do komunikatu dla gracza).</summary>
        private string DescribeMissingLinks(ModuleRuntime module)
        {
            var parts = new List<string>();
            var toBase = new List<string>();
            foreach (TransportType type in new[] { TransportType.Cable, TransportType.Pipe, TransportType.Rail })
            {
                bool needed = module.Definition.UsesTransport(type) || (type == TransportType.Pipe && NeedsPipeForLevel(module));
                if (!needed || IsLinked(module, type)) continue;
                string what = type switch { TransportType.Cable => "kabel", TransportType.Pipe => "rurę", _ => "tory" };
                IReadOnlyList<ModuleDefinition> partners = module.Definition.RailPartners;
                if (type == TransportType.Rail && partners.Count > 0)
                {
                    var names = new List<string>();
                    foreach (ModuleDefinition partner in partners) if (partner != null) names.Add(partner.DisplayName);
                    parts.Add($"tory do: {string.Join(" / ", names)}");
                }
                else toBase.Add(what);
            }

            if (toBase.Count > 0) parts.Insert(0, string.Join(" i ", toBase) + " do bazy (albo do własnych paneli / źródła wody obok)");
            return string.Join(" i ", parts);
        }

        /// <summary>Zasób danego rodzaju połączenia (do opisu „poprowadź kabel/rurę”) – z modułu albo dowolny.</summary>
        private ResourceDefinition ResourceFor(ModuleDefinition def, TransportType type)
        {
            foreach (IReadOnlyList<ResourceAmount> list in new[] { def.Consumption, def.Production, def.Storage })
                foreach (ResourceAmount a in list)
                    if (a.Resource != null && a.Resource.Transport == type) return a.Resource;
            foreach (ResourceDefinition r in resources.Resources)
                if (r != null && r.Transport == type) return r;
            return null;
        }

        private ResourceDefinition FindDisconnected(ModuleRuntime module, IReadOnlyList<ResourceAmount> items)
        {
            foreach (ResourceAmount a in items)
            {
                if (a.Resource == null || a.Resource.Transport == TransportType.None) continue;
                if (!IsLinked(module, a.Resource.Transport)) return a.Resource;
            }

            return null;
        }

        /// <summary>Rozdział zasobów na najbliższą „godzinę”.</summary>
        private void Tick()
        {
            float interval = tickIntervalSols;

            pool.Clear();
            foreach (ResourceDefinition resource in resources.Resources)
            {
                pool[resource] = resources.GetAmount(resource);
            }

            // Wzmocnienia: każdy działający budynek-wzmacniacz (np. kompostownik) obsługuje jeden budynek (szklarnię).
            boostSlots.Clear();
            foreach (ModuleRuntime module in modules)
            {
                if (!module.IsOperational) continue;
                boostSlots.TryGetValue(module.Definition, out int count);
                boostSlots[module.Definition] = count + 1;
            }

            // 1. Moduły bez zużycia pracują zawsze.
            sorted.Clear();
            foreach (ModuleRuntime module in modules)
            {
                if (module.IsBroken) continue; // zepsuty – nie bierze udziału w rozdziale

                ResourceDefinition cut = FindDisconnected(module);
                if (cut != null)
                {
                    module.SetInputs(false, cut, true);
                    module.SetBoosted(false);
                    module.SetMissingLinks(DescribeMissingLinks(module));
                    continue;
                }

                if (module.Consumption.Count == 0)
                {
                    module.SetInputs(true, null);
                    AddProduction(module, interval);
                }
                else
                {
                    sorted.Add(module);
                }
            }

            // 2. Reszta według priorytetu (wyższy pierwszy).
            sorted.Sort((a, b) => b.Definition.Priority.CompareTo(a.Definition.Priority));
            foreach (ModuleRuntime module in sorted)
            {
                // Bez obsady budynek stoi, ale „ma zasilanie” – gracz widzi „brak obsługi”, nie „brak prądu”.
                if (!module.IsStaffed)
                {
                    module.SetInputs(true, null);
                    module.SetBoosted(false);
                    continue;
                }

                float scale = module.StaffConsumptionFactor;
                ResourceDefinition missing = null;
                foreach (ResourceAmount need in module.Consumption)
                {
                    if (need.Resource == null) continue;
                    pool.TryGetValue(need.Resource, out float available);
                    if (available < need.Amount * interval * scale)
                    {
                        missing = need.Resource;
                        break;
                    }
                }

                if (missing != null)
                {
                    module.SetInputs(false, missing);
                    module.SetBoosted(false);
                    continue;
                }

                foreach (ResourceAmount need in module.Consumption)
                {
                    if (need.Resource != null) pool[need.Resource] -= need.Amount * interval * scale;
                }

                module.SetInputs(true, null);
                AddProduction(module, interval);
            }
        }

        private void AddProduction(ModuleRuntime module, float interval)
        {
            // Wzmocnienie (np. kompostownik przy szklarni): bierze jedno wolne „miejsce” od działającego wzmacniacza.
            ModuleDefinition provider = module.Definition.BoostProvider;
            if (provider != null)
            {
                boostSlots.TryGetValue(provider, out int free);
                bool boosted = free > 0;
                if (boosted) boostSlots[provider] = free - 1;
                module.SetBoosted(boosted);
            }

            float multiplier = module.GetProductionMultiplier(clock);
            foreach (ResourceAmount output in module.Production)
            {
                if (output.Resource == null) continue;
                pool.TryGetValue(output.Resource, out float current);
                pool[output.Resource] = current + output.Amount * multiplier * interval;
            }
        }
    }
}
