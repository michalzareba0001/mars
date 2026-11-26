using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Kosmoport (akt III, Docs/Scenariusz.md): duże lądowisko 12×12 dla dużych statków (od 6 osób, np. ARES-4).
    /// Zwykłe dostawy lądują dalej na lądowisku (a bez niego – na kosmoporcie). Potrzebuje prądu (kabel) i rury
    /// (instalacja paliwowa robi paliwo z wody). Później: eksport (akt V). Można mieć jeden.
    /// Menu: Mars Colony → Dane: kosmoport. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// </summary>
    public static class SpaceportSetup
    {
        private const string Path = "Assets/Data/Modules/Spaceport.asset";

        [MenuItem("Mars Colony/Dane: kosmoport")]
        public static void Run()
        {
            ModuleModels.Spaceport();

            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(Path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, Path);
            }

            IndustrySetup.Edit(definition, so =>
            {
                so.FindProperty("displayName").stringValue = "Kosmoport";
                so.FindProperty("description").stringValue =
                    "Duże lądowisko z wieżą kontroli lotów i instalacją paliwową. Tylko tu mogą wylądować duże statki " +
                    "(od 6 osób na pokładzie); zwykłe dostawy też tu bezpiecznie siądą. Podłącz kablem (prąd) i rurą (paliwo z wody). " +
                    "Można mieć jeden.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(12, 12);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("connectorsPerSide").intValue = 1;
                so.FindProperty("colonyCenter").boolValue = false;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Spaceport.prefab");
                so.FindProperty("buildHours").floatValue = 72f;
                so.FindProperty("priority").intValue = 60;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("canBreakDown").boolValue = false;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 20f), (IndustrySetup.Res("SpareParts"), 8f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 6f), (IndustrySetup.Res("Water"), 2f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                so.FindProperty("upgrades").arraySize = 0;
            });

            BuildMenuDataSetup.Set("Spaceport", BuildCategory.Logistics, ("LandingPad", 2), ("ColonyCenter", 1));
            ColonyCenterSetup.AddToBuildMenu(definition);
            BuildMenuIcons.RenderOne(definition);
            LinkDeliveryManager(definition);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: kosmoport gotowy.");
        }

        /// <summary>Menedżer dostaw na scenie musi wiedzieć, który moduł jest kosmoportem.</summary>
        private static void LinkDeliveryManager(ModuleDefinition definition)
        {
            var deliveries = Object.FindAnyObjectByType<MarsColony.Mission.DeliveryManager>();
            if (deliveries == null) return;
            var so = new SerializedObject(deliveries);
            so.FindProperty("spaceportModule").objectReferenceValue = definition;
            so.ApplyModifiedProperties();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(deliveries.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(deliveries.gameObject.scene);
        }
    }
}
