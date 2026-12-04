using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Exploration;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Akt IV · Tajemnice Marsa (Docs/Scenariusz.md): program kosmiczny (poparcie Ziemi, Fundusze), eksploracja –
    /// stacja dronów i drony, łazik ekspedycyjny (garaż poz. 2), laboratorium astrobiologiczne, znaleziska na mapie.
    /// Tworzy dane, modele, budynki w menu budowy i obiekty na scenie (Program, Exploration).
    /// Menu: Mars Colony → Dane: akt IV (eksploracja). Można uruchomić ponownie.
    /// </summary>
    public static class Act4Setup
    {
        private const string ProgramPath = "Assets/Data/Program/ProgramSettings.asset";
        private const string ExplorationPath = "Assets/Data/Exploration/ExplorationSettings.asset";

        [MenuItem("Mars Colony/Dane: akt IV (eksploracja)")]
        public static void Run()
        {
            EnsureFolder("Assets/Data", "Program");
            EnsureFolder("Assets/Data", "Exploration");
            ModuleModels.ExplorationAll();

            ProgramSettings program = LoadOrCreate<ProgramSettings>(ProgramPath);
            ExplorationSettings exploration = LoadOrCreate<ExplorationSettings>(ExplorationPath);
            SetupExploration(exploration);

            ModuleDefinition station = Module("DroneStation", so =>
            {
                so.FindProperty("displayName").stringValue = "Stacja dronów";
                so.FindProperty("description").stringValue =
                    "Płyta startowa z hangarem. Buduje drony zwiadowcze (panel stacji), które same skanują kolejne sektory mapy " +
                    "i odsłaniają znaleziska: dziwne skały, meteoryty, cenne złoża. Podłącz kablem – drony ładują się z sieci.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/DroneStation.prefab");
                so.FindProperty("buildHours").floatValue = 20f;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxCount").intValue = 2;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("droneCapacity").intValue = 2;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 6f), (IndustrySetup.Res("SpareParts"), 3f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 2f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                Upgrades(so, (4f, 2f, 10f, 1), (6f, 3f, 14f, 2));
            });

            ModuleDefinition lab = Module("AstrobiologyLab", so =>
            {
                so.FindProperty("displayName").stringValue = "Laboratorium astrobiologiczne";
                so.FindProperty("description").stringValue =
                    "Segment bazy z czystą komorą i mikroskopami. Obsada bada próbki przywiezione przez łazik ekspedycyjny – " +
                    "może trafić na ślady dawnego życia. Później przyciąga turystów.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/AstrobiologyLab.prefab");
                so.FindProperty("buildHours").floatValue = 24f;
                so.FindProperty("priority").intValue = 55;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("maxWorkers").intValue = 2;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Research;
                so.FindProperty("sampleLab").boolValue = true;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 8f), (IndustrySetup.Res("SpareParts"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                Upgrades(so, (4f, 2f, 10f, 0), (6f, 3f, 14f, 0));
                SerializedProperty upgrades = so.FindProperty("upgrades");
                for (int i = 0; i < upgrades.arraySize; i++)
                    upgrades.GetArrayElementAtIndex(i).FindPropertyRelative("productionMultiplier").floatValue = i == 0 ? 1.4f : 1.8f;
            });

            // Garaż łazików poz. 2 buduje łazik ekspedycyjny.
            var garage = AssetDatabase.LoadAssetAtPath<ModuleDefinition>("Assets/Data/Modules/RoverGarage.asset");
            if (garage != null) IndustrySetup.Edit(garage, so => so.FindProperty("expeditionFromLevel").intValue = 2);

            BuildMenuDataSetup.Set("DroneStation", BuildCategory.Production, ("ScienceCenter", 1));
            BuildMenuDataSetup.Set("AstrobiologyLab", BuildCategory.Production, ("ScienceCenter", 1));
            ColonyCenterSetup.AddToBuildMenu(station);
            ColonyCenterSetup.AddToBuildMenu(lab);
            BuildMenuIcons.RenderOne(station);
            BuildMenuIcons.RenderOne(lab);

            SetupScene(program, exploration);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: akt IV – program kosmiczny i eksploracja gotowe.");
        }

        private static void SetupExploration(ExplorationSettings settings)
        {
            var so = new SerializedObject(settings);
            so.FindProperty("sectorSize").intValue = 24;
            so.FindProperty("knownRadius").intValue = 0;
            so.FindProperty("dronePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Exploration/Drone.prefab");
            so.FindProperty("expeditionPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Exploration/ExpeditionRover.prefab");
            so.FindProperty("droneSpeed").floatValue = 6f;
            so.FindProperty("droneAltitude").floatValue = 9f;
            so.FindProperty("scanHours").floatValue = 6f;
            so.FindProperty("rechargeHours").floatValue = 3f;
            SetAmount(so.FindProperty("droneEnergyPerSol"), "Energy", 3f);
            IndustrySetup.SetAmounts(so.FindProperty("droneCost"), (IndustrySetup.Res("Materials"), 3f), (IndustrySetup.Res("SpareParts"), 2f));
            so.FindProperty("droneBuildHours").floatValue = 16f;
            so.FindProperty("expeditionSpeed").floatValue = 4f;
            so.FindProperty("expeditionWorkHours").floatValue = 10f;
            SetAmount(so.FindProperty("expeditionEnergyPerSol"), "Energy", 4f);
            IndustrySetup.SetAmounts(so.FindProperty("expeditionCost"), (IndustrySetup.Res("Materials"), 6f), (IndustrySetup.Res("SpareParts"), 3f));
            so.FindProperty("expeditionBuildHours").floatValue = 24f;
            so.FindProperty("sampleHours").floatValue = 40f;

            (FindKind kind, int count, float min, float max, int size, string prefab)[] finds =
            {
                (FindKind.StrangeRock, 2, 20f, 40f, 2, "FindStrangeRock"),
                (FindKind.Meteorite, 3, 25f, 75f, 2, "FindMeteorite"),
                (FindKind.DiamondDeposit, 1, 50f, 75f, 3, "FindDiamond"),
                (FindKind.ElementDeposit, 1, 55f, 80f, 3, "FindElement"),
                (FindKind.Cave, 1, 35f, 65f, 3, "FindCave")
            };
            SerializedProperty list = so.FindProperty("finds");
            list.arraySize = finds.Length;
            for (int i = 0; i < finds.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("kind").enumValueIndex = (int)finds[i].kind;
                item.FindPropertyRelative("count").intValue = finds[i].count;
                item.FindPropertyRelative("distance").vector2Value = new Vector2(finds[i].min, finds[i].max);
                item.FindPropertyRelative("size").intValue = finds[i].size;
                item.FindPropertyRelative("prefab").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Exploration/{finds[i].prefab}.prefab");
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }

        // ---------- Scena ----------

        private static void SetupScene(ProgramSettings program, ExplorationSettings exploration)
        {
            var programComponent = Object.FindAnyObjectByType<ColonyProgram>();
            if (programComponent == null) programComponent = new GameObject("Program").AddComponent<ColonyProgram>();
            SetField(programComponent, "settings", program);

            var explorationComponent = Object.FindAnyObjectByType<ExplorationManager>();
            if (explorationComponent == null) explorationComponent = new GameObject("Exploration").AddComponent<ExplorationManager>();
            SetField(explorationComponent, "settings", exploration);

            var world = Object.FindAnyObjectByType<StoryWorld>();
            if (world == null) world = programComponent.gameObject.AddComponent<StoryWorld>();
            SetField(world, "memorialPrefab", AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Story/Ares2Memorial.prefab"));

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(programComponent.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(programComponent.gameObject.scene);
        }

        // ---------- Pomocnicze ----------

        public static void SetField(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        public static ModuleDefinition Module(string file, System.Action<SerializedObject> change)
        {
            string path = $"Assets/Data/Modules/{file}.asset";
            var definition = LoadOrCreate<ModuleDefinition>(path);
            IndustrySetup.Edit(definition, change);
            return definition;
        }

        /// <summary>Poziomy 2 i 3: (materiały, części, godziny, dodatkowe pojazdy).</summary>
        public static void Upgrades(SerializedObject so, params (float materials, float parts, float hours, int vehicles)[] levels)
        {
            SerializedProperty upgrades = so.FindProperty("upgrades");
            upgrades.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                SerializedProperty item = upgrades.GetArrayElementAtIndex(i);
                IndustrySetup.SetAmounts(item.FindPropertyRelative("cost"),
                    (IndustrySetup.Res("Materials"), levels[i].materials), (IndustrySetup.Res("SpareParts"), levels[i].parts));
                item.FindPropertyRelative("buildHours").floatValue = levels[i].hours;
                item.FindPropertyRelative("extraVehicles").intValue = levels[i].vehicles;
                item.FindPropertyRelative("breakdownMultiplier").floatValue = i == 0 ? 0.75f : 0.5f;
                item.FindPropertyRelative("productionMultiplier").floatValue = 0f;
                item.FindPropertyRelative("storageMultiplier").floatValue = 0f;
                item.FindPropertyRelative("activityMultiplier").floatValue = 0f;
                item.FindPropertyRelative("effectMultiplier").floatValue = 0f;
                item.FindPropertyRelative("extraBeds").intValue = 0;
                item.FindPropertyRelative("needsPipe").boolValue = false;
            }
        }

        public static void SetAmount(SerializedProperty amount, string resource, float value)
        {
            amount.FindPropertyRelative("resource").objectReferenceValue = IndustrySetup.Res(resource);
            amount.FindPropertyRelative("amount").floatValue = value;
        }

        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        public static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
