using MarsColony.Building;
using MarsColony.Crew;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Spiekarka regolitu (akt I): wolne, ale stałe źródło materiałów budowlanych przed pierwszą dostawą.
    /// Z marsjańskiego pyłu i dużej ilości prądu robi płyty budowlane; potrzebuje jednej osoby obsługi.
    /// Pojawia się w menu budowy razem z misją „Kuchnia i higiena” – wtedy zapasy z kapsuły zaczynają się kończyć.
    /// Menu: Mars Colony → Dane: spiekarka regolitu. Można uruchomić ponownie.
    /// </summary>
    public static class SintererSetup
    {
        [MenuItem("Mars Colony/Dane: spiekarka regolitu")]
        public static void Run()
        {
            ModuleModels.Sinterer();

            var reveal = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Mission/Missions/04_Kitchen.asset");
            ModuleDefinition sinterer = Act4Setup.Module("Sinterer", so =>
            {
                so.FindProperty("displayName").stringValue = "Spiekarka regolitu";
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem. Topi marsjański pył w piecu i robi z niego płyty budowlane: 0,6 t materiałów/sol. " +
                    "Wolno i drogo w prądzie (14 kWh/sol), ale działa bez dostaw z Ziemi. Obsługa: 1 osoba (inżynier +25%).";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(3, 3);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/Sinterer.prefab");
                so.FindProperty("revealedBy").objectReferenceValue = reveal;
                so.FindProperty("buildHours").floatValue = 12f;
                so.FindProperty("priority").intValue = 50;
                so.FindProperty("maxCount").intValue = 2;
                so.FindProperty("needsSunlight").boolValue = false;
                so.FindProperty("windPowered").boolValue = false;
                so.FindProperty("canBreakDown").boolValue = true;
                so.FindProperty("terrainPreference").enumValueIndex = 0;
                so.FindProperty("maxWorkers").intValue = 1;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Repair;
                so.FindProperty("careHoursPerSol").floatValue = 0f;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (IndustrySetup.Res("Materials"), 3f), (IndustrySetup.Res("SpareParts"), 1f));
                IndustrySetup.SetAmounts(so.FindProperty("production"), (IndustrySetup.Res("Materials"), 0.6f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 14f));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                so.FindProperty("recipes").arraySize = 0;
                so.FindProperty("upgrades").arraySize = 0;
            });

            BuildMenuDataSetup.Set("Sinterer", BuildCategory.Production, ("SolarPanels", 1));
            ColonyCenterSetup.AddToBuildMenu(sinterer);
            BuildMenuIcons.RenderOne(sinterer);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: spiekarka regolitu gotowa (menu budowy → Produkcja, po misji „Kuchnia i higiena”).");
        }
    }
}
