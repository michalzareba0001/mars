using System.Collections.Generic;
using MarsColony.Crew;
using MarsColony.World;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Model astronauty (realistyczny skafander): gładkie, zaokrąglone bryły z fakturą tkaniny, hełm ze złotą
    /// lustrzaną szybą i lampkami, panel sterowania na piersi z przewodami do plecaka podtrzymywania życia,
    /// metalowe łożyska w barkach, nadgarstkach i pasie, ciemne rękawice, masywne buty, opaski w kolorze specjalizacji.
    /// Składa się ze „stawów” (LegL, KneeL, ArmL, ElbowL, Torso, Helmet…), które porusza AstronautAnimator.
    /// Menu: Mars Colony → Grafika: model astronauty. Podmienia „Model” w Assets/Prefabs/Astronaut.prefab.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class AstronautModelSetup
    {
        private const string MeshFolder = "Assets/Models/Astronaut";
        private const string MaterialFolder = "Assets/Materials/Modules";
        private const string FabricNormalPath = "Assets/Textures/T_SuitFabric_N.png";

        private enum Mat { Suit, Dark, Visor, Accent, Metal, Light }

        /// <summary>Części jednego stawu, pogrupowane według materiału (każda grupa = jedna siatka).</summary>
        private class Part
        {
            public readonly Dictionary<Mat, List<CombineInstance>> Pieces = new Dictionary<Mat, List<CombineInstance>>();

            public void Add(Mat material, Mesh mesh)
            {
                if (!Pieces.TryGetValue(material, out List<CombineInstance> list)) Pieces[material] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mesh, transform = Matrix4x4.identity });
            }
        }

        /// <summary>Przekrój bryły: wysokość, połowa szerokości (X) i głębokości (Z), przesunięcie środka.</summary>
        private struct Section
        {
            public float Y, W, D, X, Z;
            public Section(float y, float w, float d, float x = 0f, float z = 0f) { Y = y; W = w; D = d; X = x; Z = z; }
        }

        [MenuItem("Mars Colony/Grafika: model astronauty")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Models", "Astronaut");
            Texture2D fabric = CreateFabricNormal();
            var materials = new Dictionary<Mat, Material>
            {
                [Mat.Suit] = CreateMaterial("M_Suit", new Color(0.9f, 0.9f, 0.88f), 0f, 0.3f, fabric, 0.35f),
                [Mat.Dark] = CreateMaterial("M_SuitDark", new Color(0.16f, 0.16f, 0.18f), 0.1f, 0.35f, fabric, 0.5f),
                [Mat.Visor] = CreateMaterial("M_Visor", new Color(1f, 0.84f, 0.5f), 1f, 0.96f, null, 0f),
                [Mat.Accent] = CreateMaterial("M_SuitAccent", Color.white, 0.05f, 0.45f, null, 0f),
                [Mat.Metal] = Load("M_Steel"),
                [Mat.Light] = Load("M_Light")
            };

            var model = new GameObject("Model");

            // ---------- Biodra i nogi ----------
            const float hipY = 0.92f;
            var pelvis = new Part();
            pelvis.Add(Mat.Suit, Loft(2.6f, new Section(-0.13f, 0.13f, 0.1f), new Section(-0.06f, 0.165f, 0.115f), new Section(0.0f, 0.172f, 0.12f), new Section(0.06f, 0.165f, 0.118f)));
            pelvis.Add(Mat.Dark, Loft(2.6f, new Section(0.04f, 0.172f, 0.126f), new Section(0.1f, 0.17f, 0.124f))); // pas
            pelvis.Add(Mat.Metal, Ring(new Vector3(0f, 0.11f, 0f), 0.15f, 0.018f, Vector3.up)); // łożysko w pasie
            Build(model.transform, "Pelvis", new Vector3(0f, hipY, 0f), pelvis, materials);

            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "L" : "R";
                var thigh = new Part();
                thigh.Add(Mat.Suit, Loft(2.1f, new Section(-0.43f, 0.06f, 0.066f), new Section(-0.34f, 0.07f, 0.078f), new Section(-0.2f, 0.082f, 0.09f), new Section(-0.06f, 0.088f, 0.096f), new Section(0.03f, 0.084f, 0.092f)));
                thigh.Add(Mat.Dark, Loft(2.1f, new Section(-0.21f, 0.084f, 0.092f), new Section(-0.17f, 0.086f, 0.094f))); // ściągacz na udzie
                Transform leg = Build(model.transform, "Leg" + s, new Vector3(side * 0.095f, hipY, 0f), thigh, materials);

                var shin = new Part();
                shin.Add(Mat.Dark, Sphere(new Vector3(0f, -0.02f, 0.05f), new Vector3(0.055f, 0.065f, 0.035f))); // nakolannik
                shin.Add(Mat.Suit, Loft(2.1f, new Section(-0.3f, 0.054f, 0.06f), new Section(-0.2f, 0.06f, 0.07f), new Section(-0.1f, 0.064f, 0.074f), new Section(-0.03f, 0.06f, 0.066f), new Section(0.03f, 0.062f, 0.068f)));
                // Harmonijka kolana (karbowane przegięcie skafandra).
                shin.Add(Mat.Dark, Ring(new Vector3(0f, 0.0f, 0f), 0.062f, 0.011f, Vector3.up));
                shin.Add(Mat.Dark, Ring(new Vector3(0f, -0.028f, 0f), 0.061f, 0.011f, Vector3.up));
                // But: cholewka, nosek, gruba podeszwa.
                shin.Add(Mat.Suit, Loft(2.6f, new Section(-0.43f, 0.072f, 0.08f, 0f, 0.005f), new Section(-0.36f, 0.07f, 0.078f), new Section(-0.28f, 0.064f, 0.07f)));
                shin.Add(Mat.Dark, Loft(2.6f, new Section(-0.465f, 0.072f, 0.13f, 0f, 0.035f), new Section(-0.41f, 0.068f, 0.12f, 0f, 0.035f)));
                shin.Add(Mat.Dark, Loft(4f, new Section(-0.48f, 0.075f, 0.135f, 0f, 0.035f), new Section(-0.462f, 0.076f, 0.136f, 0f, 0.035f)));
                Build(leg, "Knee" + s, new Vector3(0f, -0.44f, 0f), shin, materials);
            }

            // ---------- Tułów, plecak, hełm ----------
            var chest = new Part();
            chest.Add(Mat.Suit, Loft(2.7f, new Section(0f, 0.15f, 0.112f), new Section(0.12f, 0.16f, 0.122f), new Section(0.28f, 0.185f, 0.135f), new Section(0.42f, 0.2f, 0.142f),
                new Section(0.53f, 0.195f, 0.138f), new Section(0.6f, 0.17f, 0.12f), new Section(0.65f, 0.12f, 0.095f)));
            foreach (int side in new[] { -1, 1 })
            {
                chest.Add(Mat.Suit, Sphere(new Vector3(side * 0.205f, 0.53f, 0f), new Vector3(0.085f, 0.085f, 0.09f))); // bark
                chest.Add(Mat.Dark, Loft(3f, new Section(0.18f, 0.02f, 0.06f, side * 0.17f), new Section(0.42f, 0.02f, 0.07f, side * 0.195f))); // panel boczny
                // Przewody z panelu na piersi do plecaka.
                Vector3 a = new Vector3(side * 0.09f, 0.36f, 0.17f), m = new Vector3(side * 0.215f, 0.38f, 0.06f), b = new Vector3(side * 0.17f, 0.46f, -0.15f);
                chest.Add(Mat.Dark, Hose(a, m, 0.016f));
                chest.Add(Mat.Dark, Hose(m, b, 0.016f));
            }

            // Panel sterowania na piersi (DCM) z przyciskami i lampką.
            chest.Add(Mat.Dark, Loft(4f, new Section(0.29f, 0.11f, 0.035f, 0f, 0.165f), new Section(0.43f, 0.11f, 0.035f, 0f, 0.16f)));
            chest.Add(Mat.Light, Box(0.39f, 0.405f, 0.03f, 0.01f, 0.03f, 0.01f, -0.05f, 0.198f));
            chest.Add(Mat.Accent, Box(0.39f, 0.405f, 0.03f, 0.01f, 0.03f, 0.01f, 0.05f, 0.198f));
            chest.Add(Mat.Metal, Box(0.32f, 0.36f, 0.12f, 0.01f, 0.12f, 0.01f, 0f, 0.198f));
            chest.Add(Mat.Metal, Ring(new Vector3(0f, 0.66f, 0f), 0.125f, 0.022f, Vector3.up)); // pierścień szyi

            // Plecak podtrzymywania życia (PLSS): duża zaokrąglona skrzynia z boczną płytą i anteną.
            chest.Add(Mat.Suit, Loft(4.5f, new Section(0.16f, 0.19f, 0.085f, 0f, -0.23f), new Section(0.62f, 0.19f, 0.09f, 0f, -0.23f), new Section(0.66f, 0.17f, 0.075f, 0f, -0.225f)));
            chest.Add(Mat.Dark, Loft(4.5f, new Section(0.2f, 0.15f, 0.012f, 0f, -0.322f), new Section(0.55f, 0.15f, 0.012f, 0f, -0.322f)));
            chest.Add(Mat.Accent, Loft(4.5f, new Section(0.57f, 0.192f, 0.092f, 0f, -0.23f), new Section(0.6f, 0.192f, 0.092f, 0f, -0.23f)));
            chest.Add(Mat.Metal, Hose(new Vector3(0.13f, 0.66f, -0.25f), new Vector3(0.13f, 0.86f, -0.25f), 0.006f));
            chest.Add(Mat.Light, Box(0.86f, 0.88f, 0.014f, 0.014f, 0.014f, 0.014f, 0.13f, -0.25f));
            Transform torso = Build(model.transform, "Torso", new Vector3(0f, 0.95f, 0f), chest, materials);

            var head = new Part();
            head.Add(Mat.Suit, Sphere(new Vector3(0f, 0.01f, -0.01f), new Vector3(0.165f, 0.175f, 0.17f)));
            head.Add(Mat.Visor, Sphere(new Vector3(0f, 0f, 0.045f), new Vector3(0.148f, 0.125f, 0.14f)));
            head.Add(Mat.Metal, Ring(new Vector3(0f, -0.115f, 0f), 0.13f, 0.02f, Vector3.up));
            foreach (int side in new[] { -1, 1 })
            {
                head.Add(Mat.Dark, Box(0.04f, 0.1f, 0.035f, 0.05f, 0.035f, 0.05f, side * 0.15f, 0.05f)); // obudowa lampy
                head.Add(Mat.Light, Box(0.05f, 0.09f, 0.025f, 0.012f, 0.025f, 0.012f, side * 0.15f, 0.08f));
            }

            Build(torso, "Helmet", new Vector3(0f, 0.74f, 0f), head, materials);

            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "L" : "R";
                var upper = new Part();
                upper.Add(Mat.Metal, Ring(new Vector3(0f, -0.01f, 0f), 0.072f, 0.014f, Vector3.up)); // łożysko barku
                upper.Add(Mat.Suit, Loft(2.1f, new Section(-0.29f, 0.052f, 0.056f), new Section(-0.2f, 0.06f, 0.064f), new Section(-0.1f, 0.066f, 0.07f), new Section(0.02f, 0.068f, 0.072f)));
                upper.Add(Mat.Accent, Loft(2.1f, new Section(-0.12f, 0.067f, 0.071f), new Section(-0.06f, 0.069f, 0.073f))); // opaska specjalizacji
                Transform arm = Build(torso, "Arm" + s, new Vector3(side * 0.27f, 0.5f, 0f), upper, materials);

                var lower = new Part();
                lower.Add(Mat.Suit, Loft(2.1f, new Section(-0.22f, 0.046f, 0.05f), new Section(-0.12f, 0.054f, 0.058f), new Section(-0.03f, 0.056f, 0.06f), new Section(0.02f, 0.054f, 0.058f)));
                lower.Add(Mat.Dark, Ring(new Vector3(0f, 0.0f, 0f), 0.056f, 0.01f, Vector3.up)); // harmonijka łokcia
                lower.Add(Mat.Dark, Ring(new Vector3(0f, -0.024f, 0f), 0.055f, 0.01f, Vector3.up));
                lower.Add(Mat.Metal, Ring(new Vector3(0f, -0.225f, 0f), 0.054f, 0.012f, Vector3.up)); // łożysko nadgarstka
                // Rękawica: dłoń i palce.
                lower.Add(Mat.Dark, Loft(3f, new Section(-0.32f, 0.032f, 0.05f), new Section(-0.27f, 0.04f, 0.056f), new Section(-0.23f, 0.044f, 0.052f)));
                lower.Add(Mat.Dark, Loft(3f, new Section(-0.37f, 0.024f, 0.04f, 0f, 0.008f), new Section(-0.32f, 0.03f, 0.047f, 0f, 0.004f)));
                lower.Add(Mat.Dark, Loft(2.5f, new Section(-0.32f, 0.014f, 0.014f, side * -0.005f, 0.045f), new Section(-0.27f, 0.016f, 0.016f, side * -0.01f, 0.04f))); // kciuk
                Transform elbow = Build(arm, "Elbow" + s, new Vector3(0f, -0.29f, 0f), lower, materials);

                if (side > 0)
                {
                    // Klucz w prawej dłoni (widoczny przy pracy).
                    var wrench = new Part();
                    wrench.Add(Mat.Metal, Box(-0.24f, 0f, 0.025f, 0.025f, 0.025f, 0.025f));
                    wrench.Add(Mat.Metal, Box(-0.3f, -0.22f, 0.07f, 0.03f, 0.07f, 0.03f));
                    Build(elbow, "Tool", new Vector3(0f, -0.33f, 0.03f), wrench, materials);
                }
            }

            ReplaceInPrefab(model);
            if (BlenderModels.HasAstronaut) BlenderModels.Astronaut(); // siatki z Blendera na tych samych stawach
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: nowy model astronauty gotowy.");
        }

        // ---------- Składanie ----------

        /// <summary>Staw: pusty obiekt w miejscu przegubu + po jednej siatce na każdy materiał.</summary>
        private static Transform Build(Transform parent, string name, Vector3 localPosition, Part part,
            Dictionary<Mat, Material> materials)
        {
            var joint = new GameObject(name).transform;
            joint.SetParent(parent, false);
            joint.localPosition = localPosition;

            foreach (KeyValuePair<Mat, List<CombineInstance>> group in part.Pieces)
            {
                var mesh = new Mesh { name = $"Astronaut_{name}_{group.Key}" };
                mesh.CombineMeshes(group.Value.ToArray(), true, true);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                string path = $"{MeshFolder}/{mesh.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    // Nadpisujemy dane istniejącej siatki (ten sam plik – prefab dalej na nią wskazuje).
                    // CopySerialized nie odświeża siatki na karcie graficznej, dlatego kopiujemy dane wprost.
                    existing.Clear();
                    existing.indexFormat = mesh.indexFormat;
                    existing.SetVertices(mesh.vertices);
                    existing.SetNormals(mesh.normals);
                    existing.SetTangents(mesh.tangents);
                    existing.SetUVs(0, mesh.uv);
                    existing.subMeshCount = 1;
                    existing.SetTriangles(mesh.triangles, 0);
                    existing.RecalculateBounds();
                    existing.name = mesh.name;
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(mesh);
                    mesh = existing;
                }
                else
                {
                    AssetDatabase.CreateAsset(mesh, path);
                }

                // Nazwa „Accent…” – Astronaut koloruje te części kolorem specjalizacji.
                var piece = new GameObject(group.Key == Mat.Accent ? $"Accent_{name}" : $"{name}_{group.Key}");
                piece.transform.SetParent(joint, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterial = materials[group.Key];
            }

            return joint;
        }

        private static void ReplaceInPrefab(GameObject model)
        {
            const string prefabPath = "Assets/Prefabs/Astronaut.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform old = root.transform.Find("Model");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            model.transform.SetParent(root.transform, false);
            model.transform.SetAsFirstSibling();
            if (root.GetComponent<AstronautAnimator>() == null) root.AddComponent<AstronautAnimator>();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        // ---------- Bryły (gładkie, z UV do tekstury tkaniny) ----------

        /// <summary>
        /// Bryła „wyciągnięta” przez kolejne przekroje (od dołu do góry). Przekrój to zaokrąglony prostokąt
        /// (superelipsa: wykładnik 2 = elipsa, 4 = prawie prostokąt). Boki gładkie, denka płaskie.
        /// </summary>
        private static Mesh Loft(float exponent, params Section[] sections)
        {
            const int segments = 18;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            float power = 2f / exponent;

            Vector3 Point(Section s, int i)
            {
                float angle = 2f * Mathf.PI * i / segments;
                float c = Mathf.Cos(angle), sn = Mathf.Sin(angle);
                float x = Mathf.Sign(c) * Mathf.Pow(Mathf.Abs(c), power) * s.W;
                float z = Mathf.Sign(sn) * Mathf.Pow(Mathf.Abs(sn), power) * s.D;
                return new Vector3(s.X + x, s.Y, s.Z + z);
            }

            for (int r = 0; r < sections.Length; r++)
            {
                for (int i = 0; i <= segments; i++)
                {
                    vertices.Add(Point(sections[r], i));
                    uvs.Add(new Vector2((float)i / segments * 2f, sections[r].Y * 3f));
                }
            }

            int ring = segments + 1;
            for (int r = 0; r < sections.Length - 1; r++)
            {
                for (int i = 0; i < segments; i++)
                {
                    int a = r * ring + i, b = a + 1, c = a + ring, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            // Denka: osobne wierzchołki (ostra krawędź), wachlarz od środka.
            AddCap(sections[0], false);
            AddCap(sections[sections.Length - 1], true);
            void AddCap(Section s, bool top)
            {
                int center = vertices.Count;
                vertices.Add(new Vector3(s.X, s.Y, s.Z));
                uvs.Add(new Vector2(0.5f, 0.5f));
                for (int i = 0; i <= segments; i++)
                {
                    Vector3 p = Point(s, i);
                    vertices.Add(p);
                    uvs.Add(new Vector2((p.x - s.X) * 3f, (p.z - s.Z) * 3f));
                }

                for (int i = 0; i < segments; i++)
                {
                    int a = center + 1 + i, b = a + 1;
                    if (top) triangles.AddRange(new[] { center, b, a });
                    else triangles.AddRange(new[] { center, a, b });
                }
            }

            return Finish(vertices, uvs, triangles);
        }

        /// <summary>Gładka elipsoida (hełm, szybka, barki, nakolanniki).</summary>
        private static Mesh Sphere(Vector3 center, Vector3 radii)
        {
            const int rings = 12, segments = 20;
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int r = 0; r <= rings; r++)
            {
                float phi = Mathf.PI * r / rings;
                for (int s = 0; s <= segments; s++)
                {
                    float theta = 2f * Mathf.PI * s / segments;
                    var unit = new Vector3(Mathf.Sin(phi) * Mathf.Sin(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Cos(theta));
                    vertices.Add(center + Vector3.Scale(unit, radii));
                    uvs.Add(new Vector2((float)s / segments * 2f, (float)r / rings));
                }
            }

            int ring = segments + 1;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    int a = r * ring + s, b = a + 1, c = a + ring, d = c + 1;
                    triangles.AddRange(new[] { a, c, b, b, c, d });
                }
            }

            return Finish(vertices, uvs, triangles);
        }

        /// <summary>Pierścień (torus) wokół osi – łożyska w stawach, kołnierz hełmu.</summary>
        private static Mesh Ring(Vector3 center, float radius, float tube, Vector3 axis)
        {
            const int major = 20, minor = 6;
            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, axis);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int i = 0; i <= major; i++)
            {
                float a = 2f * Mathf.PI * i / major;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int j = 0; j <= minor; j++)
                {
                    float b = 2f * Mathf.PI * j / minor;
                    Vector3 p = dir * (radius + Mathf.Cos(b) * tube) + Vector3.up * Mathf.Sin(b) * tube;
                    vertices.Add(center + rotation * p);
                    uvs.Add(new Vector2((float)i / major * 4f, (float)j / minor));
                }
            }

            int row = minor + 1;
            for (int i = 0; i < major; i++)
            {
                for (int j = 0; j < minor; j++)
                {
                    int a = i * row + j, b = a + 1, c = a + row, d = c + 1;
                    triangles.AddRange(new[] { a, b, c, b, d, c });
                }
            }

            return Finish(vertices, uvs, triangles);
        }

        /// <summary>Przewód (walec) między dwoma punktami.</summary>
        private static Mesh Hose(Vector3 from, Vector3 to, float radius)
        {
            const int segments = 8;
            Vector3 axis = (to - from).normalized;
            Vector3 u = Vector3.Cross(axis, Mathf.Abs(axis.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
            Vector3 v = Vector3.Cross(axis, u);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            for (int end = 0; end < 2; end++)
            {
                Vector3 c = end == 0 ? from : to;
                for (int i = 0; i <= segments; i++)
                {
                    float a = 2f * Mathf.PI * i / segments;
                    vertices.Add(c + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * radius);
                    uvs.Add(new Vector2((float)i / segments, end));
                }
            }

            int ring = segments + 1;
            for (int i = 0; i < segments; i++)
            {
                int a = i, b = i + 1, c = a + ring, d = b + ring;
                triangles.AddRange(new[] { a, b, c, b, d, c });
            }

            Mesh mesh = Finish(vertices, uvs, triangles);
            return mesh;
        }

        /// <summary>Mała kanciasta skrzynka (przyciski, lampki) – od y0 do y1, wymiary na dole i na górze.</summary>
        private static Mesh Box(float y0, float y1, float w0, float d0, float w1, float d1, float x = 0f, float z = 0f)
        {
            Vector3 P(float w, float d, float y, int sx, int sz) => new Vector3(x + sx * w * 0.5f, y, z + sz * d * 0.5f);
            Vector3[] b = { P(w0, d0, y0, -1, -1), P(w0, d0, y0, 1, -1), P(w0, d0, y0, 1, 1), P(w0, d0, y0, -1, 1) };
            Vector3[] t = { P(w1, d1, y1, -1, -1), P(w1, d1, y1, 1, -1), P(w1, d1, y1, 1, 1), P(w1, d1, y1, -1, 1) };
            Vector3[][] faces =
            {
                new[] { b[0], b[1], b[2], b[3] }, new[] { t[0], t[1], t[2], t[3] },
                new[] { b[0], b[1], t[1], t[0] }, new[] { b[1], b[2], t[2], t[1] },
                new[] { b[2], b[3], t[3], t[2] }, new[] { b[3], b[0], t[0], t[3] }
            };
            var center = new Vector3(x, (y0 + y1) * 0.5f, z);
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            foreach (Vector3[] q in faces)
            {
                foreach ((Vector3 p0, Vector3 p1, Vector3 p2) in new[] { (q[0], q[1], q[2]), (q[0], q[2], q[3]) })
                {
                    Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                    if (n.sqrMagnitude < 1e-12f) continue;
                    bool flip = Vector3.Dot(n, (p0 + p1 + p2) / 3f - center) < 0f;
                    int start = vertices.Count;
                    vertices.Add(p0);
                    vertices.Add(flip ? p2 : p1);
                    vertices.Add(flip ? p1 : p2);
                    uvs.Add(Vector2.zero);
                    uvs.Add(Vector2.right);
                    uvs.Add(Vector2.one);
                    triangles.AddRange(new[] { start, start + 1, start + 2 });
                }
            }

            return Finish(vertices, uvs, triangles);
        }

        private static Mesh Finish(List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            return mesh;
        }

        // ---------- Materiały i faktura tkaniny ----------

        private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat");

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness, Texture2D normal, float bump)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetTexture("_BaseMap", null);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
            }
            else
            {
                material.SetTexture("_BumpMap", null);
                material.DisableKeyword("_NORMALMAP");
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Faktura tkaniny skafandra: poziome fałdy, przeszycia i drobny splot (normal map, powtarza się bez szwów).</summary>
        private static Texture2D CreateFabricNormal()
        {
            const int size = 256;
            var height = new float[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size, v = (float)y / size;
                    float folds = Mathf.Sin((v * 6f + TileableNoise.Fbm(u * 2f, v * 2f, 2, 3, 11) * 1.2f) * Mathf.PI * 2f) * 0.5f + 0.5f;
                    float wrinkles = TileableNoise.Fbm(u * 8f, v * 4f, 8, 3, 13);
                    float seam = Mathf.Abs(Mathf.Repeat(v * 3f, 1f) - 0.5f) < 0.02f ? -0.4f : 0f;
                    float weave = ((x + y) % 4 < 2 ? 0.05f : 0f);
                    height[y * size + x] = folds * 0.15f + wrinkles * 0.6f + seam + weave;
                }
            }

            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hl = height[y * size + (x + size - 1) % size], hr = height[y * size + (x + 1) % size];
                    float hd = height[((y + size - 1) % size) * size + x], hu = height[((y + 1) % size) * size + x];
                    var n = new Vector3((hl - hr) * 3f, (hd - hu) * 3f, 1f).normalized;
                    pixels[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(FabricNormalPath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(FabricNormalPath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(FabricNormalPath);
            importer.textureType = TextureImporterType.NormalMap;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(FabricNormalPath);
        }
    }
}
