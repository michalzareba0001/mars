using MarsColony.Building;
using MarsColony.Crew;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Centrum kolonii (akt III, Docs/Scenariusz.md): duży segment bazy 9×9, który przejmuje rolę rakiety jako serce bazy.
    /// 8 złączy (po 2 na bok), duży magazyn, kwatery dowództwa (4 łóżka), kantyna, łączność z Ziemią (+morale kolonii);
    /// klik w centrum otwiera panel bazy jak klik w rakietę. Można mieć jedno.
    /// Menu: Mars Colony → Dane: centrum kolonii. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// </summary>
    public static class ColonyCenterSetup
    {
        private const string Path = "Assets/Data/Modules/ColonyCenter.asset";

        [MenuItem("Mars Colony/Dane: centrum kolonii")]
        public static void Run()
        {
            ModuleModels.ColonyCenter();

            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(Path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, Path);
            }

            var sleep = AssetDatabase.LoadAssetAtPath<ActivityDefinition>("Assets/Data/Crew/Activities/Sleep.asset");
            var eat = AssetDatabase.LoadAssetAtPath<ActivityDefinition>("Assets/Data/Crew/Activities/Eat.asset");

            IndustrySetup.Edit(definition, so =>
            {
                so.FindProperty("displayName").stringValue = "Centrum kolonii";
                so.FindProperty("description").stringValue =
                    "Serce rozbudowanej bazy: sala dowodzenia, łączność z Ziemią, duży magazyn, kantyna i kwatery dowództwa (4 łóżka). " +
                    "Ma 8 złączy (po 2 na każdym boku), więc baza może rosnąć szybciej. Całej kolonii lepiej się żyje (+1 morale/sol). " +
                    "Kliknij centrum, żeby otworzyć panel bazy. Można mieć jedno.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(9, 9);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("connectorsPerSide").intValue = 2;
                so.FindProperty("colonyCenter").boolValue = true;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/ColonyCenter.prefab");
                so.FindProperty("buildHours").floatValue = 60f;
                so.FindProperty("priority").intValue = 90;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("quartersCapacity").intValue = 4;
                so.FindProperty("moraleAuraPerSol").floatValue = 1f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 20f), (IndustrySetup.Res("SpareParts"), 8f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"),
                    (IndustrySetup.Res("Food"), 400f), (IndustrySetup.Res("Water"), 400f), (IndustrySetup.Res("Oxygen"), 200f),
                    (IndustrySetup.Res("Materials"), 30f), (IndustrySetup.Res("SpareParts"), 15f), (IndustrySetup.Res("Energy"), 20f));

                // Kwatery dowództwa i kantyna.
                SerializedProperty activities = so.FindProperty("activities");
                activities.arraySize = 2;
                SetOffer(activities.GetArrayElementAtIndex(0), sleep, 1f, "śpi w kwaterze dowództwa");
                SetOffer(activities.GetArrayElementAtIndex(1), eat, 1f, "je w kantynie");

                // Poziomy 2–3: większy magazyn, więcej morale, rzadsze awarie.
                SerializedProperty upgrades = so.FindProperty("upgrades");
                upgrades.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    SerializedProperty item = upgrades.GetArrayElementAtIndex(i);
                    IndustrySetup.SetAmounts(item.FindPropertyRelative("cost"),
                        (IndustrySetup.Res("Materials"), i == 0 ? 10f : 15f), (IndustrySetup.Res("SpareParts"), i == 0 ? 4f : 6f));
                    item.FindPropertyRelative("buildHours").floatValue = i == 0 ? 24f : 36f;
                    item.FindPropertyRelative("storageMultiplier").floatValue = i == 0 ? 1.5f : 2f;
                    item.FindPropertyRelative("effectMultiplier").floatValue = i == 0 ? 1.5f : 2f;
                    item.FindPropertyRelative("extraBeds").intValue = i == 0 ? 2 : 4;
                    item.FindPropertyRelative("breakdownMultiplier").floatValue = i == 0 ? 0.75f : 0.5f;
                    item.FindPropertyRelative("activityMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("productionMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("extraVehicles").intValue = 0;
                }
            });

            BuildMenuDataSetup.Set("ColonyCenter", BuildCategory.Crew, ("Workshop", 1), ("Kitchen", 1));
            AddToBuildMenu(definition);
            BuildMenuIcons.RenderOne(definition);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: centrum kolonii gotowe.");
        }

        private static void SetOffer(SerializedProperty offer, ActivityDefinition activity, float quality, string label)
        {
            offer.FindPropertyRelative("activity").objectReferenceValue = activity;
            offer.FindPropertyRelative("quality").floatValue = quality;
            offer.FindPropertyRelative("label").stringValue = label;
            offer.FindPropertyRelative("needCap").floatValue = 0f;
            offer.FindPropertyRelative("usersPerLevel").intValue = 0;
        }

        /// <summary>Dopisuje budynek do listy w menu budowy (GameHud na scenie).</summary>
        public static void AddToBuildMenu(ModuleDefinition definition)
        {
            var hud = Object.FindAnyObjectByType<MarsColony.UI.GameHud>();
            if (hud == null || definition == null) return;
            var so = new SerializedObject(hud);
            SerializedProperty list = so.FindProperty("buildableModules");
            for (int i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == definition) return;
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition;
            so.ApplyModifiedProperties();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(hud.gameObject.scene);
        }
    }
}
