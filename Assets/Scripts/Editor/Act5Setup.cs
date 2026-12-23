using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Economy;
using MarsColony.Exploration;
using MarsColony.Hazards;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Akt V · Rachunek (Docs/Scenariusz.md): Fundusze, wybuch przy rozładunku ARES-5 i pożar, diamenty
    /// (wiertnia głębinowa przy złożu, szlifiernia), eksport kapsułą z kosmoportu, hotel z turystami.
    /// Tworzy zasoby, budynki, modele, ustawienia i obiekty na scenie (Hazards, Economy).
    /// Menu: Mars Colony → Dane: akt V (rachunek). Można uruchomić ponownie.
    /// </summary>
    public static class Act5Setup
    {
        private const string EconomyPath = "Assets/Data/Economy/EconomySettings.asset";

        [MenuItem("Mars Colony/Dane: akt V (rachunek)")]
        public static void Run()
        {
            Act4Setup.EnsureFolder("Assets/Data", "Economy");
            ModuleModels.EconomyAll();
            ModuleModels.TouristPrefab();

            ResourceDefinition raw = Resource("RawDiamonds", "Surowe diamenty", "kg", new Color(0.75f, 0.78f, 0.82f));
            ResourceDefinition cut = Resource("Diamonds", "Diamenty", "kg", new Color(0.55f, 0.9f, 1f));

            // Fundusze na start aktu V: wystarczą na pierwszy statek (ARES-5).
            var program = AssetDatabase.LoadAssetAtPath<ProgramSettings>("Assets/Data/Program/ProgramSettings.asset");
            if (program != null) Set(program, so => so.FindProperty("startFunds").floatValue = 100f);

            ModuleDefinition drill = Act4Setup.Module("DiamondDrill", so =>
            {
                so.FindProperty("displayName").stringValue = "Wiertnia głębinowa";
                so.FindProperty("description").stringValue =
                    "Wierci setki metrów w głąb, do złoża diamentów. Stawia się ją przy odkrytym złożu (drony). " +
                    "Potrzebuje dużo prądu (kabel), wody do płuczki (rura) i robota-operatora (wolny robot sam przyjeżdża i zostaje na stałe). Kable i rury mogą prowadzić do bazy " +
                    "albo do własnych paneli i źródła wody obok (posterunek w górach). Daje surowe diamenty – szlifiernia zrobi z nich towar na eksport.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(3, 3);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/DiamondDrill.prefab");
                so.FindProperty("buildHours").floatValue = 40f;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxCount").intValue = 0;
                so.FindProperty("maxWorkers").intValue = 1;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Tend;
                so.FindProperty("requiredFind").intValue = (int)FindKind.DiamondDeposit;
                so.FindProperty("robotOperated").boolValue = true;
                so.FindProperty("requiredFindRadius").intValue = 6;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 15f), (IndustrySetup.Res("SpareParts"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 8f), (IndustrySetup.Res("Water"), 2f));
                // Urobek zbiera się na miejscu (FarTransportManager): część dowozi winda wiertni, resztę transport
                // (drony, łazik ekspedycyjny, kolej – tory do bazy).
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                so.FindProperty("haulRate").floatValue = 1.2f;
                so.FindProperty("haulProduct").objectReferenceValue = raw;
                so.FindProperty("haulBuffer").floatValue = 8f;
                SerializedProperty optional = so.FindProperty("optionalConnections");
                optional.arraySize = 1;
                optional.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Rail;
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                Act4Setup.Upgrades(so, (8f, 4f, 20f, 0), (12f, 6f, 28f, 0));
                SetProductionLevels(so, 1.4f, 1.8f);
            });

            ModuleDefinition cutter = Act4Setup.Module("Cutter", so =>
            {
                so.FindProperty("displayName").stringValue = "Szlifiernia";
                so.FindProperty("description").stringValue =
                    "Segment bazy z laserami do cięcia i polerowania. Obsada zamienia surowe diamenty na szlifowane – " +
                    "te wysyła się na Ziemię z kosmoportu (eksport → Fundusze).";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Cutter.prefab");
                so.FindProperty("buildHours").floatValue = 24f;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxCount").intValue = 0;
                so.FindProperty("maxWorkers").intValue = 2;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Tend;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 10f), (IndustrySetup.Res("SpareParts"), 5f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 4f), (raw, 1.0f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (cut, 0.7f));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                Act4Setup.Upgrades(so, (6f, 3f, 14f, 0), (8f, 4f, 20f, 0));
                SetProductionLevels(so, 1.3f, 1.6f);
            });

            ModuleDefinition hotel = Act4Setup.Module("Hotel", so =>
            {
                so.FindProperty("displayName").stringValue = "Hotel Mars";
                so.FindProperty("description").stringValue =
                    "Trzypiętrowa wieża z panoramicznymi oknami dla turystów z Ziemi. Goście przylatują promem na kosmoport, " +
                    "płacą za przylot i każdy sol, ale jedzą, piją i oddychają jak wszyscy. Każdy poziom: +3 miejsca.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Hotel.prefab");
                so.FindProperty("buildHours").floatValue = 36f;
                so.FindProperty("priority").intValue = 40;
                so.FindProperty("maxCount").intValue = 2;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("guestCapacity").intValue = 4;
                so.FindProperty("moraleAuraPerSol").floatValue = 0.3f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 18f), (IndustrySetup.Res("SpareParts"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 4f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                Act4Setup.Upgrades(so, (10f, 4f, 24f, 0), (14f, 6f, 32f, 0));
            });

            BuildMenuDataSetup.Set("DiamondDrill", BuildCategory.Production, ("ScienceCenter", 1));
            BuildMenuDataSetup.Set("Cutter", BuildCategory.Production, ("DiamondDrill", 1));
            BuildMenuDataSetup.Set("Hotel", BuildCategory.Crew, ("ColonyCenter", 1), ("Spaceport", 1));
            foreach (ModuleDefinition d in new[] { drill, cutter, hotel })
            {
                ColonyCenterSetup.AddToBuildMenu(d);
                BuildMenuIcons.RenderOne(d);
            }

            EconomySettings economy = Act4Setup.LoadOrCreate<EconomySettings>(EconomyPath);
            Set(economy, so =>
            {
                so.FindProperty("diamonds").objectReferenceValue = cut;
                so.FindProperty("diamondPrice").floatValue = 12f;
                so.FindProperty("capsuleCapacity").floatValue = 10f;
                IndustrySetup.SetAmounts(so.FindProperty("launchCost"), (IndustrySetup.Res("Energy"), 30f), (IndustrySetup.Res("Water"), 40f));
                so.FindProperty("cooldownSols").floatValue = 4f;
                so.FindProperty("capsulePrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Economy/ExportCapsule.prefab");
                so.FindProperty("touristPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Economy/Tourist.prefab");
                IndustrySetup.SetAmounts(so.FindProperty("guestConsumption"),
                    (IndustrySetup.Res("Oxygen"), 0.85f), (IndustrySetup.Res("Water"), 4f), (IndustrySetup.Res("Food"), 1.6f));
            });

            SetupScene(economy, raw, cut);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: akt V – pożary, diamenty, eksport i hotel gotowe.");
        }

        private static void SetProductionLevels(SerializedObject so, float level2, float level3)
        {
            SerializedProperty upgrades = so.FindProperty("upgrades");
            for (int i = 0; i < upgrades.arraySize; i++)
                upgrades.GetArrayElementAtIndex(i).FindPropertyRelative("productionMultiplier").floatValue = i == 0 ? level2 : level3;
        }

        private static ResourceDefinition Resource(string file, string displayName, string unit, Color color)
        {
            ResourceDefinition r = Act4Setup.LoadOrCreate<ResourceDefinition>($"Assets/Data/ResourceTypes/{file}.asset");
            Set(r, so =>
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("unit").stringValue = unit;
                so.FindProperty("startingAmount").floatValue = 0f;
                so.FindProperty("hasCapacity").boolValue = false;
                so.FindProperty("color").colorValue = color;
                so.FindProperty("secondary").boolValue = true;
            });
            return r;
        }

        private static void SetupScene(EconomySettings economy, params ResourceDefinition[] newResources)
        {
            var resources = Object.FindAnyObjectByType<ResourceManager>();
            var so = new SerializedObject(resources);
            SerializedProperty list = so.FindProperty("resources");
            foreach (ResourceDefinition r in newResources)
            {
                bool has = false;
                for (int i = 0; i < list.arraySize; i++) if (list.GetArrayElementAtIndex(i).objectReferenceValue == r) has = true;
                if (has) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = r;
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            var hazards = Object.FindAnyObjectByType<HazardManager>();
            if (hazards == null) hazards = new GameObject("Hazards").AddComponent<HazardManager>();
            GameObject economyRoot = GameObject.Find("Economy");
            if (economyRoot == null) economyRoot = new GameObject("Economy");
            ExportManager export = economyRoot.GetComponent<ExportManager>();
            if (export == null) export = economyRoot.AddComponent<ExportManager>();
            TourismManager tourism = economyRoot.GetComponent<TourismManager>();
            if (tourism == null) tourism = economyRoot.AddComponent<TourismManager>();
            Act4Setup.SetField(export, "settings", economy);
            Act4Setup.SetField(tourism, "settings", economy);

            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(resources.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(resources.gameObject.scene);
        }

        private static void Set(Object asset, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }
    }
}
