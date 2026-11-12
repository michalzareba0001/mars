using MarsColony.Building;
using MarsColony.Crew;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Taras widokowy: duży segment socjalny (6×6) pod szklaną kopułą. Dostępny na dalszym etapie – gdy pokój relaksu
    /// ma poziom 2. Czynność „podziwia widok” (rozrywka i dużo morale), a sam taras podnosi morale całej kolonii.
    /// Menu: Mars Colony → Dane: taras widokowy. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class ObservationDeckSetup
    {
        private const string Path = "Assets/Data/Modules/ObservationDeck.asset";

        [MenuItem("Mars Colony/Dane: taras widokowy")]
        public static void Run()
        {
            ModuleModels.ObservationDeck();
            ActivityDefinition view = Activity();

            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(Path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, Path);
            }

            IndustrySetup.Edit(definition, so =>
            {
                so.FindProperty("displayName").stringValue = "Taras widokowy";
                so.FindProperty("description").stringValue =
                    "Segment bazy pod szklaną kopułą – panorama Marsa, ławki, rośliny i teleskop. Załoga przychodzi tu podziwiać widok " +
                    "(rozrywka i dużo morale), a sam taras poprawia nastrój całej kolonii (+1,5 morale/sol). " +
                    "Dostępny, gdy pokój relaksu ma poziom 2. Można mieć jeden.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(6, 6);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/ObservationDeck.prefab");
                so.FindProperty("buildHours").floatValue = 18f;
                so.FindProperty("priority").intValue = 40;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("moraleAuraPerSol").floatValue = 1.5f;
                so.FindProperty("canBreakDown").boolValue = true;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 5f), (IndustrySetup.Res("SpareParts"), 2f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 3f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));

                SerializedProperty activities = so.FindProperty("activities");
                activities.arraySize = 1;
                SerializedProperty offer = activities.GetArrayElementAtIndex(0);
                offer.FindPropertyRelative("activity").objectReferenceValue = view;
                offer.FindPropertyRelative("quality").floatValue = 1.2f;
                offer.FindPropertyRelative("label").stringValue = "";

                // Poziomy 2–3: czynność szybciej, więcej morale, rzadsze awarie.
                SerializedProperty upgrades = so.FindProperty("upgrades");
                upgrades.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    SerializedProperty item = upgrades.GetArrayElementAtIndex(i);
                    IndustrySetup.SetAmounts(item.FindPropertyRelative("cost"),
                        (IndustrySetup.Res("Materials"), i == 0 ? 2f : 3f), (IndustrySetup.Res("SpareParts"), i == 0 ? 1f : 2f));
                    item.FindPropertyRelative("buildHours").floatValue = i == 0 ? 8f : 12f;
                    item.FindPropertyRelative("activityMultiplier").floatValue = i == 0 ? 1.3f : 1.6f;
                    item.FindPropertyRelative("effectMultiplier").floatValue = i == 0 ? 1.25f : 1.5f;
                    item.FindPropertyRelative("breakdownMultiplier").floatValue = i == 0 ? 0.75f : 0.5f;
                    item.FindPropertyRelative("productionMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("storageMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("extraBeds").intValue = 0;
                    item.FindPropertyRelative("extraVehicles").intValue = 0;
                }
            });

            BuildMenuDataSetup.Set("ObservationDeck", BuildCategory.Crew, ("RelaxRoom", 2));
            AddToBuildMenu(definition);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: taras widokowy gotowy.");
        }

        /// <summary>Czynność „podziwia widok”: rozrywka, dużo morale, trochę zdrowia (odpoczynek dla oczu i głowy).</summary>
        private static ActivityDefinition Activity()
        {
            const string path = "Assets/Data/Crew/Activities/ViewDeck.asset";
            var activity = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(path);
            if (activity == null)
            {
                activity = ScriptableObject.CreateInstance<ActivityDefinition>();
                AssetDatabase.CreateAsset(activity, path);
            }

            var so = new SerializedObject(activity);
            so.FindProperty("displayName").stringValue = "podziwia widok";
            so.FindProperty("need").enumValueIndex = (int)NeedType.Fun;
            so.FindProperty("restorePerHour").floatValue = 55f;
            so.FindProperty("moralePerHour").floatValue = 2f;
            so.FindProperty("healthPerHour").floatValue = 0.2f;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(activity);
            return activity;
        }

        private static void AddToBuildMenu(ModuleDefinition definition)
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
