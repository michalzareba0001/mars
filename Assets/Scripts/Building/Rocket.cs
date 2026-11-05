using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Rakieta – centrum bazy. Zajmuje kwadrat pól i ma 4 porty dokowania,
    /// po jednym na środku każdego boku (północ, wschód, południe, zachód).
    /// Moduł dokowany stoi tuż przy porcie i rozciąga się w kierunku od rakiety.
    /// </summary>
    public class Rocket : MonoBehaviour
    {
        /// <summary>Jeden port dokowania.</summary>
        public class DockingPort
        {
            /// <summary>Nazwa dla gracza, np. „Port N”.</summary>
            public string Name;
            /// <summary>Pierwsze pole przed portem (już poza rakietą).</summary>
            public Vector2Int Cell;
            /// <summary>Kierunek od rakiety na zewnątrz, np. (0,1) = północ.</summary>
            public Vector2Int Direction;
            /// <summary>Zadokowany moduł albo null.</summary>
            public PlacedBuilding Module;
            public Renderer Marker;

            public bool IsFree => Module == null;
        }

        [SerializeField] private BuildGrid grid;
        [Tooltip("Rozmiar rakiety w polach (najlepiej nieparzysty, żeby port był dokładnie na środku boku)")]
        [SerializeField, Min(1)] private int size = 5;

        [Header("Zasoby")]
        [Tooltip("Dane rakiety jako modułu: recykling, zużycie energii, magazyn (Assets/Data/Modules/Rocket)")]
        [SerializeField] private ModuleDefinition definition;
        [SerializeField] private ModuleSimulation modules;

        [Header("Znaczniki portów")]
        [SerializeField] private Material portMarkerMaterial;
        [SerializeField] private Color freePortColor = new Color(0.2f, 0.95f, 0.45f);
        [SerializeField] private Color occupiedPortColor = new Color(0.45f, 0.45f, 0.45f);

        private readonly List<DockingPort> ports = new List<DockingPort>();
        private MaterialPropertyBlock markerBlock;

        public IReadOnlyList<DockingPort> Ports => ports;
        public RectInt Footprint { get; private set; }

        private void Start()
        {
            // Rakieta zajmuje kwadrat pól wokół pola, nad którym ją postawiono na scenie.
            Vector2Int center = grid.WorldToCell(transform.position);
            int half = (size - 1) / 2;
            Footprint = new RectInt(center.x - half, center.y - half, size, size);
            grid.Occupy(Footprint, this);
            transform.position = grid.AreaCenter(Footprint);

            int midX = Footprint.x + half;
            int midZ = Footprint.y + half;
            AddPort("Port N", new Vector2Int(midX, Footprint.yMax), Vector2Int.up);
            AddPort("Port E", new Vector2Int(Footprint.xMax, midZ), Vector2Int.right);
            AddPort("Port S", new Vector2Int(midX, Footprint.yMin - 1), Vector2Int.down);
            AddPort("Port W", new Vector2Int(Footprint.xMin - 1, midZ), Vector2Int.left);
            RefreshPortMarkers();

            if (definition != null && modules != null)
            {
                modules.AddModule(gameObject, definition, Footprint);
            }

            // Astronauci obchodzą rakietę (wycięcie z NavMesh).
            NavObstacle.AddFor(gameObject, grid, Footprint);
        }

        /// <summary>Wolny port najbliższy wskazanemu polu albo null, gdy wszystkie są zajęte.</summary>
        public DockingPort FindNearestFreePort(Vector2Int cell)
        {
            DockingPort best = null;
            float bestDistance = float.MaxValue;
            foreach (DockingPort port in ports)
            {
                if (!port.IsFree) continue;
                float distance = (port.Cell - cell).sqrMagnitude;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = port;
                }
            }

            return best;
        }

        /// <summary>
        /// Pola, które zajmie moduł o rozmiarze footprint zadokowany do portu.
        /// footprint.x = szerokość (wzdłuż boku rakiety), footprint.y = głębokość (od rakiety).
        /// </summary>
        public RectInt GetDockedArea(DockingPort port, Vector2Int footprint)
        {
            int width = footprint.x, depth = footprint.y;
            int sideOffset = (width - 1) / 2;
            Vector2Int d = port.Direction;
            Vector2Int c = port.Cell;

            if (d == Vector2Int.up) return new RectInt(c.x - sideOffset, c.y, width, depth);
            if (d == Vector2Int.down) return new RectInt(c.x - sideOffset, c.y - depth + 1, width, depth);
            if (d == Vector2Int.right) return new RectInt(c.x, c.y - sideOffset, depth, width);
            return new RectInt(c.x - depth + 1, c.y - sideOffset, depth, width); // left
        }

        public void Dock(DockingPort port, PlacedBuilding module)
        {
            port.Module = module;
            RefreshPortMarkers();
        }

        private void AddPort(string portName, Vector2Int cell, Vector2Int direction)
        {
            var port = new DockingPort { Name = portName, Cell = cell, Direction = direction };

            // Znacznik: płaski walec na krawędzi rakiety, od strony portu.
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = portName;
            Destroy(marker.GetComponent<Collider>());
            marker.transform.SetParent(transform, false);
            Vector3 cellCenter = grid.AreaCenter(new RectInt(cell, Vector2Int.one));
            Vector3 towardRocket = -new Vector3(direction.x, 0f, direction.y) * (grid.CellSize * 0.5f);
            marker.transform.position = new Vector3(cellCenter.x, transform.position.y + 0.05f, cellCenter.z) + towardRocket;
            marker.transform.localScale = new Vector3(0.8f, 0.05f, 0.8f);
            port.Marker = marker.GetComponent<Renderer>();
            if (portMarkerMaterial != null) port.Marker.sharedMaterial = portMarkerMaterial;

            ports.Add(port);
        }

        private void RefreshPortMarkers()
        {
            markerBlock ??= new MaterialPropertyBlock();
            foreach (DockingPort port in ports)
            {
                if (port.Marker == null) continue;
                markerBlock.SetColor("_BaseColor", port.IsFree ? freePortColor : occupiedPortColor);
                port.Marker.SetPropertyBlock(markerBlock);
            }
        }
    }
}
