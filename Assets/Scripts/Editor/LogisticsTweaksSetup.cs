using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Poprawki logistyki:
    ///  - lądowisko kosztuje co najmniej 10 materiałów i zużywa prąd (światła naprowadzające) – trzeba podłączyć kabel,
    ///    od poziomu 2 także rurę (poziomy ustawia „Utwórz dane: poziomy budynków”); można do niego poprowadzić rurę,
    ///  - warsztat to dyspozytornia łazików: łaziki ruszają w nowe kursy tylko, gdy ktoś w nim pracuje.
    /// Menu: Mars Colony → Dane: lądowisko i łaziki (poprawki). Można uruchomić ponownie.
    /// </summary>
    public static class LogisticsTweaksSetup
    {
        private const string ModuleFolder = "Assets/Data/Modules";
        private const string ResourceFolder = "Assets/Data/ResourceTypes";

        private const float PadMaterials = 10f;
        private const float PadEnergyPerSol = 4f;

        [MenuItem("Mars Colony/Dane: lądowisko i łaziki (poprawki)")]
        public static void Run()
        {
            var materials = AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"{ResourceFolder}/Materials.asset");
            var energy = AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"{ResourceFolder}/Energy.asset");

            Edit("LandingPad", so =>
            {
                so.FindProperty("description").stringValue =
                    "Utwardzona płyta z radiolatarnią dla statku z dostawą. Podłącz kablem (światła naprowadzające), " +
                    "od poziomu 2 także rurą (instalacja paliwowa).";

                SerializedProperty cost = so.FindProperty("cost");
                cost.arraySize = 1;
                cost.GetArrayElementAtIndex(0).FindPropertyRelative("resource").objectReferenceValue = materials;
                cost.GetArrayElementAtIndex(0).FindPropertyRelative("amount").floatValue = PadMaterials;

                SerializedProperty consumption = so.FindProperty("consumption");
                consumption.arraySize = 1;
                consumption.GetArrayElementAtIndex(0).FindPropertyRelative("resource").objectReferenceValue = energy;
                consumption.GetArrayElementAtIndex(0).FindPropertyRelative("amount").floatValue = PadEnergyPerSol;

                // Poziomy 2 i 3: drożej i z rurą (te same liczby co w UpgradeDataSetup).
                var parts = AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"{ResourceFolder}/SpareParts.asset");
                (float materials, float parts, float hours)[] levels = { (12f, 4f, 20f), (16f, 6f, 28f) };
                SerializedProperty upgrades = so.FindProperty("upgrades");
                upgrades.arraySize = levels.Length;
                for (int i = 0; i < levels.Length; i++)
                {
                    SerializedProperty level = upgrades.GetArrayElementAtIndex(i);
                    SerializedProperty levelCost = level.FindPropertyRelative("cost");
                    levelCost.arraySize = 2;
                    levelCost.GetArrayElementAtIndex(0).FindPropertyRelative("resource").objectReferenceValue = materials;
                    levelCost.GetArrayElementAtIndex(0).FindPropertyRelative("amount").floatValue = levels[i].materials;
                    levelCost.GetArrayElementAtIndex(1).FindPropertyRelative("resource").objectReferenceValue = parts;
                    levelCost.GetArrayElementAtIndex(1).FindPropertyRelative("amount").floatValue = levels[i].parts;
                    level.FindPropertyRelative("buildHours").floatValue = levels[i].hours;
                    level.FindPropertyRelative("needsPipe").boolValue = true;
                }

                SerializedProperty optional = so.FindProperty("optionalConnections");
                bool hasPipe = false;
                for (int i = 0; i < optional.arraySize; i++)
                    if (optional.GetArrayElementAtIndex(i).enumValueIndex == (int)TransportType.Pipe) hasPipe = true;
                if (!hasPipe)
                {
                    optional.arraySize++;
                    optional.GetArrayElementAtIndex(optional.arraySize - 1).enumValueIndex = (int)TransportType.Pipe;
                }
            });

            Edit("Workshop", so => so.FindProperty("dispatchesRovers").boolValue = true);

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: lądowisko (10 materiałów, prąd, rura od poz. 2) i warsztat (dyspozytornia łazików) ustawione.");
        }

        private static void Edit(string module, System.Action<SerializedObject> change)
        {
            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{ModuleFolder}/{module}.asset");
            if (definition == null)
            {
                Debug.LogWarning($"Mars Colony: brak modułu {module}.asset – pomijam.");
                return;
            }

            var so = new SerializedObject(definition);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }
    }
}
