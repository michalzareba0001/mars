using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Mission;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Domes
{
    /// <summary>
    /// Kopuły (akt VII, Docs/Scenariusz.md): duży obszar pod szkłem z aresytu. Środek kopuły zostaje wolny – można w nim
    /// stawiać budynki (domy, głęboki odwiert) i chodzić po nim. Budynek z „Requires Dome” stoi tylko w środku kopuły.
    /// Budynki pod kopułą rzadziej psują się przy trzęsieniach, a mieszkańcy mają lepszy nastrój.
    /// Licznik: houses_in_dome. Sygnał: lake_found (głęboki odwiert pod kopułą trafił na jezioro z mikrobami).
    /// </summary>
    public class DomeManager : MonoBehaviour
    {
        [Tooltip("Głęboki odwiert: po tylu solach pracy trafia na podziemne jezioro")]
        [SerializeField, Min(0.1f)] private float lakeAfterSols = 2f;
        [Tooltip("Premia do morale dla wszystkich, dopóki stoi kopuła z domami (na sol)")]
        [SerializeField] private float domeMoralePerSol = 0.5f;

        public static DomeManager Instance { get; private set; }

        private ModuleSimulation modules;
        private BuildGrid grid;
        private StoryManager story;
        private readonly HashSet<ModuleRuntime> opened = new HashSet<ModuleRuntime>();

        private void Awake()
        {
            Instance = this;
            modules = FindAnyObjectByType<ModuleSimulation>();
            grid = FindAnyObjectByType<BuildGrid>();
            story = FindAnyObjectByType<StoryManager>();
        }

        private void OnEnable()
        {
            BuildingPlacer.PlacementRules.Add(DomeRule);
            ProgressCounters.Register("houses_in_dome", () => HousesInDomes);
            ProgressCounters.Register("domes", () => DomeCount);
            CrewManager.ExtraMoraleSources.Add(MoraleFor);
            ModuleSimulation.SuppliedByDome = IsSupplied;
        }

        /// <summary>Budynek w środku kopuły, która sama jest podłączona – prąd i woda płyną przez kopułę.</summary>
        private bool IsSupplied(ModuleRuntime module)
        {
            if (module == null || module.Definition.IsDome) return false;
            foreach (ModuleRuntime m in modules.Modules)
            {
                if (m == null || !m.Definition.IsDome || m.IsDisconnected) continue;
                RectInt inner = Interior(m);
                RectInt a = module.Area;
                if (a.xMin >= inner.xMin && a.yMin >= inner.yMin && a.xMax <= inner.xMax && a.yMax <= inner.yMax) return true;
            }

            return false;
        }

        private void OnDisable()
        {
            BuildingPlacer.PlacementRules.Remove(DomeRule);
            CrewManager.ExtraMoraleSources.Remove(MoraleFor);
            if (ModuleSimulation.SuppliedByDome == IsSupplied) ModuleSimulation.SuppliedByDome = null;
            if (Instance == this) Instance = null;
        }

        private float MoraleFor(Astronaut a) => HousesInDomes > 0 ? domeMoralePerSol : 0f;

        public int DomeCount
        {
            get
            {
                int n = 0;
                foreach (ModuleRuntime m in modules.Modules) if (m != null && m.Definition.IsDome) n++;
                return n;
            }
        }

        public int HousesInDomes
        {
            get
            {
                int n = 0;
                foreach (ModuleRuntime m in modules.Modules)
                    if (m != null && m.Definition.RequiresDome && m.QuartersCapacity > 0 && IsInsideDome(m.Area)) n++;
                return n;
            }
        }

        /// <summary>Środek kopuły (bez pierścienia ścian).</summary>
        private static RectInt Interior(ModuleRuntime dome) =>
            new RectInt(dome.Area.x + 1, dome.Area.y + 1, dome.Area.width - 2, dome.Area.height - 2);

        public bool IsInsideDome(RectInt area)
        {
            foreach (ModuleRuntime m in modules.Modules)
            {
                if (m == null || !m.Definition.IsDome) continue;
                RectInt inner = Interior(m);
                if (area.xMin >= inner.xMin && area.yMin >= inner.yMin && area.xMax <= inner.xMax && area.yMax <= inner.yMax) return true;
            }

            return false;
        }

        private string DomeRule(ModuleDefinition definition, RectInt area)
        {
            if (!definition.RequiresDome) return null;
            return IsInsideDome(area) ? null : "trzeba postawić pod kopułą (w całości w jej środku) – najpierw zbuduj kopułę";
        }

        private void Update()
        {
            foreach (ModuleRuntime m in modules.Modules)
            {
                if (m == null || !m.Definition.IsDome || opened.Contains(m)) continue;
                OpenInterior(m);
            }

            opened.RemoveWhere(m => m == null);
            WatchLake();
        }

        /// <summary>Zwalnia środek kopuły (pola zajęte przez samą kopułę) i zdejmuje przeszkodę nawigacji – można tam chodzić i budować.</summary>
        private void OpenInterior(ModuleRuntime dome)
        {
            opened.Add(dome);
            RectInt inner = Interior(dome);
            Object owner = grid.GetOccupant(new Vector2Int(dome.Area.x, dome.Area.y));
            foreach (Vector2Int cell in inner.allPositionsWithin)
            {
                if (grid.GetOccupant(cell) == owner) grid.Release(new RectInt(cell, Vector2Int.one));
            }

            foreach (NavMeshObstacle obstacle in dome.GetComponentsInChildren<NavMeshObstacle>()) Destroy(obstacle);
        }

        private void WatchLake()
        {
            if (story == null || story.HasSignal("lake_found")) return;
            foreach (ModuleRuntime m in modules.Modules)
            {
                if (m == null || !m.Definition.RequiresDome || m.Definition.QuartersCapacity > 0) continue;
                if (m.Definition.name != "DeepWell" || !m.IsOperational || m.WorkedSols < lakeAfterSols) continue;
                story.RaiseSignal("lake_found");
                MarsColony.Progress.ColonyProgram.Instance?.ChangeSupport(20f, "jezioro z życiem pod kopułą");
                MessageLog.Post("Odwiert pod kopułą trafił na podziemne jezioro! W wodzie są żywe mikroorganizmy.", 10f, true);
                return;
            }
        }

        /// <summary>Mnożnik szansy awarii przy trzęsieniu dla budynku (pod kopułą – o połowę mniej).</summary>
        public float QuakeFactor(ModuleRuntime module) => module != null && IsInsideDome(module.Area) ? 0.5f : 1f;
    }
}
