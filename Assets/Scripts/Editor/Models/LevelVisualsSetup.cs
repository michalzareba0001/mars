using System.Collections.Generic;
using MarsColony.Building;
using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Wygląd poziomów budynków: do prefabu każdego budynku z ulepszeniami dokłada wyłączone części
    /// „Level2”, „Level3”... (ModuleRuntime włącza je po ulepszeniu). Części są dopasowane do kształtu
    /// budynku – skrypt szuka prawdziwej powierzchni dachu (najwyższy punkt, płaskie miejsca):
    ///  - poziom 2: maszt anteny z lampą ostrzegawczą i klimatyzator na dachu,
    ///  - poziom 3: antena satelitarna, mały panel słoneczny, drugi klimatyzator i lampy na narożnikach.
    /// Instalacje płaskie (panele, lądowisko, kopalnia...) dostają wyposażenie na krawędziach: lampy,
    /// skrzynkę przyłączeniową, maszt.
    /// Menu: Mars Colony → Modele → Wygląd poziomów (uruchamia się też na końcu „Wszystkie moduły”).
    /// </summary>
    public static class LevelVisualsSetup
    {
        private const string MeshFolder = "Assets/Models/Modules/Levels";
        private const float Step = 0.25f;
        /// <summary>Od tej wysokości punkt uznajemy za dach (niżej jest podest / grunt).</summary>
        private const float MinRoof = 0.45f;

        /// <summary>Instalacje bez „dachu” – wyposażenie stawiamy na krawędziach.</summary>
        private static readonly HashSet<string> EdgeProfile = new HashSet<string>
        {
            "SolarPanels", "LandingPad", "Mine", "WaterExtractor", "FishFarm", "WindTurbine"
        };

        [MenuItem("Mars Colony/Modele/Wygląd poziomów")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Models/Modules", "Levels");

            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ModuleDefinition"))
            {
                var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null || def.Prefab == null || def.MaxLevel < 2) continue;
                if (Build(def)) count++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Mars Colony: wygląd poziomów gotowy ({count} budynków).");
        }

        private static bool Build(ModuleDefinition def)
        {
            string prefabPath = AssetDatabase.GetAssetPath(def.Prefab);
            string name = def.Prefab.name;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);

            // Stare części poziomów usuwamy – budujemy od nowa.
            for (int i = root.transform.childCount - 1; i >= 0; i--)
            {
                Transform child = root.transform.GetChild(i);
                if (child.name.StartsWith("Level")) Object.DestroyImmediate(child.gameObject);
            }

            var surface = new Surface(root);
            float hx = def.Footprint.x / 2f, hz = def.Footprint.y / 2f;
            var layout = new Layout(surface, hx, hz);
            bool edge = EdgeProfile.Contains(name);
            // Wieżowiec (sypialnia): całe wyposażenie poziomów jedzie z dachem w górę – bez lamp przy ziemi.
            bool tower = root.GetComponent<BedroomTower>() != null;

            for (int level = 2; level <= Mathf.Min(def.MaxLevel, 3); level++)
            {
                var b = new ModelBuilder();
                if (edge) EdgeParts(b, layout, level);
                else RoofParts(b, layout, level, !tower);
                if (b.VertexCount == 0) continue;

                string meshPath = $"{MeshFolder}/{name}_L{level}.asset";
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
                if (mesh == null)
                {
                    mesh = new Mesh();
                    AssetDatabase.CreateAsset(mesh, meshPath);
                }

                b.WriteTo(mesh);
                mesh.name = $"{name}_L{level}";
                EditorUtility.SetDirty(mesh);

                var part = new GameObject($"Level{level}", typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(root.transform, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                var materials = new Material[b.Materials.Count];
                for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
                part.GetComponent<MeshRenderer>().sharedMaterials = materials;
                part.SetActive(false); // włącza ModuleRuntime po ulepszeniu
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            return true;
        }

        // =====================================================================
        // Budynki z dachem
        // =====================================================================

        private static void RoofParts(ModelBuilder b, Layout layout, int level, bool cornerLamps)
        {
            float size = Mathf.Clamp(Mathf.Min(layout.Hx, layout.Hz) / 1.2f, 0.8f, 1.6f);
            if (level == 2)
            {
                Antenna(b, layout.Top, 0.7f + size * 0.5f);
                if (layout.Spots.Count > 0) AirUnit(b, layout.Spots[0], size);
                return;
            }

            // Poziom 3 (dokładany do części poziomu 2).
            if (layout.Spots.Count > 1) Dish(b, layout.Spots[1], size);
            else Dish(b, layout.Near(layout.Top, 0.7f), size);
            if (layout.Spots.Count > 2) SolarRack(b, layout.Spots[2], size);
            if (layout.Spots.Count > 3) AirUnit(b, layout.Spots[3], size * 0.85f);
            if (cornerLamps)
            {
                foreach (Vector3 corner in layout.Corners) Lamp(b, corner, 0.35f);
            }
        }

        // =====================================================================
        // Instalacje płaskie (panele, lądowisko...)
        // =====================================================================

        private static void EdgeParts(ModelBuilder b, Layout layout, int level)
        {
            Vector3[] corners = layout.Corners;
            if (level == 2)
            {
                Lamp(b, corners[0], 0.7f);
                Lamp(b, corners[2], 0.7f);
                JunctionBox(b, layout.EdgeMid(-1, 0));
                return;
            }

            Lamp(b, corners[1], 0.7f);
            Lamp(b, corners[3], 0.7f);
            Antenna(b, layout.EdgeMid(1, 0), 1.6f);
            JunctionBox(b, layout.EdgeMid(0, -1));
        }

        // =====================================================================
        // Części
        // =====================================================================

        /// <summary>Maszt z poprzeczkami i lampą ostrzegawczą.</summary>
        private static void Antenna(ModelBuilder b, Vector3 at, float height)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), light = b.Mat(M.Light);
            Vector3 top = at + Vector3.up * height;
            b.Cylinder(dark, at - Vector3.up * 0.1f, at + Vector3.up * 0.08f, 0.09f, 6);
            b.Cylinder(steel, at, top, 0.03f, 5);
            b.Beam(steel, top + new Vector3(-0.18f, -0.25f, 0f), top + new Vector3(0.18f, -0.25f, 0f), 0.025f);
            b.Beam(steel, top + new Vector3(0f, -0.45f, -0.14f), top + new Vector3(0f, -0.45f, 0.14f), 0.025f);
            b.Box(light, top + Vector3.up * 0.05f, new Vector3(0.09f, 0.1f, 0.09f));
        }

        /// <summary>Klimatyzator / wymiennik ciepła: skrzynka z kratką i wentylatorem.</summary>
        private static void AirUnit(ModelBuilder b, Vector3 at, float size)
        {
            int metal = b.Mat(M.Metal), grating = b.Mat(M.Grating), dark = b.Mat(M.Dark);
            Vector3 s = new Vector3(0.6f, 0.32f, 0.45f) * size;
            b.Box(dark, at - Vector3.up * 0.08f, new Vector3(s.x * 1.05f, 0.32f, s.z * 1.05f)); // podstawa (wchodzi w skośny dach)
            b.Box(metal, at + Vector3.up * (0.08f + s.y / 2f), s);
            b.Box(grating, at + Vector3.up * (0.08f + s.y + 0.01f), new Vector3(s.x * 0.8f, 0.02f, s.z * 0.8f));
            b.Cylinder(dark, at + new Vector3(0f, 0.08f + s.y, 0f), at + new Vector3(0f, 0.08f + s.y + 0.05f, 0f), s.z * 0.32f, 8);
        }

        /// <summary>Antena satelitarna na krótkim słupku, skierowana w niebo.</summary>
        private static void Dish(ModelBuilder b, Vector3 at, float size)
        {
            int steel = b.Mat(M.Steel), metal = b.Mat(M.Metal), dark = b.Mat(M.Dark);
            float post = 0.3f * size;
            b.Cylinder(dark, at - Vector3.up * 0.3f, at + Vector3.up * post, 0.05f, 6);
            b.Push(at + Vector3.up * post, Quaternion.Euler(-40f, 35f, 0f));
            // Czasza: rozszerzający się stożek z tarczą (low-poly, dobrze widać ją z góry).
            b.Tube(metal, Vector3.zero, new Vector3(0f, 0.12f * size, 0f), 0.06f * size, 0.36f * size, 10);
            b.Beam(steel, new Vector3(0f, 0.12f * size, 0f), new Vector3(0f, 0.36f * size, 0f), 0.02f);
            b.Box(dark, new Vector3(0f, 0.38f * size, 0f), Vector3.one * 0.05f);
            b.Pop();
        }

        /// <summary>Mały pochylony panel słoneczny na stelażu.</summary>
        private static void SolarRack(ModelBuilder b, Vector3 at, float size)
        {
            int solar = b.Mat(M.Solar), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            float w = 0.9f * size, d = 0.55f * size;
            b.Push(at, 20f);
            b.Beam(steel, new Vector3(-w / 2f, -0.1f, -d / 2f), new Vector3(-w / 2f, 0.12f, -d / 2f), 0.03f);
            b.Beam(steel, new Vector3(w / 2f, -0.1f, -d / 2f), new Vector3(w / 2f, 0.12f, -d / 2f), 0.03f);
            b.Beam(steel, new Vector3(-w / 2f, -0.1f, d / 2f), new Vector3(-w / 2f, 0.32f, d / 2f), 0.03f);
            b.Beam(steel, new Vector3(w / 2f, -0.1f, d / 2f), new Vector3(w / 2f, 0.32f, d / 2f), 0.03f);
            Vector3 a = new Vector3(-w / 2f, 0.14f, -d / 2f), bb = new Vector3(w / 2f, 0.14f, -d / 2f);
            Vector3 c = new Vector3(w / 2f, 0.34f, d / 2f), e = new Vector3(-w / 2f, 0.34f, d / 2f);
            Vector3 normal = Vector3.Cross(e - a, bb - a).normalized;
            if (normal.y < 0f) normal = -normal;
            b.Quad(solar, normal, a, bb, c, e);
            b.Quad(dark, -normal, a - normal * 0.02f, bb - normal * 0.02f, c - normal * 0.02f, e - normal * 0.02f);
            b.Pop();
        }

        /// <summary>Słupek z lampą (narożniki budynku, krawędzie instalacji).</summary>
        private static void Lamp(ModelBuilder b, Vector3 at, float height)
        {
            int dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard), light = b.Mat(M.Light);
            b.Cylinder(hazard, at - Vector3.up * 0.05f, at + Vector3.up * height, 0.035f, 6);
            b.Box(dark, at + Vector3.up * (height + 0.03f), new Vector3(0.1f, 0.06f, 0.1f));
            b.Box(light, at + Vector3.up * (height + 0.09f), new Vector3(0.08f, 0.06f, 0.08f));
        }

        /// <summary>Szafka przyłączeniowa z lampką stanu.</summary>
        private static void JunctionBox(ModelBuilder b, Vector3 at)
        {
            int metal = b.Mat(M.Metal), dark = b.Mat(M.Dark), green = b.Mat(M.StatusGreen);
            b.Box(dark, at + Vector3.up * 0.03f, new Vector3(0.42f, 0.08f, 0.3f));
            b.Box(metal, at + Vector3.up * 0.3f, new Vector3(0.36f, 0.48f, 0.24f));
            b.Box(green, at + new Vector3(0.1f, 0.48f, 0.125f), new Vector3(0.06f, 0.04f, 0.02f));
            b.Cylinder(dark, at + new Vector3(-0.1f, 0.54f, 0f), at + new Vector3(-0.1f, 0.62f, 0f), 0.04f, 6);
        }

        // =====================================================================
        // Powierzchnia modelu i rozmieszczenie
        // =====================================================================

        /// <summary>Trójkąty wszystkich siatek prefabu (bez części poziomów) – do szukania wysokości dachu.</summary>
        private class Surface
        {
            private readonly List<Vector3> tris = new List<Vector3>();

            public Surface(GameObject root)
            {
                Matrix4x4 toRoot = root.transform.worldToLocalMatrix;
                foreach (MeshFilter filter in root.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null || filter.name.StartsWith("Level")) continue;
                    Matrix4x4 m = toRoot * filter.transform.localToWorldMatrix;
                    Vector3[] v = filter.sharedMesh.vertices;
                    int[] t = filter.sharedMesh.triangles;
                    for (int i = 0; i < t.Length; i++) tris.Add(m.MultiplyPoint3x4(v[t[i]]));
                }
            }

            /// <summary>Najwyższy punkt modelu nad (x, z) albo -1, gdy nic tam nie ma.</summary>
            public float HeightAt(float x, float z)
            {
                float best = -1f;
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = tris[i], b = tris[i + 1], c = tris[i + 2];
                    float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z);
                    if (Mathf.Abs(d) < 1e-6f) continue; // ściana pionowa
                    float w1 = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d;
                    float w2 = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d;
                    float w3 = 1f - w1 - w2;
                    if (w1 < -1e-4f || w2 < -1e-4f || w3 < -1e-4f) continue;
                    float y = w1 * a.y + w2 * b.y + w3 * c.y;
                    if (y > best) best = y;
                }

                return best;
            }
        }

        /// <summary>Gdzie postawić części: najwyższy punkt, płaskie miejsca na dachu, narożniki.</summary>
        private class Layout
        {
            public readonly float Hx, Hz;
            public Vector3 Top;
            public readonly List<Vector3> Spots = new List<Vector3>();
            public readonly Vector3[] Corners = new Vector3[4];
            private readonly Surface surface;

            public Layout(Surface surface, float hx, float hz)
            {
                this.surface = surface;
                Hx = hx;
                Hz = hz;

                // Siatka próbek wewnątrz obrysu.
                var samples = new List<(Vector3 p, float flat)>();
                // Części mają ok. 0,5 m – miejsca na nie szukamy dalej od krawędzi (nie wystają poza budynek).
                float margin = Mathf.Min(0.75f, Mathf.Min(hx, hz) * 0.45f);
                Top = new Vector3(0f, -1f, 0f);
                for (float x = -hx + margin; x <= hx - margin + 0.001f; x += Step)
                {
                    for (float z = -hz + margin; z <= hz - margin + 0.001f; z += Step)
                    {
                        float h = surface.HeightAt(x, z);
                        if (h > Top.y) Top = new Vector3(x, h, z);
                        if (h < MinRoof) continue;
                        float flat = 0f;
                        flat = Mathf.Max(flat, Mathf.Abs(surface.HeightAt(x + Step, z) - h));
                        flat = Mathf.Max(flat, Mathf.Abs(surface.HeightAt(x - Step, z) - h));
                        flat = Mathf.Max(flat, Mathf.Abs(surface.HeightAt(x, z + Step) - h));
                        flat = Mathf.Max(flat, Mathf.Abs(surface.HeightAt(x, z - Step) - h));
                        samples.Add((new Vector3(x, h, z), flat));
                    }
                }

                if (Top.y < 0f) Top = Vector3.zero;

                // Najpierw płaskie i wysoko położone miejsca, z dala od masztu i od siebie nawzajem.
                samples.Sort((a, b) =>
                {
                    float sa = a.flat * 4f - a.p.y * 0.3f, sb = b.flat * 4f - b.p.y * 0.3f;
                    return sa.CompareTo(sb);
                });
                float spacing = Mathf.Clamp(Mathf.Min(hx, hz) * 0.8f, 0.9f, 1.8f);
                foreach ((Vector3 p, float flat) in samples)
                {
                    if (Spots.Count >= 4) break;
                    if (Flat(p, Top) < spacing * 0.8f) continue;
                    bool free = true;
                    foreach (Vector3 s in Spots) free &= Flat(p, s) >= spacing;
                    if (free) Spots.Add(p);
                }

                // Narożniki (odrobinę do środka), kolejno: −X−Z, +X−Z, +X+Z, −X+Z.
                float inset = 0.18f;
                Vector2[] xz =
                {
                    new Vector2(-hx + inset, -hz + inset), new Vector2(hx - inset, -hz + inset),
                    new Vector2(hx - inset, hz - inset), new Vector2(-hx + inset, hz - inset)
                };
                for (int i = 0; i < 4; i++) Corners[i] = new Vector3(xz[i].x, Mathf.Max(0f, surface.HeightAt(xz[i].x, xz[i].y)), xz[i].y);
            }

            /// <summary>Środek krawędzi (dx, dz = −1/0/1), na wysokości tego, co tam stoi.</summary>
            public Vector3 EdgeMid(int dx, int dz)
            {
                float x = dx * (Hx - 0.3f), z = dz * (Hz - 0.3f);
                return new Vector3(x, Mathf.Max(0f, surface.HeightAt(x, z)), z);
            }

            /// <summary>Punkt dachu obok podanego (gdy brakuje płaskich miejsc, np. na kopule).</summary>
            public Vector3 Near(Vector3 p, float distance)
            {
                float x = Mathf.Clamp(p.x + distance, -Hx + 0.3f, Hx - 0.3f);
                float z = Mathf.Clamp(p.z - distance * 0.5f, -Hz + 0.3f, Hz - 0.3f);
                return new Vector3(x, Mathf.Max(0f, surface.HeightAt(x, z)), z);
            }

            private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }
    }
}
