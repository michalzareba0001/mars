using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele aktu IV (z kodu, low-poly): stacja dronów, dron, łazik ekspedycyjny, laboratorium astrobiologiczne
    /// i znaleziska na mapie (dziwna skała, meteoryt, złoża diamentów i aresytu, jaskinia lawowa).
    /// </summary>
    public static partial class ModuleModels
    {
        private const string ExplorationFolder = "Assets/Prefabs/Exploration";

        public static void ExplorationAll()
        {
            if (!AssetDatabase.IsValidFolder(ExplorationFolder)) AssetDatabase.CreateFolder("Assets/Prefabs", "Exploration");
            DroneStation();
            AstrobiologyLab();
            DroneModel();
            ExpeditionRoverModel();
            FindModels();
            Ares2Memorial();
        }

        /// <summary>Stacja dronów (4×4): płyta startowa z oznaczeniem, hangar z bramą, maszt z anteną i lampami.</summary>
        public static void DroneStation()
        {
            if (BlenderModels.TryModule("DroneStation")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int pad = b.Mat(M.PadSurface), marking = b.Mat(M.PadMarking), panels = b.Mat(M.Panels), dark = b.Mat(M.Dark);
            int steel = b.Mat(M.Steel), light = b.Mat(M.Light), hazard = b.Mat(M.Hazard), window = b.Mat(M.Window), metal = b.Mat(M.Metal);

            // Płyta 4×4 w pasy, z dwoma kołami lądowisk dronów.
            b.Box(hazard, new Vector3(0f, 0.06f, 0f), new Vector3(3.9f, 0.12f, 3.9f));
            b.Box(pad, new Vector3(0f, 0.125f, 0f), new Vector3(3.7f, 0.01f, 3.7f));
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                const int seg = 16;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = Mathf.PI * 2f * i / seg, a1 = Mathf.PI * 2f * (i + 1) / seg;
                    var c = new Vector3(x, 0.135f, 0.6f);
                    b.Quad(marking, Vector3.up, c + new Vector3(Mathf.Cos(a0) * 0.5f, 0f, Mathf.Sin(a0) * 0.5f), c + new Vector3(Mathf.Cos(a0) * 0.6f, 0f, Mathf.Sin(a0) * 0.6f),
                        c + new Vector3(Mathf.Cos(a1) * 0.6f, 0f, Mathf.Sin(a1) * 0.6f), c + new Vector3(Mathf.Cos(a1) * 0.5f, 0f, Mathf.Sin(a1) * 0.5f));
                }
            }

            // Hangar (−Z) z półokrągłym dachem i bramą.
            b.ChamferBox(panels, new Vector3(0f, 0.6f, -1.15f), new Vector3(3.2f, 0.95f, 1.3f), 0.1f);
            b.Push(new Vector3(0f, 1.07f, -1.15f), Quaternion.Euler(0f, 0f, 90f));
            b.Tube(metal, new Vector3(0f, -1.6f, 0f), new Vector3(0f, 1.6f, 0f), 0.62f, 0.62f, 12, true, true);
            b.Pop();
            b.Box(dark, new Vector3(0f, 0.55f, -0.48f), new Vector3(2.4f, 0.75f, 0.04f));
            for (int i = 0; i < 5; i++) b.Box(steel, new Vector3(0f, 0.25f + i * 0.15f, -0.46f), new Vector3(2.4f, 0.025f, 0.03f));
            b.Box(window, new Vector3(1.61f, 0.75f, -1.15f), new Vector3(0.03f, 0.25f, 0.8f));
            b.Box(light, new Vector3(0f, 1.0f, -0.45f), new Vector3(0.2f, 0.05f, 0.05f));

            // Maszt z anteną i lampą w narożniku.
            var mast = new Vector3(1.65f, 0.12f, 1.65f);
            b.Cylinder(steel, mast, mast + Vector3.up * 2.2f, 0.05f, 6);
            b.Box(light, mast + Vector3.up * 2.25f, new Vector3(0.1f, 0.1f, 0.1f));
            b.Box(dark, mast + Vector3.up * 1.7f, new Vector3(0.5f, 0.04f, 0.04f));
            foreach (Vector3 p in new[] { new Vector3(-1.85f, 0.15f, 1.85f), new Vector3(1.85f, 0.15f, -1.85f), new Vector3(-1.85f, 0.15f, -1.85f) })
                b.Box(light, p, new Vector3(0.1f, 0.06f, 0.1f));

            Save("DroneStation", b);
        }

        /// <summary>Laboratorium astrobiologiczne (segment 4×4): biały moduł z kopułką mikroskopu, oknami i zbiornikami próbek.</summary>
        public static void AstrobiologyLab()
        {
            if (BlenderModels.TryModule("AstrobiologyLab")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), window = b.Mat(M.Window);
            int glass = b.Mat(M.Glass), light = b.Mat(M.Light), green = b.Mat(M.StatusGreen), metal = b.Mat(M.Metal);

            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.95f, 0f), new Vector3(3.3f, 1.55f, 3.3f), 0.3f);
            b.Box(window, new Vector3(0f, 1.15f, 1.66f), new Vector3(2.2f, 0.32f, 0.03f));
            b.Box(window, new Vector3(1.66f, 1.15f, 0f), new Vector3(0.03f, 0.32f, 2.2f));
            b.Box(window, new Vector3(-1.66f, 1.15f, 0f), new Vector3(0.03f, 0.32f, 2.2f));
            b.Box(dark, new Vector3(0f, 1.75f, 0f), new Vector3(3.0f, 0.08f, 3.0f));

            // Kopułka obserwacyjna i zbiorniki z próbkami (zielone).
            b.Tube(steel, new Vector3(0.6f, 1.78f, 0.4f), new Vector3(0.6f, 1.9f, 0.4f), 0.55f, 0.55f, 12, false, false);
            b.Dome(glass, new Vector3(0.6f, 1.9f, 0.4f), 0.52f, 0.4f, 12, 3);
            foreach (float x in new[] { -1.0f, -0.55f })
            {
                b.Cylinder(metal, new Vector3(x, 1.78f, -0.8f), new Vector3(x, 2.25f, -0.8f), 0.16f, 10);
                b.Cylinder(green, new Vector3(x, 2.25f, -0.8f), new Vector3(x, 2.3f, -0.8f), 0.12f, 10);
            }

            b.Box(light, new Vector3(-1.4f, 1.82f, 1.4f), new Vector3(0.1f, 0.06f, 0.1f));
            Corridor(b, -1.65f);
            Save("AstrobiologyLab", b);
        }

        /// <summary>Dron: korpus z kamerą i czterema ramionami; wirniki to osobne dzieci „Rotor0…3” (kręcą się w locie).</summary>
        public static void DroneModel()
        {
            var body = new ModelBuilder();
            int panels = body.Mat(M.Panels), dark = body.Mat(M.Dark), steel = body.Mat(M.Steel), light = body.Mat(M.Light), glass = body.Mat(M.Glass);
            body.ChamferBox(panels, new Vector3(0f, 0.1f, 0f), new Vector3(0.42f, 0.14f, 0.5f), 0.05f);
            body.Box(dark, new Vector3(0f, 0.19f, 0f), new Vector3(0.3f, 0.04f, 0.36f));
            body.Dome(glass, new Vector3(0f, 0.02f, 0.18f), 0.08f, -0.07f, 8, 2);
            body.Box(light, new Vector3(0f, 0.12f, 0.26f), new Vector3(0.08f, 0.03f, 0.02f));
            var arms = new[] { new Vector3(0.38f, 0f, 0.38f), new Vector3(-0.38f, 0f, 0.38f), new Vector3(0.38f, 0f, -0.38f), new Vector3(-0.38f, 0f, -0.38f) };
            foreach (Vector3 a in arms)
            {
                body.Beam(steel, new Vector3(0f, 0.12f, 0f), a + Vector3.up * 0.12f, 0.04f);
                body.Cylinder(dark, a + Vector3.up * 0.08f, a + Vector3.up * 0.18f, 0.05f, 8);
                body.Beam(dark, a + new Vector3(0f, 0.08f, 0f), a + new Vector3(0f, -0.08f, 0f), 0.02f); // nóżka
            }

            var rotor = new ModelBuilder();
            int blade = rotor.Mat(M.Dark), hub = rotor.Mat(M.Steel);
            rotor.Cylinder(hub, Vector3.zero, Vector3.up * 0.03f, 0.03f, 6);
            rotor.Box(blade, new Vector3(0f, 0.025f, 0f), new Vector3(0.36f, 0.01f, 0.05f));
            rotor.Box(blade, new Vector3(0f, 0.025f, 0f), new Vector3(0.05f, 0.01f, 0.36f));

            Mesh bodyMesh = SaveMesh("Drone", body, "Assets/Models");
            Mesh rotorMesh = SaveMesh("DroneRotor", rotor, "Assets/Models");
            string path = $"{ExplorationFolder}/Drone.prefab";
            var root = new GameObject("Drone");
            AddRendererChild(root, "Model", bodyMesh, body);
            for (int i = 0; i < arms.Length; i++)
            {
                var r = new GameObject($"Rotor{i}", typeof(MeshFilter), typeof(MeshRenderer));
                r.transform.SetParent(root.transform, false);
                r.transform.localPosition = arms[i] + Vector3.up * 0.18f;
                r.GetComponent<MeshFilter>().sharedMesh = rotorMesh;
                r.GetComponent<MeshRenderer>().sharedMaterials = MaterialsOf(rotor);
            }

            root.transform.localScale = Vector3.one * 1.6f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (BlenderModels.HasDrone) BlenderModels.Drone(); // model z Blendera
        }

        /// <summary>Łazik ekspedycyjny: sześć kół, kabina z oknami, maszt z kamerami i ramię z wiertłem (dziecko „Arm”).</summary>
        public static void ExpeditionRoverModel()
        {
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), window = b.Mat(M.Window);
            int light = b.Mat(M.Light), solar = b.Mat(M.Solar), hazard = b.Mat(M.Hazard), metal = b.Mat(M.Metal);
            foreach (float x in new[] { -0.55f, 0.55f })
                foreach (float z in new[] { -0.6f, 0f, 0.6f })
                {
                    b.Push(new Vector3(x, 0.24f, z), Quaternion.Euler(0f, 0f, 90f));
                    b.Cylinder(dark, new Vector3(0f, -0.1f, 0f), new Vector3(0f, 0.1f, 0f), 0.24f, 12);
                    b.Cylinder(steel, new Vector3(0f, -0.11f, 0f), new Vector3(0f, 0.11f, 0f), 0.1f, 8);
                    b.Pop();
                }

            b.ChamferBox(metal, new Vector3(0f, 0.45f, 0f), new Vector3(1.0f, 0.18f, 1.7f), 0.05f);
            b.ChamferBox(panels, new Vector3(0f, 0.75f, 0.35f), new Vector3(0.9f, 0.45f, 0.8f), 0.12f);
            b.Box(window, new Vector3(0f, 0.82f, 0.76f), new Vector3(0.7f, 0.2f, 0.02f));
            b.Box(window, new Vector3(0.46f, 0.82f, 0.35f), new Vector3(0.02f, 0.18f, 0.55f));
            b.Box(window, new Vector3(-0.46f, 0.82f, 0.35f), new Vector3(0.02f, 0.18f, 0.55f));
            b.Box(solar, new Vector3(0f, 0.58f, -0.45f), new Vector3(0.95f, 0.04f, 0.7f));
            b.Box(hazard, new Vector3(0f, 0.45f, 0.87f), new Vector3(1.0f, 0.06f, 0.04f));
            b.Box(light, new Vector3(0.3f, 0.62f, 0.87f), new Vector3(0.12f, 0.06f, 0.03f));
            b.Box(light, new Vector3(-0.3f, 0.62f, 0.87f), new Vector3(0.12f, 0.06f, 0.03f));
            b.Cylinder(steel, new Vector3(-0.3f, 0.98f, 0.1f), new Vector3(-0.3f, 1.45f, 0.1f), 0.03f, 6);
            b.Box(dark, new Vector3(-0.3f, 1.5f, 0.1f), new Vector3(0.2f, 0.1f, 0.12f));
            b.Box(light, new Vector3(-0.3f, 1.5f, 0.17f), new Vector3(0.06f, 0.04f, 0.02f));

            var arm = new ModelBuilder();
            int armSteel = arm.Mat(M.Steel), armDark = arm.Mat(M.Dark), armHazard = arm.Mat(M.Hazard);
            arm.Beam(armSteel, Vector3.zero, new Vector3(0f, 0f, 0.55f), 0.06f);
            arm.Beam(armSteel, new Vector3(0f, 0f, 0.55f), new Vector3(0f, -0.35f, 0.75f), 0.05f);
            arm.Cylinder(armHazard, new Vector3(0f, -0.35f, 0.75f), new Vector3(0f, -0.55f, 0.75f), 0.05f, 8);
            arm.Cylinder(armDark, new Vector3(0f, -0.55f, 0.75f), new Vector3(0f, -0.62f, 0.75f), 0.02f, 6);

            Mesh body = SaveMesh("ExpeditionRover", b, "Assets/Models");
            Mesh armMesh = SaveMesh("ExpeditionRoverArm", arm, "Assets/Models");
            string path = $"{ExplorationFolder}/ExpeditionRover.prefab";
            var root = new GameObject("ExpeditionRover");
            var agent = root.AddComponent<UnityEngine.AI.NavMeshAgent>();
            agent.radius = 0.6f;
            agent.height = 1.4f;
            agent.speed = 4f;
            agent.stoppingDistance = 0.3f;
            agent.obstacleAvoidanceType = UnityEngine.AI.ObstacleAvoidanceType.MedQualityObstacleAvoidance;
            AddRendererChild(root, "Model", body, b);
            var armGo = new GameObject("Arm", typeof(MeshFilter), typeof(MeshRenderer));
            armGo.transform.SetParent(root.transform, false);
            armGo.transform.localPosition = new Vector3(0.3f, 0.55f, 0.75f);
            armGo.GetComponent<MeshFilter>().sharedMesh = armMesh;
            armGo.GetComponent<MeshRenderer>().sharedMaterials = MaterialsOf(arm);
            root.transform.localScale = Vector3.one * 1.15f;
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            if (BlenderModels.HasExpeditionRover) BlenderModels.ExpeditionRover(); // model z Blendera
        }

        /// <summary>Znaleziska: model (dziecko „Model”) i świecący znacznik „Beacon” (widoczny, gdy czeka na wyprawę).</summary>
        private static void FindModels()
        {
            // Dziwna skała: ciemny głaz z jasnymi, warstwowymi żyłkami.
            var rock = new ModelBuilder();
            int r1 = rock.Mat(M.Rock), r2 = rock.Mat(M.Dark), vein = rock.Mat(M.Load("M_PadMarking") ?? M.Light);
            rock.Dome(r2, new Vector3(0f, 0f, 0f), 0.9f, 1.1f, 7, 3);
            rock.Dome(r1, new Vector3(0.6f, 0f, 0.4f), 0.5f, 0.5f, 6, 2);
            for (int i = 0; i < 4; i++) rock.Tube(vein, new Vector3(0f, 0.25f + i * 0.2f, 0f), new Vector3(0f, 0.27f + i * 0.2f, 0f),
                0.9f * Mathf.Cos(Mathf.Asin(Mathf.Min(0.99f, (0.26f + i * 0.2f) / 1.1f))) + 0.01f,
                0.9f * Mathf.Cos(Mathf.Asin(Mathf.Min(0.99f, (0.26f + i * 0.2f) / 1.1f))) + 0.01f, 7, false, false);
            SaveFind("FindStrangeRock", rock);

            // Meteoryt: ciemna, metaliczna bryła w małym kraterze.
            var meteor = new ModelBuilder();
            int crater = meteor.Mat(M.Rock), iron = meteor.Mat(M.Metal), burnt = meteor.Mat(M.Dark);
            meteor.Tube(crater, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.2f, 0f), 1.3f, 0.9f, 10, false, false);
            meteor.Dome(burnt, new Vector3(0f, 0.05f, 0f), 0.65f, 0.55f, 7, 2);
            meteor.Dome(iron, new Vector3(0.15f, 0.2f, 0.1f), 0.35f, 0.4f, 6, 2);
            SaveFind("FindMeteorite", meteor);

            // Złoże diamentów: skały z błyszczącymi kryształami.
            var diamond = new ModelBuilder();
            int dRock = diamond.Mat(M.Rock), crystal = diamond.Mat(M.Glass), dLight = diamond.Mat(M.Light);
            diamond.Dome(dRock, Vector3.zero, 1.2f, 0.6f, 8, 2);
            diamond.Dome(dRock, new Vector3(0.9f, 0f, -0.5f), 0.6f, 0.4f, 6, 2);
            for (int i = 0; i < 7; i++)
            {
                float a = i * 0.9f;
                var p = new Vector3(Mathf.Cos(a) * 0.6f, 0.35f, Mathf.Sin(a) * 0.6f);
                diamond.Push(p, Quaternion.Euler(20f, i * 50f, 15f));
                diamond.Tube(crystal, Vector3.zero, Vector3.up * 0.45f, 0.1f, 0.0f, 4, true, false);
                diamond.Pop();
            }

            diamond.Box(dLight, new Vector3(0f, 0.62f, 0f), new Vector3(0.08f, 0.08f, 0.08f));
            SaveFind("FindDiamond", diamond);

            // Złoże aresytu: zielonkawo-niebieskie kryształy (nowy pierwiastek).
            var element = new ModelBuilder();
            int eRock = element.Mat(M.Rock), eCrystal = element.Mat(M.Load("M_Oxygen") ?? M.Glass), eGreen = element.Mat(M.StatusGreen);
            element.Dome(eRock, Vector3.zero, 1.1f, 0.5f, 8, 2);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f;
                var p = new Vector3(Mathf.Cos(a) * 0.45f, 0.3f, Mathf.Sin(a) * 0.45f);
                element.Push(p, Quaternion.Euler(-15f, i * 60f, 10f));
                element.Tube(i % 2 == 0 ? eCrystal : eGreen, Vector3.zero, Vector3.up * 0.7f, 0.13f, 0.02f, 6, true, false);
                element.Pop();
            }

            SaveFind("FindElement", element);

            // Jaskinia lawowa: zapadlisko z ciemnym wejściem.
            var cave = new ModelBuilder();
            int cRock = cave.Mat(M.Rock), hole = cave.Mat(M.Dark);
            cave.Tube(cRock, Vector3.zero, new Vector3(0f, 0.35f, 0f), 1.6f, 1.2f, 10, false, false);
            cave.Cylinder(hole, new Vector3(0f, 0.02f, 0f), new Vector3(0f, 0.04f, 0f), 1.15f, 10);
            cave.Dome(cRock, new Vector3(-1.2f, 0f, 0.8f), 0.6f, 0.6f, 6, 2);
            cave.Dome(cRock, new Vector3(1.0f, 0f, -0.9f), 0.5f, 0.4f, 6, 2);
            SaveFind("FindCave", cave);
        }

        /// <summary>Pomnik ARES-2 (decyzja D1): przechylona rufa statku z dyszą i statecznikami, tablica z nazwiskami, lampki.</summary>
        public static void Ares2Memorial()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Prefabs/Story")) AssetDatabase.CreateFolder("Assets/Prefabs", "Story");
            var b = new ModelBuilder();
            int hull = b.Mat(M.Metal), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), light = b.Mat(M.Light), rock = b.Mat(M.Rock);
            int plaque = b.Mat(M.Load("M_PadMarking") ?? M.Panels);
            b.Tube(rock, Vector3.zero, new Vector3(0f, 0.25f, 0f), 1.45f, 1.2f, 10, false, true);
            b.Push(new Vector3(0f, 0.25f, 0f), Quaternion.Euler(14f, 0f, 6f));
            b.Tube(hull, Vector3.zero, Vector3.up * 2.4f, 0.75f, 0.72f, 14, true, false);
            b.Tube(dark, Vector3.up * 2.4f, Vector3.up * 2.7f, 0.72f, 0.55f, 14, false, true);   // urwana krawędź
            b.Tube(dark, Vector3.zero, Vector3.down * 0.05f, 0.5f, 0.35f, 10, false, true);      // dysza
            for (int i = 0; i < 3; i++)
            {
                b.Push(Vector3.zero, i * 120f);
                b.Box(steel, new Vector3(0f, 0.55f, 0.95f), new Vector3(0.06f, 0.9f, 0.5f));
                b.Pop();
            }

            b.Pop();
            b.ChamferBox(dark, new Vector3(0f, 0.55f, -1.2f), new Vector3(1.0f, 0.6f, 0.12f), 0.04f);
            b.Box(plaque, new Vector3(0f, 0.58f, -1.27f), new Vector3(0.8f, 0.4f, 0.02f));
            foreach (float x in new[] { -0.7f, 0.7f })
            {
                b.Cylinder(steel, new Vector3(x, 0.25f, -1.25f), new Vector3(x, 0.55f, -1.25f), 0.03f, 6);
                b.Box(light, new Vector3(x, 0.58f, -1.25f), new Vector3(0.07f, 0.06f, 0.07f));
            }

            Mesh mesh = SaveMesh("Ares2Memorial", b, "Assets/Models");
            var root = new GameObject("Ares2Memorial");
            AddRendererChild(root, "Model", mesh, b);
            PrefabUtility.SaveAsPrefabAsset(root, "Assets/Prefabs/Story/Ares2Memorial.prefab");
            Object.DestroyImmediate(root);
        }

        private static Material[] MaterialsOf(ModelBuilder b)
        {
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            return materials;
        }

        private static void SaveFind(string name, ModelBuilder b)
        {
            var beacon = new ModelBuilder();
            int glow = beacon.Mat(M.Light), pole = beacon.Mat(M.Steel);
            beacon.Cylinder(pole, Vector3.zero, Vector3.up * 2.6f, 0.03f, 6);
            beacon.Push(Vector3.up * 2.9f, Quaternion.Euler(0f, 45f, 0f));
            beacon.Tube(glow, Vector3.zero, Vector3.up * 0.25f, 0.18f, 0f, 4, true, false);
            beacon.Tube(glow, Vector3.zero, Vector3.down * 0.25f, 0.18f, 0f, 4, true, false);
            beacon.Pop();

            Mesh mesh = SaveMesh(name, b, "Assets/Models");
            Mesh beaconMesh = SaveMesh("FindBeacon", beacon, "Assets/Models");
            var root = new GameObject(name);
            AddRendererChild(root, "Model", mesh, b);
            AddRendererChild(root, "Beacon", beaconMesh, beacon);
            PrefabUtility.SaveAsPrefabAsset(root, $"{ExplorationFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            if (BlenderModels.HasFind(name)) BlenderModels.Find(name); // model z Blendera
        }
    }
}
