using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Dodatkowe jedzenie (bez odpadów i nawozu – zrezygnowaliśmy z nich):
    ///  - kompostownik: każdy działający wzmacnia JEDNĄ szklarnię o 25% (1 kompostownik = 1 szklarnia),
    ///  - hodowla grzybów: jedzenie z wody i prądu (bez światła),
    ///  - kurnik: jedzenie (jajka) z wody, tlenu i prądu, trochę morale.
    /// Menu: Mars Colony → Dane: kompost, grzyby, kurnik. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class FoodChainSetup
    {
        private const string ModuleFolder = "Assets/Data/Modules";

        [MenuItem("Mars Colony/Dane: kompost, grzyby, kurnik")]
        public static void Run()
        {
            ModuleModels.Composter();
            ModuleModels.MushroomFarm();
            ModuleModels.ChickenCoop();

            ResourceDefinition energy = IndustrySetup.Res("Energy"), water = IndustrySetup.Res("Water"), food = IndustrySetup.Res("Food");
            ResourceDefinition oxygen = IndustrySetup.Res("Oxygen"), materials = IndustrySetup.Res("Materials"), parts = IndustrySetup.Res("SpareParts");

            Module("Composter", "Kompostownik",
                "Na zewnątrz – podłącz kablem. Kompost z resztek roślin użyźnia glebę: każdy działający kompostownik zwiększa plony " +
                "jednej szklarni o 25% (dwie szklarnie = dwa kompostowniki). Bez obsługi.",
                new Vector2Int(2, 2), 6f, 0, 1, TaskType.Tend,
                cost: new[] { (materials, 1f) },
                consumption: new[] { (energy, 2f) },
                production: new (ResourceDefinition, float)[0]);

            Module("MushroomFarm", "Hodowla grzybów",
                "Na zewnątrz – kabel i rura (woda). Grzyby rosną w ciemności: pierwszy zbiór po 5 solach, " +
                "potem 4 kg jedzenia na sol (4 L wody). Obsługa 1–2 osoby (botanik szybciej).",
                new Vector2Int(4, 4), 12f, 2, 1, TaskType.Tend,
                cost: new[] { (materials, 3f), (parts, 1f) },
                consumption: new[] { (energy, 5f), (water, 4f) },
                production: new[] { (food, 4.0f) }, // 3,5 + 15%
                configure: so => so.FindProperty("productionDelaySols").floatValue = 5f);

            Module("ChickenCoop", "Kurnik",
                "Na zewnątrz – kabel i rura (woda, tlen). Kury dają jajka: 2,3 kg jedzenia na sol " +
                "(3 L wody, 0,5 kg tlenu). Zwierzęta poprawiają nastrój całej załogi (+0,5 morale/sol). " +
                "Pierwsze jajka po 3 solach. Obsługa 1 osoba.",
                new Vector2Int(4, 4), 10f, 1, 1, TaskType.Tend,
                cost: new[] { (materials, 2.5f) },
                consumption: new[] { (energy, 3f), (water, 3f), (oxygen, 0.5f) },
                production: new[] { (food, 2.3f) }, // 2 + 15%
                configure: so =>
                {
                    so.FindProperty("productionDelaySols").floatValue = 3f;
                    so.FindProperty("moraleAuraPerSol").floatValue = 0.5f;
                });

            // Szklarnia: każdy kompostownik daje +25% plonów jednej szklarni.
            IndustrySetup.Edit(Load("Greenhouse"), so =>
            {
                so.FindProperty("boostProvider").objectReferenceValue = Load("Composter");
                so.FindProperty("boostMultiplier").floatValue = 1.25f;
            });

            BuildMenuDataSetup.Set("Composter", BuildCategory.Food, ("Greenhouse", 1));
            BuildMenuDataSetup.Set("MushroomFarm", BuildCategory.Food, ("Greenhouse", 1));
            BuildMenuDataSetup.Set("ChickenCoop", BuildCategory.Food, ("Greenhouse", 1));
            Upgrades("MushroomFarm");
            Upgrades("ChickenCoop");
            Upgrades("Composter");
            AddToBuildMenu("Composter", "MushroomFarm", "ChickenCoop");
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: kompostownik, hodowla grzybów i kurnik gotowe.");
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
