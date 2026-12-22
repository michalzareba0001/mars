using MarsColony.Exploration;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Wyprawy piesze (akt I): podpina zasoby nagród (materiały, części) w ustawieniach eksploracji.
    /// Liczby (zasięg, czas, łup) zmienia się w Assets/Data/Exploration/ExplorationSettings.asset → „Wyprawy piesze”.
    /// Menu: Mars Colony → Dane: wyprawy piesze. Można uruchomić ponownie.
    /// </summary>
    public static class FootExpeditionSetup
    {
        private const string SettingsPath = "Assets/Data/Exploration/ExplorationSettings.asset";

        [MenuItem("Mars Colony/Dane: wyprawy piesze")]
        public static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<ExplorationSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError("Brak " + SettingsPath);
                return;
            }

            var so = new SerializedObject(settings);
            so.FindProperty("materialsResource").objectReferenceValue = IndustrySetup.Res("Materials");
            so.FindProperty("partsResource").objectReferenceValue = IndustrySetup.Res("SpareParts");
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: wyprawy piesze gotowe (panel rakiety).");
        }
    }
}
