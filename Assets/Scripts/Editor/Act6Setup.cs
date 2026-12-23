using MarsColony.Building;
using MarsColony.Hazards;
using MarsColony.Logistics;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Akt VI · Niespokojna planeta (Docs/Scenariusz.md): daleki transport urobku (drony, kolej, dworzec),
    /// trzęsienia ziemi, stacja sejsmiczna, wzmacnianie budynków, zdarzenia dodatkowe (koniunkcja, burza słoneczna, meteoryty).
    /// Menu: Mars Colony → Dane: akt VI (niespokojna planeta). Można uruchomić ponownie.
    /// </summary>
    public static class Act6Setup
    {
        [MenuItem("Mars Colony/Dane: akt VI (niespokojna planeta)")]
        public static void Run()
        {
            // Wiertnia (urobek na miejscu, tory) – ustawia ją skrypt aktu V.
            Act5Setup.Run();
            ModuleModels.RailStation();
            ModuleModels.SeismicStation();

            ModuleDefinition station = Act4Setup.Module("RailStation", so =>
            {
                so.FindProperty("displayName").stringValue = "Dworzec";
                so.FindProperty("description").stringValue =
                    "Stacja przeładunkowa przy torach: suwnica i kontenery. Wiertnie podłączone torami do bazy wysyłają urobek koleją, " +
                    "a z dworcem – o połowę więcej. Podłącz go kablem i torami.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(5, 5);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/RailStation.prefab");
                so.FindProperty("buildHours").floatValue = 30f;
                so.FindProperty("priority").intValue = 45;
                so.FindProperty("maxCount").intValue = 2;
                so.FindProperty("railBonus").floatValue = 0.5f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 14f), (IndustrySetup.Res("SpareParts"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 3f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                SerializedProperty optional = so.FindProperty("optionalConnections");
                optional.arraySize = 1;
                optional.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Rail;
                so.FindProperty("upgrades").arraySize = 0;
            });

            ModuleDefinition seismic = Act4Setup.Module("SeismicStation", so =>
            {
                so.FindProperty("displayName").stringValue = "Stacja sejsmiczna";
                so.FindProperty("description").stringValue =
                    "Czujniki wbite w grunt i sejsmograf. Ostrzega przed trzęsieniem ok. 8 godzin wcześniej – załoga zdąży schować się do bazy. " +
                    "Każdy poziom: ostrzeżenie wcześniej.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(3, 3);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/SeismicStation.prefab");
                so.FindProperty("buildHours").floatValue = 16f;
                so.FindProperty("priority").intValue = 60;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("seismicWarningHours").floatValue = 8f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 6f), (IndustrySetup.Res("SpareParts"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 2f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                so.FindProperty("upgrades").arraySize = 0;
            });

            BuildMenuDataSetup.Set("RailStation", BuildCategory.Logistics, ("DiamondDrill", 1));
            BuildMenuDataSetup.Set("SeismicStation", BuildCategory.LifeSupport, ("ScienceCenter", 1));
            foreach (ModuleDefinition d in new[] { station, seismic })
            {
                ColonyCenterSetup.AddToBuildMenu(d);
                BuildMenuIcons.RenderOne(d);
            }

            SetupScene();
            ReactorSetup.Run();
            SaveSystemSetup.RefreshRegistry(false);
            MountainDiamonds();
            MountainOre();
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: akt VI – daleki transport, trzęsienia, stacja sejsmiczna i zdarzenia dodatkowe gotowe.");
        }

        private static void SetupScene()
        {
            var hazards = Object.FindAnyObjectByType<HazardManager>();
            GameObject root = hazards != null ? hazards.gameObject : new GameObject("Hazards");
            QuakeManager quakes = root.GetComponent<QuakeManager>();
            if (quakes == null) quakes = root.AddComponent<QuakeManager>();
            if (root.GetComponent<SkyEvents>() == null) root.AddComponent<SkyEvents>();
            var so = new SerializedObject(quakes);
            IndustrySetup.SetAmounts(so.FindProperty("reinforceCost"), (IndustrySetup.Res("Materials"), 3f), (IndustrySetup.Res("SpareParts"), 1f));
            so.ApplyModifiedPropertiesWithoutUndo();

            var logistics = Object.FindAnyObjectByType<FarTransportManager>();
            if (logistics == null) new GameObject("Logistics").AddComponent<FarTransportManager>();

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
        }

        /// <summary>
        /// Bogate złoże rudy w górach (od misji „Daleki transport”, inny płaskowyż niż diamenty) i kopalnia górska:
        /// obsługuje ją robot, potrzebuje prądu (kabel do bazy albo własne panele), ruda zbiera się na miejscu
        /// i trzeba ją wywieźć koleją albo dronami (FarTransportManager, wydobycie ×3 jak przy diamentach w górach).
        /// </summary>
        public static void MountainOre()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MarsColony.Exploration.ExplorationSettings>("Assets/Data/Exploration/ExplorationSettings.asset");
            if (settings != null)
            {
                var so = new SerializedObject(settings);
                so.FindProperty("mountainOrePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/OreDeposit.prefab");
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(settings);
            }

            ModuleDefinition mine = Act4Setup.Module("MountainMine", so =>
            {
                so.FindProperty("displayName").stringValue = "Kopalnia górska";
                so.FindProperty("description").stringValue =
                    "Kopalnia przy bogatym złożu rudy w górach (odkrywają je geolodzy w akcie VI). Wydobywa dużo rudy, " +
                    "ale ruda zbiera się na miejscu – wywieź ją koleją (tory do bazy) albo dronami. Potrzebuje prądu (kabel do bazy " +
                    "albo własne panele obok) i robota-operatora (wolny robot sam przyjeżdża i zostaje na stałe).";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(3, 3);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Mine.prefab");
                so.FindProperty("buildHours").floatValue = 40f;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxCount").intValue = 0;
                so.FindProperty("maxWorkers").intValue = 1;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("robotOperated").boolValue = true;
                so.FindProperty("staffTaskType").enumValueIndex = (int)MarsColony.Crew.TaskType.Tend;
                so.FindProperty("requiredFind").intValue = (int)MarsColony.Exploration.FindKind.MountainOre;
                so.FindProperty("requiredFindRadius").intValue = 6;
                so.FindProperty("terrainPreference").enumValueIndex = 0;
                so.FindProperty("minTerrainEfficiency").floatValue = 0f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 12f), (IndustrySetup.Res("SpareParts"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                // 2 t/sol × 3 (bogate złoże) = 6 t/sol – półtora raza tyle co kopalnia w kraterze, ale trzeba to wywieźć.
                so.FindProperty("haulRate").floatValue = 2f;
                so.FindProperty("haulProduct").objectReferenceValue = IndustrySetup.Res("Ore");
                so.FindProperty("haulBuffer").floatValue = 20f;
                SerializedProperty optional = so.FindProperty("optionalConnections");
                optional.arraySize = 1;
                optional.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Rail;
                so.FindProperty("railPartners").arraySize = 0;
                so.FindProperty("upgrades").arraySize = 0;
                so.FindProperty("revealedBy").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<MarsColony.Mission.MissionDefinition>("Assets/Data/Mission/Missions/31_FarTransport.asset");
            });

            BuildMenuDataSetup.Set("MountainMine", BuildCategory.Production, ("Workshop", 1));
            ColonyCenterSetup.AddToBuildMenu(mine);
            BuildMenuIcons.RenderOne(mine);
        }

        /// <summary>Bogate złoże diamentów w górach: pojawia się od misji „Daleki transport”, wiertnia tam daje ×3, winda nie sięga bazy.</summary>
        public static void MountainDiamonds()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MarsColony.Exploration.ExplorationSettings>("Assets/Data/Exploration/ExplorationSettings.asset");
            var mission = AssetDatabase.LoadAssetAtPath<MarsColony.Mission.MissionDefinition>("Assets/Data/Mission/Missions/31_FarTransport.asset");
            if (settings == null) return;
            var so = new SerializedObject(settings);
            so.FindProperty("mountainMission").objectReferenceValue = mission;
            so.FindProperty("mountainYield").floatValue = 3f;
            so.FindProperty("mountainDirectShare").floatValue = 0f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
        }
}
}
