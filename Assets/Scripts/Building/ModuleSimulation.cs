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
        private float sinceLastTick;

        public IReadOnlyList<ModuleRuntime> Modules => modules;
        public SolClock Clock => clock;
        /// <summary>Ilu mieszkańców ma baza (żywi astronauci) – ustawia CrewManager; odblokowuje np. hodowlę ryb.</summary>
        public int Population { get; set; }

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
            // Nowy segment bazy od razu ma poziom bazy (np. sypialnia od razu z piętrami).
            if (module.FollowsBaseLevel && BaseLevel > 1)
            {
                module.SetLevel(BaseLevel);
                resources.RemoveFlow(module.FlowId);
                module.SetFlowId(definition.RegisterFlow(resources, module.Level));
            }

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

        /// <summary>Rakieta – centrum bazy (jej poziom to poziom bazy).</summary>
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

        /// <summary>Poziom bazy: wspólny dla wszystkich segmentów połączonych z bazą.</summary>
        public int BaseLevel => RocketModule != null ? RocketModule.Level : 1;

        /// <summary>Moduł wszedł na wyższy poziom: magazyn (np. bateria) rośnie – rejestrujemy przepływ od nowa.</summary>
        internal void OnLevelChanged(ModuleRuntime module)
        {
            resources.RemoveFlow(module.FlowId);
            module.SetFlowId(module.Definition.RegisterFlow(resources, module.Level));

            if (module.IsRocket)
            {
                // Poziom bazy: wszystkie segmenty połączone z bazą idą w górę razem z rakietą.
                int beds = 0, bedrooms = 0;
                foreach (ModuleRuntime segment in modules)
                {
                    if (segment == null || !segment.FollowsBaseLevel) continue;
                    segment.SetLevel(module.Level);
                    resources.RemoveFlow(segment.FlowId);
                    segment.SetFlowId(segment.Definition.RegisterFlow(resources, segment.Level));
                    if (segment.Definition.BedsPerFloor > 0)
                    {
                        bedrooms++;
                        beds += segment.QuartersCapacity;
                    }
                }

                Tick();
                string towers = bedrooms > 0 ? $" Sypialnie rosną: {module.Level} pięter, razem {beds} miejsc." : "";
                MarsColony.UI.MessageLog.Post($"Baza: poziom {module.Level}.{towers}", 7f);
                return;
            }

            Tick();
            MarsColony.UI.MessageLog.Post($"{module.Definition.DisplayName}: ulepszono do poziomu {module.Level}.", 5f);
        }

        /// <summary>
        /// Wczytanie zapisu: ustawia poziom bez komunikatów. Poziom rakiety (= bazy) przechodzi na segmenty,
        /// a nowe segmenty dostaną go same w AddModule.
        /// </summary>
        public void RestoreLevel(ModuleRuntime module, int level)
        {
            if (module == null || level <= 1 || module.Level == level) return;
            module.SetLevel(level);
            resources.RemoveFlow(module.FlowId);
            module.SetFlowId(module.Definition.RegisterFlow(resources, module.Level));
            if (!module.IsRocket) return;

            foreach (ModuleRuntime segment in modules)
            {
                if (segment == null || !segment.FollowsBaseLevel) continue;
                segment.SetLevel(module.Level);
                resources.RemoveFlow(segment.FlowId);
                segment.SetFlowId(segment.Definition.RegisterFlow(resources, segment.Level));
            }
        }

        // ---------- Efekty specjalne ----------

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

            missing = string.Join(", ", parts);
            return parts.Count == 0;
        }

        /// <summary>Przelicza od razu, kto ma zasilanie (np. po położeniu kabla).</summary>
        public void Recalculate() => Tick();

        /// <summary>
        /// Zasób, którego moduł nie może wymienić z bazą, bo brakuje połączenia (null = wszystko podłączone).
        /// </summary>
        private ResourceDefinition FindDisconnected(ModuleRuntime module)
        {
            if (networks == null || module.IsBaseSegment) return null;
            ModuleDefinition def = module.Definition;
            if (def.OverrideConnections)
            {
                foreach (TransportType type in def.RequiredConnections)
                {
                    if (type == TransportType.None || networks.IsConnectedToBase(module.gameObject, type)) continue;
                    return ResourceFor(def, type);
                }

                return null;
            }

            ResourceDefinition missing = FindDisconnected(module, def.Consumption);
            if (missing == null) missing = FindDisconnected(module, def.Production);
            if (missing == null) missing = FindDisconnected(module, def.Storage);
            return missing;
        }

        /// <summary>Wszystkie brakujące połączenia, np. „kabel i rurę” (do komunikatu dla gracza).</summary>
        private string DescribeMissingLinks(ModuleRuntime module)
        {
            var parts = new List<string>();
            foreach (TransportType type in new[] { TransportType.Cable, TransportType.Pipe, TransportType.Rail })
            {
                if (!module.Definition.UsesTransport(type) || networks.IsConnectedToBase(module.gameObject, type)) continue;
                parts.Add(type switch { TransportType.Cable => "kabel", TransportType.Pipe => "rurę", _ => "tory" });
            }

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
                if (!networks.IsConnectedToBase(module.gameObject, a.Resource.Transport)) return a.Resource;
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

            // 1. Moduły bez zużycia pracują zawsze.
            sorted.Clear();
            foreach (ModuleRuntime module in modules)
            {
                if (module.IsBroken) continue; // zepsuty – nie bierze udziału w rozdziale

                ResourceDefinition cut = FindDisconnected(module);
                if (cut != null)
                {
                    module.SetInputs(false, cut, true);
                    module.SetMissingLinks(DescribeMissingLinks(module));
                    continue;
                }

                if (module.Definition.Consumption.Count == 0)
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
                    continue;
                }

                float scale = module.StaffConsumptionFactor;
                ResourceDefinition missing = null;
                foreach (ResourceAmount need in module.Definition.Consumption)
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
                    continue;
                }

                foreach (ResourceAmount need in module.Definition.Consumption)
                {
                    if (need.Resource != null) pool[need.Resource] -= need.Amount * interval * scale;
                }

                module.SetInputs(true, null);
                AddProduction(module, interval);
            }
        }

        private void AddProduction(ModuleRuntime module, float interval)
        {
            float multiplier = module.GetProductionMultiplier(clock);
            foreach (ResourceAmount output in module.Definition.Production)
            {
                if (output.Resource == null) continue;
                pool.TryGetValue(output.Resource, out float current);
                pool[output.Resource] = current + output.Amount * multiplier * interval;
            }
        }
    }
}
