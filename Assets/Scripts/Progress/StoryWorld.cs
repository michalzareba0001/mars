using System;
using MarsColony.Building;
using MarsColony.Mission;
using MarsColony.SaveSystem;
using UnityEngine;

namespace MarsColony.Progress
{
    /// <summary>
    /// Skutki fabuły widoczne na mapie. Decyzja D1 (wrak ARES-2): wybór B – rufa zostaje jako pomnik
    /// (mniej materiałów z rozbiórki, a po rozbiórce reszty w miejscu wraku stoi pomnik; stała premia morale liczy ColonyProgram).
    /// </summary>
    public class StoryWorld : MonoBehaviour, ISaveExtension
    {
        [Tooltip("Model pomnika ARES-2 (rufa statku z tablicą)")]
        [SerializeField] private GameObject memorialPrefab;
        [Tooltip("Ile materiałów z wraku zostaje przy decyzji „pomnik” (0.6 = 60%)")]
        [SerializeField, Range(0.1f, 1f)] private float memorialSalvageFactor = 0.6f;

        public string SaveKey => "storyWorld";

        private BuildGrid grid;
        private Salvageable wreck;
        private bool memorialPending;
        private bool memorialBuilt;
        private Vector3 memorialPosition;
        private GameObject memorial;

        private void Awake() => grid = FindAnyObjectByType<BuildGrid>();

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            DecisionHooks.Register("D1", OnDecisionD1);
        }

        private void OnDisable() => SaveExtensions.Unregister(this);

        private void OnDecisionD1(int option, ColonyProgram program)
        {
            if (option != 1) return;
            foreach (Salvageable item in Salvageable.Active)
            {
                if (!item.IsWreck) continue;
                wreck = item;
                item.ScaleRemaining(memorialSalvageFactor);
                memorialPosition = item.Center;
                memorialPending = true;
                break;
            }
        }

        private void Update()
        {
            // Pomnik staje, gdy reszta wraku zostanie rozebrana (pola się zwolnią).
            if (!memorialPending || memorialBuilt) return;
            if (wreck != null) return;
            SpawnMemorial();
        }

        private void SpawnMemorial()
        {
            memorialPending = false;
            memorialBuilt = true;
            if (memorialPrefab == null || grid == null) return;
            Vector2Int cell = grid.WorldToCell(memorialPosition);
            var area = new RectInt(cell.x - 1, cell.y - 1, 3, 3);
            Vector3 position = grid.AreaCenter(area);
            memorial = Instantiate(memorialPrefab, position, Quaternion.Euler(0f, 25f, 0f), transform);
            memorial.name = "Pomnik ARES-2";
            if (grid.CanPlace(area, 99f))
            {
                grid.Occupy(area, memorial.transform);
                NavObstacle.AddFor(memorial, grid, area);
            }
        }

        [Serializable]
        private class State
        {
            public bool pending, built;
            public Vector3 position;
        }

        public string Capture(Func<ModuleRuntime, int> idOf) =>
            JsonUtility.ToJson(new State { pending = memorialPending, built = memorialBuilt, position = memorialPosition });

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            memorialPosition = s.position;
            memorialPending = s.pending;
            memorialBuilt = false;
            if (memorial != null) Destroy(memorial);
            if (s.built) SpawnMemorial();
            else if (memorialPending)
            {
                // Wrak jeszcze stoi? Znajdź go (zapis odtwarza wraki przed rozszerzeniami).
                foreach (Salvageable item in Salvageable.Active) if (item.IsWreck) wreck = item;
            }
        }
    }
}
