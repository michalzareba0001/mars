using System.Collections.Generic;
using MarsColony.Crew;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Model astronauty: biały kombinezon z ciemnoszarymi panelami po bokach, hełm z miedzianą szybką,
    /// rękawice, buty, paski w kolorze specjalizacji i klucz do majsterkowania.
    /// Składa się ze „stawów” (LegL, KneeL, ArmL, ElbowL, Torso…), które porusza AstronautAnimator.
    /// Menu: Mars Colony → Grafika: model astronauty. Podmienia „Model” w Assets/Prefabs/Astronaut.prefab.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class AstronautModelSetup
    {
        private const string MeshFolder = "Assets/Models/Astronaut";
        private const string MaterialFolder = "Assets/Materials/Modules";

        private enum Mat { Suit, Dark, Visor, Accent, Metal }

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

        [MenuItem("Mars Colony/Grafika: model astronauty")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Models", "Astronaut");
            var materials = new Dictionary<Mat, Material>
            {
                [Mat.Suit] = Load("M_Suit"),
                [Mat.Dark] = CreateMaterial("M_SuitDark", new Color(0.17f, 0.17f, 0.19f), 0.1f, 0.3f),
                [Mat.Visor] = CreateMaterial("M_Visor", new Color(0.78f, 0.42f, 0.2f), 0.9f, 0.88f),
                [Mat.Accent] = CreateMaterial("M_SuitAccent", Color.white, 0f, 0.3f),
                [Mat.Metal] = Load("M_DarkMetal")
            };
            materials[Mat.Suit].SetColor("_BaseColor", new Color(0.93f, 0.93f, 0.92f));
            materials[Mat.Suit].SetFloat("_Smoothness", 0.35f);
            EditorUtility.SetDirty(materials[Mat.Suit]);

            var model = new GameObject("Model");

            // ---------- Biodra i nogi ----------
            const float hipY = 0.92f;
            var pelvis = new Part();
            pelvis.Add(Mat.Suit, Box(-0.1f, 0.08f, 0.32f, 0.21f, 0.34f, 0.22f));
            pelvis.Add(Mat.Dark, Box(0.05f, 0.09f, 0.35f, 0.23f, 0.35f, 0.23f)); // pas
            Build(model.transform, "Pelvis", new Vector3(0f, hipY, 0f), pelvis, materials);

            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "L" : "R";
                var thigh = new Part();
                thigh.Add(Mat.Suit, Box(-0.44f, 0f, 0.13f, 0.15f, 0.16f, 0.18f));
                thigh.Add(Mat.Dark, Box(-0.42f, -0.03f, 0.02f, 0.06f, 0.025f, 0.07f, side * 0.075f, -0.02f)); // wąski pas boczny
                Transform leg = Build(model.transform, "Leg" + s, new Vector3(side * 0.095f, hipY, 0f), thigh, materials);

                var shin = new Part();
                shin.Add(Mat.Suit, Box(-0.40f, 0f, 0.11f, 0.13f, 0.13f, 0.15f));
                shin.Add(Mat.Dark, Box(-0.36f, -0.04f, 0.018f, 0.05f, 0.02f, 0.06f, side * 0.062f, -0.02f));
                shin.Add(Mat.Dark, Box(-0.09f, 0.01f, 0.1f, 0.03f, 0.1f, 0.03f, 0f, 0.075f)); // nakolannik
                shin.Add(Mat.Dark, Box(-0.48f, -0.38f, 0.13f, 0.25f, 0.12f, 0.2f, 0f, 0.035f)); // but
                Build(leg, "Knee" + s, new Vector3(0f, -0.44f, 0f), shin, materials);
            }

            // ---------- Tułów, hełm, ręce ----------
            var chest = new Part();
            chest.Add(Mat.Suit, Box(0f, 0.55f, 0.32f, 0.22f, 0.44f, 0.27f));
            foreach (int side in new[] { -1, 1 })
            {
                chest.Add(Mat.Dark, Box(0.03f, 0.5f, 0.025f, 0.09f, 0.03f, 0.11f, side * 0.185f, -0.02f)); // wąskie panele po bokach
            }

            chest.Add(Mat.Dark, Box(0.42f, 0.5f, 0.3f, 0.02f, 0.36f, 0.02f, 0f, 0.13f)); // ciemny karczek z przodu
            chest.Add(Mat.Dark, Box(0.54f, 0.61f, 0.22f, 0.2f, 0.2f, 0.19f)); // kołnierz hełmu
            chest.Add(Mat.Accent, Box(0.33f, 0.37f, 0.16f, 0.02f, 0.16f, 0.02f, 0f, 0.132f)); // pasek na piersi
            chest.Add(Mat.Suit, Box(0.08f, 0.46f, 0.26f, 0.08f, 0.3f, 0.09f, 0f, -0.16f)); // płaski plecak
            Transform torso = Build(model.transform, "Torso", new Vector3(0f, 0.95f, 0f), chest, materials);

            var head = new Part();
            head.Add(Mat.Suit, Ellipsoid(new Vector3(0.17f, 0.185f, 0.18f), Vector3.zero));
            head.Add(Mat.Visor, Ellipsoid(new Vector3(0.145f, 0.125f, 0.12f), new Vector3(0f, 0.005f, 0.08f)));
            Build(torso, "Helmet", new Vector3(0f, 0.74f, 0f), head, materials);

            foreach (int side in new[] { -1, 1 })
            {
                string s = side < 0 ? "L" : "R";
                var upper = new Part();
                upper.Add(Mat.Suit, Box(-0.29f, 0f, 0.1f, 0.11f, 0.12f, 0.13f));
                upper.Add(Mat.Dark, Box(-0.27f, -0.02f, 0.018f, 0.05f, 0.018f, 0.06f, side * 0.058f));
                upper.Add(Mat.Accent, Box(-0.1f, -0.05f, 0.125f, 0.135f, 0.125f, 0.135f)); // opaska w kolorze specjalizacji
                Transform arm = Build(torso, "Arm" + s, new Vector3(side * 0.27f, 0.5f, 0f), upper, materials);

                var lower = new Part();
                lower.Add(Mat.Suit, Box(-0.26f, 0f, 0.09f, 0.1f, 0.1f, 0.11f));
                lower.Add(Mat.Dark, Box(-0.27f, -0.21f, 0.1f, 0.11f, 0.1f, 0.11f)); // mankiet
                lower.Add(Mat.Suit, Box(-0.37f, -0.27f, 0.08f, 0.1f, 0.095f, 0.11f)); // rękawica
                Transform elbow = Build(arm, "Elbow" + s, new Vector3(0f, -0.29f, 0f), lower, materials);

                if (side > 0)
                {
                    // Klucz w prawej dłoni (widoczny przy pracy).
                    var wrench = new Part();
                    wrench.Add(Mat.Metal, Box(-0.24f, 0f, 0.03f, 0.03f, 0.03f, 0.03f));
                    wrench.Add(Mat.Metal, Box(-0.3f, -0.22f, 0.08f, 0.035f, 0.08f, 0.035f));
                    Build(elbow, "Tool", new Vector3(0f, -0.33f, 0.03f), wrench, materials);
                }
            }

            ReplaceInPrefab(model);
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
                string path = $"{MeshFolder}/{mesh.name}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing != null)
                {
                    EditorUtility.CopySerialized(mesh, existing);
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

        // ---------- Bryły ----------

        /// <summary>
        /// Prostopadłościan zwężany ku górze/dołowi: od y0 do y1, wymiary (szer., gł.) na dole i na górze,
        /// przesunięty o (x, z). Płaskie ściany (każda ma własne wierzchołki).
        /// </summary>
        private static Mesh Box(float y0, float y1, float w0, float d0, float w1, float d1, float x = 0f, float z = 0f)
        {
            Vector3 P(float w, float d, float y, int sx, int sz) => new Vector3(x + sx * w * 0.5f, y, z + sz * d * 0.5f);
            Vector3[] b = { P(w0, d0, y0, -1, -1), P(w0, d0, y0, 1, -1), P(w0, d0, y0, 1, 1), P(w0, d0, y0, -1, 1) };
            Vector3[] t = { P(w1, d1, y1, -1, -1), P(w1, d1, y1, 1, -1), P(w1, d1, y1, 1, 1), P(w1, d1, y1, -1, 1) };
            var faces = new List<Vector3[]>
            {
                new[] { b[0], b[1], b[2], b[3] }, new[] { t[0], t[1], t[2], t[3] },
                new[] { b[0], b[1], t[1], t[0] }, new[] { b[1], b[2], t[2], t[1] },
                new[] { b[2], b[3], t[3], t[2] }, new[] { b[3], b[0], t[0], t[3] }
            };
            return FromQuads(faces, new Vector3(x, (y0 + y1) * 0.5f, z));
        }

        /// <summary>Kanciasta elipsoida (hełm, szybka).</summary>
        private static Mesh Ellipsoid(Vector3 radii, Vector3 center)
        {
            const int rings = 6, segments = 10;
            Vector3 Point(int r, int s)
            {
                float phi = Mathf.PI * r / rings, theta = 2f * Mathf.PI * s / segments;
                return center + Vector3.Scale(new Vector3(Mathf.Sin(phi) * Mathf.Cos(theta), Mathf.Cos(phi), Mathf.Sin(phi) * Mathf.Sin(theta)), radii);
            }

            var faces = new List<Vector3[]>();
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s < segments; s++)
                {
                    faces.Add(new[] { Point(r, s), Point(r, s + 1), Point(r + 1, s + 1), Point(r + 1, s) });
                }
            }

            return FromQuads(faces, center);
        }

        /// <summary>Czworokąty → trójkąty skierowane na zewnątrz (od środka bryły), z płaskim cieniowaniem.</summary>
        private static Mesh FromQuads(List<Vector3[]> quads, Vector3 center)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Vector3[] q in quads)
            {
                AddTriangle(vertices, triangles, q[0], q[1], q[2], center);
                AddTriangle(vertices, triangles, q[0], q[2], q[3], center);
            }

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private static void AddTriangle(List<Vector3> vertices, List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 center)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-10f) return; // zdegenerowany (biegun elipsoidy)
            if (Vector3.Dot(normal, (a + b + c) / 3f - center) < 0f) (b, c) = (c, b);
            int start = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles.Add(start);
            triangles.Add(start + 1);
            triangles.Add(start + 2);
        }

        // ---------- Materiały ----------

        private static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{MaterialFolder}/{name}.mat");

        private static Material CreateMaterial(string name, Color color, float metallic, float smoothness)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
