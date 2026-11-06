using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Poziomy budynków (2 i 3): koszt, praca załogi i efekty.
    /// Menu: Mars Colony → Utwórz dane: poziomy budynków. Można uruchomić ponownie – nadpisze wartości.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class UpgradeDataSetup
    {
        private struct Level
        {
            public float materials, parts, hours, production, storage, activity, breakdown;
            public int beds;
        }

        [MenuItem("Mars Colony/Utwórz dane: poziomy budynków")]
        public static void Run()
        {
            // Produkcja: +30% i +60%, awarie −25% i −50%.
            Level[] production =
            {
                new Level { materials = 1.5f, parts = 2f, hours = 8f, production = 1.3f, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 3f, hours = 12f, production = 1.6f, breakdown = 0.5f }
            };
            Set("SolarPanels",
                new Level { materials = 1f, parts = 1f, hours = 4f, production = 1.35f, breakdown = 0.75f },
                new Level { materials = 1.5f, parts = 2f, hours = 6f, production = 1.7f, breakdown = 0.5f });
            Set("Battery",
                new Level { materials = 1f, parts = 1f, hours = 4f, storage = 1.5f, breakdown = 0.75f },
                new Level { materials = 1.5f, parts = 2f, hours = 6f, storage = 2f, breakdown = 0.5f });
            foreach (string module in new[] { "WaterExtractor", "OxygenGenerator", "Greenhouse", "Mine", "Workshop" })
            {
                Set(module, production);
            }

            // Sypialnia: 4 → 6 → 8 łóżek.
            Set("Bedroom",
                new Level { materials = 1.5f, hours = 8f, beds = 2, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 1f, hours = 12f, beds = 4, breakdown = 0.5f });
            // Kuchnia, prysznice, relaks: czynności szybciej.
            foreach (string module in new[] { "Kitchen", "Showers", "RelaxRoom" })
            {
                Set(module,
                    new Level { materials = 1f, hours = 6f, activity = 1.3f, breakdown = 0.75f },
                    new Level { materials = 2f, parts = 1f, hours = 10f, activity = 1.6f, breakdown = 0.5f });
            }

            // Lądowisko: szanse na złe lądowanie są w DeliverySettings (tabela według poziomu).
            Set("LandingPad",
                new Level { materials = 3f, parts = 3f, hours = 16f },
                new Level { materials = 5f, parts = 5f, hours = 24f });

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: poziomy budynków gotowe.");
        }

        private static void Set(string file, params Level[] levels)
        {
            var module = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{file}.asset");
            if (module == null)
            {
                Debug.LogWarning($"Mars Colony: brak modułu {file}.asset – pomijam.");
                return;
            }

            var materials = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Data/ResourceTypes/Materials.asset");
            var parts = AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Data/ResourceTypes/SpareParts.asset");
            var so = new SerializedObject(module);
            SerializedProperty list = so.FindProperty("upgrades");
            list.arraySize = levels.Length;
            for (int i = 0; i < levels.Length; i++)
            {
                Level l = levels[i];
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                SerializedProperty cost = item.FindPropertyRelative("cost");
                cost.arraySize = l.parts > 0f ? 2 : 1;
                cost.GetArrayElementAtIndex(0).FindPropertyRelative("resource").objectReferenceValue = materials;
                cost.GetArrayElementAtIndex(0).FindPropertyRelative("amount").floatValue = l.materials;
                if (l.parts > 0f)
                {
                    cost.GetArrayElementAtIndex(1).FindPropertyRelative("resource").objectReferenceValue = parts;
                    cost.GetArrayElementAtIndex(1).FindPropertyRelative("amount").floatValue = l.parts;
                }

                item.FindPropertyRelative("buildHours").floatValue = l.hours;
                item.FindPropertyRelative("productionMultiplier").floatValue = l.production;
                item.FindPropertyRelative("storageMultiplier").floatValue = l.storage;
                item.FindPropertyRelative("extraBeds").intValue = l.beds;
                item.FindPropertyRelative("activityMultiplier").floatValue = l.activity;
                item.FindPropertyRelative("breakdownMultiplier").floatValue = l.breakdown;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(module);
        }
    }
}
