using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Kategorie menu budowy i odblokowywanie budynków (co musi już stać, żeby budynek był dostępny).
    /// Menu: Mars Colony → Dane: kategorie i wymagania budynków. Można uruchomić ponownie.
    /// Liczby i powiązania da się potem zmieniać w Inspektorze (ModuleDefinition → „Menu budowy”).
    ///
    /// Drzewko (od czego zależy):
    ///   Panele → Bateria, Wiatrak, Ekstraktor wody, Lądowisko
    ///   Ekstraktor wody → Generator tlenu, Szklarnia
    ///   Sypialnia → Kuchnia; Sypialnia + Ekstraktor → Prysznice; Sypialnia + Prysznice + Kuchnia → Pokój relaksu
    ///   Sypialnia + Panele → Warsztat; Warsztat poz. 2 → Kopalnia
    ///   Sypialnia + Prysznice → Siłownia; Sypialnia + Kuchnia → Ambulatorium; Prysznice + Ekstraktor → Recykler wody
    ///   Warsztat → Magazyn, Garaż łazików; Panele + Bateria → Stacja meteo
    /// </summary>
    public static class BuildMenuDataSetup
    {
        private const string Folder = "Assets/Data/Modules";

        [MenuItem("Mars Colony/Dane: kategorie i wymagania budynków")]
        public static void Run()
        {
            Set("SolarPanels", BuildCategory.Energy);
            Set("Battery", BuildCategory.Energy, ("SolarPanels", 1));
            Set("WindTurbine", BuildCategory.Energy, ("SolarPanels", 1));

            Set("WaterExtractor", BuildCategory.LifeSupport, ("SolarPanels", 1));
            Set("OxygenGenerator", BuildCategory.LifeSupport, ("WaterExtractor", 1));

            Set("Greenhouse", BuildCategory.Food, ("WaterExtractor", 1));

            Set("Bedroom", BuildCategory.Crew);
            Set("Kitchen", BuildCategory.Crew, ("Bedroom", 1));
            Set("Showers", BuildCategory.Crew, ("Bedroom", 1), ("WaterExtractor", 1));
            Set("RelaxRoom", BuildCategory.Crew, ("Bedroom", 1), ("Showers", 1), ("Kitchen", 1));

            Set("Workshop", BuildCategory.Production, ("Bedroom", 1), ("SolarPanels", 1));
            Set("Mine", BuildCategory.Production, ("Workshop", 2));

            Set("LandingPad", BuildCategory.Logistics, ("SolarPanels", 1));
            Set("Habitat", BuildCategory.Crew);

            // Nowe budynki (NewBuildingsSetup).
            Set("Gym", BuildCategory.Crew, ("Bedroom", 1), ("Showers", 1));
            Set("MedBay", BuildCategory.Crew, ("Bedroom", 1), ("Kitchen", 1));
            Set("WaterRecycler", BuildCategory.LifeSupport, ("Showers", 1), ("WaterExtractor", 1));
            Set("Storage", BuildCategory.Logistics, ("Workshop", 1));
            Set("WeatherStation", BuildCategory.Logistics, ("SolarPanels", 1), ("Battery", 1));
            Set("RoverGarage", BuildCategory.Production, ("Workshop", 1));
            Set("FoodStorage", BuildCategory.Food, ("Kitchen", 1));
            Set("OxygenTank", BuildCategory.LifeSupport, ("WaterExtractor", 1));
            Set("RobotFactory", BuildCategory.Production, ("RoverGarage", 1));
            Set("WaterTower", BuildCategory.LifeSupport, ("WaterExtractor", 1));
            Set("Cinema", BuildCategory.Crew, ("RelaxRoom", 1));        // + 8 mieszkańców
            Set("School", BuildCategory.Crew, ("Bedroom", 1), ("Kitchen", 1)); // + 12 mieszkańców
            Set("FishFarm", BuildCategory.Food, ("Greenhouse", 1), ("WaterExtractor", 1)); // + 6 mieszkańców (minPopulation)
            Set("ResearchCenter", BuildCategory.Production, ("Workshop", 1));

            Rules();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: kategorie i wymagania budynków ustawione.");
        }

        /// <summary>
        /// Zasady rozmieszczenia:
        ///  - budynki mieszkalne (sypialnia, kuchnia, prysznice, pokój relaksu, siłownia, ambulatorium) to segmenty
        ///    bazy wokół rakiety; każdego typu można mieć tylko jeden – poza sypialniami,
        ///  - budynki produkcyjne i magazyny stoją osobno na zewnątrz (połączone kablem/rurą); ludzie chodzą
        ///    do nich do pracy i wracają do bazy na odpoczynek,
        ///  - pokój relaksu 6×6, lądowisko 10×10, szklarnia daje stałe plony (jeden pracownik = 4 osoby + 1/sol).
        /// </summary>
        private static void Rules()
        {
            foreach (string unique in new[] { "Kitchen", "Showers", "RelaxRoom", "Gym", "MedBay" })
                Edit(unique, so => so.FindProperty("maxCount").intValue = 1);
            Edit("Bedroom", so =>
            {
                so.FindProperty("maxCount").intValue = 0;
                // Wieżowiec: 3 osoby na piętro, pięter tyle, ile poziom bazy (do 10).
                so.FindProperty("bedsPerFloor").intValue = 3;
                so.FindProperty("maxFloors").intValue = 10;
                so.FindProperty("quartersCapacity").intValue = 3;
                so.FindProperty("description").stringValue =
                    "Segment bazy – marsjański wieżowiec: 3 osoby na piętro, a pięter jest tyle, ile poziom bazy (do 10). " +
                    "Ulepszasz bazę, nie samą sypialnię. Można budować wiele sypialni.";
            });
            // Pokój relaksu to też budynek socjalny – lepsze morale dla wszystkich.
            Edit("RelaxRoom", so => so.FindProperty("moraleAuraPerSol").floatValue = 1f);

            // Na zewnątrz: (plik, wymagane połączenia – null = według zasobów).
            var outside = new (string module, TransportType[] links)[]
            {
                ("Greenhouse", null),            // kabel + rura (woda)
                ("OxygenGenerator", null),       // kabel + rura (woda, tlen)
                ("WaterRecycler", null),         // kabel + rura
                ("FoodStorage", null),           // kabel (chłodzenie)
                ("Workshop", new[] { TransportType.Cable }),  // rudę dowożą łaziki – bez torów
                ("Storage", new[] { TransportType.Cable })    // magazyn rudy – bez torów
            };
            foreach ((string module, TransportType[] links) in outside)
            {
                Edit(module, so =>
                {
                    so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                    so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                    so.FindProperty("overrideConnections").boolValue = links != null;
                    SerializedProperty list = so.FindProperty("requiredConnections");
                    list.arraySize = links?.Length ?? 0;
                    for (int i = 0; i < list.arraySize; i++) list.GetArrayElementAtIndex(i).enumValueIndex = (int)links[i];
                    string description = so.FindProperty("description").stringValue;
                    so.FindProperty("description").stringValue = description.Replace("Segment bazy. ", "Na zewnątrz. ");
                });
            }

            Edit("RelaxRoom", so => so.FindProperty("footprint").vector2IntValue = new Vector2Int(6, 6));
            Edit("LandingPad", so => so.FindProperty("footprint").vector2IntValue = new Vector2Int(10, 10));
            Edit("Greenhouse", so =>
            {
                // Plony stałe, bez czekania na zbiory (wzrost roślin widać w szklarni – PlantGrowthVisual).
                so.FindProperty("productionDelaySols").floatValue = 0f;
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem (prąd) i rurą (woda). Stałe plony: jeden pracownik wyżywi 4 osoby " +
                    "z małym zapasem (+1/sol), botanik więcej. Obsługa 1–3 osoby.";
                // 22,2/sol przy pełnej obsadzie (3 os.): jeden pracownik = 7,4/sol, a 4 osoby jedzą 6,4/sol → +1/sol.
                SerializedProperty production = so.FindProperty("production");
                for (int i = 0; i < production.arraySize; i++)
                {
                    SerializedProperty item = production.GetArrayElementAtIndex(i);
                    var resource = item.FindPropertyRelative("resource").objectReferenceValue as ResourceDefinition;
                    if (resource != null && resource.name == "Food") item.FindPropertyRelative("amount").floatValue = 22.2f;
                }
            });

            // Woda: przy dłuższej grze (60+ soli, więcej ludzi i budynków) brakowało jej – ekstraktor +15% (25 → 28,75 L/sol).
            Edit("WaterExtractor", so => SetAmount(so.FindProperty("production"), "Water", 28.75f));

            // Warsztat robi z rudy tylko materiały; części zamienne robi centrum badań.
            Edit("Workshop", so =>
            {
                SerializedProperty production = so.FindProperty("production");
                for (int i = production.arraySize - 1; i >= 0; i--)
                {
                    var resource = production.GetArrayElementAtIndex(i).FindPropertyRelative("resource").objectReferenceValue as ResourceDefinition;
                    if (resource != null && resource.name == "SpareParts") production.DeleteArrayElementAtIndex(i);
                }

                SetAmount(production, "Materials", 1f);
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem. Przerabia rudę (dowożą ją łaziki) na materiały budowlane i składa łaziki. " +
                    "Części zamienne robi centrum badań. Obsługa 1–2 osoby (inżynier +25%).";
            });
        }

        /// <summary>Ustawia ilość zasobu (po nazwie pliku) na liście produkcji/zużycia.</summary>
        private static void SetAmount(SerializedProperty list, string resourceName, float amount)
        {
            for (int i = 0; i < list.arraySize; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                var resource = item.FindPropertyRelative("resource").objectReferenceValue as ResourceDefinition;
                if (resource != null && resource.name == resourceName) item.FindPropertyRelative("amount").floatValue = amount;
            }
        }

        private static void Edit(string module, System.Action<SerializedObject> change)
        {
            ModuleDefinition definition = Load(module);
            if (definition == null) return;
            var so = new SerializedObject(definition);
            change(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(definition);
        }

        /// <summary>Ustawia kategorię i wymagania (nazwa pliku modułu, minimalny poziom).</summary>
        public static void Set(string module, BuildCategory category, params (string module, int level)[] requirements)
        {
            ModuleDefinition definition = Load(module);
            if (definition == null)
            {
                Debug.LogWarning($"Brak modułu {module} – pomijam.");
                return;
            }

            var so = new SerializedObject(definition);
            so.FindProperty("category").enumValueIndex = (int)category;
            SerializedProperty list = so.FindProperty("requirements");
            list.arraySize = 0;
            foreach ((string name, int level) in requirements)
            {
                ModuleDefinition required = Load(name);
                if (required == null) continue;
                list.arraySize++;
                SerializedProperty item = list.GetArrayElementAtIndex(list.arraySize - 1);
                item.FindPropertyRelative("module").objectReferenceValue = required;
                item.FindPropertyRelative("minLevel").intValue = level;
            }

            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(definition);
        }

        public static ModuleDefinition Load(string module) =>
            AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{Folder}/{module}.asset");
    }
}
