using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele zrobione w Blenderze (FBX w Assets/Models/Blender) podpinane pod istniejące prefaby.
    /// Z Blendera bierzemy tylko geometrię; materiały z Blendera są podmieniane na nasze (shader Dusty Lit),
    /// żeby działał pył, burze i odbicia jak na reszcie bazy.
    ///
    /// Umowa eksportu z Blendera: skala gry (1 j. = 1 m), przód modelu na −Y w Blenderze (= +Z w Unity),
    /// punkt zerowy na środku spodu, części łączone w jedną siatkę na każde dziecko prefabu (np. „Model”, „Cargo”).
    /// </summary>
    public static class BlenderModels
    {
        private const string RoverFbx = "Assets/Models/Blender/Rover.fbx";

        /// <summary>Nazwa materiału w Blenderze → nazwa naszego materiału w Assets/Materials/Modules.</summary>
        private static readonly Dictionary<string, string> RoverMaterials = new()
        {
            { "Rover_WhitePaint", "M_ModulePanels" },
            { "Rover_DarkMetal", "M_DarkMetal" },
            { "Rover_Aluminium", "M_Steel" },
            { "Rover_WheelAlu", "M_Metal" },
            { "Rover_Orange", "M_RoverOrange" },
            { "Rover_Beacon", "M_Beacon" },
            { "Rover_GoldFoil", "M_AccentWorkshop" },
            { "Rover_Lens", "M_Glass" },
            { "Rover_Solar", "M_Solar" },
            { "Rover_Crystal", "M_OreCrystal" },
            { "Rover_Ore", "M_Rock" },
        };

        private const string OreDepositFbx = "Assets/Models/Blender/OreDeposit.fbx";

        private static readonly Dictionary<string, string> OreDepositMaterials = new()
        {
            { "Ore_Rock", "M_Rock" },
            { "Ore_Crystal", "M_OreCrystal" },
            { "Ore_Regolith", "M_Regolith" },
        };

        private const string RocketFbx = "Assets/Models/Blender/Rocket.fbx";
        private const string CapsuleFbx = "Assets/Models/Blender/SupplyCapsule.fbx";
        private const string BedroomFbx = "Assets/Models/Blender/Bedroom.fbx";

        public static bool HasRocket => AssetDatabase.LoadAssetAtPath<GameObject>(RocketFbx) != null;
        public static bool HasBedroom => AssetDatabase.LoadAssetAtPath<GameObject>(BedroomFbx) != null;

        /// <summary>
        /// Rakieta: jedna siatka (kadłub, nos, klapy, nogi, silniki, płyta lądowiska) w „Visual/Model”.
        /// Wymiary jak w modelu z kodu (promień 1,6 m, wysokość 13,83 m), więc dodatki poziomów pasują.
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: rakieta")]
        public static void Rocket()
        {
            if (!ImportWithOurMaterials(RocketFbx, Same("M_PadSurface", "M_Hazard", "M_DarkMetal", "M_Light",
                    "M_RocketHull", "M_Steel", "M_HeatTiles", "M_ModuleWindow", "M_Beacon"))) return;
            ApplyToPrefab(RocketFbx, "Assets/Prefabs/Rocket.prefab", "Visual/Model");
            Debug.Log("Rakieta z Blendera podpięta pod Assets/Prefabs/Rocket.prefab.");
        }

        /// <summary>
        /// Kapsuła z zaopatrzeniem: „Body” i „Parachute”. Gra barwi kolorem dostawy materiał nr 1 –
        /// w korpusie to pas M_Accent, w spadochronie czasza (kolejność materiałów ustalona w Blenderze).
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: kapsuła z zaopatrzeniem")]
        public static void SupplyCapsule()
        {
            if (!ImportWithOurMaterials(CapsuleFbx, Same("M_Steel", "M_Accent", "M_HeatTiles", "M_DarkMetal",
                    "M_Metal", "M_Hazard", "M_Light", "M_Beacon"))) return;
            ApplyToPrefab(CapsuleFbx, "Assets/Prefabs/SupplyCapsule.prefab", "Body", "Parachute");
            Debug.Log("Kapsuła z Blendera podpięta pod Assets/Prefabs/SupplyCapsule.prefab.");
        }

        /// <summary>
        /// Sypialnia (wieżowiec): parter „Model”, dach „Roof” (na wysokości 2,02 m) i siatka piętra
        /// (1,3 m) w komponencie BedroomTower – piętra składa on sam w trakcie gry.
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: sypialnia")]
        public static void Bedroom()
        {
            if (!ImportWithOurMaterials(BedroomFbx, Same("M_DarkMetal", "M_Steel", "M_ModulePanels", "M_AccentBedroom",
                    "M_Insulation", "M_ModuleWindow", "M_StatusGreen", "M_ModuleMetal", "M_Light", "M_Greenhouse",
                    "M_Grating", "M_Beacon"))) return;
            const string prefabPath = "Assets/Prefabs/Modules/Bedroom.prefab";
            ApplyToPrefab(BedroomFbx, prefabPath, "Model", "Roof");

            Transform floor = AssetDatabase.LoadAssetAtPath<GameObject>(BedroomFbx).transform.Find("Floor");
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            var so = new SerializedObject(root.GetComponent<MarsColony.Building.BedroomTower>());
            so.FindProperty("floorMesh").objectReferenceValue = floor.GetComponent<MeshFilter>().sharedMesh;
            Material[] materials = floor.GetComponent<MeshRenderer>().sharedMaterials;
            SerializedProperty list = so.FindProperty("floorMaterials");
            list.arraySize = materials.Length;
            for (int i = 0; i < materials.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = materials[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("Sypialnia z Blendera podpięta pod " + prefabPath + ".");
        }

        private const string TransportRoverFbx = "Assets/Models/Blender/TransportRover.fbx";
        private const string RobotFbx = "Assets/Models/Blender/Robot.fbx";

        public static bool HasTransportRover => AssetDatabase.LoadAssetAtPath<GameObject>(TransportRoverFbx) != null;
        public static bool HasRobot => AssetDatabase.LoadAssetAtPath<GameObject>(RobotFbx) != null;

        /// <summary>Łazik transportowy: kabina ciśnieniowa, 6 kół na wahaczach, właz dokujący z tyłu (dziecko „Model”).</summary>
        [MenuItem("Mars Colony/Modele/Blender: łazik transportowy")]
        public static void TransportRover()
        {
            EnsureOrangePaint();
            if (!ImportWithOurMaterials(TransportRoverFbx, Same("M_DarkMetal", "M_Metal", "M_Steel", "M_AccentWorkshop",
                    "M_ModulePanels", "M_ModuleWindow", "M_Glass", "M_RoverOrange", "M_Light", "M_Hazard", "M_Solar",
                    "M_Beacon"))) return;
            ApplyToPrefab(TransportRoverFbx, "Assets/Prefabs/TransportRover.prefab", "Model");
            Debug.Log("Łazik transportowy z Blendera podpięty pod Assets/Prefabs/TransportRover.prefab.");
        }

        /// <summary>Robot budowlany: gąsienice, ramiona ze spawarką i chwytakiem, głowa z wizjerem (dziecko „Model”).</summary>
        [MenuItem("Mars Colony/Modele/Blender: robot")]
        public static void Robot()
        {
            if (!ImportWithOurMaterials(RobotFbx, Same("M_DarkMetal", "M_Metal", "M_Steel", "M_ModulePanels", "M_Hazard",
                    "M_StatusGreen", "M_Light", "M_AccentWorkshop", "M_Beacon"))) return;
            ApplyToPrefab(RobotFbx, "Assets/Prefabs/Robot.prefab", "Model");
            Debug.Log("Robot z Blendera podpięty pod Assets/Prefabs/Robot.prefab.");
        }

        // ---------- Etap 5: energia ----------

        private const string SolarPanelsFbx = "Assets/Models/Blender/SolarPanels.fbx";
        private const string BatteryFbx = "Assets/Models/Blender/Battery.fbx";
        private const string WindTurbineFbx = "Assets/Models/Blender/WindTurbine.fbx";

        public static bool HasSolarPanels => AssetDatabase.LoadAssetAtPath<GameObject>(SolarPanelsFbx) != null;
        public static bool HasBattery => AssetDatabase.LoadAssetAtPath<GameObject>(BatteryFbx) != null;
        public static bool HasWindTurbine => AssetDatabase.LoadAssetAtPath<GameObject>(WindTurbineFbx) != null;

        /// <summary>Panele słoneczne: dwa stoły z siatką ogniw, nogi na palach, falownik, czujnik, szczotka (dziecko „Model”).</summary>
        [MenuItem("Mars Colony/Modele/Blender: panele słoneczne")]
        public static void SolarPanels()
        {
            if (!ImportWithOurMaterials(SolarPanelsFbx, Same("M_Steel", "M_Solar", "M_DarkMetal", "M_Metal", "M_Hazard",
                    "M_ModulePanels", "M_StatusGreen", "M_Light"))) return;
            ApplyToPrefab(SolarPanelsFbx, "Assets/Prefabs/Modules/SolarPanels.prefab", "Model");
            Debug.Log("Panele słoneczne z Blendera podpięte.");
        }

        /// <summary>Bateria: szafa z drzwiami i żaluzjami, żebra, wentylatory, diody, słupki ochronne (dziecko „Model”).</summary>
        [MenuItem("Mars Colony/Modele/Blender: bateria")]
        public static void Battery()
        {
            if (!ImportWithOurMaterials(BatteryFbx, Same("M_DarkMetal", "M_Hazard", "M_Battery", "M_Steel", "M_StatusGreen",
                    "M_Metal", "M_ModulePanels", "M_Light"))) return;
            ApplyToPrefab(BatteryFbx, "Assets/Prefabs/Modules/Battery.prefab", "Model");
            Debug.Log("Bateria z Blendera podpięta.");
        }

        /// <summary>
        /// Wiatrak: wieża z gondolą („Model”) i osobny wirnik („Rotor”, punkt obrotu w piaście, oś Z) –
        /// obraca go WindTurbineRotor.
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: wiatrak")]
        public static void WindTurbine()
        {
            if (!ImportWithOurMaterials(WindTurbineFbx, Same("M_DarkMetal", "M_Hazard", "M_Metal", "M_ModulePanels",
                    "M_Steel", "M_Grating", "M_Light", "M_StatusGreen", "M_Beacon"))) return;
            ApplyToPrefab(WindTurbineFbx, "Assets/Prefabs/Modules/WindTurbine.prefab", "Model", "Rotor");
            Debug.Log("Wiatrak z Blendera podpięty.");
        }

        /// <summary>Wszystkie trzy budynki energii, potem dopasowanie części ulepszeń i detali do nowych modeli.</summary>
        [MenuItem("Mars Colony/Modele/Blender: energia (panele, bateria, wiatrak)")]
        public static void Energy()
        {
            SolarPanels();
            Battery();
            WindTurbine();
            LevelVisualsSetup.RunFor("SolarPanels", "Battery", "WindTurbine");
            AssetDatabase.SaveAssets();
        }

        private const string KitchenFbx = "Assets/Models/Blender/Kitchen.fbx";
        private const string ShowersFbx = "Assets/Models/Blender/Showers.fbx";

        public static bool HasKitchen => AssetDatabase.LoadAssetAtPath<GameObject>(KitchenFbx) != null;
        public static bool HasShowers => AssetDatabase.LoadAssetAtPath<GameObject>(ShowersFbx) != null;

        /// <summary>
        /// Kuchnia: dach jednospadowy z rąbkiem, komin z odciągami, turbina wyciągu, świetlik, okno wydawki z blatem
        /// i donicą ziół, butle z gazem, klimatyzator, skrzynie z żywnością, korytarz do bazy (dziecko „Model”).
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: kuchnia")]
        public static void Kitchen()
        {
            if (!ImportWithOurMaterials(KitchenFbx, Same("M_DarkMetal", "M_Metal", "M_Steel", "M_ModulePanels",
                    "M_AccentKitchen", "M_Hazard", "M_ModuleMetal", "M_ModuleWindow", "M_Beacon", "M_Greenhouse",
                    "M_Light", "M_StatusGreen", "M_Int_Kitchen"))) return;
            ApplyToPrefab(KitchenFbx, "Assets/Prefabs/Modules/Kitchen.prefab", "Model");
            Debug.Log("Kuchnia z Blendera podpięta.");
        }

        /// <summary>
        /// Prysznice: ośmiokątny zbiornik z bulajami, barierka na dachu, dwa baki z dennicami, manometrami
        /// i wskaźnikiem poziomu, rury z zaworami, podgrzewacz, drabinka, korytarz do bazy (dziecko „Model”).
        /// </summary>
        [MenuItem("Mars Colony/Modele/Blender: prysznice")]
        public static void Showers()
        {
            if (!ImportWithOurMaterials(ShowersFbx, Same("M_DarkMetal", "M_Metal", "M_Steel", "M_ModulePanels",
                    "M_ModuleMetal", "M_AccentShowers", "M_ModuleWindow", "M_Hazard", "M_Water", "M_Light",
                    "M_StatusGreen"))) return;
            ApplyToPrefab(ShowersFbx, "Assets/Prefabs/Modules/Showers.prefab", "Model");
            Debug.Log("Prysznice z Blendera podpięte.");
        }

        /// <summary>Kuchnia i prysznice, potem dopasowanie części ulepszeń i detali do nowych brył.</summary>
        [MenuItem("Mars Colony/Modele/Blender: segmenty mieszkalne (kuchnia, prysznice)")]
        public static void Habitat()
        {
            Kitchen();
            Showers();
            LevelVisualsSetup.RunFor("Kitchen", "Showers");
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Budynki z jednym dzieckiem „Model”, podmieniane paczkami. Nazwa = plik FBX w Assets/Models/Blender
        /// i prefab w Assets/Prefabs/Modules. Materiały rozpoznajemy same: nazwy z Blendera = nazwy naszych materiałów.
        /// </summary>
        private static readonly string[] Batch6b =
        {
            "OxygenGenerator", "WaterExtractor", "WaterRecycler", "Storage", "RoverGarage", "Mine", "WeatherStation", "Gym",
            "MedBay", "FoodStorage",
        };

        private static readonly string[] Batch6c =
        {
            "AstrobiologyLab", "Cutter", "DeepWell", "DiamondDrill", "DroneStation", "Glassworks", "House", "RailStation",
            "SeismicStation", "Refinery",
        };

        private static readonly string[] Batch6d = { "Workshop", "OxygenTank", "WaterTower", "RobotFactory", "School", "Cinema", "ResearchCenter", "ScienceCenter", "Hotel", "LandingPad" };
        // Paczka 4: szklarnia i cmentarz podmieniają tylko „Model” – wnętrze, rośliny i groby zostają z kodu.
        private static readonly string[] Batch6e =
        {
            "Habitat", "Greenhouse", "Cemetery", "Composter", "MushroomFarm", "ChickenCoop", "FishFarm", "Reactor",
            "ColonyCenter", "Spaceport", "Dome",
        };

        // Nowe budynki dodane już z modelem z Blendera.
        private static readonly string[] Batch7 = { "Sinterer" };

        private static readonly HashSet<string> SimpleModules = new(Batch6b.Concat(Batch6c).Concat(Batch6d).Concat(Batch6e).Concat(Batch7));

        private static string ModuleFbx(string name) => $"Assets/Models/Blender/{name}.fbx";

        /// <summary>
        /// Jeśli budynek ma model z Blendera – podpina go i zwraca true (generator z kodu wtedy nic nie robi).
        /// </summary>
        public static bool TryModule(string name)
        {
            if (!SimpleModules.Contains(name) || AssetDatabase.LoadAssetAtPath<GameObject>(ModuleFbx(name)) == null) return false;
            Module(name);
            return true;
        }

        private static void Module(string name)
        {
            string fbx = ModuleFbx(name);
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbx);
            if (model == null) return;
            // Materiały z pliku: każdy, który ma nasz odpowiednik o tej samej nazwie, podmieniamy na nasz.
            var names = new List<string>();
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
                foreach (Material material in renderer.sharedMaterials)
                {
                    if (material == null || names.Contains(material.name)) continue;
                    if (M.Load(material.name) != null) names.Add(material.name);
                    else Debug.LogWarning($"{name}: brak naszego materiału {material.name}.");
                }
            if (!ImportWithOurMaterials(fbx, Same(names.ToArray()))) return;
            ApplyToPrefab(fbx, $"Assets/Prefabs/Modules/{name}.prefab", "Model");
            Debug.Log($"{name} z Blendera podpięty.");
        }

        /// <summary>Podpina paczkę budynków, potem części ulepszeń i miniatury w menu budowy.</summary>
        private static void ApplyBatch(string[] names)
        {
            foreach (string name in names) TryModule(name);
            LevelVisualsSetup.RunFor(names);
            foreach (string name in names)
            {
                var def = AssetDatabase.LoadAssetAtPath<MarsColony.Building.ModuleDefinition>($"Assets/Data/Modules/{name}.asset");
                if (def != null) BuildMenuIcons.RenderOne(def);
            }

            AssetDatabase.SaveAssets();
        }

        [MenuItem("Mars Colony/Modele/Blender: paczka 1 (tlen, woda, magazyny, garaż, kopalnia, meteo, siłownia, ambulatorium)")]
        public static void TenBuildings() => ApplyBatch(Batch6b);

        [MenuItem("Mars Colony/Modele/Blender: paczka 2 (laboratorium, szlifiernia, wiertnie, drony, huta, dom, dworzec, sejsmika, rafineria)")]
        public static void SecondBatch() => ApplyBatch(Batch6c);

        [MenuItem("Mars Colony/Modele/Blender: paczka 3 (warsztat, zbiorniki, fabryka, szkoła, kino, centra, hotel, lądowisko)")]
        public static void ThirdBatch()
        {
            InteriorWindows.Run(); // materiały szyb z wnętrzem muszą istnieć przed podpięciem modeli
            ApplyBatch(Batch6d);
        }

        [MenuItem("Mars Colony/Modele/Blender: paczka 4 (habitat, szklarnia, cmentarz, farmy, reaktor, centrum, kosmoport, kopuła)")]
        public static void FourthBatch()
        {
            InteriorWindows.Run();
            ApplyBatch(Batch6e);
        }

        // ---------- Etap 7: astronauta, dron, łazik ekspedycyjny ----------
        // Części ruchome zostają w prefabach (stawy astronauty, wirniki drona, ramię łazika) – podmieniamy tylko siatki.
        // Siatki „wypiekamy” do osobnych plików (bez obrotów z FBX), żeby części kręciły się wokół właściwych osi.

        private const string AstronautFbx = "Assets/Models/Blender/Astronaut.fbx";
        private const string DroneFbx = "Assets/Models/Blender/Drone.fbx";
        private const string ExpeditionRoverFbx = "Assets/Models/Blender/ExpeditionRover.fbx";
        private const string BakedFolder = "Assets/Models/Blender/Baked";

        public static bool HasAstronaut => AssetDatabase.LoadAssetAtPath<GameObject>(AstronautFbx) != null;
        public static bool HasDrone => AssetDatabase.LoadAssetAtPath<GameObject>(DroneFbx) != null;
        public static bool HasExpeditionRover => AssetDatabase.LoadAssetAtPath<GameObject>(ExpeditionRoverFbx) != null;

        [MenuItem("Mars Colony/Modele/Blender: astronauta, dron, łazik ekspedycyjny")]
        public static void Units()
        {
            Astronaut();
            Drone();
            ExpeditionRover();
            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Astronauta: obiekty „Staw__Materiał” z FBX trafiają jako dzieci do stawów modelu (Pelvis, LegL, KneeL, Torso,
        /// Helmet, ArmL, ElbowL, Tool…), które porusza AstronautAnimator. Części z M_SuitAccent nazywamy „Accent_…” –
        /// gra barwi je kolorem specjalizacji.
        /// </summary>
        public static void Astronaut()
        {
            if (!ImportAuto(AstronautFbx)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(AstronautFbx).transform;
            const string prefabPath = "Assets/Prefabs/Astronaut.prefab";
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            Transform model = root.transform.Find("Model");
            var joints = new Dictionary<string, Transform>();
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t != model && t.GetComponent<MeshRenderer>() == null) joints[t.name] = t;

            foreach (Transform joint in joints.Values)
                for (int i = joint.childCount - 1; i >= 0; i--)
                    if (joint.GetChild(i).GetComponent<MeshRenderer>() != null) Object.DestroyImmediate(joint.GetChild(i).gameObject);

            foreach (Transform source in fbx)
            {
                string[] parts = source.name.Split(new[] { "__" }, System.StringSplitOptions.None);
                if (parts.Length != 2 || !joints.TryGetValue(parts[0], out Transform joint))
                {
                    Debug.LogWarning($"Astronauta: nie wiem, gdzie dać {source.name}.");
                    continue;
                }

                string material = parts[1];
                Mesh mesh = Bake(source, fbx, $"Astronaut_{parts[0]}_{material.Replace("M_", "")}");
                var piece = new GameObject(material == "M_SuitAccent" ? $"Accent_{parts[0]}" : $"{parts[0]}_{material.Replace("M_", "")}");
                piece.transform.SetParent(joint, false);
                piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                piece.AddComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log("Astronauta z Blendera podpięty.");
            // Turysta to kopia astronauty – odświeżamy go razem z nim.
            if (AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Economy/Tourist.prefab") != null) ModuleModels.TouristPrefab();
        }

        /// <summary>Dron: korpus „Model” i ta sama siatka wirnika w Rotor0…3 (pozycje wirników bez zmian).</summary>
        public static void Drone()
        {
            if (!ImportAuto(DroneFbx)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(DroneFbx).transform;
            ReplaceMeshes("Assets/Prefabs/Exploration/Drone.prefab", fbx, ("Model", "Model", "Drone_Model"), ("Rotor", "Rotor", "Drone_Rotor"));
            Debug.Log("Dron z Blendera podpięty.");
        }

        /// <summary>Łazik ekspedycyjny: „Model” i ramię z wiertłem „Arm” (przegub ramienia bez zmian).</summary>
        public static void ExpeditionRover()
        {
            if (!ImportAuto(ExpeditionRoverFbx)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ExpeditionRoverFbx).transform;
            ReplaceMeshes("Assets/Prefabs/Exploration/ExpeditionRover.prefab", fbx, ("Model", "Model", "ExpeditionRover_Model"),
                ("Arm", "Arm", "ExpeditionRover_Arm"));
            Debug.Log("Łazik ekspedycyjny z Blendera podpięty.");
        }

        // ---------- Etap 8: znaleziska i kapsuła eksportowa ----------

        private static readonly string[] Finds = { "FindStrangeRock", "FindMeteorite", "FindDiamond", "FindElement", "FindCave" };
        private const string ExportCapsuleFbx = "Assets/Models/Blender/ExportCapsule.fbx";

        public static bool HasFind(string name) => AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/Blender/{name}.fbx") != null;
        public static bool HasExportCapsule => AssetDatabase.LoadAssetAtPath<GameObject>(ExportCapsuleFbx) != null;

        [MenuItem("Mars Colony/Modele/Blender: znaleziska i kapsuła eksportowa")]
        public static void FindsAndCapsule()
        {
            foreach (string name in Finds) Find(name);
            ExportCapsule();
            AssetDatabase.SaveAssets();
        }

        /// <summary>Znalezisko: „Model” i świecący znacznik „Beacon” (wspólny wygląd, osobna kopia siatki w każdym pliku).</summary>
        public static void Find(string name)
        {
            string fbxPath = $"Assets/Models/Blender/{name}.fbx";
            if (!ImportAuto(fbxPath)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath).transform;
            ReplaceMeshes($"Assets/Prefabs/Exploration/{name}.prefab", fbx, ("Model", "Model", $"{name}_Model"),
                ("Beacon", "Beacon", "FindBeacon"));
            Debug.Log($"{name} z Blendera podpięte.");
        }

        /// <summary>Kapsuła eksportowa / prom turystów: jedna siatka „Model”.</summary>
        public static void ExportCapsule()
        {
            if (!ImportAuto(ExportCapsuleFbx)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(ExportCapsuleFbx).transform;
            ReplaceMeshes("Assets/Prefabs/Economy/ExportCapsule.prefab", fbx, ("Model", "Model", "ExportCapsule_Model"));
            Debug.Log("Kapsuła eksportowa z Blendera podpięta.");
        }

        // ---------- Etap 9: części sieci (podpory rur, podkłady, wagonik) ----------

        private const string NetworkPrefabs = "Assets/Prefabs/Networks";

        [MenuItem("Mars Colony/Modele/Blender: podpory rur, podkłady, wagonik i znaczniki kabli")]
        public static void NetworkParts()
        {
            if (!AssetDatabase.IsValidFolder(NetworkPrefabs)) AssetDatabase.CreateFolder("Assets/Prefabs", "Networks");
            GameObject support = PartsPrefab("PipeSupport", ("Clamp", "Clamp", Vector3.zero), ("Post", "Post", Vector3.zero),
                ("Foot", "Foot", new Vector3(0f, -0.3f, 0f)));
            GameObject sleeper = PartsPrefab("RailSleeper", ("Sleeper", "Sleeper", Vector3.zero));
            GameObject cart = PartsPrefab("RailCart", ("Body", "Body", Vector3.zero),
                ("Koło LT", "Wheel", new Vector3(-0.28f, 0.1f, 0.3f)), ("Koło RT", "Wheel", new Vector3(0.28f, 0.1f, 0.3f)),
                ("Koło LB", "Wheel", new Vector3(-0.28f, 0.1f, -0.3f)), ("Koło RB", "Wheel", new Vector3(0.28f, 0.1f, -0.3f)),
                ("Ruda", "Ore", Vector3.zero));
            GameObject marker = PartsPrefab("CableMarker", ("Marker", "Marker", Vector3.zero));
            if (support == null || sleeper == null || cart == null || marker == null) return;

            Assign("Assets/Data/Networks/Pipe.asset", ("supportModel", support));
            Assign("Assets/Data/Networks/Cable.asset", ("supportModel", marker));
            var cable = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Networks/Cable.asset"));
            cable.FindProperty("supportSpacing").floatValue = 3f; // znacznik co 3 m
            cable.ApplyModifiedPropertiesWithoutUndo();
            Assign("Assets/Data/Networks/Rail.asset", ("sleeperModel", sleeper), ("cartModel", cart));
            AssetDatabase.SaveAssets();
            Debug.Log("Części sieci z Blendera podpięte (rura: podpory, tory: podkłady i wagonik).");
        }

        /// <summary>
        /// Prefab z części FBX: każde dziecko = (nazwa, obiekt w FBX, położenie). Kilka dzieci może dzielić siatkę (koła).
        /// Cienie wyłączone jak w częściach z prymitywów (setki kopii na długich trasach).
        /// </summary>
        // ---------- Etap 10: kształty kamieni ----------

        [MenuItem("Mars Colony/Modele/Blender: kamienie")]
        public static void Rocks()
        {
            const string fbxPath = "Assets/Models/Blender/Rocks.fbx";
            if (!ImportAuto(fbxPath)) return;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath).transform;
            var boulders = new Mesh[6];
            var pebbles = new Mesh[6];
            for (int i = 0; i < 6; i++)
            {
                Transform boulder = fbx.Find($"Boulder{i}"), pebble = fbx.Find($"Pebble{i}");
                if (boulder == null || pebble == null)
                {
                    Debug.LogError($"Brak Boulder{i}/Pebble{i} w {fbxPath}.");
                    return;
                }

                boulders[i] = Bake(boulder, fbx, $"Rock_Boulder{i}");
                pebbles[i] = Bake(pebble, fbx, $"Rock_Pebble{i}");
            }

            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            string path = $"Assets/Resources/{MarsColony.World.RockShapeSet.ResourceName}.asset";
            var set = AssetDatabase.LoadAssetAtPath<MarsColony.World.RockShapeSet>(path);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<MarsColony.World.RockShapeSet>();
                AssetDatabase.CreateAsset(set, path);
            }

            set.Set(boulders, pebbles);
            EditorUtility.SetDirty(set);
            AssetDatabase.SaveAssets();
            Debug.Log("Kamienie z Blendera gotowe (6 głazów, 6 kamyków) – RockScatter użyje ich przy starcie gry.");
        }

        /// <summary>Aparat turysty (siatka i materiały z FBX) – null, gdy nie ma modelu.</summary>
        public static (Mesh mesh, Material[] materials)? TouristCamera()
        {
            const string fbxPath = "Assets/Models/Blender/TouristCamera.fbx";
            if (AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath) == null || !ImportAuto(fbxPath)) return null;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath).transform;
            Transform source = fbx.GetComponent<MeshFilter>() != null ? fbx : fbx.Find("Camera");
            if (source == null) return null;
            return (Bake(source, fbx, "TouristCamera"), source.GetComponent<MeshRenderer>().sharedMaterials);
        }

        private static GameObject PartsPrefab(string name, params (string child, string source, Vector3 position)[] parts)
        {
            string fbxPath = $"Assets/Models/Blender/{name}.fbx";
            if (!ImportAuto(fbxPath)) return null;
            Transform fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath).transform;
            var root = new GameObject(name);
            var meshes = new Dictionary<string, (Mesh, Material[])>();
            foreach ((string child, string sourceName, Vector3 position) in parts)
            {
                if (!meshes.TryGetValue(sourceName, out (Mesh mesh, Material[] materials) entry))
                {
                    Transform source = fbx.Find(sourceName);
                    if (source == null && fbx.GetComponent<MeshFilter>() != null) source = fbx;
                    if (source == null)
                    {
                        Debug.LogError($"Brak „{sourceName}” w {fbxPath}.");
                        Object.DestroyImmediate(root);
                        return null;
                    }

                    entry = (Bake(source, fbx, $"{name}_{sourceName}"), source.GetComponent<MeshRenderer>().sharedMaterials);
                    meshes[sourceName] = entry;
                }

                var go = new GameObject(child, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(root.transform, false);
                go.transform.localPosition = position;
                go.GetComponent<MeshFilter>().sharedMesh = entry.mesh;
                var renderer = go.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = entry.materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{NetworkPrefabs}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Assign(string assetPath, params (string field, GameObject value)[] fields)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
            if (asset == null)
            {
                Debug.LogError($"Brak {assetPath}.");
                return;
            }

            var so = new SerializedObject(asset);
            foreach ((string field, GameObject value) in fields) so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Dzieci prefabu, których nazwa zaczyna się od prefix, dostają wypieczoną siatkę obiektu source z FBX.</summary>
        private static void ReplaceMeshes(string prefabPath, Transform fbx, params (string prefix, string source, string meshName)[] map)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            foreach ((string prefix, string sourceName, string meshName) in map)
            {
                Transform source = fbx.Find(sourceName);
                // FBX z jednym obiektem: Unity kładzie siatkę na korzeniu.
                if (source == null && map.Length == 1 && fbx.GetComponent<MeshFilter>() != null) source = fbx;
                if (source == null)
                {
                    Debug.LogError($"Brak „{sourceName}” w FBX dla {prefabPath}.");
                    continue;
                }

                Mesh mesh = Bake(source, fbx, meshName);
                Material[] materials = source.GetComponent<MeshRenderer>().sharedMaterials;
                foreach (Transform child in root.transform)
                {
                    if (!child.name.StartsWith(prefix) || child.GetComponent<MeshFilter>() == null) continue;
                    child.GetComponent<MeshFilter>().sharedMesh = mesh;
                    child.GetComponent<MeshRenderer>().sharedMaterials = materials;
                }
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }

        /// <summary>Import FBX z materiałami rozpoznanymi po nazwie (jak w budynkach).</summary>
        private static bool ImportAuto(string fbxPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            if (model == null)
            {
                Debug.LogError($"Brak modelu {fbxPath} – najpierw wyeksportuj go z Blendera.");
                return false;
            }

            var names = new List<string>();
            foreach (MeshRenderer renderer in model.GetComponentsInChildren<MeshRenderer>())
                foreach (Material material in renderer.sharedMaterials)
                    if (material != null && !names.Contains(material.name) && M.Load(material.name) != null) names.Add(material.name);
            return ImportWithOurMaterials(fbxPath, Same(names.ToArray()));
        }

        /// <summary>
        /// Kopia siatki z FBX z przeliczonym położeniem względem korzenia pliku (bez obrotu osi z importu) – zapisana
        /// jako osobny plik; istniejący plik nadpisujemy, żeby prefaby dalej na niego wskazywały.
        /// </summary>
        private static Mesh Bake(Transform source, Transform fbxRoot, string name)
        {
            Mesh src = source.GetComponent<MeshFilter>().sharedMesh;
            Matrix4x4 m = fbxRoot.worldToLocalMatrix * source.localToWorldMatrix;
            bool flip = m.determinant < 0f;
            Vector3[] vertices = src.vertices, normals = src.normals;
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = m.MultiplyPoint3x4(vertices[i]);
                if (i < normals.Length) normals[i] = m.MultiplyVector(normals[i]).normalized;
            }

            if (!AssetDatabase.IsValidFolder(BakedFolder)) AssetDatabase.CreateFolder("Assets/Models/Blender", "Baked");
            string path = $"{BakedFolder}/{name}.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool created = mesh == null;
            if (created) mesh = new Mesh();
            mesh.Clear();
            mesh.name = name;
            mesh.indexFormat = src.indexFormat;
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.uv = src.uv;
            mesh.subMeshCount = src.subMeshCount;
            for (int s = 0; s < src.subMeshCount; s++)
            {
                int[] triangles = src.GetTriangles(s);
                if (flip) System.Array.Reverse(triangles);
                mesh.SetTriangles(triangles, s);
            }

            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            if (created) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
            return mesh;
        }

        /// <summary>Materiały nazwane w Blenderze tak samo jak nasze (np. „M_Steel” → M_Steel).</summary>
        private static Dictionary<string, string> Same(params string[] names)
        {
            var map = new Dictionary<string, string>();
            foreach (string n in names) map[n] = n;
            return map;
        }

        public static bool HasRover => AssetDatabase.LoadAssetAtPath<GameObject>(RoverFbx) != null;
        public static bool HasOreDeposit => AssetDatabase.LoadAssetAtPath<GameObject>(OreDepositFbx) != null;

        [MenuItem("Mars Colony/Modele/Blender: złoże rudy")]
        public static void OreDeposit()
        {
            EnsureOreCrystal();
            if (!ImportWithOurMaterials(OreDepositFbx, OreDepositMaterials)) return;
            ApplyToPrefab(OreDepositFbx, "Assets/Prefabs/OreDeposit.prefab", "Model");
            Debug.Log("Złoże rudy z Blendera podpięte pod Assets/Prefabs/OreDeposit.prefab.");
        }

        [MenuItem("Mars Colony/Modele/Blender: łazik")]
        public static void Rover()
        {
            EnsureOrangePaint();
            EnsureOreCrystal();
            if (!ImportWithOurMaterials(RoverFbx, RoverMaterials)) return;
            ApplyToPrefab(RoverFbx, "Assets/Prefabs/Rover.prefab", "Model", "Cargo");
            Debug.Log("Łazik z Blendera podpięty pod Assets/Prefabs/Rover.prefab.");
        }

        /// <summary>Pomarańczowy lakier łazika – kopia białych paneli (ten sam shader i pył), inny kolor.</summary>
        private static void EnsureOrangePaint()
        {
            if (M.Load("M_RoverOrange") != null) return;
            Material source = M.Load("M_ModulePanels");
            var orange = new Material(source) { name = "M_RoverOrange" };
            orange.SetColor("_BaseColor", new Color(0.86f, 0.36f, 0.08f));
            orange.SetFloat("_Smoothness", 0.45f);
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)).Replace('\\', '/');
            AssetDatabase.CreateAsset(orange, $"{folder}/M_RoverOrange.mat");
        }

        /// <summary>
        /// Kryształy rudy (złoże i paka łazika): stalowo-niebieski metal z połyskiem i lekką poświatą,
        /// żeby rudę było widać z daleka w pomarańczowym świetle (zwykłe M_Ore wychodzi tam brązowe).
        /// </summary>
        private static void EnsureOreCrystal()
        {
            if (M.Load("M_OreCrystal") != null) return;
            Material source = M.Load("M_Ore");
            var crystal = new Material(source) { name = "M_OreCrystal" };
            crystal.SetColor("_BaseColor", new Color(0.42f, 0.58f, 0.82f));
            crystal.SetFloat("_Metallic", 0.55f);
            crystal.SetFloat("_Smoothness", 0.82f);
            crystal.SetColor("_EmissionColor", new Color(0.05f, 0.14f, 0.32f));
            crystal.EnableKeyword("_EMISSION");
            crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)).Replace('\\', '/');
            AssetDatabase.CreateAsset(crystal, $"{folder}/M_OreCrystal.mat");
        }

        /// <summary>Ustawia import FBX (bez kamer, świateł i animacji) i podmienia jego materiały na nasze.</summary>
        private static bool ImportWithOurMaterials(string fbxPath, Dictionary<string, string> map)
        {
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter importer)
            {
                Debug.LogError($"Brak modelu {fbxPath} – najpierw wyeksportuj go z Blendera.");
                return false;
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            foreach (KeyValuePair<string, string> pair in map)
            {
                Material ours = M.Load(pair.Value);
                if (ours == null)
                {
                    Debug.LogWarning($"Brak materiału {pair.Value} dla {pair.Key}.");
                    continue;
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), ours);
            }

            importer.SaveAndReimport();
            return true;
        }

        /// <summary>Podmienia siatki i materiały w dzieciach prefabu na te z FBX (reszta prefabu zostaje).</summary>
        private static void ApplyToPrefab(string fbxPath, string prefabPath, params string[] children)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            foreach (string child in children)
            {
                // FBX z jednym obiektem: Unity kładzie siatkę na korzeniu zamiast w dziecku.
                string sourceName = child.Substring(child.LastIndexOf('/') + 1);
                Transform source = fbx.transform.Find(sourceName);
                if (source == null && children.Length == 1 && fbx.GetComponent<MeshFilter>() != null) source = fbx.transform;
                Transform target = root.transform.Find(child);
                if (source == null || target == null)
                {
                    Debug.LogError($"Brak dziecka „{child}” w {fbxPath} albo w {prefabPath}.");
                    continue;
                }

                bool isRoot = source == fbx.transform;
                target.localPosition = isRoot ? Vector3.zero : source.localPosition;
                target.localRotation = isRoot ? Quaternion.identity : source.localRotation;
                target.localScale = isRoot ? Vector3.one : source.localScale;
                target.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                target.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
