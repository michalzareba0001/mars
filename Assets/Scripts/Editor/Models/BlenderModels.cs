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

        private static readonly HashSet<string> SimpleModules = new(Batch6b.Concat(Batch6c).Concat(Batch6d).Concat(Batch6e));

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
