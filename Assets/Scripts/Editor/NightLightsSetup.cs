using MarsColony.Simulation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Światła nocą: dokłada NightLights obok DayNightCycle (słońce na scenie) i ustawia, co świeci po zmroku:
    /// okna budynków (ciepłe światło), okna rakiety, lampy (jaśniej) i szkło szklarni (lekka zielonkawa poświata).
    /// Menu: Mars Colony → Grafika: światła nocą. Można uruchomić ponownie – kolory zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class NightLightsSetup
    {
        [MenuItem("Mars Colony/Grafika: światła nocą")]
        public static void Run()
        {
            var cycle = Object.FindAnyObjectByType<DayNightCycle>(FindObjectsInactive.Include);
            if (cycle == null)
            {
                Debug.LogWarning("Mars Colony: brak DayNightCycle na scenie.");
                return;
            }

            var lights = cycle.GetComponent<NightLights>();
            if (lights == null) lights = cycle.gameObject.AddComponent<NightLights>();
            var so = new SerializedObject(lights);
            so.FindProperty("cycle").objectReferenceValue = cycle;
            SerializedProperty list = so.FindProperty("glows");
            list.arraySize = 0;

            Material windows = ModuleTextures.Window, rocketWindows = ModuleTextures.Load("M_Window");
            Material lamps = ModuleTextures.Light, glass = ModuleTextures.Load("M_GreenhouseGlass");
            Add(list, windows, Color.black, new Color(1f, 0.66f, 0.32f) * 1.15f);
            Add(list, rocketWindows, Emission(rocketWindows), Emission(rocketWindows) * 2.2f);
            Add(list, lamps, Emission(lamps), Emission(lamps) * 1.8f);
            Add(list, glass, Color.black, new Color(0.35f, 0.6f, 0.4f) * 0.45f);

            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(cycle.gameObject.scene);
            EditorSceneManager.SaveScene(cycle.gameObject.scene);
            Debug.Log("Mars Colony: światła nocą gotowe.");
        }

        private static Color Emission(Material material) =>
            material != null && material.IsKeywordEnabled("_EMISSION") ? material.GetColor("_EmissionColor") : Color.black;

        private static void Add(SerializedProperty list, Material material, Color day, Color night)
        {
            if (material == null) return;
            list.arraySize++;
            SerializedProperty item = list.GetArrayElementAtIndex(list.arraySize - 1);
            item.FindPropertyRelative("material").objectReferenceValue = material;
            item.FindPropertyRelative("dayEmission").colorValue = day;
            item.FindPropertyRelative("nightEmission").colorValue = night;
        }
    }
}
