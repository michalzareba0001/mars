using MarsColony.World;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Logiczna siatka budowy nałożona na teren.
    /// Pole (komórka) ma współrzędne całkowite: (0,0) = lewy dolny róg mapy.
    /// Pamięta, które pola są zajęte i które są wystarczająco płaskie, żeby na nich budować.
    /// </summary>
    [RequireComponent(typeof(GroundGrid))]
    public class BuildGrid : MonoBehaviour
    {
        [Tooltip("Maksymalna różnica wysokości narożników pola, żeby dało się na nim budować (m)")]
        [SerializeField, Min(0f)] private float maxHeightDifference = 0.35f;

        private GroundGrid ground;
        private Collider groundCollider;
        private bool[] flat;
        private Object[] occupants;

        public int Width => ground.CellsX;
        public int Depth => ground.CellsZ;
        public float CellSize => ground.CellSize;

        private void Awake()
        {
            ground = GetComponent<GroundGrid>();
            groundCollider = GetComponent<Collider>();

            occupants = new Object[Width * Depth];
            flat = new bool[Width * Depth];
            for (int z = 0; z < Depth; z++)
            {
                for (int x = 0; x < Width; x++)
                {
                    float h00 = CornerHeight(x, z), h10 = CornerHeight(x + 1, z);
                    float h01 = CornerHeight(x, z + 1), h11 = CornerHeight(x + 1, z + 1);
                    float min = Mathf.Min(Mathf.Min(h00, h10), Mathf.Min(h01, h11));
                    float max = Mathf.Max(Mathf.Max(h00, h10), Mathf.Max(h01, h11));
                    flat[z * Width + x] = max - min <= maxHeightDifference;
                }
            }
        }

        // ---------- Stan pól ----------

        public bool InBounds(Vector2Int cell) => cell.x >= 0 && cell.y >= 0 && cell.x < Width && cell.y < Depth;

        /// <summary>Czy pole jest na mapie i jest wystarczająco płaskie.</summary>
        public bool IsBuildable(Vector2Int cell) => InBounds(cell) && flat[Index(cell)];

        public bool IsFree(Vector2Int cell) => InBounds(cell) && occupants[Index(cell)] == null;

        /// <summary>Kto zajmuje pole (budynek, rakieta) albo null.</summary>
        public Object GetOccupant(Vector2Int cell) => InBounds(cell) ? occupants[Index(cell)] : null;

        /// <summary>Czy wszystkie pola obszaru są na mapie, płaskie i wolne.</summary>
        public bool CanPlace(RectInt area)
        {
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                if (!IsBuildable(cell) || !IsFree(cell)) return false;
            }

            return true;
        }

        public void Occupy(RectInt area, Object owner)
        {
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                if (InBounds(cell)) occupants[Index(cell)] = owner;
            }
        }

        public void Release(RectInt area)
        {
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                if (InBounds(cell)) occupants[Index(cell)] = null;
            }
        }

        // ---------- Przeliczanie świat <-> pola ----------

        /// <summary>Pole, w którym leży punkt świata (może być poza mapą – sprawdź InBounds).</summary>
        public Vector2Int WorldToCell(Vector3 world)
        {
            Vector3 origin = MapOrigin();
            return new Vector2Int(
                Mathf.FloorToInt((world.x - origin.x) / CellSize),
                Mathf.FloorToInt((world.z - origin.z) / CellSize));
        }

        /// <summary>Punkt świata w narożniku pól (x, z) – na powierzchni terenu.</summary>
        public Vector3 CornerWorld(int x, int z)
        {
            Vector3 origin = MapOrigin();
            float wx = origin.x + x * CellSize;
            float wz = origin.z + z * CellSize;
            return new Vector3(wx, ground.GetHeight(wx, wz), wz);
        }

        /// <summary>
        /// Środek obszaru w świecie. Wysokość = najwyższy narożnik, żeby budynek nie wbijał się w teren.
        /// </summary>
        public Vector3 AreaCenter(RectInt area)
        {
            Vector3 origin = MapOrigin();
            float maxHeight = float.MinValue;
            for (int z = area.yMin; z <= area.yMax; z++)
            {
                for (int x = area.xMin; x <= area.xMax; x++)
                {
                    maxHeight = Mathf.Max(maxHeight, CornerHeight(x, z));
                }
            }

            return new Vector3(
                origin.x + (area.x + area.width * 0.5f) * CellSize,
                maxHeight,
                origin.z + (area.y + area.height * 0.5f) * CellSize);
        }

        /// <summary>Pole terenu trafione promieniem (np. spod kursora). False, gdy promień nie trafia w mapę.</summary>
        public bool TryGetCell(Ray ray, out Vector2Int cell)
        {
            if (groundCollider != null && groundCollider.Raycast(ray, out RaycastHit hit, 1000f))
            {
                cell = WorldToCell(hit.point);
                return InBounds(cell);
            }

            cell = default;
            return false;
        }

        /// <summary>Obcina obszar do granic mapy.</summary>
        public RectInt ClampToMap(RectInt area)
        {
            int xMin = Mathf.Max(area.xMin, 0), zMin = Mathf.Max(area.yMin, 0);
            int xMax = Mathf.Min(area.xMax, Width), zMax = Mathf.Min(area.yMax, Depth);
            return new RectInt(xMin, zMin, Mathf.Max(0, xMax - xMin), Mathf.Max(0, zMax - zMin));
        }

        // ---------- Pomocnicze ----------

        private int Index(Vector2Int cell) => cell.y * Width + cell.x;

        private float CornerHeight(int x, int z) => CornerWorld(x, z).y;

        /// <summary>Narożnik (0,0) mapy w świecie.</summary>
        private Vector3 MapOrigin()
        {
            Vector2 half = ground.SizeWorld * 0.5f;
            return ground.transform.position - new Vector3(half.x, 0f, half.y);
        }
    }
}
