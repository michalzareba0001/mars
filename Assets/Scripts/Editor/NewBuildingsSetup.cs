using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Nowe budynki: siłownia, ambulatorium, magazyn, recykler wody, stacja meteo, garaż łazików.
    /// Tworzy (albo aktualizuje) definicje modułów w Assets/Data/Modules, czynność „trening”,
    /// bonus lekarza do pracy medycznej i dopisuje budynki do menu budowy (GameHud na scenie).
    /// Modele: Mars Colony → Modele → Wszystkie moduły (uruchamiane tu najpierw).
    /// Menu: Mars Colony → Dane: nowe budynki. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// </summary>
    public static class NewBuildingsSetup
    {
        private const string Folder = "Assets/Data/Modules";

        private static ResourceDefinition Materials => Res("Materials");
        private static ResourceDefinition Parts => Res("SpareParts");
        private static ResourceDefinition Energy => Res("Energy");
        private static ResourceDefinition Water => Res("Water");
        private static ResourceDefinition Ore => Res("Ore");

        [MenuItem("Mars Colony/Dane: nowe budynki")]
        public static void Run()
        {
            ModuleModels.RunAll();

            ActivityDefinition training = Training();
            ActivityDefinition movie = Activity("Movie", "ogląda film", NeedType.Fun, 60f, 1.2f, 0f);

            Module("Gym", "Siłownia", "Segment bazy. Trening: rozrywka, morale i zdrowie (na Marsie mięśnie szybko słabną).",
                new Vector2Int(4, 4), ModulePlacement.Docked, 12f,
                cost: new[] { (Materials, 2f) }, consumption: new[] { (Energy, 3f) },
                configure: so =>
                {
                    SerializedProperty list = so.FindProperty("activities");
                    list.arraySize = 1;
                    SerializedProperty offer = list.GetArrayElementAtIndex(0);
                    so.FindProperty("moraleAuraPerSol").floatValue = 0.5f;
                    offer.FindPropertyRelative("activity").objectReferenceValue = training;
                    offer.FindPropertyRelative("quality").floatValue = 1f;
                    offer.FindPropertyRelative("label").stringValue = "";
                });

            Module("MedBay", "Ambulatorium", "Segment bazy. Łóżka dla chorych i rannych: 1 na start i +1 z każdym poziomem ambulatorium (do 5). " +
                                             "W łóżku pacjent ma opiekę i nie słabnie. Obsługa 1–2 osoby (lekarz +40%) – leczenie dużo szybsze, " +
                                             "a cała załoga szybciej wraca do zdrowia.",
                new Vector2Int(4, 4), ModulePlacement.Docked, 14f,
                cost: new[] { (Materials, 2.5f), (Parts, 1f) }, consumption: new[] { (Energy, 4f) },
                configure: so =>
                {
                    so.FindProperty("maxWorkers").intValue = 2;
                    so.FindProperty("minWorkers").intValue = 1;
                    so.FindProperty("patientBeds").intValue = 1;
                    so.FindProperty("patientBedsPerLevel").intValue = 1;
                    so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Medical;
                    so.FindProperty("healingBonus").floatValue = 1.5f;
                });

            Module("Storage", "Magazyn rudy", "Segment bazy. Miejsce na rudę z łazików i kopalni (+12 t).",
                new Vector2Int(4, 4), ModulePlacement.Docked, 10f,
                cost: new[] { (Materials, 1.5f) }, consumption: new[] { (Energy, 1f) }, storage: new[] { (Ore, 12f) });

            Module("WaterRecycler", "Recykler wody", "Segment bazy. Odzyskuje wodę z pryszniców i kuchni – mniej pracy dla ekstraktora.",
                new Vector2Int(3, 3), ModulePlacement.Docked, 10f,
                cost: new[] { (Materials, 1.5f), (Parts, 1f) }, consumption: new[] { (Energy, 5f) }, production: new[] { (Water, 3f) });

            Module("WeatherStation", "Stacja meteo", WeatherStationDescription,
                new Vector2Int(2, 2), ModulePlacement.Freestanding, 6f,
                cost: new[] { (Materials, 0.8f), (Parts, 1f) }, consumption: new[] { (Energy, 1f) },
                configure: so =>
                {
                    so.FindProperty("stormWarningBonusSols").floatValue = 3f;
                    so.FindProperty("stormShortenSols").floatValue = 1f;
                    so.FindProperty("maxHeightDifference").floatValue = 0.6f;
                    WeatherStationAlarm(so);
                });

            Module("RoverGarage", "Garaż łazików", "Na zewnątrz. Pierwszy łazik w cenie – składa się sam po zbudowaniu garażu. " +
                                                  "Kolejne: kliknij garaż → „Zbuduj łazik” (bez obsługi). +2 do limitu łazików. " +
                                                  "Potrzebuje prądu: kabel albo postaw garaż przy podłączonym budynku (np. warsztacie).",
                new Vector2Int(3, 3), ModulePlacement.Freestanding, 10f,
                cost: new[] { (Materials, 2f) }, consumption: new[] { (Energy, 2f) },
                configure: so =>
                {
                    so.FindProperty("roverCapacity").intValue = 2;
                    so.FindProperty("buildsRovers").boolValue = true;
                    so.FindProperty("firstRoverFree").boolValue = true;
                    so.FindProperty("maxHeightDifference").floatValue = 0.4f;
                });

            Module("FoodStorage", "Magazyn jedzenia", "Segment bazy. Chłodzona spiżarnia: +400 kg jedzenia (rakieta mieści tylko 300 kg).",
                new Vector2Int(4, 4), ModulePlacement.Docked, 10f,
                cost: new[] { (Materials, 1.5f) }, consumption: new[] { (Energy, 2f) }, storage: new[] { (Res("Food"), 400f) });

            Module("OxygenTank", "Zbiornik tlenu", "Na zewnątrz – podłącz rurą do bazy. Wielka kula ciekłego tlenu na nogach (4×4 pola): " +
                                                  "+400 kg tlenu (rakieta mieści 120 kg).",
                new Vector2Int(4, 4), ModulePlacement.Freestanding, 10f,
                cost: new[] { (Materials, 1.8f), (Parts, 1f) }, storage: new[] { (Res("Oxygen"), 400f) },
                configure: so => so.FindProperty("maxHeightDifference").floatValue = 0.5f);

            Module("RobotFactory", "Fabryka robotów", "Na zewnątrz. Składa roboty (budują i naprawiają, także w burzy; do 4) " +
                                                     "i łaziki transportowe (podwożą ludzi i roboty na dalekie budowy; do 2). " +
                                                     "Obsługa 1–2 osoby (inżynier +25%). Potrzebuje kabla.",
                new Vector2Int(4, 4), ModulePlacement.Freestanding, 16f,
                cost: new[] { (Materials, 3f), (Parts, 3f) }, consumption: new[] { (Energy, 6.6f) },
                configure: so =>
                {
                    so.FindProperty("maxWorkers").intValue = 2;
                    so.FindProperty("minWorkers").intValue = 1;
                    so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Repair;
                    so.FindProperty("buildsRobots").boolValue = true;
                    so.FindProperty("robotCapacity").intValue = 4;
                    so.FindProperty("transportCapacity").intValue = 2;
                    so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                });

            Module("FishFarm", "Hodowla ryb", "Na zewnątrz – kabel i rura. Baseny z rybami: sporo jedzenia (6,9/sol na pracownika), " +
                                              "ale zużywa dużo wody (40/sol – potrzebne ok. 2 ekstraktory). Dla bazy od 6 mieszkańców.",
                new Vector2Int(6, 6), ModulePlacement.Freestanding, 18f,
                cost: new[] { (Materials, 4f), (Parts, 2f) },
                consumption: new[] { (Water, 40f), (Energy, 15f) }, production: new[] { (Res("Food"), 13.8f) }, // 12 + 15%
                configure: so =>
                {
                    so.FindProperty("maxWorkers").intValue = 2;
                    so.FindProperty("minWorkers").intValue = 1;
                    so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Tend;
                    so.FindProperty("minPopulation").intValue = 6;
                    so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                });

            Module("WaterTower", "Wieża ciśnień", "Na zewnątrz – podłącz rurą. Wysoka wieża z dużym zbiornikiem (4×4 pola): " +
                                                  "magazyn wody +800 L (rakieta mieści 500 L).",
                new Vector2Int(4, 4), ModulePlacement.Freestanding, 8f,
                cost: new[] { (Materials, 1.5f) }, storage: new[] { (Water, 800f) },
                configure: so => so.FindProperty("maxHeightDifference").floatValue = 0.5f);

            Module("Cinema", "Kino", "Segment bazy. Seanse filmowe: rozrywka, a całe miasteczko ma lepsze morale (+2/sol dla wszystkich). " +
                                     "Od 8 mieszkańców.",
                new Vector2Int(4, 4), ModulePlacement.Docked, 14f,
                cost: new[] { (Materials, 3f), (Parts, 1f) }, consumption: new[] { (Energy, 4f) },
                configure: so =>
                {
                    so.FindProperty("moraleAuraPerSol").floatValue = 2f;
                    so.FindProperty("minPopulation").intValue = 8;
                    so.FindProperty("maxCount").intValue = 1;
                    SerializedProperty list = so.FindProperty("activities");
                    list.arraySize = 1;
                    SerializedProperty offer = list.GetArrayElementAtIndex(0);
                    offer.FindPropertyRelative("activity").objectReferenceValue = movie;
                    offer.FindPropertyRelative("quality").floatValue = 1f;
                    offer.FindPropertyRelative("label").stringValue = "";
                });

            Module("School", "Szkoła", "Segment bazy. Lepsze morale dla wszystkich (+1,5/sol), a dzieci dorastają o 50% szybciej. " +
                                       "W szkole wybierasz dzieciom zawód (bez wyboru – losowy). Dostępna od narodzin pierwszego dziecka.",
                new Vector2Int(4, 4), ModulePlacement.Docked, 16f,
                cost: new[] { (Materials, 3f), (Parts, 1f) }, consumption: new[] { (Energy, 3f) },
                configure: so =>
                {
                    so.FindProperty("moraleAuraPerSol").floatValue = 1.5f;
                    so.FindProperty("childGrowthBonus").floatValue = 0.5f;
                    so.FindProperty("minPopulation").intValue = 0;
                    so.FindProperty("requiresChild").boolValue = true;
                    so.FindProperty("maxCount").intValue = 1;
                });

            // Laboratorium (plik ResearchCenter): jedyne źródło części zamiennych (warsztat robi z rudy tylko materiały).
            // Badania naukowe prowadzi osobny budynek – centrum badań naukowych (ResearchSetup).
            Module("ResearchCenter", "Laboratorium", "Na zewnątrz – podłącz kablem. Laboratoria i drukarki 3D: z materiałów robią " +
                                                      "części zamienne (naprawy, ulepszenia, nowe budynki). Obsługa 1–2 osoby (inżynier +25%).",
                new Vector2Int(4, 4), ModulePlacement.Freestanding, 16f,
                cost: new[] { (Materials, 3f) },
                consumption: new[] { (Materials, 0.3f), (Energy, 8.8f) }, production: new[] { (Parts, 2f) },
                configure: so =>
                {
                    so.FindProperty("maxWorkers").intValue = 2;
                    so.FindProperty("minWorkers").intValue = 1;
                    so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Repair;
                    so.FindProperty("canBreakDown").boolValue = true;
                    so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                });

            // Wiatrak: dzień i noc połowa mocy panelu (9 zamiast średnio 18 kWh/sol), w burzy ×1,5 – gdy panele stoją.
            Module("WindTurbine", "Wiatrak", "Na zewnątrz – podłącz kablem. Prąd w dzień i w nocy, ale o połowę mniej niż panel " +
                                             "(9 kWh/sol). W burzy piaskowej mocniej wieje: ×1,5 (13,5 kWh/sol), gdy panele nie dają prądu. " +
                                             "Najlepiej na wzniesieniach. Droższy od panelu.",
                new Vector2Int(2, 2), ModulePlacement.Freestanding, 8f,
                cost: new[] { (Materials, 2f), (Parts, 1f) }, production: new[] { (Energy, 9f) },
                configure: so =>
                {
                    so.FindProperty("windPowered").boolValue = true;
                    so.FindProperty("stormPowerBoost").floatValue = 1.5f;
                    so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.HighGround;
                    so.FindProperty("canBreakDown").boolValue = true;
                    so.FindProperty("maxHeightDifference").floatValue = 0.6f;
                });

            // Cmentarz: zmarłych trzeba pochować – niepochowane ciało obniża morale całej załogi.
            Module("Cemetery", "Cmentarz", "Na zewnątrz, bez prądu. Załoga przenosi tu ciała zmarłych i je chowa: 12 grobów, " +
                                           "poziom 2 – kolumbarium (+12 nisz), poziom 3 – pawilon pamięci (+12 nisz). " +
                                           "Niepochowane ciało obniża morale wszystkich, pogrzeb przynosi ulgę. Pomnik upamiętnia ofiary katastrof.",
                new Vector2Int(6, 6), ModulePlacement.Freestanding, 8f,
                cost: new[] { (Materials, 0.6f) },
                configure: so => so.FindProperty("maxHeightDifference").floatValue = 0.6f);

            Capacities();
            DoctorBonus();
            MedicalData();
            BuildMenuDataSetup.Run();
            AddToBuildMenu("Gym", "MedBay", "Storage", "WaterRecycler", "WeatherStation", "RoverGarage", "FoodStorage", "OxygenTank", "RobotFactory", "FishFarm", "WaterTower", "Cinema", "School", "ResearchCenter", "WindTurbine", "Cemetery");
            // Nowe budynki dostają poziomy ulepszeń i ich wygląd (definicje powstały dopiero teraz).
            UpgradeDataSetup.Run();
            LevelVisualsSetup.Run();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: nowe budynki gotowe.");
        }

        private const string WeatherStationDescription =
            "Na zewnątrz – podłącz kablem. Alarm ok. 3 h przed burzą piaskową (na wzniesieniu do 4 h, w dolinie krócej), " +
            "żeby załoga zdążyła się schować – bez stacji front widać dopiero w ostatniej chwili. Prognoza burzy o 3 sole " +
            "wcześniej i burza krótsza o 1 sol.";

        /// <summary>Stacja meteo: alarm przed burzą (3 h), najlepiej na wzniesieniu.</summary>
        private static void WeatherStationAlarm(SerializedObject so)
        {
            so.FindProperty("description").stringValue = WeatherStationDescription;
            so.FindProperty("stormAlarmHours").floatValue = 3f;
            so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.HighGround;
            so.FindProperty("minTerrainEfficiency").floatValue = 0f;
        }

        /// <summary>Tylko ustawienia alarmu stacji meteo (bez tworzenia innych budynków).</summary>
        public static void ConfigureWeatherStation()
        {
            ModuleDefinition station = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{Folder}/WeatherStation.asset");
            if (station == null) return;
            var so = new SerializedObject(station);
            WeatherStationAlarm(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(station);
        }

        // ---------- Pomocnicze ----------

        private static void Module(string file, string displayName, string description, Vector2Int footprint,
            ModulePlacement placement, float buildHours, (ResourceDefinition, float)[] cost,
            (ResourceDefinition, float)[] consumption = null, (ResourceDefinition, float)[] production = null,
            (ResourceDefinition, float)[] storage = null, System.Action<SerializedObject> configure = null)
        {
            string path = $"{Folder}/{file}.asset";
            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            var so = new SerializedObject(definition);
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("description").stringValue = description;
            so.FindProperty("footprint").vector2IntValue = footprint;
            so.FindProperty("placement").enumValueIndex = (int)placement;
            so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Prefabs/Modules/{file}.prefab");
            so.FindProperty("buildHours").floatValue = buildHours;
            so.FindProperty("priority").intValue = 45;
            SetAmounts(so.FindProperty("cost"), cost);
            SetAmounts(so.FindProperty("consumption"), consumption);
            SetAmounts(so.FindProperty("production"), production);
            SetAmounts(so.FindProperty("storage"), storage);
            configure?.Invoke(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(definition);
        }

        private static void SetAmounts(SerializedProperty list, (ResourceDefinition resource, float amount)[] items)
        {
            items ??= new (ResourceDefinition, float)[0];
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("resource").objectReferenceValue = items[i].resource;
                item.FindPropertyRelative("amount").floatValue = items[i].amount;
            }
        }

        /// <summary>Czynność „trenuje”: zaspokaja rozrywkę, podnosi morale i trochę leczy.</summary>
        private static ActivityDefinition Training()
        {
            const string path = "Assets/Data/Crew/Activities/Training.asset";
            var activity = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(path);
            if (activity == null)
            {
                activity = ScriptableObject.CreateInstance<ActivityDefinition>();
                AssetDatabase.CreateAsset(activity, path);
            }

            var so = new SerializedObject(activity);
            so.FindProperty("displayName").stringValue = "trenuje";
            so.FindProperty("need").enumValueIndex = (int)NeedType.Fun;
            so.FindProperty("restorePerHour").floatValue = 45f;
            so.FindProperty("moralePerHour").floatValue = 0.6f;
            so.FindProperty("healthPerHour").floatValue = 1.5f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(activity);
            return activity;
        }

        /// <summary>
        /// Jedzenie i tlen mają ograniczone miejsce (spiżarnia i zbiorniki rakiety); nadmiar przepada.
        /// Tlen płynie rurami – zbiornik tlenu na zewnątrz trzeba podłączyć rurą do bazy.
        /// </summary>
        private static void Capacities()
        {
            SetResource("Food", so =>
            {
                so.FindProperty("hasCapacity").boolValue = true;
                so.FindProperty("baseCapacity").floatValue = 300f;
            });
            SetResource("Water", so =>
            {
                so.FindProperty("hasCapacity").boolValue = true;
                so.FindProperty("baseCapacity").floatValue = 500f;
            });
            SetResource("Oxygen", so =>
            {
                so.FindProperty("hasCapacity").boolValue = true;
                so.FindProperty("baseCapacity").floatValue = 120f;
                so.FindProperty("transport").enumValueIndex = (int)TransportType.Pipe;
            });

            var pipe = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/Networks/Pipe.asset");
            if (pipe != null)
            {
                var so = new SerializedObject(pipe);
                so.FindProperty("description").stringValue = "Woda i tlen: ekstraktor wody, zbiornik tlenu ↔ baza.";
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(pipe);
            }
        }

        private static void SetResource(string name, System.Action<SerializedObject> change)
        {
            ResourceDefinition resource = Res(name);
            if (resource == null) return;
            var so = new SerializedObject(resource);
            change(so);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(resource);
        }

        /// <summary>Czynność w segmencie (tworzy albo aktualizuje Assets/Data/Crew/Activities/&lt;plik&gt;.asset).</summary>
        private static ActivityDefinition Activity(string file, string label, NeedType need, float restore, float morale, float health)
        {
            string path = $"Assets/Data/Crew/Activities/{file}.asset";
            var activity = AssetDatabase.LoadAssetAtPath<ActivityDefinition>(path);
            if (activity == null)
            {
                activity = ScriptableObject.CreateInstance<ActivityDefinition>();
                AssetDatabase.CreateAsset(activity, path);
            }

            var so = new SerializedObject(activity);
            so.FindProperty("displayName").stringValue = label;
            so.FindProperty("need").enumValueIndex = (int)need;
            so.FindProperty("restorePerHour").floatValue = restore;
            so.FindProperty("moralePerHour").floatValue = morale;
            so.FindProperty("healthPerHour").floatValue = health;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(activity);
            return activity;
        }

        /// <summary>Lekarz pracuje w ambulatorium o 40% wydajniej.</summary>
        /// <summary>Ustawienia chorób, leczenia i pochówku (Assets/Data/Crew/MedicalSettings) podpięte do załogi.</summary>
        private static void MedicalData()
        {
            const string path = "Assets/Data/Crew/MedicalSettings.asset";
            var settings = AssetDatabase.LoadAssetAtPath<MedicalSettings>(path);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<MedicalSettings>();
                AssetDatabase.CreateAsset(settings, path);
            }

            var crew = Object.FindAnyObjectByType<CrewManager>(FindObjectsInactive.Include);
            if (crew == null) return;
            var so = new SerializedObject(crew);
            so.FindProperty("medical").objectReferenceValue = settings;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(crew.gameObject.scene);
        }

        private static void DoctorBonus()
        {
            var doctor = AssetDatabase.LoadAssetAtPath<SpecializationDefinition>("Assets/Data/Crew/Doctor.asset");
            if (doctor == null) return;
            var so = new SerializedObject(doctor);
            SerializedProperty bonuses = so.FindProperty("bonuses");
            for (int i = 0; i < bonuses.arraySize; i++)
            {
                if (bonuses.GetArrayElementAtIndex(i).FindPropertyRelative("task").enumValueIndex == (int)TaskType.Medical) return;
            }

            bonuses.arraySize++;
            SerializedProperty bonus = bonuses.GetArrayElementAtIndex(bonuses.arraySize - 1);
            bonus.FindPropertyRelative("task").enumValueIndex = (int)TaskType.Medical;
            bonus.FindPropertyRelative("multiplier").floatValue = 1.4f;
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(doctor);
        }

        /// <summary>Dopisuje moduły do listy w menu budowy (GameHud na otwartej scenie), jeśli ich tam nie ma.</summary>
        private static void AddToBuildMenu(params string[] files)
        {
            var hud = Object.FindAnyObjectByType<GameHud>();
            if (hud == null) return;
            var so = new SerializedObject(hud);
            SerializedProperty list = so.FindProperty("buildableModules");
            foreach (string file in files)
            {
                ModuleDefinition definition = BuildMenuDataSetup.Load(file);
                if (definition == null) continue;
                bool present = false;
                for (int i = 0; i < list.arraySize; i++)
                {
                    if (list.GetArrayElementAtIndex(i).objectReferenceValue == definition) present = true;
                }

                if (present) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = definition;
            }

            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(hud.gameObject.scene);
            EditorSceneManager.SaveScene(hud.gameObject.scene);
        }

        private static ResourceDefinition Res(string name) =>
            AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"Assets/Data/ResourceTypes/{name}.asset");
    }
}
