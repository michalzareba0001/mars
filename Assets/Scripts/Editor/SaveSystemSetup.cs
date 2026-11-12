using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Events;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using MarsColony.Vehicles;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Zapis gry w edytorze:
    ///  - rejestr definicji (Assets/Data/SaveRegistry.asset) uzupełnia się sam przy starcie edytora i przed buildem,
    ///    więc nowy moduł czy zasób od razu da się zapisać;
    ///  - „Mars Colony/Zapis gry: ustaw scenę” tworzy na scenie SaveManager i menu gry (UIDocument nad HUD-em)
    ///    i podpina wszystkie odwołania.
    /// </summary>
    [InitializeOnLoad]
    public class SaveSystemSetup : IPreprocessBuildWithReport
    {
        private const string RegistryPath = "Assets/Data/SaveRegistry.asset";
        private const string MenusUxmlPath = "Assets/UI/GameMenus.uxml";
        private const string PanelSettingsPath = "Assets/UI/GamePanelSettings.asset";

        static SaveSystemSetup()
        {
            // Po kompilacji / starcie edytora – gdy baza assetów jest już gotowa.
            EditorApplication.delayCall += () => RefreshRegistry(false);
        }

        public int callbackOrder => 0;

        public void OnPreprocessBuild(BuildReport report) => RefreshRegistry(true);

        [MenuItem("Mars Colony/Zapis gry: odśwież rejestr")]
        public static void RefreshRegistryMenu() => RefreshRegistry(true);

        /// <summary>Uzupełnia rejestr wszystkimi definicjami z projektu. create = utwórz plik, gdy go nie ma.</summary>
        public static SaveRegistry RefreshRegistry(bool create)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
            var registry = AssetDatabase.LoadAssetAtPath<SaveRegistry>(RegistryPath);
            if (registry == null)
            {
                if (!create) return null;
                registry = ScriptableObject.CreateInstance<SaveRegistry>();
                AssetDatabase.CreateAsset(registry, RegistryPath);
            }

            bool changed = registry.SetContents(FindAll<ModuleDefinition>(), FindAll<ResourceDefinition>(), FindAll<LinkDefinition>(),
                FindAll<SpecializationDefinition>(), FindAll<CapsuleDefinition>());
            if (changed)
            {
                EditorUtility.SetDirty(registry);
                AssetDatabase.SaveAssets();
                Debug.Log("Rejestr zapisu gry zaktualizowany.");
            }

            return registry;
        }

        private static List<T> FindAll<T>() where T : Object
        {
            var result = new List<T>();
            foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/Data" }))
            {
                var asset = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid));
                if (asset != null) result.Add(asset);
            }

            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        [MenuItem("Mars Colony/Zapis gry: ustaw scenę")]
        public static void SetupScene()
        {
            SaveRegistry registry = RefreshRegistry(true);

            // SaveManager
            var saves = Object.FindAnyObjectByType<SaveManager>(FindObjectsInactive.Include);
            if (saves == null) saves = new GameObject("SaveManager").AddComponent<SaveManager>();
            var so = new SerializedObject(saves);
            Set(so, "registry", registry);
            Set(so, "clock", Find<SolClock>());
            Set(so, "resources", Find<ResourceManager>());
            Set(so, "modules", Find<ModuleSimulation>());
            Set(so, "grid", Find<BuildGrid>());
            Set(so, "placer", Find<BuildingPlacer>());
            Set(so, "networks", Find<NetworkManager>());
            Set(so, "crew", Find<CrewManager>());
            Set(so, "rocket", Find<Rocket>());
            Set(so, "landing", Find<LandingSequence>());
            Set(so, "mission", Find<MissionController>());
            Set(so, "deliveries", Find<DeliveryManager>());
            Set(so, "events", Find<EventManager>());
            Set(so, "robots", Find<RobotManager>());
            Set(so, "rovers", Find<RoverManager>());
            Set(so, "transports", Find<TransportManager>());
            Set(so, "cameraController", Find<IsometricCameraController>());
            so.ApplyModifiedPropertiesWithoutUndo();

            // Menu gry: osobny UIDocument nad HUD-em (wyższy Sort Order).
            var hud = Find<GameHud>();
            var menus = Object.FindAnyObjectByType<GameMenus>(FindObjectsInactive.Include);
            if (menus == null)
            {
                var go = new GameObject("GameMenus");
                go.AddComponent<UIDocument>();
                menus = go.AddComponent<GameMenus>();
            }

            var document = menus.GetComponent<UIDocument>();
            document.panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            document.visualTreeAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(MenusUxmlPath);
            document.sortingOrder = 10;
            EditorUtility.SetDirty(document);

            so = new SerializedObject(menus);
            Set(so, "saves", saves);
            Set(so, "clock", Find<SolClock>());
            Set(so, "landing", Find<LandingSequence>());
            Set(so, "cameraController", Find<IsometricCameraController>());
            Set(so, "hud", hud != null ? hud.GetComponent<UIDocument>() : null);
            so.ApplyModifiedPropertiesWithoutUndo();

            if (hud != null)
            {
                so = new SerializedObject(hud);
                Set(so, "menus", menus);
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(saves.gameObject.scene);
            EditorSceneManager.SaveScene(saves.gameObject.scene);
            Debug.Log("Zapis gry: SaveManager i menu gry ustawione na scenie.");
        }

        private static T Find<T>() where T : Object => Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);

        private static void Set(SerializedObject so, string property, Object value)
        {
            SerializedProperty p = so.FindProperty(property);
            if (p == null)
            {
                Debug.LogWarning($"{so.targetObject.GetType().Name}: brak pola {property}.");
                return;
            }

            if (value == null) Debug.LogWarning($"{so.targetObject.GetType().Name}.{property}: nie znaleziono obiektu na scenie.");
            p.objectReferenceValue = value;
        }
    }
}
