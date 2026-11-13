using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Łańcuch z odpadów: załoga i kuchnia wytwarzają odpady organiczne → kompostownik robi z nich nawóz →
    /// nawóz zwiększa plony szklarni (+25%) i karmi hodowlę grzybów (szybkie jedzenie bez światła).
    /// Kurnik je odpady, daje jajka (jedzenie), obornik (znów odpady do kompostu) i trochę morale.
    /// Menu: Mars Colony → Dane: kompost, grzyby, kurnik. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class FoodChainSetup
    {
        private const string ModuleFolder = "Assets/Data/Modules";

        [MenuItem("Mars Colony/Dane: kompost, grzyby, kurnik")]
        public static void Run()
        {
            ResourceDefinition waste = Resource("Waste", "Odpady", "kg", 60f, new Color(0.62f, 0.52f, 0.3f), "brak odpadów");
            ResourceDefinition fertilizer = Resource("Fertilizer", "Nawóz", "kg", 40f, new Color(0.45f, 0.78f, 0.35f), "brak nawozu");
            IndustrySetup.AddToResourceManager(waste, "Ore");
            IndustrySetup.AddToResourceManager(fertilizer, "Waste");

            ModuleModels.Composter();
            ModuleModels.MushroomFarm();
            ModuleModels.ChickenCoop();

            ResourceDefinition energy = IndustrySetup.Res("Energy"), water = IndustrySetup.Res("Water"), food = IndustrySetup.Res("Food");
            ResourceDefinition oxygen = IndustrySetup.Res("Oxygen"), materials = IndustrySetup.Res("Materials"), parts = IndustrySetup.Res("SpareParts");

            Module("Composter", "Kompostownik",
                "Na zewnątrz – podłącz kablem. Z odpadów organicznych (resztki jedzenia załogi i kuchni, obornik z kurnika) robi nawóz: " +
                "6 kg odpadów → 4 kg nawozu na sol. Nawóz zwiększa plony szklarni o 25% i jest paszą dla hodowli grzybów. Bez obsługi.",
                new Vector2Int(2, 2), 6f, 0, 1, TaskType.Tend,
                cost: new[] { (materials, 1f) },
                consumption: new[] { (energy, 2f), (waste, 6f) },
                production: new[] { (fertilizer, 4f) },
                storage: new[] { (waste, 40f), (fertilizer, 30f) });

            Module("MushroomFarm", "Hodowla grzybów",
                "Na zewnątrz – kabel i rura (woda). Grzyby rosną w ciemności na nawozie z kompostownika: pierwszy zbiór po 5 solach, " +
                "potem 3,5 kg jedzenia na sol (3 kg nawozu, 4 L wody). Obsługa 1–2 osoby (botanik szybciej).",
                new Vector2Int(4, 4), 12f, 2, 1, TaskType.Tend,
                cost: new[] { (materials, 3f), (parts, 1f) },
                consumption: new[] { (energy, 5f), (water, 4f), (fertilizer, 3f) },
                production: new[] { (food, 3.5f) },
                configure: so => so.FindProperty("productionDelaySols").floatValue = 5f);

            Module("ChickenCoop", "Kurnik",
                "Na zewnątrz – kabel i rura (woda, tlen). Kury jedzą odpady organiczne i dają jajka: 2 kg jedzenia na sol " +
                "(3 kg odpadów, 3 L wody, 0,5 kg tlenu), a obornik (1,5 kg) wraca do kompostownika. Zwierzęta poprawiają nastrój " +
                "całej załogi (+0,5 morale/sol). Pierwsze jajka po 3 solach. Obsługa 1 osoba.",
                new Vector2Int(4, 4), 10f, 1, 1, TaskType.Tend,
                cost: new[] { (materials, 2.5f) },
                consumption: new[] { (energy, 3f), (water, 3f), (oxygen, 0.5f), (waste, 3f) },
                production: new[] { (food, 2f), (waste, 1.5f) },
                configure: so =>
                {
                    so.FindProperty("productionDelaySols").floatValue = 3f;
                    so.FindProperty("moraleAuraPerSol").floatValue = 0.5f;
                });

            // Szklarnia: nawóz +25% plonów (2 kg/sol przy pełnej obsadzie).
            IndustrySetup.Edit(Load("Greenhouse"), so =>
            {
                so.FindProperty("boostResource").objectReferenceValue = fertilizer;
                so.FindProperty("boostPerSol").floatValue = 2f;
                so.FindProperty("boostMultiplier").floatValue = 1.25f;
            });

            // Kuchnia: resztki z gotowania (2 kg/sol).
            IndustrySetup.Edit(Load("Kitchen"), so => IndustrySetup.SetAmounts(so.FindProperty("production"), (waste, 2f)));

            // Załoga: odpady organiczne 0,8 kg/sol na osobę.
            var crew = AssetDatabase.LoadAssetAtPath<CrewSettings>("Assets/Data/Crew/CrewSettings.asset");
            if (crew != null)
            {
                var so = new SerializedObject(crew);
                IndustrySetup.SetAmounts(so.FindProperty("productionPerPerson"), (waste, 0.8f));
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(crew);
            }

            BuildMenuDataSetup.Set("Composter", BuildCategory.Food, ("Greenhouse", 1));
            BuildMenuDataSetup.Set("MushroomFarm", BuildCategory.Food, ("Composter", 1));
            BuildMenuDataSetup.Set("ChickenCoop", BuildCategory.Food, ("Composter", 1));
            Upgrades("MushroomFarm");
            Upgrades("ChickenCoop");
            Upgrades("Composter");
            AddToBuildMenu("Composter", "MushroomFarm", "ChickenCoop");
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: kompostownik, hodowla grzybów i kurnik gotowe.");
        }

        private static ResourceDefinition Resource(string file, string displayName, string unit, float capacity, Color color, string shortage)
        {
            string path = $"Assets/Data/ResourceTypes/{file}.asset";
            var resource = AssetDatabase.LoadAssetAtPath<ResourceDefinition>(path);
            if (resource == null)
            {
                resource = ScriptableObject.CreateInstance<ResourceDefinition>();
                AssetDatabase.CreateAsset(resource, path);
            }

            var so = new SerializedObject(resource);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("unit").stringValue = unit;
            so.FindProperty("startingAmount").floatValue = 0f;
            so.FindProperty("hasCapacity").boolValue = true;
            so.FindProperty("baseCapacity").floatValue = capacity;
            so.FindProperty("color").colorValue = color;
            so.FindProperty("shortageLabel").stringValue = shortage;
            so.FindProperty("transport").enumValueIndex = (int)TransportType.None;
            so.FindProperty("secondary").boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(resource);
            return resource;
        }

        private static void Module(string file, string displayName, string description, Vector2Int footprint, float buildHours,
            int maxWorkers, int minWorkers, TaskType staffType, (ResourceDefinition, float)[] cost,
            (ResourceDefinition, float)[] consumption, (ResourceDefinition, float)[] production,
            (ResourceDefinition, float)[] storage = null, System.Action<SerializedObject> configure = null)
        {
            string path = $"{ModuleFolder}/{file}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            IndustrySetup.Edit(definition, so =>
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("footprint").vector2IntValue = footprint;
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Modules/{file}.prefab");
                so.FindProperty("buildHours").floatValue = buildHours;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxWorkers").intValue = maxWorkers;
                so.FindProperty("minWorkers").intValue = minWorkers;
                so.FindProperty("staffTaskType").enumValueIndex = (int)staffType;
                so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), cost);
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), consumption);
                IndustrySetup.SetAmounts(so.FindProperty("production"), production);
                IndustrySetup.SetAmounts(so.FindProperty("storage"), storage ?? new (ResourceDefinition, float)[0]);
                configure?.Invoke(so);
            });
        }

        /// <summary>Poziomy 2–3: produkcja ×1,3 / ×1,6, awarie −25% / −50%.</summary>
        private static void Upgrades(string file)
        {
            IndustrySetup.Edit(Load(file), so =>
            {
                SerializedProperty list = so.FindProperty("upgrades");
                list.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    SerializedProperty item = list.GetArrayElementAtIndex(i);
                    IndustrySetup.SetAmounts(item.FindPropertyRelative("cost"),
                        (IndustrySetup.Res("Materials"), i == 0 ? 1.5f : 2.5f), (IndustrySetup.Res("SpareParts"), i == 0 ? 1f : 2f));
                    item.FindPropertyRelative("buildHours").floatValue = i == 0 ? 6f : 10f;
                    item.FindPropertyRelative("productionMultiplier").floatValue = i == 0 ? 1.3f : 1.6f;
                    item.FindPropertyRelative("breakdownMultiplier").floatValue = i == 0 ? 0.75f : 0.5f;
                    item.FindPropertyRelative("storageMultiplier").floatValue = i == 0 ? 1.5f : 2f;
                    item.FindPropertyRelative("effectMultiplier").floatValue = i == 0 ? 1.25f : 1.5f;
                    item.FindPropertyRelative("activityMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("extraBeds").intValue = 0;
                    item.FindPropertyRelative("extraVehicles").intValue = 0;
                }
            });
        }

        private static void AddToBuildMenu(params string[] files)
        {
            foreach (string file in files)
            {
                // Ta sama logika co w IndustrySetup (bez duplikatów, zapis sceny).
                ModuleDefinition definition = Load(file);
                var hud = Object.FindAnyObjectByType<MarsColony.UI.GameHud>();
                if (hud == null || definition == null) continue;
                var so = new SerializedObject(hud);
                SerializedProperty list = so.FindProperty("buildableModules");
                bool present = false;
                for (int i = 0; i < list.arraySize; i++) present |= list.GetArrayElementAtIndex(i).objectReferenceValue == definition;
                if (present) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition;
                so.ApplyModifiedProperties();
                UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
                UnityEditor.SceneManagement.EditorSceneManager.SaveScene(hud.gameObject.scene);
            }
        }

        private static ModuleDefinition Load(string file) => AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{ModuleFolder}/{file}.asset");
    }
}
