using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Rakieta – centrum bazy i jej pierwszy segment. Zajmuje kwadrat pól i ma 4 złącza
    /// (po jednym na środku boku), do których podpina się kolejne segmenty bazy.
    /// </summary>
    public class Rocket : MonoBehaviour
    {
        [SerializeField] private BuildGrid grid;
        [Tooltip("Rozmiar rakiety w polach (najlepiej nieparzysty, żeby złącze było dokładnie na środku boku)")]
        [SerializeField, Min(1)] private int size = 5;

        [Header("Zasoby")]
        [Tooltip("Dane rakiety jako modułu: recykling, zużycie energii (Assets/Data/Modules/Rocket)")]
        [SerializeField] private ModuleDefinition definition;
        [SerializeField] private ModuleSimulation modules;

        [Header("Złącza")]
        [Tooltip("Materiał znaczników wolnych złączy (dla wszystkich segmentów bazy)")]
        [SerializeField] private Material portMarkerMaterial;

        public RectInt Footprint { get; private set; }
        /// <summary>Rozmiar rakiety w polach (kwadrat).</summary>
        public int Size => size;
        /// <summary>Czy rakieta już zajęła pola i ma złącza (po Start).</summary>
        public bool IsReady { get; private set; }
        /// <summary>Rakieta jako segment bazy (złącza).</summary>
        public BaseSegment Segment { get; private set; }

        private void Start()
        {
            // Rakieta zajmuje kwadrat pól wokół pola, nad którym ją postawiono na scenie.
            Vector2Int center = grid.WorldToCell(transform.position);
            int half = (size - 1) / 2;
            Footprint = new RectInt(center.x - half, center.y - half, size, size);
            grid.Occupy(Footprint, this);
            transform.position = grid.AreaCenter(Footprint);

            BaseSegment.MarkerMaterial = portMarkerMaterial;
            Segment = gameObject.AddComponent<BaseSegment>();
            Segment.Init("Rakieta", Footprint, grid, null);

            if (definition != null && modules != null)
            {
                modules.AddModule(gameObject, definition, Footprint);
            }

            // Astronauci obchodzą rakietę (wycięcie z NavMesh).
            NavObstacle.AddFor(gameObject, grid, Footprint);
            IsReady = true;
        }
    }
}
