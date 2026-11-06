using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Kamienie i głazy rozrzucone po terenie (low-poly, kilka wspólnych siatek).
    /// Gęściej na stromych zboczach i krawędziach kraterów, rzadko na płaskim, wcale w strefie lądowania.
    /// Gdy w danym miejscu stanie budynek, kamienie pod nim znikają.
    /// </summary>
    public class RockScatter : MonoBehaviour
    {
        [SerializeField] private GroundGrid ground;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private Material rockMaterial;
        [SerializeField, Range(0, 2000)] private int rockCount = 420;
        [SerializeField] private int seed = 5;
        [Tooltip("Bez kamieni w tej odległości od środka mapy (strefa lądowania), m")]
        [SerializeField, Min(0f)] private float clearRadius = 17f;

        private readonly List<(Transform rock, Vector2Int cell)> rocks = new List<(Transform, Vector2Int)>();

        private void Start()
        {
            var rng = new System.Random(seed);
            Mesh[] meshes = { CreateRockMesh(rng, 0.8f), CreateRockMesh(rng, 1.1f), CreateRockMesh(rng, 0.6f), CreateRockMesh(rng, 1.3f) };
            Vector3 center = ground.transform.position;

            int placed = 0;
            for (int attempt = 0; attempt < rockCount * 6 && placed < rockCount; attempt++)
            {
                var cell = new Vector2Int(rng.Next(0, grid.Width), rng.Next(0, grid.Depth));
                Vector3 position = grid.CellCenterWorld(cell);
                if (Vector2.Distance(new Vector2(position.x, position.z), new Vector2(center.x, center.z)) < clearRadius) continue;
                if (!grid.IsFree(cell)) continue;

                bool steep = !grid.IsBuildable(cell);
                if (rng.NextDouble() > (steep ? 0.9 : 0.12)) continue;

                // Przesunięcie wewnątrz pola, losowy obrót i rozmiar (na zboczach większe głazy).
                position += new Vector3((float)rng.NextDouble() - 0.5f, 0f, (float)rng.NextDouble() - 0.5f) * grid.CellSize * 0.8f;
                position.y = ground.GetHeight(position.x, position.z);
                float size = Mathf.Lerp(0.15f, steep ? 0.85f : 0.45f, Mathf.Pow((float)rng.NextDouble(), 1.6f));

                var go = new GameObject("Rock");
                go.transform.SetParent(transform, false);
                go.transform.SetPositionAndRotation(position - Vector3.up * size * 0.25f,
                    Quaternion.Euler((float)rng.NextDouble() * 20f, (float)rng.NextDouble() * 360f, (float)rng.NextDouble() * 20f));
                go.transform.localScale = new Vector3(size * (0.8f + (float)rng.NextDouble() * 0.5f), size * 0.7f, size);
                go.AddComponent<MeshFilter>().sharedMesh = meshes[rng.Next(meshes.Length)];
                var meshRenderer = go.AddComponent<MeshRenderer>();
                meshRenderer.sharedMaterial = rockMaterial;
                rocks.Add((go.transform, cell));
                placed++;
            }

            grid.AreaOccupied += HideRocksIn;
        }

        private void OnDestroy()
        {
            if (grid != null) grid.AreaOccupied -= HideRocksIn;
        }

        private void HideRocksIn(RectInt area)
        {
            var padded = new RectInt(area.x - 1, area.y - 1, area.width + 2, area.height + 2);
            foreach ((Transform rock, Vector2Int cell) in rocks)
            {
                if (rock != null && padded.Contains(cell)) rock.gameObject.SetActive(false);
            }
        }

        /// <summary>Kanciasty kamień: kula o kilku ścianach z losowo przesuniętymi wierzchołkami.</summary>
        private static Mesh CreateRockMesh(System.Random rng, float roughness)
        {
            const int rings = 4, segments = 7;
            var points = new Vector3[(rings + 1) * segments];
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s < segments; s++)
                {
                    float theta = 2f * Mathf.PI * s / segments;
                    float radius = 0.5f * (1f + ((float)rng.NextDouble() - 0.5f) * 0.45f * roughness);
                    points[r * segments + s] = new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)) * radius;
                }
            }

            // Płaskie cieniowanie: każdy trójkąt ma własne wierzchołki.
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int s1 = (s + 1) % segments;
                    Vector3 a = points[r * segments + s], b = points[r * segments + s1];
                    Vector3 c = points[(r + 1) * segments + s], d = points[(r + 1) * segments + s1];
                    AddTriangle(vertices, triangles, a, b, c);
                    AddTriangle(vertices, triangles, b, d, c);
                }
            }

            var mesh = new Mesh { name = "Rock" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c)
        {
            // Ściana skierowana na zewnątrz kamienia (od środka).
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (Vector3.Dot(normal, (a + b + c) / 3f) < 0f) (b, c) = (c, b);
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }
    }
}
