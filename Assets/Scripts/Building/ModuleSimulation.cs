using System.Collections.Generic;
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
    /// Co klatkę ustawia też mnożnik produkcji (panele według słońca, szklarnia przed plonami = 0).
    /// DefaultExecutionOrder(-95): po zegarze (-100), przed menedżerem zasobów (-90).
    /// </summary>
    [DefaultExecutionOrder(-95)]
    public class ModuleSimulation : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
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

        /// <summary>
        /// Ile słońca dociera do paneli (1 = normalnie, np. 0.1 w czasie burzy piaskowej).
        /// Ustawia to system zdarzeń.
        /// </summary>
        public float SolarFactor { get; set; } = 1f;

        /// <summary>Dodaje moduł do symulacji: rejestruje jego zasoby i od razu sprawdza zasilanie.</summary>
        public ModuleRuntime AddModule(GameObject moduleObject, ModuleDefinition definition, RectInt area)
        {
            var module = moduleObject.AddComponent<ModuleRuntime>();
            module.Init(definition, area, definition.RegisterFlow(resources), indicatorMaterial, this);
            modules.Add(module);
            Tick();
            return module;
        }

        private void Update()
        {
            float deltaSols = clock.DeltaSols;

            foreach (ModuleRuntime module in modules)
            {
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
                // Zepsuty moduł nic nie produkuje i nic nie zużywa.
                resources.SetFlowState(module.FlowId, module.IsOperational, module.GetProductionMultiplier(clock));
            }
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
                ResourceDefinition missing = null;
                foreach (ResourceAmount need in module.Definition.Consumption)
                {
                    if (need.Resource == null) continue;
                    pool.TryGetValue(need.Resource, out float available);
                    if (available < need.Amount * interval)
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
                    if (need.Resource != null) pool[need.Resource] -= need.Amount * interval;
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
