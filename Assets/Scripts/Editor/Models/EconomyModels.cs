using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>Modele aktu V (z kodu, low-poly): wiertnia głębinowa, szlifiernia, hotel, kapsuła eksportowa.</summary>
    public static partial class ModuleModels
    {
        public static void EconomyAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Economy")) AssetDatabase.CreateFolder("Assets/Prefabs", "Economy");
            DiamondDrill();
            Cutter();
            Hotel();
            ExportCapsule();
        }

        /// <summary>Wiertnia głębinowa (3×3): kratownicowa wieża z głowicą, platforma, zbiornik płuczki, kontener na urobek.</summary>
        public static void DiamondDrill()
        {
            if (BlenderModels.TryModule("DiamondDrill")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), hazard = b.Mat(M.Hazard), panels = b.Mat(M.Panels);
            int metal = b.Mat(M.Metal), light = b.Mat(M.Light), glass = b.Mat(M.Glass);
            b.Box(dark, new Vector3(0f, 0.1f, 0f), new Vector3(2.9f, 0.2f, 2.9f));
            b.Box(hazard, new Vector3(0f, 0.21f, 0f), new Vector3(1.4f, 0.02f, 1.4f));
            // Wieża: cztery nogi zbiegające się ku górze i poprzeczki.
            const float h = 4.2f;
            Vector3[] feet = { new Vector3(-0.7f, 0.2f, -0.7f), new Vector3(0.7f, 0.2f, -0.7f), new Vector3(0.7f, 0.2f, 0.7f), new Vector3(-0.7f, 0.2f, 0.7f) };
            Vector3 top = new Vector3(0f, h, 0f);
            foreach (Vector3 f in feet) b.Beam(steel, f, Vector3.Lerp(f, top, 0.85f), 0.08f);
            for (int k = 1; k < 5; k++)
            {
                float t = k / 5f * 0.85f;
                for (int i = 0; i < 4; i++) b.Beam(steel, Vector3.Lerp(feet[i], top, t), Vector3.Lerp(feet[(i + 1) % 4], top, t), 0.04f);
            }

            b.Box(dark, new Vector3(0f, h - 0.4f, 0f), new Vector3(0.5f, 0.3f, 0.5f));
            b.Box(light, new Vector3(0f, h - 0.2f, 0f), new Vector3(0.12f, 0.12f, 0.12f));
            b.Cylinder(metal, new Vector3(0f, 0.2f, 0f), new Vector3(0f, h - 0.5f, 0f), 0.12f, 8); // przewód wiertniczy
            b.Cylinder(dark, new Vector3(0f, 1.2f, 0f), new Vector3(0f, 1.6f, 0f), 0.3f, 10);       // głowica
            // Kabina operatora, zbiornik i kontener na urobek.
            b.ChamferBox(panels, new Vector3(1.05f, 0.65f, -0.95f), new Vector3(0.75f, 0.9f, 0.75f), 0.08f);
            b.Box(glass, new Vector3(1.05f, 0.85f, -0.57f), new Vector3(0.55f, 0.3f, 0.02f));
            b.Cylinder(metal, new Vector3(-1.0f, 0.2f, 0.95f), new Vector3(-1.0f, 1.2f, 0.95f), 0.38f, 12);
            b.ChamferBox(hazard, new Vector3(1.0f, 0.45f, 1.0f), new Vector3(0.8f, 0.5f, 0.7f), 0.05f);
            Save("DiamondDrill", b);
        }

        /// <summary>Szlifiernia (segment 4×4): hala z przeszklonym dachem, stoły z laserem (czerwone światła), szafa sterująca.</summary>
        public static void Cutter()
        {
            if (BlenderModels.TryModule("Cutter")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), glass = b.Mat(M.Glass);
            int window = b.Mat(M.Window), light = b.Mat(M.Light), metal = b.Mat(M.Metal);
            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.85f, 0f), new Vector3(3.3f, 1.35f, 3.3f), 0.2f);
            b.Box(glass, new Vector3(0f, 1.56f, 0f), new Vector3(2.4f, 0.08f, 2.4f));
            for (int i = -1; i <= 1; i++) b.Box(steel, new Vector3(i * 0.8f, 1.6f, 0f), new Vector3(0.06f, 0.06f, 2.4f));
            b.Box(window, new Vector3(0f, 1.0f, 1.66f), new Vector3(2.4f, 0.3f, 0.02f));
            b.Box(window, new Vector3(1.66f, 1.0f, 0f), new Vector3(0.02f, 0.3f, 2.4f));
            // Komin wyciągu i szafa sterująca na dachu.
            b.Cylinder(metal, new Vector3(-1.2f, 1.52f, -1.2f), new Vector3(-1.2f, 2.2f, -1.2f), 0.14f, 8);
            b.ChamferBox(dark, new Vector3(1.1f, 1.75f, -1.1f), new Vector3(0.6f, 0.4f, 0.5f), 0.05f);
            b.Box(light, new Vector3(1.1f, 1.98f, -1.1f), new Vector3(0.1f, 0.06f, 0.1f));
            Corridor(b, -1.65f);
            Save("Cutter", b);
        }

        /// <summary>Hotel Mars (segment 4×4): trzykondygnacyjna wieża z panoramicznymi oknami, tarasem i neonem.</summary>
        public static void Hotel()
        {
            if (BlenderModels.TryModule("Hotel")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), window = b.Mat(M.Window);
            int glass = b.Mat(M.Glass), light = b.Mat(M.Light), accent = b.Mat(M.Load("M_AccentRelax") ?? M.Metal);
            Plinth(b, 1.8f, 1.8f);
            for (int floor = 0; floor < 3; floor++)
            {
                float y = 0.16f + floor * 1.0f;
                float r = 1.6f - floor * 0.12f;
                b.Tube(panels, new Vector3(0f, y, 0f), new Vector3(0f, y + 0.92f, 0f), r, r, 12, false, false);
                b.Tube(window, new Vector3(0f, y + 0.35f, 0f), new Vector3(0f, y + 0.7f, 0f), r + 0.02f, r + 0.02f, 12, false, false);
                b.Tube(accent, new Vector3(0f, y + 0.9f, 0f), new Vector3(0f, y + 1.0f, 0f), r + 0.1f, r + 0.1f, 12, false, true);
            }

            b.Dome(glass, new Vector3(0f, 3.16f, 0f), 1.25f, 0.6f, 12, 3);
            b.Cylinder(steel, new Vector3(0f, 3.7f, 0f), new Vector3(0f, 4.3f, 0f), 0.04f, 6);
            b.Box(light, new Vector3(0f, 4.35f, 0f), new Vector3(0.1f, 0.1f, 0.1f));
            // Neon „HOTEL” nad wejściem.
            b.Box(dark, new Vector3(0f, 2.0f, -1.6f), new Vector3(1.4f, 0.32f, 0.08f));
            b.Box(light, new Vector3(0f, 2.0f, -1.65f), new Vector3(1.2f, 0.18f, 0.02f));
            Corridor(b, -1.6f);
            Save("Hotel", b);
        }

        /// <summary>Kapsuła eksportowa / prom: stożkowa kapsuła z osłoną termiczną i nogami.</summary>
        public static void ExportCapsule()
        {
            var b = new ModelBuilder();
            int hull = b.Mat(M.Metal), dark = b.Mat(M.Dark), light = b.Mat(M.Light), hazard = b.Mat(M.Hazard);
            b.Tube(hull, new Vector3(0f, 0.3f, 0f), new Vector3(0f, 1.5f, 0f), 0.75f, 0.32f, 12, false, true);
            b.Tube(dark, new Vector3(0f, 0.1f, 0f), new Vector3(0f, 0.3f, 0f), 0.8f, 0.75f, 12, true, false);
            b.Box(hazard, new Vector3(0f, 0.9f, 0.55f), new Vector3(0.4f, 0.08f, 0.04f));
            b.Box(light, new Vector3(0f, 1.52f, 0f), new Vector3(0.08f, 0.06f, 0.08f));
            for (int i = 0; i < 3; i++)
            {
                float a = i * Mathf.PI * 2f / 3f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Beam(dark, d * 0.6f + Vector3.up * 0.3f, d * 0.95f, 0.05f);
            }

            Mesh mesh = SaveMesh("ExportCapsule", b, "Assets/Models");
            var root = new GameObject("ExportCapsule");
            AddRendererChild(root, "Model", mesh, b);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Economy/ExportCapsule.prefab");
            Object.DestroyImmediate(root);
            if (BlenderModels.HasExportCapsule) BlenderModels.ExportCapsule(); // model z Blendera
        }

        private static Transform FindDeep(Transform parent, string childName)
        {
            foreach (Transform child in parent)
            {
                if (child.name == childName) return child;
                Transform found = FindDeep(child, childName);
                if (found != null) return found;
            }

            return null;
        }

        /// <summary>Turysta: kopia prefabu astronauty bez logiki załogi (zostaje model, animacja chodu i nawigacja).</summary>
        public static void TouristPrefab()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Economy")) AssetDatabase.CreateFolder("Assets/Prefabs", "Economy");
            const string target = "Assets/Prefabs/Economy/Tourist.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents("Assets/Prefabs/Astronaut.prefab");
            foreach (var astronaut in root.GetComponentsInChildren<MarsColony.Crew.Astronaut>(true)) Object.DestroyImmediate(astronaut);
            foreach (var collider in root.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(collider);
            if (root.GetComponent<UnityEngine.AI.NavMeshAgent>() == null) root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            if (root.GetComponent<MarsColony.Economy.Tourist>() == null) root.AddComponent<MarsColony.Economy.Tourist>();
            root.name = "Tourist";
            // Turysta zamiast klucza trzyma aparat i robi zdjęcia.
            Transform tool = FindDeep(root.transform, "Tool");
            var camera = BlenderModels.TouristCamera();
            if (tool != null && camera.HasValue)
            {
                for (int i = tool.childCount - 1; i >= 0; i--) Object.DestroyImmediate(tool.GetChild(i).gameObject);
                var go = new GameObject("Tool_Camera", typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(tool, false);
                go.GetComponent<MeshFilter>().sharedMesh = camera.Value.mesh;
                go.GetComponent<MeshRenderer>().sharedMaterials = camera.Value.materials;
            }

            PrefabUtility.SaveAsPrefabAsset(root, target);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
