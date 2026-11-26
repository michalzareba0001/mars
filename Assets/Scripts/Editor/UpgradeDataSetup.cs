using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Poziomy budynków (każdy budynek ulepsza się osobno, większość ma 3 poziomy, sypialnia 10, ambulatorium 5):
    /// koszt, praca załogi i efekty.
    /// Więcej poziomów = dopisz kolejny Level w Set(...) – gra i panel budynku obsłużą je same.
    /// Menu: Mars Colony → Utwórz dane: poziomy budynków. Można uruchomić ponownie – nadpisze wartości.
    /// Po zmianie danych warto też odświeżyć wygląd: Mars Colony → Modele → Wygląd poziomów.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class UpgradeDataSetup
    {
        private struct Level
        {
            public float materials, parts, hours, production, storage, activity, breakdown, effect;
            public int beds, vehicles;
            /// <summary>Od tego poziomu budynek musi mieć też rurę do bazy.</summary>
            public bool pipe;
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
            Set("WindTurbine",
                new Level { materials = 1.5f, parts = 1f, hours = 5f, production = 1.35f, breakdown = 0.75f },
                new Level { materials = 2f, parts = 2f, hours = 7f, production = 1.7f, breakdown = 0.5f });
            Set("Battery",
                new Level { materials = 1f, parts = 1f, hours = 4f, storage = 1.5f, breakdown = 0.75f },
                new Level { materials = 1.5f, parts = 2f, hours = 6f, storage = 2f, breakdown = 0.5f });
            foreach (string module in new[] { "WaterExtractor", "OxygenGenerator", "Greenhouse", "Mine", "Workshop", "FishFarm", "WaterRecycler", "ResearchCenter" })
            {
                Set(module, production);
            }

            // Magazyny: miejsce ×1,5 i ×2.
            foreach (string module in new[] { "Storage", "FoodStorage", "OxygenTank", "WaterTower" })
            {
                Set(module,
                    new Level { materials = 1f, parts = 1f, hours = 6f, storage = 1.5f, breakdown = 0.75f },
                    new Level { materials = 2f, parts = 1f, hours = 10f, storage = 2f, breakdown = 0.5f });
            }

            // Sypialnia (wieżowiec): każdy poziom = kolejne piętro (3 osoby), poziomy 2–10; koszt rośnie z wysokością.
            var bedroomLevels = new Level[9];
            for (int level = 2; level <= 10; level++)
            {
                bedroomLevels[level - 2] = new Level
                {
                    materials = 1f + 0.5f * level,
                    parts = Mathf.Floor(0.35f * level),
                    hours = 6f + 2f * level,
                    breakdown = level == 2 ? 0.75f : 0.5f
                };
            }

            Set("Bedroom", bedroomLevels);
            // Habitat: 6 → 8 → 10 łóżek.
            Set("Habitat",
                new Level { materials = 1.5f, hours = 8f, beds = 2, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 1f, hours = 12f, beds = 4, breakdown = 0.5f });

            // Kuchnia, prysznice: czynności szybciej.
            foreach (string module in new[] { "Kitchen", "Showers" })
            {
                Set(module,
                    new Level { materials = 1f, hours = 6f, activity = 1.3f, breakdown = 0.75f },
                    new Level { materials = 2f, parts = 1f, hours = 10f, activity = 1.6f, breakdown = 0.5f });
            }

            // Budynki socjalne: czynności szybciej i więcej morale dla całej kolonii.
            Set("RelaxRoom",
                new Level { materials = 1f, hours = 6f, activity = 1.3f, effect = 1.25f, breakdown = 0.75f },
                new Level { materials = 2f, parts = 1f, hours = 10f, activity = 1.6f, effect = 1.5f, breakdown = 0.5f });
            Set("Gym",
                new Level { materials = 1f, hours = 6f, activity = 1.3f, effect = 1.5f, breakdown = 0.75f },
                new Level { materials = 2f, parts = 1f, hours = 10f, activity = 1.6f, effect = 2f, breakdown = 0.5f });
            Set("Cinema",
                new Level { materials = 1.5f, parts = 1f, hours = 8f, activity = 1.3f, effect = 1.25f, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 2f, hours = 12f, activity = 1.6f, effect = 1.5f, breakdown = 0.5f });
            // Szkoła: morale i szybsze dorastanie dzieci.
            Set("School",
                new Level { materials = 1.5f, parts = 1f, hours = 8f, effect = 1.25f, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 2f, hours = 12f, effect = 1.5f, breakdown = 0.5f });
            // Ambulatorium: +1 łóżko dla chorych na poziom (dane w module: patientBedsPerLevel) i szybsze leczenie.
            Set("MedBay",
                new Level { materials = 1f, parts = 1f, hours = 6f, effect = 1.3f, breakdown = 0.75f },
                new Level { materials = 2f, parts = 2f, hours = 10f, effect = 1.6f, breakdown = 0.5f },
                new Level { materials = 3f, parts = 2f, hours = 14f, effect = 1.8f, breakdown = 0.5f },
                new Level { materials = 4f, parts = 3f, hours = 18f, effect = 2f, breakdown = 0.5f });
            // Stacja meteo: prognoza 3 → 4 → 5 soli wcześniej, burza krótsza o 1 → 1,3 → 1,7 sola.
            Set("WeatherStation",
                new Level { materials = 1f, parts = 1f, hours = 6f, effect = 1.34f, breakdown = 0.75f },
                new Level { materials = 1.5f, parts = 2f, hours = 10f, effect = 1.67f, breakdown = 0.5f });

            // Pojazdy: garaż +1 / +2 łaziki, fabryka +1 / +2 roboty i łaziki transportowe, szybsze składanie.
            Set("RoverGarage",
                new Level { materials = 1.5f, parts = 1f, hours = 8f, vehicles = 1, breakdown = 0.75f },
                new Level { materials = 2.5f, parts = 2f, hours = 12f, vehicles = 2, breakdown = 0.5f });
            Set("RobotFactory",
                new Level { materials = 2f, parts = 2f, hours = 10f, vehicles = 1, production = 1.3f, breakdown = 0.75f },
                new Level { materials = 3f, parts = 3f, hours = 14f, vehicles = 2, production = 1.6f, breakdown = 0.5f });

            // Rakieta: lepszy recykling tlenu i wody (segmenty bazy ulepsza się każdy osobno).
            Set("Rocket",
                new Level { materials = 2f, parts = 1f, hours = 10f, production = 1.3f, breakdown = 0.75f },
                new Level { materials = 3f, parts = 2f, hours = 14f, production = 1.6f, breakdown = 0.5f });

            // Cmentarz: +12 miejsc na poziom (kolumbarium, pawilon pamięci) – liczba miejsc w Cemetery.GravesPerLevel.
            Set("Cemetery",
                new Level { materials = 1.5f, hours = 8f },
                new Level { materials = 2.5f, parts = 1f, hours = 12f });

            // Lądowisko: szanse na złe lądowanie są w DeliverySettings (tabela według poziomu).
            // Od poziomu 2 potrzebna też rura do bazy (instalacja paliwowa) – prąd (kabel) potrzebny od początku.
            Set("LandingPad",
                new Level { materials = 12f, parts = 4f, hours = 20f, pipe = true },
                new Level { materials = 16f, parts = 6f, hours = 28f, pipe = true });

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
                item.FindPropertyRelative("effectMultiplier").floatValue = l.effect;
                item.FindPropertyRelative("extraVehicles").intValue = l.vehicles;
                item.FindPropertyRelative("needsPipe").boolValue = l.pipe;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(module);
        }
    }
}
