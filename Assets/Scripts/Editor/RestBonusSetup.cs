using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Budynki socjalne przyspieszają odpoczynek całej załogi (pole „Rest Bonus” w ModuleDefinition).
    /// Premie kilku budynków się sumują i rosną z poziomem budynku (do limitu „Max Rest Bonus” w CrewSettings).
    /// Menu: Mars Colony → Dane: odpoczynek (budynki socjalne). Można uruchomić ponownie.
    /// </summary>
    public static class RestBonusSetup
    {
        private const string ModuleFolder = "Assets/Data/Modules";

        // Budynek → o ile szybciej załoga odpoczywa (0.15 = o 15%).
        private static readonly (string module, float bonus)[] Bonuses =
        {
            ("RelaxRoom", 0.15f),
            ("Gym", 0.10f),
            ("Cinema", 0.15f),
            ("ObservationDeck", 0.25f)
        };

        [MenuItem("Mars Colony/Dane: odpoczynek (budynki socjalne)")]
        public static void Run()
        {
            foreach ((string module, float bonus) in Bonuses)
            {
                var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{ModuleFolder}/{module}.asset");
                if (definition == null)
                {
                    Debug.LogWarning($"Brak modułu {module} – pomijam premię do odpoczynku.");
                    continue;
                }

                var so = new SerializedObject(definition);
                so.FindProperty("restBonus").floatValue = bonus;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(definition);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Premie do odpoczynku ustawione: pokój relaksu, siłownia, kino, taras widokowy.");
        }
    }
}
