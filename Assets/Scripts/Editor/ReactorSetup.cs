using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Reaktor (akt VI, opcjonalny budynek z Docs/Scenariusz.md): stały prąd w dzień i w nocy, niezależny od burz
    /// piaskowych i zapylenia. Drogi, wymaga centrum badań naukowych poz. 2 i wody do chłodzenia (rura).
    /// Menu: Mars Colony → Dane: reaktor. Można uruchomić ponownie (uruchamia go też skrypt aktu VI).
    /// </summary>
    public static class ReactorSetup
    {
        [MenuItem("Mars Colony/Dane: reaktor")]
        public static void Run()
        {
            ModuleModels.Reactor();

            ModuleDefinition reactor = Act4Setup.Module("Reactor", so =>
            {
                so.FindProperty("displayName").stringValue = "Reaktor";
                so.FindProperty("description").stringValue =
                    "Mały reaktor jądrowy: 60 kWh/sol w dzień i w nocy, bez względu na burze i kurz. " +
                    "Chłodzi go woda (2 L/sol) – podłącz kablem i rurą. Drogi; przy awarii stoi do naprawy.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Reactor.prefab");
                so.FindProperty("buildHours").floatValue = 40f;
                so.FindProperty("priority").intValue = 45;
                so.FindProperty("maxCount").intValue = 2;
                so.FindProperty("needsSunlight").boolValue = false;
                so.FindProperty("windPowered").boolValue = false;
                so.FindProperty("canBreakDown").boolValue = true;
                so.FindProperty("terrainPreference").enumValueIndex = 0;
                so.FindProperty("maxWorkers").intValue = 0;
                so.FindProperty("careHoursPerSol").floatValue = 0f;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 30f), (IndustrySetup.Res("SpareParts"), 12f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (IndustrySetup.Res("Energy"), 60f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Water"), 2f));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                so.FindProperty("upgrades").arraySize = 0;
            });

            BuildMenuDataSetup.Set("Reactor", BuildCategory.Energy, ("ScienceCenter", 2));
            ColonyCenterSetup.AddToBuildMenu(reactor);
            BuildMenuIcons.RenderOne(reactor);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: reaktor gotowy (menu budowy → Energia).");
        }
    }
}
