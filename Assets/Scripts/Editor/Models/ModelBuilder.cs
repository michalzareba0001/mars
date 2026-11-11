using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Składanie modeli low-poly z prostych brył (skrzynki, walce, rury między punktami, kopuły, belki).
    ///  - płaskie cieniowanie: każda ściana ma własne wierzchołki (wyraźne krawędzie, styl low-poly),
    ///  - jedna podsiatka na materiał – Mat(material) zwraca jej numer (dodaje nową przy pierwszym użyciu),
    ///  - stos przekształceń (Push/Pop): części można składać we własnym układzie i obracać,
    ///  - ściany podaje się z kierunkiem „na zewnątrz” – kolejność wierzchołków dobiera się sama,
    ///  - UV z rzutu prostopadłego, 1 kafel tekstury = 2 m (jak w VisualSetup), więc skala tekstur
    ///    jest taka sama na wszystkich budynkach.
    /// Jednostki: metry, 1 pole siatki = 1 m. Oś +Z = „na zewnątrz” od złącza (segmenty bazy).
    /// </summary>
    internal class ModelBuilder
    {
        private const float TileMeters = 2f;

        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uvs = new List<Vector2>();
        private readonly List<List<int>> triangles = new List<List<int>>();
        private readonly List<Material> materials = new List<Material>();
        private readonly Stack<Matrix4x4> stack = new Stack<Matrix4x4>();
        private Matrix4x4 matrix = Matrix4x4.identity;

        public IReadOnlyList<Material> Materials => materials;
        public int VertexCount => vertices.Count;

        /// <summary>Numer podsiatki dla materiału (nowa przy pierwszym użyciu).</summary>
        public int Mat(Material material)
        {
            int index = materials.IndexOf(material);
            if (index >= 0) return index;
            materials.Add(material);
            triangles.Add(new List<int>());
            return materials.Count - 1;
        }

        // ---------- Przekształcenia ----------

        public void Push(Vector3 position, Quaternion rotation, Vector3? scale = null)
        {
            stack.Push(matrix);
            matrix *= Matrix4x4.TRS(position, rotation, scale ?? Vector3.one);
        }

        public void Push(Vector3 position, float yawDegrees = 0f) => Push(position, Quaternion.Euler(0f, yawDegrees, 0f));

        public void Pop() => matrix = stack.Pop();

        // ---------- Ściany ----------

        /// <summary>Wielokąt wypukły (wachlarz). outward = w którą stronę ma być widoczny.</summary>
        public void Polygon(int sub, Vector3 outward, params Vector3[] points)
        {
            var world = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++) world[i] = matrix.MultiplyPoint3x4(points[i]);
            Vector3 worldOutward = matrix.MultiplyVector(outward);

            Vector3 normal = Vector3.zero;
            for (int i = 1; i < world.Length - 1; i++) normal += Vector3.Cross(world[i] - world[0], world[i + 1] - world[0]);
            if (normal.sqrMagnitude < 1e-12f) return; // zdegenerowana ściana
            bool flip = Vector3.Dot(normal, worldOutward) < 0f;
            normal = (flip ? -normal : normal).normalized;

            int start = vertices.Count;
            foreach (Vector3 v in world)
            {
                vertices.Add(v);
                normals.Add(normal);
                uvs.Add(PlanarUv(v, normal));
            }

            List<int> list = triangles[sub];
            for (int i = 1; i < world.Length - 1; i++)
            {
                if (flip) list.AddRange(new[] { start, start + i + 1, start + i });
                else list.AddRange(new[] { start, start + i, start + i + 1 });
            }
        }

        public void Quad(int sub, Vector3 outward, Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Polygon(sub, outward, a, b, c, d);

        // ---------- Bryły ----------

        /// <summary>Prostopadłościan (środek, rozmiar).</summary>
        public void Box(int sub, Vector3 center, Vector3 size, bool bottom = false)
        {
            Vector3 h = size / 2f;
            Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
            Quad(sub, Vector3.up, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));
            if (bottom) Quad(sub, Vector3.down, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1));
            Quad(sub, Vector3.back, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1));
            Quad(sub, Vector3.forward, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));
            Quad(sub, Vector3.left, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1));
            Quad(sub, Vector3.right, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));
        }

        /// <summary>Skrzynka ze ściętymi krawędziami pionowymi (ośmiokąt w rzucie) – „bardziej techniczny” kształt.</summary>
        public void ChamferBox(int sub, Vector3 center, Vector3 size, float chamfer, bool bottom = false)
        {
            float hx = size.x / 2f, hz = size.z / 2f, c = Mathf.Min(chamfer, Mathf.Min(hx, hz) * 0.9f);
            var outline = new[]
            {
                new Vector2(-hx + c, -hz), new Vector2(hx - c, -hz), new Vector2(hx, -hz + c), new Vector2(hx, hz - c),
                new Vector2(hx - c, hz), new Vector2(-hx + c, hz), new Vector2(-hx, hz - c), new Vector2(-hx, -hz + c)
            };
            Extrude(sub, center - Vector3.up * size.y / 2f, outline, size.y, true, bottom);
        }

        /// <summary>Wyciąga wypukły obrys (XZ, wokół base) w górę o height.</summary>
        public void Extrude(int sub, Vector3 baseCenter, Vector2[] outline, float height, bool top = true, bool bottom = false)
        {
            int n = outline.Length;
            var low = new Vector3[n];
            var high = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                low[i] = baseCenter + new Vector3(outline[i].x, 0f, outline[i].y);
                high[i] = low[i] + Vector3.up * height;
            }

            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector3 mid = (low[i] + low[j]) / 2f - baseCenter;
                mid.y = 0f;
                Quad(sub, mid, low[i], low[j], high[j], high[i]);
            }

            if (top) Polygon(sub, Vector3.up, high);
            if (bottom) Polygon(sub, Vector3.down, low);
        }

        /// <summary>
        /// Walec / stożek ścięty między punktami a i b (dowolna oś): promień ra przy a, rb przy b.
        /// sides = liczba boków (6–12 w stylu low-poly).
        /// </summary>
        public void Tube(int sub, Vector3 a, Vector3 b, float ra, float rb, int sides, bool capA = true, bool capB = true, float twistDegrees = 0f)
        {
            Vector3 axis = (b - a).normalized;
            Vector3 helper = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(axis, helper).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            var ringA = new Vector3[sides];
            var ringB = new Vector3[sides];
            float twist = twistDegrees * Mathf.Deg2Rad;
            for (int i = 0; i < sides; i++)
            {
                float angle = twist + Mathf.PI * 2f * i / sides;
                Vector3 dir = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                ringA[i] = a + dir * ra;
                ringB[i] = b + dir * rb;
            }

            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                Vector3 outward = (ringA[i] + ringA[j]) / 2f - a;
                outward -= axis * Vector3.Dot(outward, axis);
                if (outward.sqrMagnitude < 1e-8f) outward = (ringB[i] + ringB[j]) / 2f - b;
                if (rb <= 0.0001f) Polygon(sub, outward, ringA[i], ringA[j], b);
                else if (ra <= 0.0001f) Polygon(sub, outward, a, ringB[j], ringB[i]);
                else Quad(sub, outward, ringA[i], ringA[j], ringB[j], ringB[i]);
            }

            if (capA && ra > 0.0001f) Polygon(sub, -axis, ringA);
            if (capB && rb > 0.0001f) Polygon(sub, axis, ringB);
        }

        public void Cylinder(int sub, Vector3 a, Vector3 b, float radius, int sides, bool caps = true) =>
            Tube(sub, a, b, radius, radius, sides, caps, caps);

        /// <summary>Belka o kwadratowym przekroju między punktami (kratownice, nogi, poręcze).</summary>
        public void Beam(int sub, Vector3 a, Vector3 b, float thickness) =>
            Tube(sub, a, b, thickness * 0.7071f, thickness * 0.7071f, 4, true, true, 45f);

        /// <summary>Kopuła (półsfera spłaszczona do height) nad środkiem podstawy.</summary>
        public void Dome(int sub, Vector3 baseCenter, float radius, float height, int sides, int rings)
        {
            for (int r = 0; r < rings; r++)
            {
                float t0 = (float)r / rings * Mathf.PI / 2f, t1 = (float)(r + 1) / rings * Mathf.PI / 2f;
                float r0 = Mathf.Cos(t0) * radius, r1 = Mathf.Cos(t1) * radius;
                float y0 = Mathf.Sin(t0) * height, y1 = Mathf.Sin(t1) * height;
                for (int i = 0; i < sides; i++)
                {
                    float a0 = Mathf.PI * 2f * i / sides, a1 = Mathf.PI * 2f * (i + 1) / sides;
                    Vector3 p00 = baseCenter + new Vector3(Mathf.Cos(a0) * r0, y0, Mathf.Sin(a0) * r0);
                    Vector3 p01 = baseCenter + new Vector3(Mathf.Cos(a1) * r0, y0, Mathf.Sin(a1) * r0);
                    Vector3 p10 = baseCenter + new Vector3(Mathf.Cos(a0) * r1, y1, Mathf.Sin(a0) * r1);
                    Vector3 p11 = baseCenter + new Vector3(Mathf.Cos(a1) * r1, y1, Mathf.Sin(a1) * r1);
                    Vector3 outward = (p00 + p01 + p10 + p11) / 4f - baseCenter;
                    if (r == rings - 1) Polygon(sub, outward, p00, p01, p10);
                    else Quad(sub, outward, p00, p01, p11, p10);
                }
            }
        }

        /// <summary>Kopuła tylko w pasie wysokości t0..t1 (0 = podstawa, 1 = szczyt) – np. pas szyb w kopule.</summary>
        public void DomeBand(int sub, Vector3 baseCenter, float radius, float height, int sides, float t0, float t1, float offset = 0f)
        {
            float a0 = t0 * Mathf.PI / 2f, a1 = t1 * Mathf.PI / 2f;
            float r0 = Mathf.Cos(a0) * radius + offset, r1 = Mathf.Cos(a1) * radius + offset;
            float y0 = Mathf.Sin(a0) * height, y1 = Mathf.Sin(a1) * height;
            for (int i = 0; i < sides; i++)
            {
                float b0 = Mathf.PI * 2f * i / sides, b1 = Mathf.PI * 2f * (i + 1) / sides;
                Vector3 p00 = baseCenter + new Vector3(Mathf.Cos(b0) * r0, y0, Mathf.Sin(b0) * r0);
                Vector3 p01 = baseCenter + new Vector3(Mathf.Cos(b1) * r0, y0, Mathf.Sin(b1) * r0);
                Vector3 p10 = baseCenter + new Vector3(Mathf.Cos(b0) * r1, y1, Mathf.Sin(b0) * r1);
                Vector3 p11 = baseCenter + new Vector3(Mathf.Cos(b1) * r1, y1, Mathf.Sin(b1) * r1);
                Quad(sub, (p00 + p01 + p10 + p11) / 4f - baseCenter, p00, p01, p11, p10);
            }
        }

        // ---------- Zapis ----------

        public void WriteTo(Mesh mesh)
        {
            mesh.Clear();
            mesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.subMeshCount = triangles.Count;
            for (int i = 0; i < triangles.Count; i++) mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
        }

        private static Vector2 PlanarUv(Vector3 v, Vector3 n)
        {
            float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
            Vector2 projected = ay >= ax && ay >= az ? new Vector2(v.x, v.z)
                : ax >= az ? new Vector2(v.z, v.y)
                : new Vector2(v.x, v.y);
            return projected / TileMeters;
        }
    }
}
