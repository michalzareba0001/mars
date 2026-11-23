using MarsColony.Crew;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Jednorazowe przygotowanie danych etapu B: czynności (sen, posiłek, prysznic, telewizja)
    /// w Assets/Data/Crew/Activities i ich przypisanie do segmentów bazy.
    /// Menu: Mars Colony → Utwórz dane czynności. Można uruchomić ponownie – nadpisze wartości.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class ActivityDataSetup
    {
        private const string Folder = "Assets/Data/Crew/Activities";

        [MenuItem("Mars Colony/Utwórz dane czynności")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Data/Crew", "Activities");

            var food = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Data/ResourceTypes/Food.asset");
            var water = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Data/ResourceTypes/Water.asset");

            ActivityDefinition sleep = CreateActivity("Sleep", "śpi", NeedType.Sleep, 12f, 0f, null);
            ActivityDefinition eat = CreateActivity("Eat", "je posiłek", NeedType.Food, 100f, 0.3f, food);
            ActivityDefinition shower = CreateActivity("Shower", "bierze prysznic", NeedType.Hygiene, 200f, 0.2f, water);
            ActivityDefinition tv = CreateActivity("WatchTv", "ogląda telewizję", NeedType.Fun, 50f, 0.4f, null);

            SetOffers("Bedroom", (sleep, 1f, ""));
            SetOffers("Kitchen", (eat, 1f, ""));
            SetOffers("Showers", (shower, 1f, ""));
            SetCrowding("Showers", usersPerLevel: 4); // 4 osoby na poziom
            SetOffers("RelaxRoom", (tv, 1f, ""));
            // Rakieta: wszystko da się zrobić, ale gorzej i wolniej.
            SetOffers("Rocket",
                (sleep, 0.7f, "śpi w koi"),
                (eat, 0.6f, "je racje"),
                (shower, 0.5f, "myje się chusteczkami"),
                (tv, 0.5f, "czyta książkę"));
            // Chusteczkami nie da się porządnie umyć – higiena najwyżej do 50.
            SetNeedCap("Rocket", shower, 50f);

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: dane czynności gotowe (Assets/Data/Crew/Activities).");
        }

        private static ActivityDefinition CreateActivity(string fileName, string displayName, NeedType need,
            float restorePerHour, float moralePerHour, ResourceDefinition required)
        {
            string path = $"{Folder}/{fileName}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ActivityDefinition>();
                AssetDatabase.CreateAsset(asset, path);
            }

            var so = new SerializedObject(asset);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("need").enumValueIndex = (int)need;
            so.FindProperty("restorePerHour").floatValue = restorePerHour;
            so.FindProperty("moralePerHour").floatValue = moralePerHour;
            so.FindProperty("requiredResource").objectReferenceValue = required;
            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        /// <summary>Limit potrzeby dla czynności w danym module (np. chusteczki w rakiecie – 50).</summary>
        public static void SetNeedCap(string moduleFile, ActivityDefinition activity, float cap)
        {
            EditOffers(moduleFile, item =>
            {
                if (item.FindPropertyRelative("activity").objectReferenceValue == activity)
                    item.FindPropertyRelative("needCap").floatValue = cap;
            });
        }

        /// <summary>Ilu mieszkańców obsłuży jeden poziom modułu (dotyczy wszystkich jego czynności).</summary>
        public static void SetCrowding(string moduleFile, int usersPerLevel)
        {
            EditOffers(moduleFile, item => item.FindPropertyRelative("usersPerLevel").intValue = usersPerLevel);
        }

        private static void EditOffers(string moduleFile, System.Action<SerializedProperty> edit)
        {
            var module = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Modules/{moduleFile}.asset");
            if (module == null) return;
            var so = new SerializedObject(module);
            SerializedProperty list = so.FindProperty("activities");
            for (int i = 0; i < list.arraySize; i++) edit(list.GetArrayElementAtIndex(i));
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(module);
        }

        private static void SetOffers(string moduleFile, params (ActivityDefinition activity, float quality, string label)[] offers)
        {
            var module = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Modules/{moduleFile}.asset");
            if (module == null)
            {
                Debug.LogWarning($"Mars Colony: brak modułu {moduleFile}.asset – pomijam.");
                return;
            }

            var so = new SerializedObject(module);
            SerializedProperty list = so.FindProperty("activities");
            list.arraySize = offers.Length;
            for (int i = 0; i < offers.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("activity").objectReferenceValue = offers[i].activity;
                item.FindPropertyRelative("quality").floatValue = offers[i].quality;
                item.FindPropertyRelative("label").stringValue = offers[i].label;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(module);
        }
    }
}
