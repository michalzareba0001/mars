using System.Collections.Generic;
using MarsColony.Building;
using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Wygląd poziomów budynków: do prefabu każdego budynku z ulepszeniami dokłada wyłączone części
    /// „Level2”, „Level3”… (ModuleRuntime włącza je po ulepszeniu – kolejne poziomy dokładają się do poprzednich).
    /// Każdy poziom ma wyraźnie zmieniać sylwetkę budynku widzianego z góry:
    ///  - poziom 2 „rozbudowa”: nadbudówka na dachu (kabina z oknami), barierka dookoła płaskiego dachu z drabiną,
    ///    maszt z lampą, klimatyzator,
    ///  - poziom 3 „pełne wyposażenie”: duże radiatory, kratownicowa wieża łączności z anteną i czerwonym światłem,
    ///    zadaszenie z paneli słonecznych, reflektory na narożnikach,
    ///  - poziom 4–5 (np. ambulatorium): ogródek pod szkłem na dachu, duża antena na wieżyczce.
    /// Osobne zestawy: budynki szklane i instalacje (wyposażenie na ziemi), rakieta (zbiorniki recyklingu,
    /// wieża serwisowa), lądowisko (światła podejścia, kabina kontroli, maszty z reflektorami).
    /// Części dopasowują się do kształtu budynku – skrypt szuka prawdziwej powierzchni dachu.
    /// Menu: Mars Colony → Modele → Wygląd poziomów (uruchamia się też na końcu „Wszystkie moduły”).
    /// Podgląd: Mars Colony → Grafika: galeria poziomów.
    /// </summary>
    public static class LevelVisualsSetup
    {
        private const string MeshFolder = "Assets/Models/Modules/Levels";
        private const float Step = 0.25f;
        /// <summary>Od tej wysokości punkt uznajemy za dach (niżej jest podest / grunt).</summary>
        private const float MinRoof = 0.45f;

        /// <summary>Instalacje i budynki szklane – wyposażenie stawiamy na ziemi, przy krawędziach.</summary>
        private static readonly HashSet<string> GroundProfile = new HashSet<string>
        {
            "SolarPanels", "Mine", "WaterExtractor", "FishFarm", "WindTurbine", "Greenhouse", "ObservationDeck",
            "ChickenCoop", "Composter", "Battery", "WeatherStation", "OxygenTank", "WaterTower"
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

        /// <summary>Wygląd poziomów tylko wybranych budynków (np. nowy budynek – bez przebudowy wszystkich).</summary>
        public static void RunFor(params string[] modules)
        {
            if (!AssetDatabase.IsValidFolder(MeshFolder)) AssetDatabase.CreateFolder("Assets/Models/Modules", "Levels");
            foreach (string file in modules)
            {
                var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{file}.asset");
                if (def != null && def.Prefab != null && def.MaxLevel >= 2) Build(def);
            }

            AssetDatabase.SaveAssets();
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
                if (child.name.StartsWith("Level") || child.name == "Details") Object.DestroyImmediate(child.gameObject);
            }

            var surface = new Surface(root);
            float hx = def.Footprint.x / 2f, hz = def.Footprint.y / 2f;
            var layout = new Layout(surface, hx, hz);
            bool tower = root.GetComponent<BedroomTower>() != null;
            bool rocket = root.GetComponent<Rocket>() != null || def.name == "Rocket";

            for (int level = 2; level <= Mathf.Min(def.MaxLevel, 5); level++)
            {
                var b = new ModelBuilder();
                if (def.name == "Cemetery") CemeteryParts(b, level);
                else if (def.name == "ScienceCenter") ModuleModels.ScienceCenterFloor(b, level); // kolejne piętra
                else if (rocket) RocketParts(b, layout, level);
                else if (def.name == "LandingPad") PadParts(b, layout, level);
                else if (GroundProfile.Contains(def.name)) GroundParts(b, layout, level);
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
                if (def.name == "Cemetery") AddNiches(part.transform, level);
            }

            if (!rocket && def.name != "LandingPad" && def.name != "Cemetery") BuildDetails(root, layout, name);

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            return true;
        }

        // =====================================================================
        // Detale na gruncie (zawsze widoczne): pył pod ścianami, skrzynie, butle, rura z zaworem
        // =====================================================================

        private static void BuildDetails(GameObject root, Layout layout, string name)
        {
            var b = new ModelBuilder();
            List<(Vector3 p, Vector3 toWall)> feet = layout.WallFeet();
            if (feet.Count == 0) return;

            // Pył nawiany pod ściany – niskie, wydłużone kopczyki regolitu wzdłuż ściany.
            int regolith = b.Mat(RegolithMaterial());
            var drifts = Spread(feet, 5, 1.1f, null);
            var random = new System.Random(name.GetHashCode());
            foreach ((Vector3 p, Vector3 toWall) in drifts)
            {
                // Dwa nachodzące na siebie płaskie kopczyki – nieregularny kształt, niski przy końcach.
                float r = 0.22f + (float)random.NextDouble() * 0.12f, h = 0.05f + (float)random.NextDouble() * 0.04f;
                float yaw = (float)(random.NextDouble() * 20.0 - 10.0);
                b.Push(p + toWall * 0.1f, Quaternion.LookRotation(toWall) * Quaternion.Euler(0f, yaw, 0f), new Vector3(2.3f, 1f, 1.1f));
                b.Dome(regolith, new Vector3(0f, -0.015f, 0f), r, h, 10, 2);
                b.Dome(regolith, new Vector3(r * 0.55f, -0.015f, -r * 0.2f), r * 0.6f, h * 0.7f, 8, 2);
                b.Pop();
            }

            // Sprzęt pod ścianą – z dala od wejścia (−Z, środek) i od wyposażenia poziomów na gruncie.
            var avoid = new List<Vector3>();
            for (int i = 0; i < 8; i++) avoid.Add(layout.GroundSpot(i));
            var props = feet.FindAll(f => !(Mathf.Abs(f.p.x) < 0.75f && f.p.z < -layout.Hz + 1.2f));
            props = props.FindAll(f =>
            {
                foreach (Vector3 a in avoid) if (Flat(a, f.p) < 0.5f) return false;
                return true;
            });
            var spots = Spread(props, 3, 1.0f, null);
            for (int i = 0; i < spots.Count; i++)
            {
                (Vector3 p, Vector3 toWall) = spots[i];
                if (i == 0) Crates(b, p, toWall);
                else if (i == 1) GasCylinders(b, p, toWall);
                else WallPipe(b, layout, p, toWall);
            }

            if (b.VertexCount == 0) return;
            string meshPath = $"{MeshFolder}/{name}_Details.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            b.WriteTo(mesh);
            mesh.name = $"{name}_Details";
            EditorUtility.SetDirty(mesh);
            var part = new GameObject("Details", typeof(MeshFilter), typeof(MeshRenderer));
            part.transform.SetParent(root.transform, false);
            part.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            part.GetComponent<MeshRenderer>().sharedMaterials = materials;
        }

        /// <summary>Wybiera do count miejsc możliwie daleko od siebie (co najmniej minDistance).</summary>
        private static List<(Vector3 p, Vector3 toWall)> Spread(List<(Vector3 p, Vector3 toWall)> from, int count, float minDistance, Vector3? start)
        {
            var result = new List<(Vector3, Vector3)>();
            if (from.Count == 0) return result;
            // Start: punkt najdalej od środka (narożnik) – deterministycznie.
            (Vector3 p, Vector3 toWall) first = from[0];
            foreach (var f in from) if (f.p.x * 0.7f + f.p.z > first.p.x * 0.7f + first.p.z) first = f;
            result.Add(first);
            while (result.Count < count)
            {
                (Vector3 p, Vector3 toWall) best = first;
                float bestDistance = -1f;
                foreach (var f in from)
                {
                    float min = float.MaxValue;
                    foreach (var r in result) min = Mathf.Min(min, Flat(r.Item1, f.p));
                    if (min > bestDistance)
                    {
                        bestDistance = min;
                        best = f;
                    }
                }

                if (bestDistance < minDistance) break;
                result.Add(best);
            }

            return result;
        }

        /// <summary>Skrzynie: dwie obok siebie i jedna na górze, z pasami w kolorze ostrzegawczym.</summary>
        private static void Crates(ModelBuilder b, Vector3 p, Vector3 toWall)
        {
            int metal = b.Mat(M.Metal), accent = b.Mat(M.Load("M_AccentWorkshop") ?? M.Hazard), dark = b.Mat(M.Dark);
            b.Push(p, Quaternion.LookRotation(toWall));
            foreach ((Vector3 c, float size) in new[] { (new Vector3(-0.17f, 0.13f, 0f), 0.26f), (new Vector3(0.15f, 0.11f, 0.02f), 0.22f), (new Vector3(-0.08f, 0.36f, 0f), 0.2f) })
            {
                b.Box(metal, c, Vector3.one * size);
                b.Box(accent, c, new Vector3(size + 0.01f, size * 0.18f, size + 0.01f));
                b.Box(dark, c + Vector3.up * (size / 2f), new Vector3(size * 0.6f, 0.01f, size * 0.15f));
            }

            b.Pop();
        }

        /// <summary>Trzy butle z gazem przy ścianie, z kołnierzami i obejmą.</summary>
        private static void GasCylinders(ModelBuilder b, Vector3 p, Vector3 toWall)
        {
            int steel = b.Mat(M.Steel), color = b.Mat(M.Oxygen ?? M.Metal), dark = b.Mat(M.Dark);
            Vector3 side = Vector3.Cross(Vector3.up, toWall).normalized;
            for (int i = -1; i <= 1; i++)
            {
                Vector3 c = p + side * (i * 0.14f);
                b.Cylinder(i == 0 ? steel : color, c, c + Vector3.up * 0.48f, 0.06f, 8);
                b.Cylinder(dark, c + Vector3.up * 0.48f, c + Vector3.up * 0.54f, 0.025f, 6);
            }

            b.Beam(dark, p - side * 0.24f + Vector3.up * 0.32f + toWall * 0.06f, p + side * 0.24f + Vector3.up * 0.32f + toWall * 0.06f, 0.025f);
        }

        /// <summary>Rura wychodząca z gruntu i wchodząca w ścianę, z kołnierzami i zaworem (kółkiem).</summary>
        private static void WallPipe(ModelBuilder b, Layout layout, Vector3 p, Vector3 toWall)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard);
            float distance = 0.05f;
            while (distance < 0.6f && layout.HeightAt(p.x + toWall.x * distance, p.z + toWall.z * distance) < MinRoof) distance += 0.04f;
            float y = 0.42f;
            Vector3 top = p + Vector3.up * y;
            b.Cylinder(steel, p - Vector3.up * 0.05f, top, 0.045f, 8);
            b.Cylinder(steel, top, top + toWall * distance, 0.045f, 8);
            b.Tube(dark, top + toWall * (distance - 0.04f), top + toWall * distance, 0.07f, 0.07f, 8);
            b.Tube(dark, p + Vector3.up * 0.04f, p + Vector3.up * 0.08f, 0.07f, 0.07f, 8);
            // Zawór: kółko z ramionami na pionowym odcinku.
            Vector3 valve = p + Vector3.up * 0.24f - toWall * 0.07f;
            b.Beam(dark, p + Vector3.up * 0.24f, valve, 0.025f);
            b.Tube(hazard, valve - toWall * 0.01f, valve + toWall * 0.01f, 0.07f, 0.07f, 10, false, false);
            Vector3 side = Vector3.Cross(Vector3.up, toWall).normalized;
            b.Beam(hazard, valve - side * 0.065f, valve + side * 0.065f, 0.012f);
            b.Beam(hazard, valve - Vector3.up * 0.065f, valve + Vector3.up * 0.065f, 0.012f);
        }

        /// <summary>Regolit (kolor gruntu) na pył pod ścianami – tworzony raz w Assets/Materials/Modules.</summary>
        private static Material RegolithMaterial()
        {
            const string path = "Assets/Materials/Modules/M_Regolith.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(M.Rock) { name = "M_Regolith" };
                AssetDatabase.CreateAsset(material, path);
            }

            // Ciemniej niż kamień – ma się zlewać z gruntem jak nawiany pył.
            material.SetColor("_BaseColor", new Color(0.46f, 0.24f, 0.14f));
            material.SetFloat("_Smoothness", 0.02f);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        // =====================================================================
        // Budynki z dachem
        // =====================================================================

        private static void RoofParts(ModelBuilder b, Layout layout, int level, bool groundExtras)
        {
            float size = layout.Size;
            switch (level)
            {
                case 2:
                {
                    // Rozbudowa: nadbudówka, barierka z drabiną, maszt, klimatyzator.
                    float w = 0.55f * size + 0.35f, d = 0.45f * size + 0.3f;
                    Cabin(b, layout, layout.Fit(layout.Spot(0), w / 2f + 0.1f, d / 2f + 0.1f), w, d, 0.5f + 0.1f * size);
                    if (layout.FlatRoof) Railing(b, layout, groundExtras);
                    Antenna(b, layout.Fit(layout.Spot(1, 0.5f), 0.15f, 0.15f), 0.9f + size * 0.5f);
                    AirUnit(b, layout.Fit(layout.Spot(2, 0.6f), 0.4f * size, 0.25f * size), size);
                    break;
                }
                case 3:
                {
                    // Pełne wyposażenie: radiatory, wieża łączności, panele, reflektory.
                    float length = 0.9f + 0.4f * size;
                    Radiators(b, layout.Fit(layout.Spot(3, 0.6f), 0.35f, length / 2f + 0.05f), size);
                    LatticeTower(b, layout.Fit(layout.Spot(4, 0.4f), 0.3f, 0.3f), 1.4f + size * 0.6f, size);
                    bool wide = size >= 1.1f;
                    float half = SolarRackHalfWidth(size) * (wide ? 2.1f : 1f);
                    SolarCanopy(b, layout.Fit(layout.Spot(5, 0.6f), half, 0.45f * size + 0.15f), size, wide);
                    if (groundExtras)
                    {
                        Floodlight(b, layout.GroundSpot(0), 0.9f, 45f);
                        Floodlight(b, layout.GroundSpot(2), 0.9f, 225f);
                    }

                    break;
                }
                case 4:
                    RoofGarden(b, layout.Fit(layout.Spot(6, 0.5f), 0.55f, 0.45f), size);
                    if (groundExtras)
                    {
                        Floodlight(b, layout.GroundSpot(1), 0.9f, 135f);
                        Floodlight(b, layout.GroundSpot(3), 0.9f, 315f);
                    }

                    break;
                case 5:
                    BigDish(b, layout.Fit(layout.Spot(7, 0.5f), 0.4f, 0.4f), size);
                    break;
            }
        }

        // =====================================================================
        // Instalacje i budynki szklane – wyposażenie na ziemi
        // =====================================================================

        /// <summary>Wyposażenie na wolnym gruncie dookoła budynku (nie na szkle ani na panelach).</summary>
        private static void GroundParts(ModelBuilder b, Layout layout, int level)
        {
            float size = layout.Size;
            switch (level)
            {
                case 2:
                    Lamp(b, layout.GroundSpot(0), 0.75f);
                    Lamp(b, layout.GroundSpot(2), 0.75f);
                    ControlCabinet(b, layout.GroundSpot(1));
                    Antenna(b, layout.GroundSpot(3), 1.1f + size * 0.3f);
                    break;
                case 3:
                    LatticeTower(b, layout.GroundSpot(4), 1.8f + size * 0.4f, Mathf.Min(size, 1.2f));
                    Floodlight(b, layout.GroundSpot(5), 1.3f, 315f);
                    JunctionBox(b, layout.GroundSpot(6));
                    Lamp(b, layout.GroundSpot(7), 0.75f);
                    break;
                default:
                    Floodlight(b, layout.GroundSpot(level + 4), 1.3f, 135f);
                    break;
            }
        }

        // =====================================================================
        // Rakieta i lądowisko
        // =====================================================================

        private static void RocketParts(ModelBuilder b, Layout layout, int level)
        {
            Vector3[] c = layout.Corners;
            if (level == 2)
            {
                // Recykling: zbiorniki tlenu i wody przy płycie, rury do rakiety.
                TankCluster(b, c[0] + new Vector3(0.25f, 0f, 0.25f), 0.42f);
                TankCluster(b, c[2] - new Vector3(0.25f, 0f, 0.25f), 0.42f);
                foreach (Vector3 corner in new[] { c[0], c[2] })
                {
                    Vector3 toward = new Vector3(-corner.x, 0f, -corner.z).normalized;
                    b.Beam(b.Mat(M.Steel), corner + Vector3.up * 0.2f, corner + toward * 1.2f + Vector3.up * 0.2f, 0.06f);
                }

                return;
            }

            // Wieża serwisowa z ramieniem do rakiety i reflektory.
            Vector3 g = c[1];
            float h = Mathf.Max(3f, layout.Top.y * 0.6f);
            SquareTower(b, g, h, 0.55f);
            Vector3 arm = new Vector3(-g.x, 0f, -g.z).normalized;
            int hazard = b.Mat(M.Hazard), dark = b.Mat(M.Dark);
            b.Beam(hazard, g + Vector3.up * (h * 0.75f), g + arm * 1.3f + Vector3.up * (h * 0.75f), 0.12f);
            b.Beam(dark, g + Vector3.up * (h * 0.75f - 0.1f), g + arm * 1.3f + Vector3.up * (h * 0.75f - 0.1f), 0.05f);
            Beacon(b, g + Vector3.up * (h + 0.05f));
            Floodlight(b, c[3], 1.6f, 315f);
        }

        /// <summary>
        /// Lądowisko (ośmiokątna płyta na działce 10×10): wyposażenie stoi w narożnikach działki, poza płytą.
        /// Poziom 2: światła podejścia wzdłuż dwóch krawędzi i kabina kontroli lotów; poziom 3: maszty z reflektorami,
        /// wieża radaru i zbiorniki paliwa.
        /// </summary>
        private static void PadParts(ModelBuilder b, Layout layout, int level)
        {
            float hx = layout.Hx, hz = layout.Hz;
            // Narożniki działki (trójkąty poza ośmiokątem płyty).
            Vector3 Corner(int sx, int sz, float inset) => layout.Ground(new Vector3(sx * (hx - inset), 0f, sz * (hz - inset)));
            if (level == 2)
            {
                int light = b.Mat(M.Light), dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard);
                for (int i = 0; i < 7; i++)
                {
                    float t = Mathf.Lerp(-hx + 2.4f, hx - 2.4f, i / 6f);
                    foreach (Vector3 p in new[] { new Vector3(t, 0f, -hz + 0.2f), new Vector3(-hx + 0.2f, 0f, t) })
                    {
                        Vector3 at = layout.Ground(p);
                        b.Cylinder(hazard, at, at + Vector3.up * 0.18f, 0.05f, 6);
                        b.Box(dark, at + Vector3.up * 0.2f, new Vector3(0.2f, 0.06f, 0.2f));
                        b.Box(light, at + Vector3.up * 0.26f, new Vector3(0.16f, 0.07f, 0.16f));
                    }
                }

                Cabin(b, layout, Corner(1, -1, 0.75f), 1.0f, 0.9f, 0.8f);
                Antenna(b, Corner(1, -1, 0.35f) + Vector3.up * 0.9f, 1.3f);
                Floodlight(b, Corner(-1, -1, 0.5f), 2.0f, 45f);
                return;
            }

            Floodlight(b, Corner(1, 1, 0.5f), 2.4f, 225f);
            Floodlight(b, Corner(-1, 1, 0.9f), 2.4f, 315f);
            LatticeTower(b, Corner(-1, 1, 0.45f) + new Vector3(0.5f, 0f, 0f), 3.2f, 1.4f);
            TankCluster(b, Corner(1, 1, 0.9f) + new Vector3(-0.3f, 0f, -0.1f), 0.32f);
        }

        // =====================================================================
        // Cmentarz: kolumbarium (poz. 2), pawilon pamięci i druga ściana nisz (poz. 3)
        // =====================================================================

        /// <summary>Ściany nisz: x ściany, kierunek, w który patrzą nisze (−1 = ku ścieżce, +1 = od niej).</summary>
        private static (float x, float facing) WallFor(int level) => level == 2 ? (2.35f, -1f) : (0.95f, 1f);

        private static void CemeteryParts(ModelBuilder b, int level)
        {
            int rock = b.Mat(M.Rock), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), plants = b.Mat(M.Plants), light = b.Mat(M.Light);
            (float wx, float facing) = WallFor(level);
            const float z0 = -2.25f, z1 = 1.0f, height = 1.15f, thick = 0.32f;

            // Ściana kolumbarium: cokół, mur, daszek, puste wnęki (ciemne) – nisze odsłaniają się przy pochówku.
            b.Box(dark, new Vector3(wx, 0.06f, (z0 + z1) / 2f), new Vector3(thick + 0.12f, 0.12f, z1 - z0 + 0.12f));
            b.ChamferBox(rock, new Vector3(wx, 0.12f + height / 2f, (z0 + z1) / 2f), new Vector3(thick, height, z1 - z0), 0.03f);
            b.Box(steel, new Vector3(wx, 0.12f + height + 0.03f, (z0 + z1) / 2f), new Vector3(thick + 0.14f, 0.06f, z1 - z0 + 0.14f));
            for (int i = 0; i < 6; i++)
            {
                float z = NicheZ(i);
                foreach (float y in new[] { 0.45f, 0.85f })
                    b.Box(dark, new Vector3(wx + facing * (thick / 2f + 0.003f), y, z), new Vector3(0.01f, 0.3f, 0.4f));
            }

            // Krzewy na końcach ściany.
            foreach (float z in new[] { z0 - 0.3f, z1 + 0.3f })
            {
                var p = new Vector3(wx, 0f, z);
                b.Cylinder(rock, p, p + Vector3.up * 0.2f, 0.16f, 8);
                b.Dome(plants, p + Vector3.up * 0.2f, 0.18f, 0.55f, 8, 3);
            }

            if (level == 2)
            {
                // Ławka między ścianami.
                b.Box(dark, new Vector3(1.65f, 0.12f, 1.25f), new Vector3(0.7f, 0.24f, 0.12f));
                b.Box(steel, new Vector3(1.65f, 0.26f, 1.25f), new Vector3(0.8f, 0.04f, 0.3f));
                return;
            }

            // Pawilon pamięci: cztery kolumny, dach z płyty, iglica ze światłem, wieczny znicz w środku.
            var pav = new Vector3(1.65f, 0f, 2.1f);
            b.Box(rock, pav + Vector3.up * 0.06f, new Vector3(1.3f, 0.12f, 1.1f));
            foreach (float dx in new[] { -0.52f, 0.52f })
            foreach (float dz in new[] { -0.42f, 0.42f })
                b.Cylinder(steel, pav + new Vector3(dx, 0.12f, dz), pav + new Vector3(dx, 1.25f, dz), 0.05f, 8);
            b.ChamferBox(rock, pav + Vector3.up * 1.32f, new Vector3(1.4f, 0.14f, 1.2f), 0.03f);
            b.Tube(dark, pav + Vector3.up * 1.39f, pav + Vector3.up * 2.1f, 0.18f, 0.02f, 4, true, false, 45f);
            b.Box(light, pav + Vector3.up * 2.1f, new Vector3(0.06f, 0.06f, 0.06f));
            b.Cylinder(dark, pav + Vector3.up * 0.12f, pav + Vector3.up * 0.5f, 0.12f, 8);
            b.Dome(b.Mat(BeaconMaterial()), pav + Vector3.up * 0.5f, 0.09f, 0.12f, 8, 2);
        }

        private static float NicheZ(int i) => Mathf.Lerp(-1.95f, 0.7f, i / 5f);

        /// <summary>Nisze (12 na poziom): tablica z lampką; ukryte, Cemetery odsłania kolejną przy pochówku.</summary>
        private static void AddNiches(Transform part, int level)
        {
            var n = new ModelBuilder();
            int steel = n.Mat(M.Steel), light = n.Mat(M.Light), dark = n.Mat(M.Dark);
            n.Box(steel, new Vector3(0f, 0f, 0f), new Vector3(0.04f, 0.26f, 0.36f));
            n.Box(dark, new Vector3(0.025f, 0.02f, 0f), new Vector3(0.01f, 0.06f, 0.2f));
            n.Box(light, new Vector3(0.04f, -0.09f, 0.12f), new Vector3(0.04f, 0.05f, 0.04f));
            string meshPath = $"{MeshFolder}/Cemetery_Niche.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, meshPath);
            }

            n.WriteTo(mesh);
            mesh.name = "Cemetery_Niche";
            var materials = new Material[n.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = n.Materials[i];

            (float wx, float facing) = WallFor(level);
            int number = 1 + MarsColony.Building.Cemetery.GravesPerLevel * (level - 1);
            foreach (float y in new[] { 0.85f, 0.45f })
            {
                for (int i = 0; i < 6; i++)
                {
                    var niche = new GameObject($"Grave{number:00}", typeof(MeshFilter), typeof(MeshRenderer));
                    niche.transform.SetParent(part, false);
                    niche.transform.localPosition = new Vector3(wx + facing * 0.17f, y, NicheZ(i));
                    niche.transform.localRotation = Quaternion.Euler(0f, facing > 0f ? 0f : 180f, 0f);
                    niche.GetComponent<MeshFilter>().sharedMesh = mesh;
                    niche.GetComponent<MeshRenderer>().sharedMaterials = materials;
                    niche.SetActive(false);
                    number++;
                }
            }
        }

        // =====================================================================
        // Części
        // =====================================================================

        /// <summary>
        /// Nadbudówka: kabina z oknami, drzwiami, pasem w kolorze akcentu i wywietrznikami. Na nierównym dachu
        /// stoi na podeście z nogami sięgającymi do dachu.
        /// </summary>
        private static void Cabin(ModelBuilder b, Layout layout, Vector3 at, float w, float d, float h)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), window = b.Mat(M.Window), steel = b.Mat(M.Steel);
            int accent = b.Mat(M.Load("M_Accent") ?? M.Hazard), grating = b.Mat(M.Grating);
            // Wysokość podstawy: najwyższy punkt dachu pod kabiną.
            float[] hs =
            {
                layout.HeightAt(at.x - w / 2f, at.z - d / 2f), layout.HeightAt(at.x + w / 2f, at.z - d / 2f),
                layout.HeightAt(at.x + w / 2f, at.z + d / 2f), layout.HeightAt(at.x - w / 2f, at.z + d / 2f), at.y
            };
            float baseY = Mathf.Max(hs), lowY = Mathf.Min(hs);
            if (baseY - lowY > 0.06f)
            {
                b.Box(grating, new Vector3(at.x, baseY + 0.02f, at.z), new Vector3(w + 0.2f, 0.04f, d + 0.2f));
                foreach (float dx in new[] { -w / 2f, w / 2f })
                foreach (float dz in new[] { -d / 2f, d / 2f })
                {
                    float floor = layout.HeightAt(at.x + dx, at.z + dz);
                    b.Cylinder(dark, new Vector3(at.x + dx, Mathf.Max(0f, floor) - 0.05f, at.z + dz), new Vector3(at.x + dx, baseY, at.z + dz), 0.035f, 6);
                }
            }

            var c = new Vector3(at.x, baseY + 0.04f, at.z);
            b.ChamferBox(panels, c + Vector3.up * (h / 2f), new Vector3(w, h, d), 0.04f);
            b.Box(dark, c + Vector3.up * (h + 0.03f), new Vector3(w + 0.06f, 0.06f, d + 0.06f));
            b.Box(accent, c + Vector3.up * (h * 0.25f), new Vector3(w + 0.01f, 0.05f, d + 0.01f));
            // Okna dookoła (pas szyb) i drzwi od −Z.
            b.Box(window, c + Vector3.up * (h * 0.62f), new Vector3(w * 0.8f, h * 0.22f, d + 0.012f));
            b.Box(window, c + Vector3.up * (h * 0.62f), new Vector3(w + 0.012f, h * 0.22f, d * 0.7f));
            b.Box(dark, c + new Vector3(-w * 0.2f, h * 0.38f, -d / 2f - 0.01f), new Vector3(w * 0.22f, h * 0.72f, 0.02f));
            b.Box(b.Mat(M.Light), c + new Vector3(-w * 0.2f, h * 0.82f, -d / 2f - 0.02f), new Vector3(0.08f, 0.04f, 0.03f));
            // Wywietrzniki na dachu kabiny.
            b.Cylinder(steel, c + new Vector3(w * 0.25f, h + 0.06f, d * 0.2f), c + new Vector3(w * 0.25f, h + 0.2f, d * 0.2f), 0.05f, 8);
            b.Cylinder(dark, c + new Vector3(w * 0.25f, h + 0.2f, d * 0.2f), c + new Vector3(w * 0.25f, h + 0.24f, d * 0.2f), 0.08f, 8);
            b.Box(steel, c + new Vector3(-w * 0.2f, h + 0.1f, -d * 0.1f), new Vector3(0.18f, 0.08f, 0.14f));
        }

        /// <summary>Barierka dookoła płaskiego dachu (słupki, poręcz, przeciągnik) i drabina na ścianie od −Z.</summary>
        private static void Railing(ModelBuilder b, Layout layout, bool ladder)
        {
            int steel = b.Mat(M.Steel), hazard = b.Mat(M.Hazard);
            Rect r = layout.Plateau;
            float y = layout.PlateauHeight;
            float inset = 0.06f;
            float x0 = r.xMin + inset, x1 = r.xMax - inset, z0 = r.yMin + inset, z1 = r.yMax - inset;
            Vector3[] corners = { new Vector3(x0, y, z0), new Vector3(x1, y, z0), new Vector3(x1, y, z1), new Vector3(x0, y, z1) };
            float gapCenter = (x0 + x1) / 2f;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = corners[i], e = corners[(i + 1) % 4];
                float length = Vector3.Distance(a, e);
                int posts = Mathf.Max(2, Mathf.CeilToInt(length / 0.5f) + 1);
                for (int k = 0; k < posts; k++)
                {
                    Vector3 p = Vector3.Lerp(a, e, k / (float)(posts - 1));
                    if (i == 0 && Mathf.Abs(p.x - gapCenter) < 0.25f) continue;
                    b.Cylinder(steel, p, p + Vector3.up * 0.3f, 0.018f, 4);
                }

                if (i == 0)
                {
                    // Przerwa na wejście z drabiny.
                    b.Beam(hazard, a + Vector3.up * 0.3f, new Vector3(gapCenter - 0.25f, y + 0.3f, a.z), 0.03f);
                    b.Beam(hazard, new Vector3(gapCenter + 0.25f, y + 0.3f, a.z), e + Vector3.up * 0.3f, 0.03f);
                    b.Beam(steel, a + Vector3.up * 0.15f, new Vector3(gapCenter - 0.25f, y + 0.15f, a.z), 0.015f);
                    b.Beam(steel, new Vector3(gapCenter + 0.25f, y + 0.15f, a.z), e + Vector3.up * 0.15f, 0.015f);
                    continue;
                }

                b.Beam(hazard, a + Vector3.up * 0.3f, e + Vector3.up * 0.3f, 0.03f);
                b.Beam(steel, a + Vector3.up * 0.15f, e + Vector3.up * 0.15f, 0.015f);
            }

            if (!ladder) return;
            // Drabina po ścianie od −Z (do gruntu), z poręczami wystającymi nad dach.
            float zWall = r.yMin - 0.04f;
            foreach (float dx in new[] { -0.14f, 0.14f })
                b.Cylinder(steel, new Vector3(gapCenter + dx, 0.15f, zWall), new Vector3(gapCenter + dx, y + 0.4f, zWall), 0.016f, 4);
            for (float ry = 0.3f; ry < y; ry += 0.22f)
                b.Beam(steel, new Vector3(gapCenter - 0.14f, ry, zWall), new Vector3(gapCenter + 0.14f, ry, zWall), 0.012f);
        }

        /// <summary>Maszt z poprzeczkami i lampą ostrzegawczą.</summary>
        private static void Antenna(ModelBuilder b, Vector3 at, float height)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            Vector3 top = at + Vector3.up * height;
            b.Cylinder(dark, at - Vector3.up * 0.1f, at + Vector3.up * 0.1f, 0.1f, 6);
            b.Cylinder(steel, at, top, 0.035f, 5);
            b.Beam(steel, top + new Vector3(-0.22f, -0.3f, 0f), top + new Vector3(0.22f, -0.3f, 0f), 0.03f);
            b.Beam(steel, top + new Vector3(0f, -0.55f, -0.18f), top + new Vector3(0f, -0.55f, 0.18f), 0.03f);
            Beacon(b, top);
        }

        /// <summary>Czerwone światło ostrzegawcze (dla lotów) na szczycie masztu.</summary>
        private static void Beacon(ModelBuilder b, Vector3 at)
        {
            int dark = b.Mat(M.Dark), red = b.Mat(BeaconMaterial());
            b.Cylinder(dark, at, at + Vector3.up * 0.05f, 0.06f, 8);
            b.Dome(red, at + Vector3.up * 0.05f, 0.06f, 0.08f, 8, 2);
        }

        /// <summary>Klimatyzator / wymiennik ciepła: skrzynka z kratką i dwoma wentylatorami.</summary>
        private static void AirUnit(ModelBuilder b, Vector3 at, float size)
        {
            int metal = b.Mat(M.Metal), grating = b.Mat(M.Grating), dark = b.Mat(M.Dark);
            Vector3 s = new Vector3(0.75f, 0.32f, 0.45f) * size;
            b.Box(dark, at - Vector3.up * 0.08f, new Vector3(s.x * 1.05f, 0.32f, s.z * 1.05f)); // podstawa (wchodzi w skośny dach)
            b.Box(metal, at + Vector3.up * (0.08f + s.y / 2f), s);
            b.Box(grating, at + Vector3.up * (0.08f + s.y + 0.01f), new Vector3(s.x * 0.85f, 0.02f, s.z * 0.8f));
            foreach (float dx in new[] { -0.22f, 0.22f })
                b.Cylinder(dark, at + new Vector3(dx * s.x, 0.08f + s.y, 0f), at + new Vector3(dx * s.x, 0.08f + s.y + 0.05f, 0f), s.z * 0.3f, 10);
        }

        /// <summary>Radiatory: dwa duże białe skrzydła w kształcie V na stelażu, z żebrami – oddają ciepło w kosmos.</summary>
        private static void Radiators(ModelBuilder b, Vector3 at, float size)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            float length = 0.9f + 0.4f * size, height = 0.45f + 0.15f * size;
            b.Box(dark, at + Vector3.up * 0.05f, new Vector3(0.3f, 0.2f, length * 0.6f));
            foreach (float tilt in new[] { -22f, 22f })
            {
                b.Push(at + Vector3.up * 0.15f, Quaternion.Euler(0f, 0f, tilt));
                b.Box(panels, new Vector3(0f, height / 2f + 0.05f, 0f), new Vector3(0.035f, height, length));
                b.Box(dark, new Vector3(0f, height + 0.06f, 0f), new Vector3(0.05f, 0.03f, length + 0.04f));
                for (int i = 0; i < 6; i++)
                {
                    float z = Mathf.Lerp(-length / 2f + 0.08f, length / 2f - 0.08f, i / 5f);
                    b.Box(steel, new Vector3(0f, height / 2f + 0.05f, z), new Vector3(0.045f, height * 0.92f, 0.02f));
                }

                b.Pop();
            }
        }

        /// <summary>Kratownicowa wieża łączności (trzy nogi z poprzeczkami), antena satelitarna i światło na szczycie.</summary>
        private static void LatticeTower(ModelBuilder b, Vector3 at, float height, float size)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard);
            float r0 = 0.22f + 0.04f * size, r1 = 0.06f;
            var legsBottom = new Vector3[3];
            var legsTop = new Vector3[3];
            for (int i = 0; i < 3; i++)
            {
                float a = Mathf.PI * 2f * i / 3f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                legsBottom[i] = at + dir * r0 - Vector3.up * 0.08f;
                legsTop[i] = at + dir * r1 + Vector3.up * height;
                b.Beam(steel, legsBottom[i], legsTop[i], 0.035f);
            }

            int levels = Mathf.Max(3, Mathf.RoundToInt(height / 0.35f));
            for (int k = 1; k < levels; k++)
            {
                float t0 = (k - 1) / (float)levels, t1 = k / (float)levels;
                for (int i = 0; i < 3; i++)
                {
                    Vector3 a0 = Vector3.Lerp(legsBottom[i], legsTop[i], t1), a1 = Vector3.Lerp(legsBottom[(i + 1) % 3], legsTop[(i + 1) % 3], t1);
                    Vector3 lo = Vector3.Lerp(legsBottom[i], legsTop[i], t0);
                    b.Beam(steel, a0, a1, 0.014f);
                    b.Beam(steel, lo, a1, 0.012f);
                }
            }

            Vector3 top = at + Vector3.up * height;
            b.Box(hazard, top - Vector3.up * 0.25f, new Vector3(0.16f, 0.08f, 0.16f));
            Dish(b, top - Vector3.up * 0.4f + new Vector3(0.12f, 0f, 0.08f), 0.8f + 0.2f * size);
            b.Cylinder(dark, top, top + Vector3.up * 0.3f, 0.02f, 4);
            Beacon(b, top + Vector3.up * 0.3f);
        }

        /// <summary>Kwadratowa wieża kratownicowa (wieża serwisowa rakiety).</summary>
        private static void SquareTower(ModelBuilder b, Vector3 at, float height, float width)
        {
            int steel = b.Mat(M.Steel), hazard = b.Mat(M.Hazard), dark = b.Mat(M.Dark);
            float h = width / 2f;
            Vector3[] legs = { new Vector3(-h, 0f, -h), new Vector3(h, 0f, -h), new Vector3(h, 0f, h), new Vector3(-h, 0f, h) };
            b.Box(dark, at + Vector3.up * 0.05f, new Vector3(width + 0.3f, 0.1f, width + 0.3f));
            foreach (Vector3 l in legs) b.Beam(hazard, at + l, at + l + Vector3.up * height, 0.06f);
            for (float y = 0.4f; y < height; y += 0.45f)
            {
                for (int i = 0; i < 4; i++)
                {
                    Vector3 a = at + legs[i] + Vector3.up * y, e = at + legs[(i + 1) % 4] + Vector3.up * y;
                    b.Beam(steel, a, e, 0.025f);
                    b.Beam(steel, a, at + legs[(i + 1) % 4] + Vector3.up * (y - 0.45f), 0.018f);
                }
            }

            b.Box(dark, at + Vector3.up * height, new Vector3(width + 0.1f, 0.06f, width + 0.1f));
        }

        /// <summary>Antena satelitarna na krótkim słupku, skierowana w niebo.</summary>
        private static void Dish(ModelBuilder b, Vector3 at, float size)
        {
            int steel = b.Mat(M.Steel), metal = b.Mat(M.Metal), dark = b.Mat(M.Dark);
            float post = 0.3f * size;
            b.Cylinder(dark, at - Vector3.up * 0.3f, at + Vector3.up * post, 0.05f, 6);
            b.Push(at + Vector3.up * post, Quaternion.Euler(-40f, 35f, 0f));
            b.Tube(metal, Vector3.zero, new Vector3(0f, 0.12f * size, 0f), 0.06f * size, 0.38f * size, 12);
            b.Beam(steel, new Vector3(0f, 0.12f * size, 0f), new Vector3(0f, 0.38f * size, 0f), 0.02f);
            b.Box(dark, new Vector3(0f, 0.4f * size, 0f), Vector3.one * 0.05f);
            b.Pop();
        }

        /// <summary>Duża antena (poziom 5): czasza na obrotowej wieżyczce.</summary>
        private static void BigDish(ModelBuilder b, Vector3 at, float size)
        {
            int dark = b.Mat(M.Dark), panels = b.Mat(M.Panels);
            b.Cylinder(dark, at - Vector3.up * 0.2f, at + Vector3.up * 0.25f, 0.22f, 10);
            b.Box(panels, at + Vector3.up * 0.35f, new Vector3(0.35f, 0.2f, 0.3f));
            Dish(b, at + Vector3.up * 0.45f, 1.6f + 0.3f * size);
        }

        private static float SolarRackHalfWidth(float size) => (0.8f * size + 0.3f) / 2f + 0.1f;

        /// <summary>Zadaszenie z pochylonych paneli słonecznych na stelażu (na dużym dachu dwa panele).</summary>
        private static void SolarCanopy(ModelBuilder b, Vector3 at, float size, bool wide)
        {
            if (!wide)
            {
                SolarRack(b, at, size);
                return;
            }

            float w = 0.8f * size + 0.3f;
            SolarRack(b, at + new Vector3(-w * 0.52f, 0f, 0f), size);
            SolarRack(b, at + new Vector3(w * 0.52f, 0f, 0f), size);
        }

        /// <summary>Pochylony panel słoneczny na stelażu.</summary>
        private static void SolarRack(ModelBuilder b, Vector3 at, float size)
        {
            int solar = b.Mat(M.Solar), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark);
            float w = 0.8f * size + 0.3f, d = 0.5f * size + 0.2f;
            b.Push(at, 0f);
            b.Beam(steel, new Vector3(-w / 2f, -0.1f, -d / 2f), new Vector3(-w / 2f, 0.14f, -d / 2f), 0.03f);
            b.Beam(steel, new Vector3(w / 2f, -0.1f, -d / 2f), new Vector3(w / 2f, 0.14f, -d / 2f), 0.03f);
            b.Beam(steel, new Vector3(-w / 2f, -0.1f, d / 2f), new Vector3(-w / 2f, 0.36f, d / 2f), 0.03f);
            b.Beam(steel, new Vector3(w / 2f, -0.1f, d / 2f), new Vector3(w / 2f, 0.36f, d / 2f), 0.03f);
            Vector3 a = new Vector3(-w / 2f, 0.16f, -d / 2f), bb = new Vector3(w / 2f, 0.16f, -d / 2f);
            Vector3 c = new Vector3(w / 2f, 0.38f, d / 2f), e = new Vector3(-w / 2f, 0.38f, d / 2f);
            Vector3 normal = Vector3.Cross(e - a, bb - a).normalized;
            if (normal.y < 0f) normal = -normal;
            b.Quad(solar, normal, a, bb, c, e);
            b.Quad(dark, -normal, a - normal * 0.02f, bb - normal * 0.02f, c - normal * 0.02f, e - normal * 0.02f);
            b.Pop();
        }

        /// <summary>Ogródek na dachu (poziom 4): szklana skrzynia z roślinami na niskiej podstawie.</summary>
        private static void RoofGarden(ModelBuilder b, Vector3 at, float size)
        {
            int glass = b.Mat(M.Load("M_GreenhouseGlass") ?? M.Glass), plants = b.Mat(M.Plants), dark = b.Mat(M.Dark), soil = b.Mat(M.Ore);
            float w = 0.6f + 0.3f * size, d = 0.5f + 0.2f * size;
            b.Box(dark, at + Vector3.up * 0.05f, new Vector3(w + 0.08f, 0.12f, d + 0.08f));
            b.Box(soil, at + Vector3.up * 0.12f, new Vector3(w, 0.02f, d));
            for (int i = 0; i < 3; i++)
                b.Dome(plants, at + new Vector3((i - 1) * w * 0.3f, 0.13f, 0f), 0.12f, 0.18f, 8, 2);
            b.Box(glass, at + Vector3.up * 0.32f, new Vector3(w, 0.38f, d));
        }

        /// <summary>Reflektor na wysokim słupie, skierowany w dół na teren (yaw = kierunek świecenia).</summary>
        private static void Floodlight(ModelBuilder b, Vector3 at, float height, float yaw)
        {
            int hazard = b.Mat(M.Hazard), dark = b.Mat(M.Dark), light = b.Mat(M.Light);
            b.Box(dark, at + Vector3.up * 0.04f, new Vector3(0.18f, 0.08f, 0.18f));
            b.Cylinder(hazard, at, at + Vector3.up * height, 0.04f, 6);
            b.Push(at + Vector3.up * height, Quaternion.Euler(0f, yaw, 0f));
            b.Beam(dark, new Vector3(-0.16f, 0.02f, 0f), new Vector3(0.16f, 0.02f, 0f), 0.04f);
            foreach (float x in new[] { -0.12f, 0.12f })
            {
                b.Push(new Vector3(x, 0.08f, 0.02f), Quaternion.Euler(35f, 0f, 0f));
                b.Box(dark, Vector3.zero, new Vector3(0.12f, 0.1f, 0.08f));
                b.Box(light, new Vector3(0f, 0f, 0.045f), new Vector3(0.1f, 0.08f, 0.02f));
                b.Pop();
            }

            b.Pop();
        }

        /// <summary>Słupek z lampą.</summary>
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

        /// <summary>Szafa sterownicza: dwie skrzynie, panel z kontrolkami, daszek.</summary>
        private static void ControlCabinet(ModelBuilder b, Vector3 at)
        {
            int metal = b.Mat(M.Metal), dark = b.Mat(M.Dark), green = b.Mat(M.StatusGreen), light = b.Mat(M.Light), accent = b.Mat(M.Load("M_Accent") ?? M.Hazard);
            b.Box(dark, at + Vector3.up * 0.04f, new Vector3(0.6f, 0.08f, 0.36f));
            b.Box(metal, at + new Vector3(-0.13f, 0.38f, 0f), new Vector3(0.28f, 0.6f, 0.28f));
            b.Box(metal, at + new Vector3(0.15f, 0.28f, 0f), new Vector3(0.26f, 0.4f, 0.28f));
            b.Box(accent, at + new Vector3(-0.13f, 0.6f, 0f), new Vector3(0.29f, 0.04f, 0.29f));
            b.Box(dark, at + new Vector3(0f, 0.72f, 0f), new Vector3(0.66f, 0.03f, 0.4f));
            for (int i = 0; i < 3; i++)
                b.Box(i == 1 ? light : green, at + new Vector3(-0.2f + i * 0.07f, 0.48f, 0.145f), new Vector3(0.04f, 0.03f, 0.02f));
        }

        /// <summary>Trzy zbiorniki (kule na nogach) połączone rurą – recykling / paliwo.</summary>
        private static void TankCluster(ModelBuilder b, Vector3 at, float radius)
        {
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), accent = b.Mat(M.Oxygen ?? M.Metal);
            Vector3[] offsets = { new Vector3(-radius * 1.2f, 0f, 0f), new Vector3(radius * 1.2f, 0f, 0f), new Vector3(0f, 0f, radius * 1.9f) };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 c = at + offsets[i] + Vector3.up * (radius + 0.25f);
                foreach (float a in new[] { 0f, 120f, 240f })
                {
                    Vector3 foot = at + offsets[i] + Quaternion.Euler(0f, a, 0f) * new Vector3(radius * 0.8f, 0f, 0f);
                    b.Beam(dark, foot, c - Vector3.up * radius * 0.4f, 0.03f);
                }

                int mat = i == 2 ? accent : panels;
                b.Dome(mat, c, radius, radius, 10, 3);
                b.Push(c, Quaternion.Euler(180f, 0f, 0f));
                b.Dome(mat, Vector3.zero, radius, radius, 10, 3);
                b.Pop();
                b.Tube(steel, c - Vector3.up * 0.02f, c + Vector3.up * 0.02f, radius + 0.02f, radius + 0.02f, 12);
            }

            b.Beam(steel, at + offsets[0] + Vector3.up * 0.35f, at + offsets[1] + Vector3.up * 0.35f, 0.04f);
            b.Beam(steel, at + Vector3.up * 0.35f, at + offsets[2] + Vector3.up * 0.35f, 0.04f);
        }

        /// <summary>Czerwone światło ostrzegawcze (emisja) – tworzone raz w Assets/Materials/Modules.</summary>
        private static Material BeaconMaterial()
        {
            const string path = "Assets/Materials/Modules/M_Beacon.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(M.Light) { name = "M_Beacon" };
            material.SetColor("_BaseColor", new Color(1f, 0.15f, 0.1f));
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", new Color(1f, 0.1f, 0.05f) * 3f);
            AssetDatabase.CreateAsset(material, path);
            return material;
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
                    if (filter.sharedMesh == null || filter.name.StartsWith("Level") || filter.name.StartsWith("Grave")
                        || filter.name == "Details") continue;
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

        /// <summary>
        /// Gdzie postawić części: najwyższy punkt, płaskie miejsca na dachu, płaski dach główny (do barierki), narożniki.
        /// </summary>
        private class Layout
        {
            public readonly float Hx, Hz;
            public Vector3 Top;
            public readonly List<Vector3> Spots = new List<Vector3>();
            public readonly Vector3[] Corners = new Vector3[4];
            /// <summary>Płaski dach główny (prostokąt w XZ) i jego wysokość.</summary>
            public Rect Plateau;
            public float PlateauHeight;
            public bool FlatRoof;
            /// <summary>Skala części (0,8–1,6) zależna od wielkości budynku.</summary>
            public float Size => Mathf.Clamp(Mathf.Min(Hx, Hz) / 1.2f, 0.8f, 1.6f);
            private readonly Surface surface;

            public Layout(Surface surface, float hx, float hz)
            {
                this.surface = surface;
                Hx = hx;
                Hz = hz;

                var samples = new List<(Vector3 p, float flat)>();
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
                FindPlateau(hx, hz);

                // Najpierw płaskie i wysoko położone miejsca, z dala od siebie nawzajem.
                samples.Sort((a, b) =>
                {
                    float sa = a.flat * 4f - a.p.y * 0.3f, sb = b.flat * 4f - b.p.y * 0.3f;
                    return sa.CompareTo(sb);
                });
                float spacing = Mathf.Clamp(Mathf.Min(hx, hz) * 0.6f, 0.75f, 1.6f);
                for (int pass = 0; pass < 3 && Spots.Count < 8; pass++)
                {
                    foreach ((Vector3 p, float flat) in samples)
                    {
                        if (Spots.Count >= 8) break;
                        bool free = true;
                        foreach (Vector3 s in Spots) free &= Flat(p, s) >= spacing;
                        if (free) Spots.Add(p);
                    }

                    spacing *= 0.7f; // mały dach – dopuszczamy ciaśniej
                }

                float inset = 0.18f;
                Vector2[] xz =
                {
                    new Vector2(-hx + inset, -hz + inset), new Vector2(hx - inset, -hz + inset),
                    new Vector2(hx - inset, hz - inset), new Vector2(-hx + inset, hz - inset)
                };
                for (int i = 0; i < 4; i++) Corners[i] = new Vector3(xz[i].x, Mathf.Max(0f, surface.HeightAt(xz[i].x, xz[i].y)), xz[i].y);
            }

            /// <summary>
            /// Płaski dach: najczęstsza wysokość wśród płaskich próbek dachu; prostokąt tych próbek musi być
            /// prawie cały wypełniony (inaczej to kopuła, łuk albo kilka dachów).
            /// </summary>
            private void FindPlateau(float hx, float hz)
            {
                var counts = new Dictionary<int, int>();
                var heights = new List<(float x, float z, float h)>();
                for (float x = -hx + 0.1f; x <= hx - 0.1f + 0.001f; x += Step)
                {
                    for (float z = -hz + 0.1f; z <= hz - 0.1f + 0.001f; z += Step)
                    {
                        float h = surface.HeightAt(x, z);
                        if (h < MinRoof) continue;
                        heights.Add((x, z, h));
                        int key = Mathf.RoundToInt(h / 0.04f);
                        counts[key] = counts.TryGetValue(key, out int c) ? c + 1 : 1;
                    }
                }

                int bestKey = 0, bestCount = 0;
                foreach (KeyValuePair<int, int> pair in counts)
                {
                    if (pair.Value > bestCount || (pair.Value == bestCount && pair.Key > bestKey))
                    {
                        bestCount = pair.Value;
                        bestKey = pair.Key;
                    }
                }

                if (bestCount < 6) return;
                float level = bestKey * 0.04f;
                float x0 = float.MaxValue, x1 = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue, sum = 0f;
                int inside = 0;
                foreach ((float x, float z, float h) in heights)
                {
                    if (Mathf.Abs(h - level) > 0.05f) continue;
                    x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x);
                    z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z);
                    sum += h;
                    inside++;
                }

                float area = (x1 - x0 + Step) * (z1 - z0 + Step);
                float coverage = inside * Step * Step / Mathf.Max(0.01f, area);
                Plateau = Rect.MinMaxRect(x0 - Step / 2f, z0 - Step / 2f, x1 + Step / 2f, z1 + Step / 2f);
                PlateauHeight = sum / Mathf.Max(1, inside);
                FlatRoof = coverage > 0.85f && Plateau.width >= 1.4f && Plateau.height >= 1.4f && PlateauHeight >= Top.y - 0.6f;
            }

            /// <summary>
            /// Przesuwa punkt tak, żeby część o połowie szerokości (halfX, halfZ) mieściła się na dachu
            /// (płaski dach – w jego obrysie, inny – w obrysie budynku); wysokość z dachu w nowym miejscu.
            /// </summary>
            public Vector3 Fit(Vector3 p, float halfX, float halfZ)
            {
                Rect r = FlatRoof ? Plateau : Rect.MinMaxRect(-Hx + 0.1f, -Hz + 0.1f, Hx - 0.1f, Hz - 0.1f);
                float x = r.width > halfX * 2f ? Mathf.Clamp(p.x, r.xMin + halfX, r.xMax - halfX) : r.center.x;
                float z = r.height > halfZ * 2f ? Mathf.Clamp(p.z, r.yMin + halfZ, r.yMax - halfZ) : r.center.y;
                if (Mathf.Approximately(x, p.x) && Mathf.Approximately(z, p.z)) return p;
                return new Vector3(x, Mathf.Max(0f, surface.HeightAt(x, z)), z);
            }

            private List<Vector3> groundSpots;

            /// <summary>
            /// Wolne miejsce na gruncie/podeście przy krawędzi działki (nie na budynku), kolejne – możliwie daleko
            /// od poprzednich. Gdy wolnego gruntu nie ma – narożniki.
            /// </summary>
            public Vector3 GroundSpot(int index)
            {
                if (groundSpots == null)
                {
                    var candidates = new List<Vector3>();
                    float inset = 0.28f;
                    for (float t = 0f; t <= 1f; t += 0.02f)
                    {
                        float x = Mathf.Lerp(-Hx + inset, Hx - inset, t), z = Mathf.Lerp(-Hz + inset, Hz - inset, t);
                        foreach (Vector2 c in new[] { new Vector2(x, -Hz + inset), new Vector2(x, Hz - inset), new Vector2(-Hx + inset, z), new Vector2(Hx - inset, z) })
                        {
                            float h = surface.HeightAt(c.x, c.y);
                            // Wokół części 0,2 m też musi być nisko (słupek nie wchodzi w ścianę).
                            float around = Mathf.Max(h, surface.HeightAt(c.x + 0.15f, c.y), surface.HeightAt(c.x - 0.15f, c.y),
                                surface.HeightAt(c.x, c.y + 0.15f), surface.HeightAt(c.x, c.y - 0.15f));
                            if (around <= 0.32f) candidates.Add(new Vector3(c.x, Mathf.Max(0f, h), c.y));
                        }
                    }

                    groundSpots = new List<Vector3>();
                    if (candidates.Count > 0)
                    {
                        Vector3 first = candidates[0];
                        foreach (Vector3 c in candidates) if (Mathf.Abs(c.x) + Mathf.Abs(c.z) > Mathf.Abs(first.x) + Mathf.Abs(first.z)) first = c;
                        groundSpots.Add(first);
                        while (groundSpots.Count < 10)
                        {
                            Vector3 best = first;
                            float bestDistance = -1f;
                            foreach (Vector3 c in candidates)
                            {
                                float min = float.MaxValue;
                                foreach (Vector3 g in groundSpots) min = Mathf.Min(min, Flat(c, g));
                                if (min > bestDistance)
                                {
                                    bestDistance = min;
                                    best = c;
                                }
                            }

                            if (bestDistance < 0.35f) break;
                            groundSpots.Add(best);
                        }
                    }
                }

                if (groundSpots.Count == 0) return Corners[index % 4];
                return groundSpots[index % groundSpots.Count];
            }

            private List<(Vector3 p, Vector3 toWall)> wallFeet;

            /// <summary>
            /// Miejsca na gruncie tuż przy ścianie budynku (nisko, a 0,3 m dalej w stronę budynku jest już ściana)
            /// z kierunkiem do ściany – na pył, skrzynie, butle, rury.
            /// </summary>
            public List<(Vector3 p, Vector3 toWall)> WallFeet()
            {
                if (wallFeet != null) return wallFeet;
                wallFeet = new List<(Vector3, Vector3)>();
                Vector3[] dirs = { Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
                for (float x = -Hx + 0.18f; x <= Hx - 0.18f + 0.001f; x += 0.2f)
                {
                    for (float z = -Hz + 0.18f; z <= Hz - 0.18f + 0.001f; z += 0.2f)
                    {
                        float h = surface.HeightAt(x, z);
                        if (h > 0.32f) continue;
                        // Miejsce na część (~0,3 m) też musi być nisko.
                        if (Mathf.Max(surface.HeightAt(x + 0.12f, z), surface.HeightAt(x - 0.12f, z),
                                surface.HeightAt(x, z + 0.12f), surface.HeightAt(x, z - 0.12f)) > 0.32f) continue;
                        foreach (Vector3 d in dirs)
                        {
                            if (surface.HeightAt(x + d.x * 0.32f, z + d.z * 0.32f) < MinRoof) continue;
                            wallFeet.Add((new Vector3(x, Mathf.Max(0f, h), z), d));
                            break;
                        }
                    }
                }

                return wallFeet;
            }

            /// <summary>Miejsce nr i (gdy brakuje płaskich – obok najwyższego punktu).</summary>
            public Vector3 Spot(int index, float fallbackDistance = 0.6f)
            {
                if (index < Spots.Count) return Spots[index];
                float angle = index * 1.7f;
                return Near(Top, fallbackDistance * Mathf.Cos(angle), fallbackDistance * Mathf.Sin(angle));
            }

            public float HeightAt(float x, float z) => surface.HeightAt(x, z);

            /// <summary>Punkt na ziemi/podeście pod (x, z).</summary>
            public Vector3 Ground(Vector3 p) => new Vector3(p.x, Mathf.Max(0f, Mathf.Min(surface.HeightAt(p.x, p.z), 0.3f)), p.z);

            /// <summary>Środek krawędzi (dx, dz = −1/0/1), na wysokości tego, co tam stoi.</summary>
            public Vector3 EdgeMid(int dx, int dz)
            {
                float x = dx * (Hx - 0.3f), z = dz * (Hz - 0.3f);
                return new Vector3(x, Mathf.Max(0f, surface.HeightAt(x, z)), z);
            }

            private Vector3 Near(Vector3 p, float dx, float dz)
            {
                float x = Mathf.Clamp(p.x + dx, -Hx + 0.3f, Hx - 0.3f);
                float z = Mathf.Clamp(p.z + dz, -Hz + 0.3f, Hz - 0.3f);
                return new Vector3(x, Mathf.Max(0f, surface.HeightAt(x, z)), z);
            }

            private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }
    }
}
