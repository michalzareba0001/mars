using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Kamienie na powierzchni Marsa (jak na zdjęciach z łazików):
    ///  - głazy (do ok. 1 m) – gęsto na stromych zboczach i krawędziach kraterów, rzadko na płaskim,
    ///  - drobne kamienie (5–30 cm) – wszędzie, także przy bazie, w skupiskach.
    /// Wszystkie kamienie z jednego fragmentu mapy (chunkSize × chunkSize m) są złączone w jedną siatkę –
    /// tysiące kamieni to kilkadziesiąt obiektów zamiast tysięcy (ważne na telefonie i w przeglądarce).
    /// Każdy kamień ma inny fragment tekstury skały (losowe przesunięcie UV), więc nie wyglądają jak kopie.
    /// Gdy w danym miejscu stanie budynek, kamienie pod nim znikają (fragment składa się od nowa).
    /// </summary>
    public class RockScatter : MonoBehaviour
    {
        [SerializeField] private GroundGrid ground;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private Material rockMaterial;

        [Header("Głazy")]
        [SerializeField, Range(0, 2000)] private int rockCount = 420;
        [Tooltip("Bez głazów w tej odległości od środka mapy (strefa lądowania), m")]
        [SerializeField, Min(0f)] private float clearRadius = 17f;

        [Header("Drobne kamienie")]
        [Tooltip("Liczba drobnych kamieni na PC (telefon i przeglądarka: 40%)")]
        [SerializeField, Range(0, 40000)] private int pebbleCount = 20000;
        [Tooltip("Bez kamieni tuż przy rakiecie (m)")]
        [SerializeField, Min(0f)] private float rocketClearRadius = 3.2f;

        [SerializeField] private int seed = 5;
        [Tooltip("Rozmiar fragmentu mapy, którego kamienie są złączone w jedną siatkę (m)")]
        [SerializeField, Min(4f)] private float chunkSize = 16f;

        private struct Stone
        {
            public int Mesh;
            public Matrix4x4 Matrix;
            public Vector2 UvOffset;
            public Vector2Int Cell;
            public bool Hidden;
        }

        /// <summary>
        /// Fragment mapy: dwie siatki – głazy (rzucają cień) i drobne kamyki (bez cienia: przy niskim słońcu
        /// na zboczach dawały długie, „szumiące” smugi, a na telefonie oszczędzamy rysowanie cieni).
        /// </summary>
        private class Chunk
        {
            public readonly List<Stone> Stones = new List<Stone>();
            public readonly MeshFilter[] Filters = new MeshFilter[2];
            public readonly Mesh[] Meshes = new Mesh[2];
        }

        /// <summary>Kształty 0–5 to głazy, 6–11 drobne kamyki.</summary>
        private const int FirstPebbleShape = 6;

        private Mesh[] shapes;
        /// <summary>Czy kształty wygenerowaliśmy sami (wtedy sprzątamy je przy zniszczeniu; plików z Blendera nie ruszamy).</summary>
        private bool ownShapes;
        private Chunk[,] chunks;
        private int chunksX, chunksZ;

        private void Start()
        {
            // Inna mapa = inne kamienie (ziarno mapy z bieżącej gry).
            var rng = new System.Random(seed + ground.Seed * 7919);
            // 0–5: głazy (gęstsza siatka), 6–11: drobne kamienie (lżejsza siatka).
            shapes = new Mesh[12];
            // Kształty z Blendera (Assets/Resources/RockShapes.asset), a gdy ich nie ma – generowane w kodzie.
            var shapeSet = Resources.Load<RockShapeSet>(RockShapeSet.ResourceName);
            ownShapes = shapeSet == null || !shapeSet.IsComplete;
            for (int i = 0; i < 6; i++) shapes[i] = ownShapes ? CreateRockMesh(rng, 0.7f + i * 0.12f, 7, 11) : shapeSet.Boulders[i];
            for (int i = 6; i < 12; i++) shapes[i] = ownShapes ? CreateRockMesh(rng, 0.6f + (i - 6) * 0.15f, 3, 6) : shapeSet.Pebbles[i - 6];

            Vector2 size = ground.SizeWorld;
            chunksX = Mathf.CeilToInt(size.x / chunkSize);
            chunksZ = Mathf.CeilToInt(size.y / chunkSize);
            chunks = new Chunk[chunksX, chunksZ];
            for (int x = 0; x < chunksX; x++)
            for (int z = 0; z < chunksZ; z++)
                chunks[x, z] = new Chunk();

            ScatterBoulders(rng);
            ScatterPebbles(rng);

            for (int x = 0; x < chunksX; x++)
            for (int z = 0; z < chunksZ; z++)
                Rebuild(x, z);

            grid.AreaOccupied += HideRocksIn;
        }

        private void OnDestroy()
        {
            if (grid != null) grid.AreaOccupied -= HideRocksIn;
            if (chunks != null)
            {
                foreach (Chunk chunk in chunks)
                {
                    foreach (Mesh mesh in chunk.Meshes)
                    {
                        if (mesh != null) Destroy(mesh);
                    }
                }
            }

            if (shapes != null && ownShapes)
            {
                foreach (Mesh shape in shapes) Destroy(shape);
            }
        }

        private static float Random01(System.Random rng) => (float)rng.NextDouble();

        /// <summary>Telefon i przeglądarka: mniej kamieni (mniej wierzchołków do narysowania).</summary>
        private static bool LightPlatform => Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;

        /// <summary>
        /// Większa mapa = więcej kamieni, ale wolniej niż rośnie powierzchnia (√ – mapa 384 m: 2× więcej):
        /// najgęściej i tak jest na zboczach, a liczba trójkątów zostaje rozsądna w przeglądarce.
        /// </summary>
        private float MapCountFactor => Mathf.Sqrt(ground.SizeWorld.x * ground.SizeWorld.y / (192f * 192f));

        private void ScatterBoulders(System.Random rng)
        {
            Vector3 center = ground.transform.position;
            int count = Mathf.RoundToInt((LightPlatform ? rockCount * 3 / 5 : rockCount) * MapCountFactor);
            int placed = 0;
            for (int attempt = 0; attempt < count * 6 && placed < count; attempt++)
            {
                var cell = new Vector2Int(rng.Next(0, grid.Width), rng.Next(0, grid.Depth));
                Vector3 position = grid.CellCenterWorld(cell);
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(center.x, center.z)) < clearRadius) continue;
                if (!grid.IsFree(cell)) continue;

                bool steep = !grid.IsBuildable(cell);
                if (rng.NextDouble() > (steep ? 0.9 : 0.12)) continue;

                // Przesunięcie wewnątrz pola, losowy obrót i rozmiar (na zboczach większe głazy).
                position += new Vector3(Random01(rng) - 0.5f, 0f, Random01(rng) - 0.5f) * grid.CellSize * 0.8f;
                float size = Mathf.Lerp(0.15f, steep ? 0.95f : 0.5f, Mathf.Pow(Random01(rng), 1.6f));
                Add(rng, rng.Next(0, 6), position, size, cell);
                placed++;
            }
        }

        private void ScatterPebbles(System.Random rng)
        {
            int count = Mathf.RoundToInt((LightPlatform ? pebbleCount * 2 / 5 : pebbleCount) * MapCountFactor);
            Vector2 half = ground.SizeWorld * 0.5f;
            Vector3 origin = ground.transform.position;
            Vector3 rocket = origin;
            var rocketObject = FindAnyObjectByType<Rocket>(FindObjectsInactive.Include);
            if (rocketObject != null) rocket = rocketObject.transform.position;
            float noiseX = Random01(rng) * 100f, noiseZ = Random01(rng) * 100f;

            int placed = 0;
            for (int attempt = 0; attempt < count * 8 && placed < count; attempt++)
            {
                var position = new Vector3(origin.x + (Random01(rng) * 2f - 1f) * half.x, 0f, origin.z + (Random01(rng) * 2f - 1f) * half.y);
                Vector2Int cell = grid.WorldToCell(position);
                if (!grid.IsFree(cell)) continue;
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(rocket.x, rocket.z)) < rocketClearRadius) continue;

                // Skupiska: gęsto tam, gdzie szum jest wysoki, i na zboczach (kamienie zsypują się w dół).
                float clusters = Mathf.PerlinNoise(position.x * 0.07f + noiseX, position.z * 0.07f + noiseZ);
                float density = Mathf.Lerp(0.08f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.75f, clusters)));
                if (!grid.IsBuildable(cell)) density = Mathf.Max(density, 0.7f);
                if (Random01(rng) > density) continue;

                // Dużo małych, mało większych (rozkład potęgowy jak w naturze).
                float size = Mathf.Lerp(0.08f, 0.42f, Mathf.Pow(Random01(rng), 2.2f));
                Add(rng, rng.Next(6, 12), position, size, cell);
                placed++;
            }
        }

        /// <summary>Dodaje kamień do fragmentu mapy (zagłębiony w gruncie, losowo obrócony i spłaszczony).</summary>
        private void Add(System.Random rng, int mesh, Vector3 position, float size, Vector2Int cell)
        {
            Quaternion rotation = Quaternion.Euler(Random01(rng) * 24f - 12f, Random01(rng) * 360f, Random01(rng) * 24f - 12f);
            var scale = new Vector3(size * (0.8f + Random01(rng) * 0.5f), size * (0.5f + Random01(rng) * 0.35f), size);
            // Płaski spód siatki jest na −0,22 – kamień wystaje z gruntu ok. 2/3 wysokości, reszta w ziemi.
            position.y = ground.GetHeight(position.x, position.z) + scale.y * 0.1f;

            Vector3 local = position - ground.transform.position;
            int cx = Mathf.Clamp(Mathf.FloorToInt((local.x + ground.SizeWorld.x * 0.5f) / chunkSize), 0, chunksX - 1);
            int cz = Mathf.Clamp(Mathf.FloorToInt((local.z + ground.SizeWorld.y * 0.5f) / chunkSize), 0, chunksZ - 1);
            chunks[cx, cz].Stones.Add(new Stone
            {
                Mesh = mesh,
                // Pozycja względem obiektu RockScatter (fragmenty są jego dziećmi).
                Matrix = transform.worldToLocalMatrix * Matrix4x4.TRS(position, rotation, scale),
                UvOffset = new Vector2(Random01(rng), Random01(rng)),
                Cell = cell
            });
        }

        private void HideRocksIn(RectInt area)
        {
            var padded = new RectInt(area.x - 1, area.y - 1, area.width + 2, area.height + 2);
            for (int x = 0; x < chunksX; x++)
            {
                for (int z = 0; z < chunksZ; z++)
                {
                    List<Stone> stones = chunks[x, z].Stones;
                    bool changed = false;
                    for (int i = 0; i < stones.Count; i++)
                    {
                        Stone stone = stones[i];
                        if (stone.Hidden || !padded.Contains(stone.Cell)) continue;
                        stone.Hidden = true;
                        stones[i] = stone;
                        changed = true;
                    }

                    if (changed) Rebuild(x, z);
                }
            }
        }

        // Bufory wielokrotnego użytku przy składaniu fragmentów.
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private readonly List<Vector3> shapeVertices = new List<Vector3>();
        private readonly List<Vector3> shapeNormals = new List<Vector3>();
        private readonly List<Vector2> shapeUvs = new List<Vector2>();
        private readonly List<int> shapeTriangles = new List<int>();

        /// <summary>Składa widoczne kamienie fragmentu: osobno głazy i drobne kamyki.</summary>
        private void Rebuild(int cx, int cz)
        {
            Rebuild(cx, cz, false);
            Rebuild(cx, cz, true);
        }

        private void Rebuild(int cx, int cz, bool pebbles)
        {
            Chunk chunk = chunks[cx, cz];
            int part = pebbles ? 1 : 0;
            vertices.Clear();
            normals.Clear();
            uvs.Clear();
            triangles.Clear();

            foreach (Stone stone in chunk.Stones)
            {
                if (stone.Hidden || (stone.Mesh >= FirstPebbleShape) != pebbles) continue;
                Mesh shape = shapes[stone.Mesh];
                shape.GetVertices(shapeVertices);
                shape.GetNormals(shapeNormals);
                shape.GetUVs(0, shapeUvs);
                shape.GetTriangles(shapeTriangles, 0);
                Matrix4x4 normalMatrix = stone.Matrix.inverse.transpose;
                int start = vertices.Count;
                for (int i = 0; i < shapeVertices.Count; i++)
                {
                    vertices.Add(stone.Matrix.MultiplyPoint3x4(shapeVertices[i]));
                    normals.Add(normalMatrix.MultiplyVector(shapeNormals[i]).normalized);
                    uvs.Add(shapeUvs[i] + stone.UvOffset);
                }

                foreach (int index in shapeTriangles) triangles.Add(start + index);
            }

            if (vertices.Count == 0)
            {
                if (chunk.Filters[part] != null) chunk.Filters[part].gameObject.SetActive(false);
                return;
            }

            if (chunk.Filters[part] == null)
            {
                var go = new GameObject(pebbles ? $"Pebbles {cx},{cz}" : $"Rocks {cx},{cz}");
                go.transform.SetParent(transform, false);
                chunk.Filters[part] = go.AddComponent<MeshFilter>();
                var meshRenderer = go.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = rockMaterial;
                if (pebbles) meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                chunk.Meshes[part] = new Mesh { name = go.name };
                chunk.Filters[part].sharedMesh = chunk.Meshes[part];
            }

            chunk.Filters[part].gameObject.SetActive(true);
            Mesh mesh = chunk.Meshes[part];
            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateTangents(); // do normal mapy skały
            mesh.RecalculateBounds();
        }

        /// <summary>
        /// Kamień bazaltowy: nieregularna bryła (kula z pofałdowaną powierzchnią), kilka płaskich, ostrych przełamań
        /// (jak odłupane ściany skały) i spłaszczony spód. Wspólne wierzchołki – przełamania są płaskie,
        /// a krawędzie lekko zaokrąglone (wygląda naturalniej niż kanciasta kula). UV: dookoła i z góry na dół.
        /// </summary>
        private static Mesh CreateRockMesh(System.Random rng, float roughness, int rings, int segments)
        {
            float R() => (float)rng.NextDouble();
            var offset = new Vector3(R() * 100f, R() * 100f, R() * 100f);

            var vertices = new List<Vector3>();
            var uv = new List<Vector2>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2f * Mathf.PI * (s % segments) / segments;
                    var dir = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta));
                    // Pofałdowanie: szum na dwóch płaszczyznach (wystarczy na nieregularny kształt).
                    float n = Mathf.PerlinNoise(dir.x * 1.6f + offset.x, dir.y * 1.6f + offset.y) * 0.6f
                              + Mathf.PerlinNoise(dir.z * 3.1f + offset.z, dir.x * 3.1f + offset.y) * 0.4f;
                    float radius = 0.5f * (0.82f + (n - 0.5f) * 0.55f * roughness);
                    vertices.Add(dir * radius);
                    uv.Add(new Vector2((float)s / segments * 1.5f, (float)r / rings * 0.75f));
                }
            }

            // Przełamania: wierzchołki po zewnętrznej stronie płaszczyzny są na nią „ścinane”.
            int cuts = 3 + rng.Next(4);
            for (int c = 0; c < cuts; c++)
            {
                Vector3 normal = new Vector3(R() * 2f - 1f, R() * 1.4f - 0.3f, R() * 2f - 1f).normalized;
                float distance = Mathf.Lerp(0.26f, 0.4f, R());
                for (int i = 0; i < vertices.Count; i++)
                {
                    float d = Vector3.Dot(vertices[i], normal);
                    if (d > distance) vertices[i] -= normal * (d - distance);
                }
            }

            // Spłaszczony spód (kamień leży na gruncie).
            for (int i = 0; i < vertices.Count; i++)
            {
                if (vertices[i].y < -0.22f) vertices[i] = new Vector3(vertices[i].x, -0.22f, vertices[i].z);
            }

            var triangles = new List<int>();
            int ring = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            var mesh = new Mesh { name = "Rock" };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            // Szew na długości 0/360°: wspólne normalne po obu stronach (bez widocznej linii).
            Vector3[] normals = mesh.normals;
            for (int r = 0; r <= rings; r++)
            {
                int first = r * ring, last = r * ring + segments;
                Vector3 n = (normals[first] + normals[last]).normalized;
                normals[first] = n;
                normals[last] = n;
            }

            mesh.normals = normals;
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
