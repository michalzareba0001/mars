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

        /// <summary>
        /// Cała gotowa siatka (np. model z FBX) ze wspólnymi wierzchołkami – dużo mniej wierzchołków niż trójkąt
        /// po trójkącie. Działa w bieżącym przekształceniu (Push/Pop).
        /// </summary>
        public void AddMesh(int sub, Vector3[] meshVertices, Vector3[] meshNormals, Vector2[] meshUvs, int[] meshTriangles)
        {
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            int start = vertices.Count;
            for (int i = 0; i < meshVertices.Length; i++)
            {
                vertices.Add(matrix.MultiplyPoint3x4(meshVertices[i]));
                normals.Add(normalMatrix.MultiplyVector(meshNormals[i]).normalized);
                uvs.Add(i < meshUvs.Length ? meshUvs[i] : Vector2.zero);
            }

            List<int> list = triangles[sub];
            foreach (int index in meshTriangles) list.Add(start + index);
        }

        /// <summary>
        /// Trójkąt z gotowej siatki (np. z FBX) z jej normalnymi i UV – kolejność wierzchołków bez zmian.
        /// Działa w bieżącym przekształceniu (Push/Pop).
        /// </summary>
        public void Triangle(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 na, Vector3 nb, Vector3 nc, Vector2 uva, Vector2 uvb, Vector2 uvc)
        {
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            int start = vertices.Count;
            vertices.Add(matrix.MultiplyPoint3x4(a));
            vertices.Add(matrix.MultiplyPoint3x4(b));
            vertices.Add(matrix.MultiplyPoint3x4(c));
            normals.Add(normalMatrix.MultiplyVector(na).normalized);
            normals.Add(normalMatrix.MultiplyVector(nb).normalized);
            normals.Add(normalMatrix.MultiplyVector(nc).normalized);
            uvs.Add(uva);
            uvs.Add(uvb);
            uvs.Add(uvc);
            triangles[sub].AddRange(new[] { start, start + 1, start + 2 });
        }

        /// <summary>
        /// Ściana z własnymi normalnymi w wierzchołkach (gładkie cieniowanie walców i kopuł) i podanymi UV.
        /// Kolejność wierzchołków dobiera się sama według średniej normalnej.
        /// </summary>
        private void SmoothPolygon(int sub, Vector3[] points, Vector3[] pointNormals, Vector2[] pointUvs)
        {
            int n = points.Length;
            var world = new Vector3[n];
            Matrix4x4 normalMatrix = matrix.inverse.transpose;
            Vector3 average = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                world[i] = matrix.MultiplyPoint3x4(points[i]);
                average += normalMatrix.MultiplyVector(pointNormals[i]).normalized;
            }

            Vector3 face = Vector3.zero;
            for (int i = 1; i < n - 1; i++) face += Vector3.Cross(world[i] - world[0], world[i + 1] - world[0]);
            if (face.sqrMagnitude < 1e-14f) return;
            bool flip = Vector3.Dot(face, average) < 0f;

            int start = vertices.Count;
            for (int i = 0; i < n; i++)
            {
                vertices.Add(world[i]);
                normals.Add(normalMatrix.MultiplyVector(pointNormals[i]).normalized);
                uvs.Add(pointUvs[i]);
            }

            List<int> list = triangles[sub];
            for (int i = 1; i < n - 1; i++)
            {
                if (flip) list.AddRange(new[] { start, start + i + 1, start + i });
                else list.AddRange(new[] { start, start + i, start + i + 1 });
            }
        }

        /// <summary>Ile boków ma gładki łuk o danym promieniu: odcinki ok. 8 cm, co najmniej 12, najwyżej 64.</summary>
        private static int SmoothSides(float radius, int requested) =>
            Mathf.Clamp(Mathf.CeilToInt(2f * Mathf.PI * radius / 0.08f), Mathf.Max(requested, 12), 64);

        // ---------- Bryły ----------

        /// <summary>
        /// Szerokość fazki na krawędziach skrzynek (m). Wąska, ścięta krawędź łapie światło jak prawdziwa blacha –
        /// bryły przestają wyglądać jak „pudełka z gry sprzed lat”. 0 = ostre krawędzie.
        /// </summary>
        public float Bevel = 0.025f;

        /// <summary>Walce (od 6 boków) i kopuły (od 8 boków) gładkie i gęstsze zamiast kanciastych.</summary>
        public bool SmoothCurves = true;

        /// <summary>Prostopadłościan (środek, rozmiar) ze sfazowanymi krawędziami.</summary>
        public void Box(int sub, Vector3 center, Vector3 size, bool bottom = false)
        {
            Vector3 h = size / 2f;
            float minDim = Mathf.Min(size.x, Mathf.Min(size.y, size.z));
            float bevel = Mathf.Min(Bevel, minDim * 0.2f);
            if (bevel < 0.004f)
            {
                SharpBox(sub, center, h, bottom);
                return;
            }

            // e = połowa rozmiaru bez fazki. Ściany główne, 12 fazek na krawędziach i 8 trójkątów w narożnikach.
            Vector3 e = h - Vector3.one * bevel;
            Vector3 P(float x, float y, float z) => center + new Vector3(x, y, z);

            // Ściany główne (±X, ±Y, ±Z).
            for (int axis = 0; axis < 3; axis++)
            {
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    if (axis == 1 && sign < 0 && !bottom) continue;
                    var corners = new Vector3[4];
                    for (int k = 0; k < 4; k++)
                    {
                        float u = k == 0 || k == 3 ? -1f : 1f, v = k < 2 ? -1f : 1f;
                        Vector3 p = Vector3.zero;
                        p[axis] = sign * h[axis];
                        p[(axis + 1) % 3] = u * e[(axis + 1) % 3];
                        p[(axis + 2) % 3] = v * e[(axis + 2) % 3];
                        corners[k] = center + p;
                    }

                    Vector3 n = Vector3.zero;
                    n[axis] = sign;
                    Quad(sub, n, corners[0], corners[1], corners[2], corners[3]);
                }
            }

            // Fazki wzdłuż krawędzi: dla każdej pary osi (a, b) i znaków – pas wzdłuż trzeciej osi c.
            for (int a = 0; a < 3; a++)
            {
                int b = (a + 1) % 3, c = (a + 2) % 3;
                for (int sa = -1; sa <= 1; sa += 2)
                {
                    for (int sb = -1; sb <= 1; sb += 2)
                    {
                        Vector3 p0 = Vector3.zero, p1 = Vector3.zero, p2 = Vector3.zero, p3 = Vector3.zero;
                        p0[a] = sa * h[a]; p0[b] = sb * e[b]; p0[c] = -e[c];
                        p1[a] = sa * h[a]; p1[b] = sb * e[b]; p1[c] = e[c];
                        p2[a] = sa * e[a]; p2[b] = sb * h[b]; p2[c] = e[c];
                        p3[a] = sa * e[a]; p3[b] = sb * h[b]; p3[c] = -e[c];
                        Vector3 n = Vector3.zero;
                        n[a] = sa; n[b] = sb;
                        Quad(sub, n, center + p0, center + p1, center + p2, center + p3);
                    }
                }
            }

            // Narożniki.
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sy = -1; sy <= 1; sy += 2)
                {
                    for (int sz = -1; sz <= 1; sz += 2)
                    {
                        Polygon(sub, new Vector3(sx, sy, sz),
                            P(sx * h.x, sy * e.y, sz * e.z), P(sx * e.x, sy * h.y, sz * e.z), P(sx * e.x, sy * e.y, sz * h.z));
                    }
                }
            }
        }

        private void SharpBox(int sub, Vector3 center, Vector3 h, bool bottom)
        {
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
            bool smooth = SmoothCurves && sides >= 6;
            if (smooth) sides = SmoothSides(Mathf.Max(ra, rb), sides);
            Vector3 axis = (b - a).normalized;
            float length = Vector3.Distance(a, b);
            Vector3 helper = Mathf.Abs(Vector3.Dot(axis, Vector3.up)) > 0.9f ? Vector3.right : Vector3.up;
            Vector3 u = Vector3.Cross(axis, helper).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            var ringA = new Vector3[sides + 1];
            var ringB = new Vector3[sides + 1];
            var dirs = new Vector3[sides + 1];
            float twist = twistDegrees * Mathf.Deg2Rad;
            for (int i = 0; i <= sides; i++)
            {
                float angle = twist + Mathf.PI * 2f * i / sides;
                dirs[i] = u * Mathf.Cos(angle) + v * Mathf.Sin(angle);
                ringA[i] = a + dirs[i] * ra;
                ringB[i] = b + dirs[i] * rb;
            }

            if (smooth)
            {
                // Normalna boku stożka: promieniowo, pochylona o różnicę promieni.
                float averageRadius = (ra + rb) * 0.5f;
                for (int i = 0; i < sides; i++)
                {
                    int j = i + 1;
                    Vector3 ni = (dirs[i] * length + axis * (ra - rb)).normalized;
                    Vector3 nj = (dirs[j] * length + axis * (ra - rb)).normalized;
                    float ui = (float)i / sides * 2f * Mathf.PI * averageRadius / TileMeters;
                    float uj = (float)j / sides * 2f * Mathf.PI * averageRadius / TileMeters;
                    float vb = length / TileMeters;
                    if (rb <= 0.0001f)
                    {
                        Vector3 nm = ((dirs[i] + dirs[j]) * 0.5f * length + axis * ra).normalized;
                        SmoothPolygon(sub, new[] { ringA[i], ringA[j], b }, new[] { ni, nj, nm },
                            new[] { new Vector2(ui, 0f), new Vector2(uj, 0f), new Vector2((ui + uj) * 0.5f, vb) });
                    }
                    else if (ra <= 0.0001f)
                    {
                        Vector3 nm = ((dirs[i] + dirs[j]) * 0.5f * length - axis * rb).normalized;
                        SmoothPolygon(sub, new[] { a, ringB[j], ringB[i] }, new[] { nm, nj, ni },
                            new[] { new Vector2((ui + uj) * 0.5f, 0f), new Vector2(uj, vb), new Vector2(ui, vb) });
                    }
                    else
                    {
                        SmoothPolygon(sub, new[] { ringA[i], ringA[j], ringB[j], ringB[i] }, new[] { ni, nj, nj, ni },
                            new[] { new Vector2(ui, 0f), new Vector2(uj, 0f), new Vector2(uj, vb), new Vector2(ui, vb) });
                    }
                }
            }
            else
            {
                for (int i = 0; i < sides; i++)
                {
                    int j = i + 1;
                    Vector3 outward = (ringA[i] + ringA[j]) / 2f - a;
                    outward -= axis * Vector3.Dot(outward, axis);
                    if (outward.sqrMagnitude < 1e-8f) outward = (ringB[i] + ringB[j]) / 2f - b;
                    if (rb <= 0.0001f) Polygon(sub, outward, ringA[i], ringA[j], b);
                    else if (ra <= 0.0001f) Polygon(sub, outward, a, ringB[j], ringB[i]);
                    else Quad(sub, outward, ringA[i], ringA[j], ringB[j], ringB[i]);
                }
            }

            var capRingA = new Vector3[sides];
            var capRingB = new Vector3[sides];
            System.Array.Copy(ringA, capRingA, sides);
            System.Array.Copy(ringB, capRingB, sides);
            if (capA && ra > 0.0001f) Polygon(sub, -axis, capRingA);
            if (capB && rb > 0.0001f) Polygon(sub, axis, capRingB);
        }

        public void Cylinder(int sub, Vector3 a, Vector3 b, float radius, int sides, bool caps = true) =>
            Tube(sub, a, b, radius, radius, sides, caps, caps);

        /// <summary>Belka o kwadratowym przekroju między punktami (kratownice, nogi, poręcze).</summary>
        public void Beam(int sub, Vector3 a, Vector3 b, float thickness) =>
            Tube(sub, a, b, thickness * 0.7071f, thickness * 0.7071f, 4, true, true, 45f);

        /// <summary>Kopuła (półsfera spłaszczona do height) nad środkiem podstawy.</summary>
        public void Dome(int sub, Vector3 baseCenter, float radius, float height, int sides, int rings)
        {
            bool smooth = SmoothCurves && sides >= 8;
            if (smooth)
            {
                sides = SmoothSides(radius, sides);
                rings = Mathf.Max(rings, sides / 4);
            }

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
                    if (smooth)
                    {
                        Vector3 N(float a, float t) =>
                            new Vector3(Mathf.Cos(a) * Mathf.Cos(t) / radius, Mathf.Sin(t) / Mathf.Max(0.001f, height), Mathf.Sin(a) * Mathf.Cos(t) / radius).normalized;
                        Vector2 Uv(Vector3 p) => new Vector2(p.x, p.z) / TileMeters;
                        if (r == rings - 1)
                            SmoothPolygon(sub, new[] { p00, p01, p10 }, new[] { N(a0, t0), N(a1, t0), Vector3.up },
                                new[] { Uv(p00), Uv(p01), Uv(p10) });
                        else
                            SmoothPolygon(sub, new[] { p00, p01, p11, p10 }, new[] { N(a0, t0), N(a1, t0), N(a1, t1), N(a0, t1) },
                                new[] { Uv(p00), Uv(p01), Uv(p11), Uv(p10) });
                        continue;
                    }

                    Vector3 outward = (p00 + p01 + p10 + p11) / 4f - baseCenter;
                    if (r == rings - 1) Polygon(sub, outward, p00, p01, p10);
                    else Quad(sub, outward, p00, p01, p11, p10);
                }
            }
        }

        /// <summary>Kopuła tylko w pasie wysokości t0..t1 (0 = podstawa, 1 = szczyt) – np. pas szyb w kopule.</summary>
        public void DomeBand(int sub, Vector3 baseCenter, float radius, float height, int sides, float t0, float t1, float offset = 0f)
        {
            bool smooth = SmoothCurves && sides >= 8;
            if (smooth) sides = SmoothSides(radius, sides);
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
                if (smooth)
                {
                    Vector3 N(float b, float t) =>
                        new Vector3(Mathf.Cos(b) * Mathf.Cos(t) / radius, Mathf.Sin(t) / Mathf.Max(0.001f, height), Mathf.Sin(b) * Mathf.Cos(t) / radius).normalized;
                    float arc = 2f * Mathf.PI * radius / TileMeters;
                    float u0 = (float)i / sides * arc, u1 = (float)(i + 1) / sides * arc;
                    SmoothPolygon(sub, new[] { p00, p01, p11, p10 }, new[] { N(b0, a0), N(b1, a0), N(b1, a1), N(b0, a1) },
                        new[] { new Vector2(u0, y0 / TileMeters), new Vector2(u1, y0 / TileMeters), new Vector2(u1, y1 / TileMeters), new Vector2(u0, y1 / TileMeters) });
                    continue;
                }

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
