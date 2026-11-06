using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Teren Marsa z widoczną siatką pól, generowany w kodzie.
    /// Wysokość terenu to suma kilku warstw:
    ///  - szum (drobne nierówności),
    ///  - wzniesienia (łagodne pagórki),
    ///  - kratery (miska z podniesionym wałem),
    ///  - dolina (kręte obniżenie przecinające mapę),
    /// a w środku jest wyrównana do zera strefa lądowania (miejsce na rakietę i moduły).
    /// Te same liczby z tego samego ziarna (seed) dają zawsze tę samą mapę.
    ///
    /// [ExecuteAlways] = skrypt działa też w edytorze, więc teren widać bez trybu Play.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GroundGrid : MonoBehaviour
    {
        [Header("Rozmiar mapy")]
        [Tooltip("Liczba pól w osi X")]
        [SerializeField, Range(8, 160)] private int cellsX = 96;
        [Tooltip("Liczba pól w osi Z")]
        [SerializeField, Range(8, 160)] private int cellsZ = 96;
        [Tooltip("Rozmiar jednego pola w metrach (jednostkach Unity)")]
        [SerializeField, Min(0.1f)] private float cellSize = 1f;

        [Header("Losowanie")]
        [Tooltip("Ziarno losowania – inna liczba = inne położenie kraterów, wzgórz i doliny")]
        [SerializeField] private int seed = 1;

        [Header("Strefa lądowania (płaska)")]
        [SerializeField] private Vector2 landingZoneCenter = Vector2.zero;
        [Tooltip("Promień idealnie płaskiego terenu (m)")]
        [SerializeField, Min(0f)] private float landingZoneRadius = 14f;
        [Tooltip("Szerokość łagodnego przejścia od płaskiej strefy do rzeźby terenu (m)")]
        [SerializeField, Min(0.1f)] private float landingZoneBlend = 8f;

        [Header("Nierówności (szum)")]
        [SerializeField, Min(0f)] private float noiseAmplitude = 0.7f;
        [SerializeField, Min(0.001f)] private float noiseFrequency = 0.06f;

        [Header("Wzniesienia")]
        [SerializeField, Range(0, 20)] private int hillCount = 6;
        [SerializeField] private Vector2 hillRadius = new Vector2(5f, 12f);
        [SerializeField] private Vector2 hillHeight = new Vector2(2f, 5f);

        [Header("Kratery")]
        [SerializeField, Range(0, 30)] private int craterCount = 8;
        [SerializeField] private Vector2 craterRadius = new Vector2(3f, 10f);
        [Tooltip("Głębokość krateru jako ułamek promienia")]
        [SerializeField, Range(0.05f, 1f)] private float craterDepthRatio = 0.35f;
        [Tooltip("Wysokość wału krateru jako ułamek promienia")]
        [SerializeField, Range(0f, 0.5f)] private float craterRimRatio = 0.12f;

        [Header("Dolina")]
        [SerializeField] private bool valley = true;
        [SerializeField, Min(0f)] private float valleyDepth = 3f;
        [Tooltip("Połowa szerokości doliny (m)")]
        [SerializeField, Min(0.5f)] private float valleyHalfWidth = 6f;
        [Tooltip("Jak mocno dolina się wije (m)")]
        [SerializeField, Min(0f)] private float valleyMeander = 6f;

        [Header("Wygląd")]
        [SerializeField] private Color groundColor = new Color(0.76f, 0.42f, 0.24f);
        [SerializeField] private Color lineColor = new Color(0.52f, 0.25f, 0.13f);
        [Tooltip("Rozdzielczość tekstury jednego pola (piksele)")]
        [SerializeField, Range(8, 128)] private int pixelsPerCell = 32;
        [Tooltip("Grubość linii siatki (piksele tekstury)")]
        [SerializeField, Range(1, 8)] private int lineWidthPixels = 1;

        /// <summary>Rozmiar mapy w metrach (X, Z).</summary>
        public Vector2 SizeWorld => new Vector2(cellsX * cellSize, cellsZ * cellSize);
        public float CellSize => cellSize;
        public int CellsX => cellsX;
        public int CellsZ => cellsZ;

        // Elementy terenu wylosowane z ziarna
        private struct Hill { public Vector2 Center; public float Radius; public float Height; }
        private struct Crater { public Vector2 Center; public float Radius; public float Depth; public float Rim; }

        private readonly List<Hill> hills = new List<Hill>();
        private readonly List<Crater> craters = new List<Crater>();
        private bool featuresReady;
        private Vector2 noiseOffset;
        private float valleyAngle, valleyOffset, valleyPhase;

        private Mesh mesh;
        private Texture2D cellTexture;
        private MaterialPropertyBlock propertyBlock;
        private bool needsRebuild = true;

        private void OnEnable()
        {
            needsRebuild = true;
            Rebuild();
        }

        private void OnDisable()
        {
            DestroySafe(mesh);
            DestroySafe(cellTexture);
            mesh = null;
            cellTexture = null;
        }

        private void OnValidate()
        {
            // Zmiana w Inspectorze: przebudujemy teren w najbliższym Update
            // (w OnValidate Unity nie pozwala bezpiecznie podmieniać siatki).
            featuresReady = false;
            needsRebuild = true;
        }

        private void Update()
        {
            if (needsRebuild)
            {
                Rebuild();
            }
        }

        /// <summary>Co jest w danym miejscu terenu (do wydajności budynków).</summary>
        public struct TerrainSample
        {
            /// <summary>Wysokość względem strefy lądowania (m): wzniesienia &gt; 0, doliny i kratery &lt; 0.</summary>
            public float Height;
            /// <summary>0 = poza doliną, 1 = środek dna doliny.</summary>
            public float Valley;
            /// <summary>0 = poza kraterem, 1 = środek krateru.</summary>
            public float Crater;
        }

        // ---------- Publiczne API ----------

        /// <summary>Opis terenu w punkcie świata: wysokość, dolina, krater.</summary>
        public TerrainSample Sample(float worldX, float worldZ)
        {
            EnsureFeatures();
            Vector3 origin = transform.position;
            float x = worldX - origin.x, z = worldZ - origin.z;
            var sample = new TerrainSample { Height = LocalHeight(x, z) };

            if (valley) sample.Valley = ValleyFactor(x, z);
            foreach (Crater crater in craters)
            {
                float d = Vector2.Distance(new Vector2(x, z), crater.Center) / crater.Radius;
                if (d < 1f) sample.Crater = Mathf.Max(sample.Crater, 1f - d);
            }

            // W strefie lądowania teren jest wyrównany – nie ma tam ani doliny, ani krateru.
            float blend = SmoothStep01((Vector2.Distance(new Vector2(x, z), landingZoneCenter) - landingZoneRadius) / landingZoneBlend);
            sample.Valley *= blend;
            sample.Crater *= blend;
            return sample;
        }

        /// <summary>Wysokość terenu (świat Y) w punkcie świata (x, z).</summary>
        public float GetHeight(float worldX, float worldZ)
        {
            EnsureFeatures();
            Vector3 origin = transform.position;
            return origin.y + LocalHeight(worldX - origin.x, worldZ - origin.z);
        }

        // ---------- Wysokość terenu ----------

        private float LocalHeight(float x, float z)
        {
            float h = 0f;

            // 1. Szum: duże fale + drobniejsze nierówności
            float nx = (x + noiseOffset.x) * noiseFrequency;
            float nz = (z + noiseOffset.y) * noiseFrequency;
            h += (Mathf.PerlinNoise(nx, nz) - 0.5f) * 2f * noiseAmplitude;
            h += (Mathf.PerlinNoise(nx * 3.1f + 17.3f, nz * 3.1f + 5.7f) - 0.5f) * 0.6f * noiseAmplitude;

            // 2. Wzniesienia (krzywa dzwonowa)
            foreach (Hill hill in hills)
            {
                float d2 = (new Vector2(x, z) - hill.Center).sqrMagnitude / (hill.Radius * hill.Radius);
                h += hill.Height * Mathf.Exp(-d2 * 2f);
            }

            // 3. Dolina: kręta linia, wzdłuż niej obniżenie o łagodnych zboczach
            if (valley) h -= valleyDepth * ValleyFactor(x, z);

            // 4. Kratery: miska w środku, wał na krawędzi, łagodny zanik na zewnątrz
            foreach (Crater crater in craters)
            {
                float d = Vector2.Distance(new Vector2(x, z), crater.Center) / crater.Radius;
                if (d < 1f)
                {
                    float d2 = d * d;
                    h += -crater.Depth * (1f - d2) + crater.Rim * d2 * d2 * d2;
                }
                else
                {
                    float o = (d - 1f) / 0.35f;
                    h += crater.Rim * Mathf.Exp(-o * o);
                }
            }

            // 5. Strefa lądowania: w środku idealnie płasko, dalej płynne przejście
            float distanceToLanding = Vector2.Distance(new Vector2(x, z), landingZoneCenter);
            float blend = SmoothStep01((distanceToLanding - landingZoneRadius) / landingZoneBlend);
            return h * blend;
        }

        /// <summary>Jak głęboko w dolinie jest punkt (0 = poza, 1 = środek dna).</summary>
        private float ValleyFactor(float x, float z)
        {
            float cos = Mathf.Cos(valleyAngle), sin = Mathf.Sin(valleyAngle);
            float along = x * cos + z * sin;
            float across = -x * sin + z * cos;
            float centerLine = valleyOffset + valleyMeander * Mathf.Sin(along * 0.08f + valleyPhase);
            float t = 1f - Mathf.Clamp01(Mathf.Abs(across - centerLine) / valleyHalfWidth);
            return SmoothStep01(t);
        }

        private static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>Losuje położenie wzgórz, kraterów i doliny z ziarna (zawsze tak samo dla tego samego seed).</summary>
        private void EnsureFeatures()
        {
            if (featuresReady) return;
            featuresReady = true;

            // System.Random z ziarnem – nie rusza globalnego UnityEngine.Random.
            var rng = new System.Random(seed);
            float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);

            Vector2 half = SizeWorld * 0.5f;
            float keepOut = landingZoneRadius + landingZoneBlend * 0.5f;
            noiseOffset = new Vector2(Range(0f, 1000f), Range(0f, 1000f));

            hills.Clear();
            for (int attempt = 0; attempt < 200 && hills.Count < hillCount; attempt++)
            {
                var hill = new Hill
                {
                    Center = new Vector2(Range(-half.x, half.x), Range(-half.y, half.y)),
                    Radius = Range(hillRadius.x, hillRadius.y),
                    Height = Range(hillHeight.x, hillHeight.y)
                };
                if (Vector2.Distance(hill.Center, landingZoneCenter) > keepOut + hill.Radius * 0.5f)
                {
                    hills.Add(hill);
                }
            }

            craters.Clear();
            for (int attempt = 0; attempt < 400 && craters.Count < craterCount; attempt++)
            {
                float radius = Range(craterRadius.x, craterRadius.y);
                Vector2 center = new Vector2(Range(-half.x, half.x), Range(-half.y, half.y));
                // Krater nie może zahaczać o strefę lądowania ani mocno nachodzić na inny krater.
                bool ok = Vector2.Distance(center, landingZoneCenter) > keepOut + radius * 1.4f;
                foreach (Crater other in craters)
                {
                    if (Vector2.Distance(center, other.Center) < (radius + other.Radius) * 0.8f) ok = false;
                }

                if (ok)
                {
                    craters.Add(new Crater
                    {
                        Center = center,
                        Radius = radius,
                        Depth = radius * craterDepthRatio,
                        Rim = radius * craterRimRatio
                    });
                }
            }

            // Dolina: losowy kierunek, przesunięta od środka tak, żeby omijała strefę lądowania.
            valleyAngle = Range(0f, Mathf.PI);
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            float minOffset = keepOut + valleyHalfWidth + valleyMeander;
            valleyOffset = side * Mathf.Max(minOffset, Range(minOffset, Mathf.Min(half.x, half.y) * 0.8f));
            valleyPhase = Range(0f, Mathf.PI * 2f);
        }

        // ---------- Budowa siatki (mesh) ----------

        private void Rebuild()
        {
            needsRebuild = false;
            EnsureFeatures();

            // Siatka jest w metrach, więc obiekt nie może być skalowany.
            transform.localScale = Vector3.one;

            if (mesh == null)
            {
                // HideAndDontSave: siatka żyje tylko w pamięci, nie zapisuje się w scenie.
                mesh = new Mesh { name = "MarsTerrain", hideFlags = HideFlags.HideAndDontSave };
            }

            BuildMesh(mesh);
            GetComponent<MeshFilter>().sharedMesh = mesh;

            // Collider do klikania w teren (kamera, a w kroku 2 – stawianie budynków).
            var meshCollider = GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = null; // wymusza odświeżenie kolizji
                meshCollider.sharedMesh = mesh;
            }

            ApplyGridTexture();
        }

        private void BuildMesh(Mesh target)
        {
            int vertsX = cellsX + 1;
            int vertsZ = cellsZ + 1;
            Vector2 half = SizeWorld * 0.5f;

            // Wysokości w narożnikach pól
            var heights = new float[vertsX * vertsZ];
            for (int j = 0; j < vertsZ; j++)
            {
                for (int i = 0; i < vertsX; i++)
                {
                    heights[j * vertsX + i] = LocalHeight(i * cellSize - half.x, j * cellSize - half.y);
                }
            }

            // Styl low-poly: każdy trójkąt ma własne wierzchołki, więc ścianki są płasko cieniowane.
            int vertexCount = cellsX * cellsZ * 6;
            var vertices = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            var triangles = new int[vertexCount];
            int v = 0;

            for (int j = 0; j < cellsZ; j++)
            {
                for (int i = 0; i < cellsX; i++)
                {
                    // Narożniki pola: a = lewy dolny, b = prawy dolny, c = lewy górny, d = prawy górny
                    Vector3 a = Corner(i, j), b = Corner(i + 1, j), c = Corner(i, j + 1), d = Corner(i + 1, j + 1);
                    AddTriangle(a, c, b);
                    AddTriangle(b, c, d);
                }
            }

            target.Clear();
            target.indexFormat = vertexCount > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            target.vertices = vertices;
            target.uv = uvs;
            target.triangles = triangles;
            target.RecalculateNormals();
            target.RecalculateBounds();
            return;

            Vector3 Corner(int i, int j)
            {
                return new Vector3(i * cellSize - half.x, heights[j * vertsX + i], j * cellSize - half.y);
            }

            void AddTriangle(Vector3 p0, Vector3 p1, Vector3 p2)
            {
                AddVertex(p0);
                AddVertex(p1);
                AddVertex(p2);
            }

            void AddVertex(Vector3 p)
            {
                vertices[v] = p;
                // UV = pozycja w polach, więc tekstura jednego pola powtarza się co pole.
                uvs[v] = new Vector2((p.x + half.x) / cellSize, (p.z + half.y) / cellSize);
                triangles[v] = v;
                v++;
            }
        }

        private void ApplyGridTexture()
        {
            // Tworzymy od nowa, bo w Inspectorze mogły się zmienić kolory albo grubość linii.
            DestroySafe(cellTexture);
            cellTexture = CreateCellTexture();

            // MaterialPropertyBlock zmienia wygląd tylko tego obiektu, bez kopiowania materiału
            // (działa też w edytorze i nie zmienia pliku materiału).
            propertyBlock ??= new MaterialPropertyBlock();
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetTexture("_BaseMap", cellTexture);
            propertyBlock.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
            propertyBlock.SetColor("_BaseColor", Color.white); // kolor gruntu jest już w teksturze
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        /// <summary>Tekstura jednego pola: kolor gruntu i linia na lewej i dolnej krawędzi.</summary>
        private Texture2D CreateCellTexture()
        {
            int size = pixelsPerCell;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "GroundGridCell",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };

            var pixels = new Color32[size * size];
            Color32 ground = groundColor;
            Color32 line = lineColor;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Linia tylko z dwóch stron – sąsiednie pole dorysuje resztę.
                    bool isLine = x < lineWidthPixels || y < lineWidthPixels;
                    pixels[y * size + x] = isLine ? line : ground;
                }
            }

            texture.SetPixels32(pixels);
            // true, true = wygeneruj mipmapy i zwolnij kopię w pamięci RAM (oszczędność pamięci).
            texture.Apply(true, true);
            return texture;
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
