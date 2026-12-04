using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Domes;
using MarsColony.Exploration;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Akt VII · Pod kopułą (Docs/Scenariusz.md): kopalnia aresytu, rafineria, huta szkła, kopuła, domy pod kopułą,
    /// głęboki odwiert (jezioro z mikrobami), finał i tryb bez końca.
    /// Menu: Mars Colony → Dane: akt VII (pod kopułą). Można uruchomić ponownie.
    /// </summary>
    public static class Act7Setup
    {
        [MenuItem("Mars Colony/Dane: akt VII (pod kopułą)")]
        public static void Run()
        {
            ModuleModels.Act7All();
            ResourceDefinition ore = Resource("AresytOre", "Ruda aresytu", "kg", new Color(0.45f, 0.85f, 0.75f));
            ResourceDefinition aresyt = Resource("Aresyt", "Aresyt", "kg", new Color(0.3f, 0.95f, 0.85f));
            ResourceDefinition glass = Resource("Glass", "Szkło kopułowe", "szt.", new Color(0.75f, 0.92f, 1f));
            AddToResourceManager(ore, aresyt, glass);

            ModuleDefinition mine = Act4Setup.Module("ElementDrill", so =>
            {
                Basic(so, "Kopalnia aresytu", "Wiertnia przy złożu nieznanego pierwiastka (drony). Wydobywa rudę aresytu – urobek trzeba dowieźć " +
                          "do bazy jak z wiertni diamentów (drony, łazik, kolej). Potrzebuje prądu i operatora.",
                    new Vector2Int(3, 3), ModulePlacement.Freestanding, "DiamondDrill", 40f);
                so.FindProperty("maxWorkers").intValue = 1;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Tend;
                so.FindProperty("requiredFind").intValue = (int)FindKind.ElementDeposit;
                so.FindProperty("requiredFindRadius").intValue = 6;
                so.FindProperty("haulRate").floatValue = 1.0f;
                so.FindProperty("haulProduct").objectReferenceValue = ore;
                so.FindProperty("haulBuffer").floatValue = 8f;
                SerializedProperty optional = so.FindProperty("optionalConnections");
                optional.arraySize = 1;
                optional.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Rail;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 15f), (IndustrySetup.Res("SpareParts"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 8f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
            });

            ModuleDefinition refinery = Act4Setup.Module("Refinery", so =>
            {
                Basic(so, "Rafineria aresytu", "Segment bazy z kolumnami destylacyjnymi. Obsada oczyszcza rudę aresytu – z czystego pierwiastka " +
                          "huta zrobi wytrzymałe, przezroczyste szkło.", new Vector2Int(4, 4), ModulePlacement.Docked, "Refinery", 30f);
                Staff(so, 2);
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 14f), (IndustrySetup.Res("SpareParts"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f), (ore, 1.0f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (aresyt, 0.5f));
            });

            ModuleDefinition glassworks = Act4Setup.Module("Glassworks", so =>
            {
                Basic(so, "Huta szkła", "Segment bazy z piecem. Z aresytu i materiałów wytapia tafle szkła kopułowego – twardszego niż stal, " +
                          "przepuszczającego światło i zatrzymującego promieniowanie.", new Vector2Int(4, 4), ModulePlacement.Docked, "Glassworks", 30f);
                Staff(so, 2);
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 14f), (IndustrySetup.Res("SpareParts"), 5f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 8f), (aresyt, 0.4f), (IndustrySetup.Res("Materials"), 0.3f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (glass, 1.0f));
            });

            ModuleDefinition dome = Act4Setup.Module("Dome", so =>
            {
                Basic(so, "Kopuła", "Ogromna kopuła ze szkła aresytowego (12×12 pól). W środku można stawiać domy i inne budynki – bez skafandrów, " +
                          "bezpieczniej przy trzęsieniach, z lepszym nastrojem. Podłącz kopułę kablem i rurą – budynki w środku dostaną z niej prąd i wodę.",
                    new Vector2Int(12, 12), ModulePlacement.Freestanding, "Dome", 90f);
                so.FindProperty("isDome").boolValue = true;
                so.FindProperty("maxCount").intValue = 3;
                so.FindProperty("moraleAuraPerSol").floatValue = 1f;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (glass, 20f), (IndustrySetup.Res("Materials"), 15f), (IndustrySetup.Res("SpareParts"), 5f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f), (IndustrySetup.Res("Water"), 3f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
            });

            var sleep = AssetDatabase.LoadAssetAtPath<ActivityDefinition>("Assets/Data/Crew/Activities/Sleep.asset");
            ModuleDefinition house = Act4Setup.Module("House", so =>
            {
                Basic(so, "Dom", "Prawdziwy dom pod kopułą: pokoje dla rodziny (6 osób), okna na ogródek. Stawia się go tylko pod kopułą.",
                    new Vector2Int(3, 3), ModulePlacement.Freestanding, "House", 24f);
                so.FindProperty("requiresDome").boolValue = true;
                so.FindProperty("quartersCapacity").intValue = 6;
                so.FindProperty("moraleAuraPerSol").floatValue = 0.2f;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 8f), (glass, 4f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                SerializedProperty activities = so.FindProperty("activities");
                activities.arraySize = 1;
                SerializedProperty offer = activities.GetArrayElementAtIndex(0);
                offer.FindPropertyRelative("activity").objectReferenceValue = sleep;
                offer.FindPropertyRelative("quality").floatValue = 1.3f;
                offer.FindPropertyRelative("label").stringValue = "śpi w domu";
                offer.FindPropertyRelative("needCap").floatValue = 0f;
                offer.FindPropertyRelative("usersPerLevel").intValue = 0;
            });

            ModuleDefinition well = Act4Setup.Module("DeepWell", so =>
            {
                Basic(so, "Głęboki odwiert", "Wiertnica pod kopułą, która schodzi setki metrów w głąb – pod nami może być lód. " +
                          "Po kilku solach wiercenia daje dużo wody. Prąd i wodę dostaje z kopuły (kopuła musi być podłączona).",
                    new Vector2Int(3, 3), ModulePlacement.Freestanding, "DeepWell", 40f);
                so.FindProperty("requiresDome").boolValue = true;
                so.FindProperty("productionDelaySols").floatValue = 2f;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 12f), (IndustrySetup.Res("SpareParts"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (IndustrySetup.Res("Water"), 40f));
            });

            BuildMenuDataSetup.Set("ElementDrill", BuildCategory.Production, ("ScienceCenter", 1));
            BuildMenuDataSetup.Set("Refinery", BuildCategory.Production, ("ElementDrill", 1));
            BuildMenuDataSetup.Set("Glassworks", BuildCategory.Production, ("Refinery", 1));
            BuildMenuDataSetup.Set("Dome", BuildCategory.Crew, ("Glassworks", 1));
            BuildMenuDataSetup.Set("House", BuildCategory.Crew, ("Dome", 1));
            BuildMenuDataSetup.Set("DeepWell", BuildCategory.LifeSupport, ("Dome", 1));
            foreach (ModuleDefinition d in new[] { mine, refinery, glassworks, dome, house, well })
            {
                ColonyCenterSetup.AddToBuildMenu(d);
                BuildMenuIcons.RenderOne(d);
            }

            SetupScene();
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: akt VII – aresyt, szkło, kopuły, domy, odwiert i finał gotowe.");
        }

        private static void Basic(SerializedObject so, string name, string description, Vector2Int footprint, ModulePlacement placement,
            string prefab, float hours)
        {
            so.FindProperty("displayName").stringValue = name;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("footprint").vector2IntValue = footprint;
            so.FindProperty("placement").enumValueIndex = (int)placement;
            so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Modules/{prefab}.prefab");
            so.FindProperty("buildHours").floatValue = hours;
            so.FindProperty("priority").intValue = 50;
            so.FindProperty("maxWorkers").intValue = 0;
            so.FindProperty("canBreakDown").boolValue = true;
            IndustrySetup.SetAmounts(so.FindProperty("storage"));
            so.FindProperty("upgrades").arraySize = 0;
        }

        private static void Staff(SerializedObject so, int workers)
        {
            so.FindProperty("maxWorkers").intValue = workers;
            so.FindProperty("minWorkers").intValue = 1;
            so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Tend;
        }

        private static ResourceDefinition Resource(string file, string displayName, string unit, Color color)
        {
            ResourceDefinition r = Act4Setup.LoadOrCreate<ResourceDefinition>($"Assets/Data/ResourceTypes/{file}.asset");
            var so = new SerializedObject(r);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("unit").stringValue = unit;
            so.FindProperty("startingAmount").floatValue = 0f;
            so.FindProperty("hasCapacity").boolValue = false;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("secondary").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(r);
            return r;
        }

        private static void AddToResourceManager(params ResourceDefinition[] list)
        {
            var resources = Object.FindAnyObjectByType<ResourceManager>();
            var so = new SerializedObject(resources);
            SerializedProperty items = so.FindProperty("resources");
            foreach (ResourceDefinition r in list)
            {
                bool has = false;
                for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).objectReferenceValue == r) has = true;
                if (has) continue;
                items.arraySize++;
                items.GetArrayElementAtIndex(items.arraySize - 1).objectReferenceValue = r;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetupScene()
        {
            var program = Object.FindAnyObjectByType<ColonyProgram>();
            GameObject root = program.gameObject;
            if (root.GetComponent<DomeManager>() == null) root.AddComponent<DomeManager>();
            if (root.GetComponent<FinaleManager>() == null) root.AddComponent<FinaleManager>();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(root.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(root.scene);
        }
    }
}
