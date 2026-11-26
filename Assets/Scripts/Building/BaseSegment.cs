using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Segment bazy – część „wnętrza”, po której astronauci chodzą bez skafandra
    /// (rakieta, sypialnia, kuchnia, szklarnia...). Każdy segment ma 4 złącza, po jednym na środku boku.
    /// Nowy segment podpina się do wolnego złącza istniejącego segmentu (jedno złącze zużywa),
    /// a sam wnosi 3 kolejne – tak baza rośnie segment po segmencie.
    /// </summary>
    public class BaseSegment : MonoBehaviour
    {
        /// <summary>Jedno złącze na boku segmentu.</summary>
        public class Connector
        {
            public BaseSegment Owner;
            /// <summary>Pierwsze pole za złączem (już poza segmentem) – tu zaczyna się podpięty segment.</summary>
            public Vector2Int Cell;
            /// <summary>Kierunek na zewnątrz segmentu, np. (0,1) = północ.</summary>
            public Vector2Int Direction;
            /// <summary>Podpięty segment albo null.</summary>
            public BaseSegment Attached;
            public Renderer Marker;

            public bool IsFree => Attached == null;

            /// <summary>
            /// Pola, które zajmie segment o rozmiarze footprint podpięty do tego złącza.
            /// footprint.x = szerokość (wzdłuż boku), footprint.y = głębokość (od złącza na zewnątrz).
            /// </summary>
            public RectInt GetAttachedArea(Vector2Int footprint)
            {
                int width = footprint.x, depth = footprint.y;
                int sideOffset = (width - 1) / 2;
                Vector2Int d = Direction;
                Vector2Int c = Cell;

                if (d == Vector2Int.up) return new RectInt(c.x - sideOffset, c.y, width, depth);
                if (d == Vector2Int.down) return new RectInt(c.x - sideOffset, c.y - depth + 1, width, depth);
                if (d == Vector2Int.right) return new RectInt(c.x, c.y - sideOffset, depth, width);
                return new RectInt(c.x - depth + 1, c.y - sideOffset, depth, width); // w lewo
            }
        }

        private static readonly List<BaseSegment> AllSegments = new List<BaseSegment>();
        private static readonly Color FreeColor = new Color(0.2f, 0.95f, 0.45f);
        private static bool markersVisible;

        /// <summary>Materiał znaczników złączy (ustawia go rakieta przy starcie).</summary>
        public static Material MarkerMaterial { get; set; }
        public static IReadOnlyList<BaseSegment> All => AllSegments;

        public string DisplayName { get; private set; }
        public RectInt Area { get; private set; }
        public IReadOnlyList<Connector> Connectors => connectors;

        private readonly List<Connector> connectors = new List<Connector>();
        /// <summary>Złącze segmentu-gospodarza, do którego ten jest podpięty (null dla rakiety).</summary>
        private Connector attachedVia;
        private bool retired;

        /// <summary>Segment, do którego ten jest podpięty (null dla rakiety).</summary>
        public BaseSegment Host => attachedVia != null ? attachedVia.Owner : null;

        /// <summary>
        /// Czy do tego segmentu jest podpięty dalej inny segment. Takiego nie można rozebrać,
        /// bo dalsza część bazy straciłaby połączenie.
        /// </summary>
        public bool HasAttachedSegments
        {
            get
            {
                foreach (Connector c in connectors)
                {
                    if (c.Attached != null && c.Attached != Host) return true;
                }

                return false;
            }
        }

        /// <summary>
        /// Tworzy złącza segmentu. attachedVia = złącze innego segmentu, do którego ten jest podpięty
        /// (null dla rakiety – pierwszego segmentu).
        /// </summary>
        public void Init(string displayName, RectInt area, BuildGrid grid, Connector attachedVia, int connectorsPerSide = 1)
        {
            DisplayName = displayName;
            Area = area;

            int midX = area.x + (area.width - 1) / 2;
            int midZ = area.y + (area.height - 1) / 2;
            // Złącza na boku: 1 = na środku, 2 = w ćwierci i trzech czwartych boku, 3 = środek i dwa po bokach.
            foreach (int offsetX in SideOffsets(area.width, connectorsPerSide))
            {
                AddConnector(grid, new Vector2Int(midX + offsetX, area.yMax), Vector2Int.up);
                AddConnector(grid, new Vector2Int(midX + offsetX, area.yMin - 1), Vector2Int.down);
            }

            foreach (int offsetZ in SideOffsets(area.height, connectorsPerSide))
            {
                AddConnector(grid, new Vector2Int(area.xMax, midZ + offsetZ), Vector2Int.right);
                AddConnector(grid, new Vector2Int(area.xMin - 1, midZ + offsetZ), Vector2Int.left);
            }

            this.attachedVia = attachedVia;
            if (attachedVia != null)
            {
                // Złącza tego segmentu zwrócone w stronę gospodarza są zajęte – tamtędy wchodzi korytarz
                // (przy kilku złączach na boku pozostałe i tak wychodzą na ścianę gospodarza).
                attachedVia.Attached = this;
                foreach (Connector own in connectors)
                {
                    if (own.Direction == -attachedVia.Direction) own.Attached = attachedVia.Owner;
                }
            }

            AllSegments.Add(this);
            RefreshAllMarkers();
        }

        /// <summary>Przesunięcia złączy od środka boku (w polach).</summary>
        private static int[] SideOffsets(int length, int perSide)
        {
            if (perSide <= 1 || length < 5) return new[] { 0 };
            int quarter = Mathf.Max(2, (length - 1) / 4);
            if (perSide == 2) return new[] { -quarter, quarter };
            int third = Mathf.Max(2, (length - 1) / 3);
            return new[] { -third, 0, third };
        }

        /// <summary>
        /// Rozbiórka: segment przestaje oferować wolne złącza (nic nowego się do niego nie podepnie).
        /// Złącze gospodarza zwalnia się dopiero, gdy segment zniknie.
        /// </summary>
        public void Retire()
        {
            if (retired) return;
            retired = true;
            AllSegments.Remove(this);
            foreach (Connector c in connectors)
            {
                if (c.Marker != null) c.Marker.enabled = false;
            }
        }

        private void OnDestroy()
        {
            AllSegments.Remove(this);
            // Zwalniamy złącze gospodarza – można tam podpiąć nowy segment.
            if (attachedVia != null && attachedVia.Attached == this)
            {
                attachedVia.Attached = null;
                RefreshAllMarkers();
            }
        }

        // ---------- Wyszukiwanie złączy ----------

        /// <summary>
        /// Najlepsze wolne złącze dla segmentu o rozmiarze footprint, blisko wskazanego pola.
        /// Złącza, przy których segment się zmieści (płasko i wolno), mają pierwszeństwo.
        /// Zwraca null, gdy w całej bazie nie ma wolnego złącza.
        /// </summary>
        public static Connector FindBestFreeConnector(Vector2Int pointerCell, Vector2Int footprint, BuildGrid grid)
        {
            Connector best = null;
            float bestScore = float.MaxValue;
            foreach (BaseSegment segment in AllSegments)
            {
                foreach (Connector connector in segment.connectors)
                {
                    if (!connector.IsFree) continue;
                    RectInt area = connector.GetAttachedArea(footprint);
                    float distance = (area.center - (Vector2)pointerCell).sqrMagnitude;
                    // Miejsca, gdzie nie da się postawić, liczymy jako dużo dalsze.
                    float score = grid.CanPlace(area) ? distance : distance + 10000f;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        best = connector;
                    }
                }
            }

            return best;
        }

        /// <summary>Pokazuje / ukrywa znaczniki wolnych złączy (widoczne tylko przy stawianiu segmentu).</summary>
        public static void ShowMarkers(bool visible)
        {
            if (markersVisible == visible) return;
            markersVisible = visible;
            RefreshAllMarkers();
        }

        private static void RefreshAllMarkers()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", FreeColor);
            foreach (BaseSegment segment in AllSegments)
            {
                foreach (Connector connector in segment.connectors)
                {
                    if (connector.Marker == null) continue;
                    connector.Marker.enabled = markersVisible && connector.IsFree;
                    connector.Marker.SetPropertyBlock(block);
                }
            }
        }

        private void AddConnector(BuildGrid grid, Vector2Int cell, Vector2Int direction)
        {
            var connector = new Connector { Owner = this, Cell = cell, Direction = direction };

            // Znacznik: płaski walec przy krawędzi segmentu, od strony złącza.
            GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name = "Connector";
            Destroy(marker.GetComponent<Collider>());
            marker.transform.SetParent(transform, false);
            Vector3 cellCenter = grid.AreaCenter(new RectInt(cell, Vector2Int.one));
            Vector3 towardSegment = -new Vector3(direction.x, 0f, direction.y) * (grid.CellSize * 0.5f);
            marker.transform.position = new Vector3(cellCenter.x, cellCenter.y + 0.06f, cellCenter.z) + towardSegment;
            marker.transform.rotation = Quaternion.identity;
            marker.transform.localScale = new Vector3(0.8f, 0.05f, 0.8f);
            connector.Marker = marker.GetComponent<Renderer>();
            if (MarkerMaterial != null) connector.Marker.sharedMaterial = MarkerMaterial;
            connector.Marker.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            connector.Marker.enabled = false;

            connectors.Add(connector);
        }
    }
}
