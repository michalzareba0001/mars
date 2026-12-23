using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Dane rozgrywki: zapasy na pierwsze 45 soli (kapsuły), misje samouczka i ustawienia dostaw.
    /// Menu: Mars Colony → Utwórz dane: misje i zapasy. Można uruchomić ponownie – nadpisze wartości.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class MissionDataSetup
    {
        private const string MissionFolder = "Assets/Data/Mission/Missions";

        [MenuItem("Mars Colony/Utwórz dane: misje i zapasy")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(MissionFolder)) AssetDatabase.CreateFolder("Assets/Data/Mission", "Missions");

            var oxygen = Res("Oxygen");
            var water = Res("Water");
            var food = Res("Food");
            var materials = Res("Materials");
            var parts = Res("SpareParts");

            // ---------- Zapasy na pierwsze 45 soli ----------
            // 4 osoby zużywają na sol: 3,4 kg tlenu, 16 L wody, 6,4 kg jedzenia; rakieta z prądem odzyskuje
            // 1,5 kg tlenu i 6 L wody → netto 1,9 kg tlenu i 10 L wody na sol (80 kg tlenu ≈ 42 sole).
            // Bez prądu tlen kończy się po ok. 23 solach.
            // Druga misja (sol 30) miała przywieźć resztę, ale się rozbija – trzeba szybko produkować samemu.
            SetCargo("CapsuleA", (oxygen, 80f), (water, 450f), (food, 290f));

            // ---------- Pierwsza misja: 4 osoby (dwóch inżynierów, botanik, lekarz) ----------
            SetStartingCrew();
            // Kapsuła B (budowa): materiały i części na pierwsze budynki (+10 t i +10 części po testach – start był za ciasny).
            SetCargo("CapsuleB", (materials, 24f), (parts, 10f));

            // Puste kapsuły można rozebrać na materiały.
            foreach (string capsule in new[] { "CapsuleA", "CapsuleB" })
            {
                var capsuleAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Landing/{capsule}.asset");
                Set(capsuleAsset, so =>
                {
                    SetAmounts(so.FindProperty("salvageYield"), (materials, 2f));
                    so.FindProperty("salvageHours").floatValue = 8f;
                });
            }

            // Druga misja przylatuje po miesiącu.
            var colony = AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/Data/ColonySettings.asset");
            Set(colony, so => so.FindProperty("deliverySol").intValue = 30);

            // ---------- Dostawy ----------
            var delivery = LoadOrCreate<DeliverySettings>("Assets/Data/Mission/DeliverySettings.asset");
            Set(delivery, so =>
            {
                so.FindProperty("intervalSols").intValue = 90;
                so.FindProperty("catastropheMinDeaths").intValue = 1;
                so.FindProperty("catastropheMinSurvivors").intValue = 1;
                SetAmounts(so.FindProperty("cargo"), (food, 700f), (water, 300f), (oxygen, 120f), (materials, 15f), (parts, 8f));
                so.FindProperty("cargoPackages").intValue = 10;
                so.FindProperty("containerLook").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<CapsuleDefinition>("Assets/Data/Landing/CapsuleB.asset");
                so.FindProperty("newcomersFromDelivery").intValue = 1;
                so.FindProperty("delaysFromDelivery").intValue = 2;
                SetAmounts(so.FindProperty("wreckYield"), (materials, 25f), (parts, 8f));
                so.FindProperty("wreckSalvageHours").floatValue = 60f;
                so.FindProperty("newcomersPerDelivery").intValue = 3;
                // Scenariusz: ARES-2 – 3 osoby, ARES-3 – 3, ARES-4 – sześcioro (wymaga kosmoportu, krok 3d).
                SerializedProperty byDelivery = so.FindProperty("newcomersByDelivery");
                int[] counts = { 3, 3, 6, 8 }; // ARES-5 – ośmioro (akt V)
                byDelivery.arraySize = counts.Length;
                for (int i = 0; i < counts.Length; i++) byDelivery.GetArrayElementAtIndex(i).intValue = counts[i];
                SetNewcomers(so.FindProperty("newcomers"),
                    ("Tomasz Nowak", "Engineer"), ("Aiko Tanaka", "Botanist"), ("Jan Wiśniewski", "Doctor"),
                    ("Sara Okafor", "Engineer"), ("Piotr Lewandowski", "Botanist"), ("Maria Silva", "Doctor"),
                    ("Igor Kamiński", "Engineer"), ("Nora Berg", "Botanist"), ("Leo Martin", "Doctor"),
                    // ARES-4 przywozi sześcioro: dalej trzy nowe osoby (Nora Berg – przyszła astrobiolożka, akt IV).
                    ("Hana Kowalczyk", "Engineer"), ("Omar Haddad", "Doctor"), ("Julia Mazur", "Botanist"),
                    // ARES-5 (ośmioro, akt V):
                    ("Kenji Sato", "Engineer"), ("Amara Diallo", "Doctor"), ("Paweł Zając", "Botanist"),
                    ("Ingrid Holm", "Engineer"), ("Rafael Moreno", "Botanist"), ("Zofia Krawczyk", "Doctor"),
                    ("Tariq Haddad", "Engineer"), ("Mei Chen", "Botanist"),
                    // Kolejne statki:
                    ("Bartosz Lis", "Engineer"), ("Elena Vasquez", "Doctor"), ("Niklas Weber", "Botanist"),
                    ("Aisha Bello", "Engineer"), ("Karol Wróbel", "Doctor"), ("Freya Larsen", "Botanist"));

                // Scenariusz: druga misja – katastrofa, pierwsza dostawa – normalnie (o ile jest lądowisko); dalej losowanie.
                SerializedProperty scripted = so.FindProperty("scriptedOutcomes");
                LandingOutcome[] script = { LandingOutcome.Catastrophe, LandingOutcome.Normal };
                scripted.arraySize = script.Length;
                for (int i = 0; i < script.Length; i++) scripted.GetArrayElementAtIndex(i).enumValueIndex = (int)script[i];

                SetChances(so.FindProperty("withoutPad"), 0.5f, 0.15f);
                SerializedProperty levels = so.FindProperty("perPadLevel");
                (float hard, float cat)[] table = { (0.2f, 0.05f), (0.1f, 0.02f), (0.04f, 0.005f) };
                levels.arraySize = table.Length;
                for (int i = 0; i < table.Length; i++) SetChances(levels.GetArrayElementAtIndex(i), table[i].hard, table[i].cat);
            });

            // ---------- Misje (samouczek) ----------
            MissionDefinition power = Mission("01_Power", "Prąd dla bazy",
                "Zapasy starczą na ok. 45 soli, a druga misja przylatuje za 30. Bez prądu rakieta nie odzyskuje tlenu ani wody! " +
                "Budowa → Panele słoneczne. Najlepiej na wzniesieniu (zielone pola na mapie). " +
                "Potem Budowa → Kabel: kliknij panele, a potem rakietę – załoga ułoży kabel. Bateria przechowa prąd na noc.",
                Build("SolarPanels", 1, true, ""),
                Build("Battery", 1, true, "Bateria (na noc)", optional: true));
            MissionDefinition waterMission = Mission("02_Water", "Woda",
                "Postaw ekstraktor wody na dnie doliny (zielone pola). Podłącz go kablem (prąd) i rurą (woda) " +
                "do bazy albo do baterii.",
                Build("WaterExtractor", 1, true, ""));
            MissionDefinition bedroom = Mission("03_Bedroom", "Sypialnia",
                "W rakiecie jest ciasno. Dobuduj sypialnię do bazy – segmenty podpinają się do złączy " +
                "(pomarańczowe znaczniki) rakiety albo innych segmentów.",
                Build("Bedroom", 1, false, ""));
            MissionDefinition kitchen = Mission("04_Kitchen", "Kuchnia i higiena",
                "Dobuduj kuchnię – posiłki w kuchni są szybsze i lepsze niż racje w rakiecie. " +
                "Prysznice poprawią higienę i morale.",
                Build("Kitchen", 1, false, ""),
                Build("Showers", 1, false, "", optional: true));
            (MissionDefinition stormPrep, MissionDefinition medBay) = FirstMonthMissions();
            MissionDefinition second = Mission("05_SecondMission", "Przygotowania na drugą misję",
                "W solu 30 przylatuje druga misja – 3 osoby i zapasy na kolejne miesiące. Przygotuj łóżka dla 7 osób " +
                "(sypialnia ma 3 miejsca na piętro – rozbuduj ją do poziomu 3 albo postaw drugą), prąd i wodę. Przy 7 osobach tlen z rakiety zejdzie w kilka tygodni – " +
                "generator tlenu warto postawić już teraz.",
                Build("OxygenGenerator", 1, false, "Generator tlenu (na zapas)", optional: true),
                new ObjectiveSpec { type = ObjectiveType.BedsAtLeast, count = 7, deliveryNumber = 1, optional = true },
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 1, count = 1, label = "Przylot drugiej misji" });
            MissionDefinition crash = Mission("06_Crash", "Katastrofa",
                "Statek drugiej misji rozbił się! Ratujcie, co się da: rozładujcie kontener i rozbierzcie wrak " +
                "oraz puste kapsuły na materiały (zaznacz astronautę i wskaż wrak, żeby zrobił to od razu).",
                new ObjectiveSpec { type = ObjectiveType.WreckSalvaged, count = 1, deliveryNumber = 1 });
            MissionDefinition lifeSupport = Mission("07_LifeSupport", "Trzy miesiące samotności",
                "Następna dostawa dopiero za 90 soli, a zapasy się kurczą. Zbuduj szklarnię (plony po ok. 30 solach) " +
                "i generator tlenu, żeby załoga przetrwała. Pilnuj prądu – burza piaskowa wyłącza panele.",
                Build("Greenhouse", 1, false, ""),
                Build("OxygenGenerator", 1, false, ""));
            MissionDefinition pad = Mission("08_LandingPad", "Lądowisko",
                "Do przylotu następnego statku musi stać lądowisko. Bez niego lądowanie to loteria: " +
                "duża szansa na zniszczenie ładunku, a nawet kolejną katastrofę. " +
                "Światła naprowadzające potrzebują prądu – podłącz lądowisko kablem do bazy.",
                Build("LandingPad", 1, false, "", mustWork: true));
            ObjectiveSpec padLevel2 = Build("LandingPad", 1, false, "");
            padLevel2.minLevel = 2;
            padLevel2.mustWork = true;
            MissionDefinition safer = Mission("09_SaferLandings", "Bezpieczniejsze lądowania",
                "Kliknij lądowisko i wybierz „Ulepsz”. Wyższy poziom lądowiska to mniejsza szansa na twarde " +
                "lądowanie i katastrofę. Każdy budynek, także segment bazy, " +
                "ulepszysz po kliknięciu w niego (sypialnie dostają wtedy kolejne piętra). " +
                "Lądowisko poziomu 2 ma instalację paliwową – poprowadź do niego także rurę z bazy.",
                padLevel2);

            MissionDefinition workshop = WorkshopMission();
            MissionDefinition robots = RobotsMission();

            // ---------- Akt IV · Tajemnice Marsa ----------
            MissionDefinition[] act4 = Act4Missions();
            MissionDefinition[] act5 = Act5Missions();
            MissionDefinition[] act6 = Act6Missions();
            MissionDefinition[] act7 = Act7Missions();

            // ---------- Akt III · Rozbudowa ----------
            MissionDefinition firstDelivery = Mission("13_FirstDelivery", "Pierwsza dostawa",
                "ARES-3 przywozi trzy osoby i kontener zapasów. Gdy wyląduje, rozładujcie kontener – zaznacz astronautów " +
                "i wskaż go, żeby zabrali się za to od razu. Zrób wcześniej miejsce w magazynach.",
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 2, count = 1 },
                new ObjectiveSpec { type = ObjectiveType.DeliveryUnloaded, deliveryNumber = 2, count = 1 });
            MissionDefinition colonyCenter = Mission("14_ColonyCenter", "Centrum kolonii",
                "Rakieta nie wystarczy na sześć kolejnych osób. Zbuduj centrum kolonii (Budowa → Załoga): duży segment z 8 złączami, " +
                "magazynem, kantyną i kwaterami. Podepnij je do złącza bazy – zajmuje 9×9 pól, więc zostaw miejsce.",
                Build("ColonyCenter", 1, false, ""));
            MissionDefinition roomForSix = Mission("15_RoomForSix", "Miejsce dla szóstki",
                "Po przylocie ARES-4 w bazie będzie ok. 15 osób. Przygotuj łóżka (sypialnie, moduł mieszkalny, kwatery w centrum) " +
                "i magazyn jedzenia na zapasy z dostaw.",
                new ObjectiveSpec { type = ObjectiveType.BedsAtLeast, count = 15 },
                Build("FoodStorage", 1, false, ""));
            ObjectiveSpec foodBalance = new ObjectiveSpec { type = ObjectiveType.ResourceBalanceAtLeast, resource = food, amount = 0f, count = 1 };
            MissionDefinition feedColony = Mission("16_FeedColony", "Wyżywienie kolonii",
                "Dostawy z Ziemi nie wykarmią tylu ludzi. Produkcja jedzenia musi pokrywać zużycie: więcej szklarni (z obsługą), " +
                "hodowla ryb albo kurnik. Bilans widać przy celu misji (na plusie = gotowe).",
                foodBalance,
                Build("FishFarm", 1, false, "Hodowla ryb (opcjonalnie)", optional: true),
                Build("ChickenCoop", 1, false, "Kurnik (opcjonalnie)", optional: true));
            ObjectiveSpec spaceportReady = Build("Spaceport", 1, false, "", mustWork: true);
            MissionDefinition spaceport = Mission("17_Spaceport", "Kosmoport",
                "ARES-4 to duży statek – nie siądzie na zwykłym lądowisku. Zbuduj kosmoport (Budowa → Logistyka, 12×12 pól) " +
                "na płaskim terenie i podłącz go kablem (prąd) i rurą (paliwo z wody). Bez kosmoportu statek siądzie obok bazy – duże ryzyko.",
                spaceportReady);
            MissionDefinition six = Mission("18_Six", "Sześcioro",
                "ARES-4 leci z sześciorgiem ludzi i zapasami. Gdy wyląduje na kosmoporcie, rozładujcie kontener. " +
                "Pilnuj łóżek, jedzenia i tlenu – po przylocie będzie was dwa razy więcej.",
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 3, count = 1 },
                new ObjectiveSpec { type = ObjectiveType.DeliveryUnloaded, deliveryNumber = 3, count = 1 });

            // Czekanie na statki nie blokuje misji: w międzyczasie misje dla załogi (siłownia, relaks, taras, kino).
            MissionDefinition[] crewLife = CrewLifeMissions();

            // Misje ze starego scenariusza.
            foreach (string old in new[] { "05_FirstDelivery", "06_LandingPad", "07_Newcomers", "08_ThirdDelivery", "09_RepairPad", "10_SaferLandings" })
            {
                AssetDatabase.DeleteAsset($"{MissionFolder}/{old}.asset");
            }

            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>("Assets/Data/Mission/MissionSettings.asset");
            Set(settings, so =>
            {
                SerializedProperty list = so.FindProperty("missions");
                MissionDefinition[] chain = { power, waterMission, bedroom, kitchen, stormPrep, medBay, second, crash, lifeSupport, workshop, robots, pad, safer,
                                              firstDelivery, crewLife[0], colonyCenter, roomForSix, feedColony, crewLife[1], spaceport, six,
                                              act4[0], act4[1], act4[2], act4[3], act4[4], act4[5],
                                              act5[0], act5[1], act5[2], act5[3], act5[4], act5[5],
                                              act6[0], act6[1], act6[2], act6[3], act6[4], act6[5],
                                              act7[0], act7[1], act7[2], act7[3], act7[4], act7[5], act7[6] };
                list.arraySize = chain.Length;
                for (int i = 0; i < chain.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = chain[i];
            });

            // ---------- Akty (rozdziały, Docs/Scenariusz.md) ----------
            ActDefinition[] acts = CreateActs();
            SetAct(acts[0], power, waterMission, bedroom, kitchen, stormPrep, medBay, second);

            // Porada o sterowaniu w pierwszej misji: jak zaznaczać załogę i wydawać rozkazy.
            SetControls(power,
                "Sterowanie: klik w astronautę – zaznacz, prawy klik w cel – rozkaz (kapsuła = rozładuj, plac budowy = buduj). " +
                "Kilka osób: przytrzymaj Shift i przeciągnij myszą ramkę albo Shift + klik w kolejne osoby. " +
                "Klik w kartę osoby też ją zaznacza, drugi klik pokazuje, gdzie jest.",
                "Sterowanie: stuknij astronautę, a potem cel – rozkaz (kapsuła = rozładuj, plac budowy = buduj). " +
                "Kilka osób: przytrzymaj palec w miejscu i przeciągnij ramkę. " +
                "Stuknięcie w kartę osoby też ją zaznacza, drugie stuknięcie pokazuje, gdzie jest.");
            foreach (MissionDefinition other in new[] { waterMission, bedroom, kitchen, stormPrep, medBay, second, crash, lifeSupport, workshop, pad, safer, firstDelivery,
                                                        crewLife[0], colonyCenter, roomForSix, feedColony, crewLife[1], spaceport, six })
                SetControls(other, "", "");
            foreach (MissionDefinition other in act4) SetControls(other, "", "");
            foreach (MissionDefinition other in act5) SetControls(other, "", "");
            foreach (MissionDefinition other in act6) SetControls(other, "", "");
            foreach (MissionDefinition other in act7) SetControls(other, "", "");
            SetAct(acts[1], crash, lifeSupport, workshop, robots, pad, safer);
            SetAct(acts[2], firstDelivery, crewLife[0], colonyCenter, roomForSix, feedColony, crewLife[1], spaceport, six);
            SetAct(acts[3], act4);
            SetAct(acts[4], act5);
            SetAct(acts[5], act6);
            SetAct(acts[6], act7);

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: misje samouczka, akty, zapasy i dostawy gotowe.");
        }

        private const string ActFolder = "Assets/Data/Mission/Acts";

        /// <summary>Siedem aktów fabuły (Docs/Scenariusz.md). Misje mają na razie akty I–II.</summary>
        private static ActDefinition[] CreateActs()
        {
            if (!AssetDatabase.IsValidFolder(ActFolder)) AssetDatabase.CreateFolder("Assets/Data/Mission", "Acts");
            (string title, string intro)[] data =
            {
                ("Pierwsi",
                    "Sol 0. Czworo ludzi, rakieta i dwie kapsuły z zapasami. Za wami leci {them} – do jego przylotu baza musi stanąć na nogi."),
                ("Sami",
                    "Do następnego statku zostało 90 soli. Rąk do pracy brakuje, a każda tona materiałów i każdy robot są na wagę złota."),
                ("Rozbudowa",
                    "Pierwsza dostawa jest w drodze, a Ziemia już zapowiada następny, większy statek – sześć osób. " +
                    "Baza musi urosnąć: nowe centrum, więcej łóżek i duże lądowisko."),
                ("Tajemnice Marsa",
                    "Kolonia przetrwała. Czas zapytać, co kryje ta planeta: drony, wyprawy i laboratoria szukają cennych złóż i śladów dawnego życia."),
                ("Rachunek",
                    "Każdy lot na Marsa kosztuje fortunę, a budżet się kończy. Kolonia musi zacząć na siebie zarabiać."),
                ("Niespokojna planeta",
                    "Złoża leżą daleko od bazy, a wiercenia obudziły coś głęboko pod powierzchnią. Mars zaczyna drżeć."),
                ("Pod kopułą",
                    "Nowy pierwiastek z marsjańskich skał daje szkło mocniejsze niż stal. Pod kopułami może powstać prawdziwe miasto.")
            };

            var acts = new ActDefinition[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                int number = i + 1;
                acts[i] = LoadOrCreate<ActDefinition>($"{ActFolder}/Act{number}.asset");
                Set(acts[i], so =>
                {
                    so.FindProperty("number").intValue = number;
                    so.FindProperty("title").stringValue = data[number - 1].title;
                    so.FindProperty("intro").stringValue = data[number - 1].intro;
                });
            }

            return acts;
        }

        private static void SetAct(ActDefinition act, params MissionDefinition[] missions)
        {
            foreach (MissionDefinition mission in missions)
                Set(mission, so => so.FindProperty("act").objectReferenceValue = act);
        }

        /// <summary>
        /// Zadania na pierwsze 30 soli (po kuchni, przed przylotem drugiej misji): przygotowanie na burze (wiatrak +
        /// stacja meteo na wzniesieniu) i ambulatorium. Pliki „04a_…”, „04b_…”, żeby nie zmieniać nazw starszych misji.
        /// </summary>
        public static (MissionDefinition stormPrep, MissionDefinition medBay) FirstMonthMissions()
        {
            MissionDefinition stormPrep = Mission("04a_StormPrep", "Przed burzą",
                "Około sola 35 przyjdzie pierwsza burza piaskowa: panele przestaną dawać prąd, a kto zostanie na zewnątrz, " +
                "traci zdrowie. Postaw wiatrak – kręci się dzień i noc, a w burzy daje więcej prądu. Potem stację meteo, " +
                "najlepiej na wzniesieniu (zielone pola): ogłosi alarm na kilka godzin przed burzą, żeby załoga zdążyła się " +
                "schować (bez niej front widać dopiero w ostatniej chwili). Oba budynki podłącz kablem.",
                Build("WindTurbine", 1, true, ""),
                Build("WeatherStation", 1, true, "Stacja meteo (najlepiej na wzniesieniu)"));
            MissionDefinition medBay = Mission("04b_MedBay", "Ambulatorium",
                "Przy budowie łatwo o kontuzję, a brud i zmęczenie sprzyjają chorobom. Dobuduj do bazy ambulatorium " +
                "(Budowa → Załoga): chory leży tam w łóżku, ma opiekę i szybciej wraca do zdrowia, a z lekarzem – jeszcze szybciej.",
                Build("MedBay", 1, false, ""));
            return (stormPrep, medBay);
        }

        /// <summary>
        /// Tylko nowe zadania na pierwsze 30 soli: tworzy misje „Przed burzą” i „Ambulatorium”, wstawia je po kuchni
        /// (jeśli ich nie ma) i ustawia stację meteo (alarm przed burzą, najlepiej na wzniesieniu). Reszta danych bez zmian.
        /// </summary>
        [MenuItem("Mars Colony/Dane: zadania na pierwsze 30 soli (burza, ambulatorium)")]
        public static void RunFirstMonth()
        {
            (MissionDefinition stormPrep, MissionDefinition medBay) = FirstMonthMissions();
            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>("Assets/Data/Mission/MissionSettings.asset");
            Set(settings, so =>
            {
                SerializedProperty list = so.FindProperty("missions");
                var chain = new System.Collections.Generic.List<MissionDefinition>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    var m = list.GetArrayElementAtIndex(i).objectReferenceValue as MissionDefinition;
                    if (m != null && m != stormPrep && m != medBay) chain.Add(m);
                }

                int kitchen = chain.FindIndex(m => m.name == "04_Kitchen");
                int at = kitchen >= 0 ? kitchen + 1 : chain.Count;
                chain.Insert(at, medBay);
                chain.Insert(at, stormPrep);
                list.arraySize = chain.Count;
                for (int i = 0; i < chain.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = chain[i];
            });

            NewBuildingsSetup.ConfigureWeatherStation();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: zadania na pierwsze 30 soli gotowe (Przed burzą, Ambulatorium).");
        }

        /// <summary>
        /// Misja po katastrofie (po szklarni, przed lądowiskiem): przemysł – warsztat, garaż łazików i laboratorium.
        /// Fabryka robotów ma osobną misję zaraz potem (RobotsMission).
        /// Plik nazywa się „10_Workshop” z historii (kolejność ustala lista w MissionSettings).
        /// </summary>
        public static MissionDefinition WorkshopMission()
        {
            return Mission("10_Workshop", "Własny przemysł",
                "Wrak nie wystarczy na długo, a materiały i części z Ziemi są drogie. Zbuduj warsztat (Budowa → Produkcja) – " +
                "z rudy robi materiały budowlane. Potem garaż łazików: pierwszy łazik składa w cenie, a łaziki zbierają rudę " +
                "ze złóż. Laboratorium robi części zamienne z materiałów. Wszystko podłącz kablem.",
                Build("Workshop", 1, true, ""),
                Build("RoverGarage", 1, true, "Garaż łazików"),
                Build("ResearchCenter", 1, true, "Laboratorium"));
        }

        /// <summary>
        /// Misja „Roboty” (po warsztacie): fabryka robotów i dwa nowe roboty. Ma uświadomić graczowi, że ludzi jest
        /// za mało, żeby i budować, i obsadzić budynki – roboty przejmują budowę, kable i naprawy.
        /// Cel „robots” liczy wszystkie roboty, razem z robotem z pierwszej rakiety (stąd 3).
        /// </summary>
        public static MissionDefinition RobotsMission()
        {
            return Mission("10a_Robots", "Roboty",
                "Ludzi jest za mało, żeby obsadzić szklarnię, warsztat i laboratorium, a do tego jeszcze budować. " +
                "Roboty budują, ulepszają, kładą kable i rury i naprawiają – także w burzy. Nie jedzą i nie śpią, " +
                "potrzebują tylko prądu. Zbuduj fabrykę robotów (Budowa → Produkcja), podłącz ją kablem, kliknij ją " +
                "i złóż dwa roboty (fabryka potrzebuje obsługi). Gdy stanie, odblokuje się centrum badań naukowych.",
                Build("RobotFactory", 1, true, "Fabryka robotów"),
                Counter("robots", 3f, "Roboty w bazie (z robotem z rakiety)"));
        }

        /// <summary>
        /// Akt III: przylot statku nie blokuje misji. „Pierwsza dostawa” i „Sześcioro” czekają w tle
        /// (continueWhileWaiting), a w międzyczasie są misje dla załogi:
        /// „Życie w bazie” (po pierwszej dostawie) i „Wieczory na Marsie” (po wyżywieniu kolonii).
        /// Zwraca { życie w bazie, wieczory }; w łańcuchu ustawia je MissionDataSetup albo StorySetup.SetupCrewLife.
        /// </summary>
        public static MissionDefinition[] CrewLifeMissions()
        {
            ObjectiveSpec relaxLevel2 = Build("RelaxRoom", 1, true, "", optional: true);
            relaxLevel2.minLevel = 2;
            MissionDefinition crewLife = Mission("13a_CrewLife", "Życie w bazie",
                "Do przylotu statku zostało sporo czasu, a ludzie zamknięci w bazie słabną i tracą humor. Zbuduj siłownię " +
                "i pokój relaksu (Budowa → Załoga) i dołącz je do bazy – trening to zdrowie, odpoczynek to morale. " +
                "Ulepszony pokój relaksu (poziom 2) otworzy później taras widokowy.",
                Build("Gym", 1, true, ""),
                Build("RelaxRoom", 1, true, ""),
                relaxLevel2);
            MissionDefinition evenings = Mission("16a_Evenings", "Wieczory na Marsie",
                "Przy kilkunastu osobach jedna świetlica nie wystarczy. Zbuduj taras widokowy (Budowa → Załoga; wymaga pokoju " +
                "relaksu na poziomie 2) – panorama Marsa poprawia nastrój całej kolonii. Kino (od 8 mieszkańców) – jeśli dasz radę.",
                Build("ObservationDeck", 1, true, ""),
                Build("Cinema", 1, true, "", optional: true));

            var act3 = AssetDatabase.LoadAssetAtPath<ActDefinition>($"{ActFolder}/Act3.asset");
            foreach (MissionDefinition m in new[] { crewLife, evenings })
                Set(m, so => so.FindProperty("act").objectReferenceValue = act3);

            foreach (string waiting in new[] { "13_FirstDelivery", "18_Six" })
            {
                var mission = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"{MissionFolder}/{waiting}.asset");
                if (mission != null) Set(mission, so => so.FindProperty("continueWhileWaiting").boolValue = true);
            }

            return new[] { crewLife, evenings };
        }

        // ---------- Pomocnicze ----------

        private static void SetAmounts(SerializedProperty list, params (ResourceDefinition resource, float amount)[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("resource").objectReferenceValue = items[i].resource;
                list.GetArrayElementAtIndex(i).FindPropertyRelative("amount").floatValue = items[i].amount;
            }
        }

        private static void SetNewcomers(SerializedProperty list, params (string name, string specialization)[] people)
        {
            list.arraySize = people.Length;
            for (int i = 0; i < people.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("name").stringValue = people[i].name;
                item.FindPropertyRelative("specialization").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<SpecializationDefinition>($"Assets/Data/Crew/{people[i].specialization}.asset");
            }
        }

        private static void SetChances(SerializedProperty chances, float hard, float catastrophe)
        {
            chances.FindPropertyRelative("hard").floatValue = hard;
            chances.FindPropertyRelative("catastrophe").floatValue = catastrophe;
        }

        private static ObjectiveSpec Build(string module, int count, bool connected, string label, bool optional = false,
            bool mustWork = false)
        {
            return new ObjectiveSpec
            {
                type = ObjectiveType.BuildModule,
                module = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"Assets/Data/Modules/{module}.asset"),
                count = count,
                mustBeConnected = connected,
                mustWork = mustWork,
                label = label,
                optional = optional,
                deliveryNumber = 1
            };
        }

        /// <summary>Porada o sterowaniu w panelu misji (mysz / dotyk; puste = brak).</summary>
        private static void SetControls(MissionDefinition mission, string mouse, string touch)
        {
            Set(mission, so =>
            {
                so.FindProperty("controlsMouse").stringValue = mouse;
                so.FindProperty("controlsTouch").stringValue = touch;
            });
        }

        /// <summary>Opis misji 31 (diamenty w górach) – też dla poprawki danych bez uruchamiania całego skryptu.</summary>
        public const string MountainHint =
            "Geolodzy wskazali bogate złoże diamentów na płaskowyżu w górach. Postaw tam wiertnię głębinową (prąd: długi kabel albo " +
            "panele obok) i wywieź urobek – winda z gór nie sięga bazy. Wybierz sposób: drony w trybie transportu (panel stacji dronów, " +
            "mało naraz) albo tory do bazy (kolej – droga i długo się buduje, ale wozi wszystko).";

        private static ObjectiveSpec Counter(string key, float amount, string label) =>
            new ObjectiveSpec { type = ObjectiveType.CounterAtLeast, key = key, amount = amount, count = 1, label = label };

        private static ObjectiveSpec Signal(string key, string label) =>
            new ObjectiveSpec { type = ObjectiveType.SignalRaised, key = key, count = 1, label = label };

        /// <summary>Akt VII · Pod kopułą (misje 37–43, finał).</summary>
        private static MissionDefinition[] Act7Missions()
        {
            ObjectiveSpec firstBirth = Signal("first_birth", "Pierwsze dziecko urodzone na Marsie");
            firstBirth.optional = true;
            return new[]
            {
                Mission("37_Element", "Nowy pierwiastek",
                    "Postaw kopalnię aresytu przy odkrytym złożu nieznanego pierwiastka (drony) i dowieź rudę do bazy. " +
                    "Rafineria (segment bazy, obsada) oczyści ją na czysty aresyt.",
                    Build("ElementDrill", 1, true, ""),
                    Build("Refinery", 1, false, ""),
                    new ObjectiveSpec { type = ObjectiveType.ResourceAtLeast, resource = Res("Aresyt"), amount = 3f, count = 1 }),
                Mission("38_Glass", "Szkło z Marsa",
                    "Zbuduj hutę szkła (segment bazy, obsada) – z aresytu i materiałów wytopi szkło kopułowe. " +
                    "Na pierwszą kopułę potrzeba 20 tafli.",
                    Build("Glassworks", 1, false, ""),
                    new ObjectiveSpec { type = ObjectiveType.ResourceAtLeast, resource = Res("Glass"), amount = 20f, count = 1 }),
                Mission("39_Dome", "Pierwsza kopuła",
                    "Postaw kopułę (Budowa → Załoga, 12×12 pól) na płaskim terenie i podłącz ją kablem i rurą. " +
                    "W jej środku zbudujesz domy – bez skafandrów i bezpieczniej przy wstrząsach.",
                    Build("Dome", 1, true, "")),
                Mission("40_Homes", "Dom",
                    "Zbuduj trzy domy pod kopułą (każdy dla 6 osób). Pierwsze rodziny przeprowadzą się z ciasnych modułów do prawdziwych domów.",
                    Counter("houses_in_dome", 3, "Domy pod kopułą")),
                Mission("41_Generation", "Nowe pokolenie",
                    "Kolonia to już miasto – dzieci potrzebują szkoły. Zbuduj szkołę (segment bazy).",
                    Build("School", 1, false, ""),
                    firstBirth),
                Mission("42_Lake", "Podziemne jezioro",
                    "Radar pokazuje lód głęboko pod kopułą. Postaw głęboki odwiert pod kopułą (prąd i wodę dostaje z kopuły) – " +
                    "po kilku solach wiercenia trafi na wodę.",
                    Build("DeepWell", 1, false, ""),
                    Signal("lake_found", "Podziemne jezioro")),
                Mission("43_Finale", "Marsjanie",
                    "Ostatni krok: samowystarczalne miasto. Co najmniej 25 mieszkańców, jedzenie, woda, tlen i prąd na plusie przez 30 soli " +
                    "z rzędu, trzy domy pod kopułą i Fundusze na plusie.",
                    Counter("population", 25, "Mieszkańcy"),
                    Counter("self_sufficient_sols", 30, "Soli samowystarczalności z rzędu"),
                    Counter("houses_in_dome", 3, "Domy pod kopułą"),
                    Counter("funds", 1, "Fundusze na plusie (mln)"))
            };
        }

        /// <summary>Akt VI · Niespokojna planeta (misje 31–36).</summary>
        private static MissionDefinition[] Act6Missions()
        {
            return new[]
            {
                Mission("31_FarTransport", "Daleki transport",
                    MountainHint,
                    Counter("mountain_delivered", 15, "Urobek z gór wywieziony (kg)")),
                Mission("32_Station", "Dworzec",
                    "Kolej jest droga, ale się opłaca. Postaw dworzec (Budowa → Logistyka) i podłącz go kablem – wiertnie z torami do bazy " +
                    "wysyłają wtedy o połowę więcej.",
                    Build("RailStation", 1, true, "")),
                Mission("33_Quake", "Ziemia drży",
                    "Sejsmometry pokazują coś niepokojącego. Trzymaj ludzi blisko bazy i przygotuj części na naprawy. " +
                    "Po wstrząsie napraw uszkodzone budynki.",
                    Signal("quake_first", "Przetrwać trzęsienie"),
                    Signal("quake_repaired", "Naprawić szkody po trzęsieniu")),
                Mission("34_Seismic", "Słuchać planety",
                    "Zbuduj stację sejsmiczną (Budowa → Podtrzymanie życia) i podłącz ją kablem – ostrzeże przed wstrząsem kilka godzin wcześniej, " +
                    "a załoga sama schowa się do bazy.",
                    Build("SeismicStation", 1, true, "")),
                Mission("35_Reinforce", "Wzmocnienia",
                    "Wzmocnij konstrukcję najważniejszych budynków (przycisk w panelu budynku) – wzmocnione rzadko psują się przy wstrząsach. " +
                    "Zacznij od centrum, sypialni, szklarni i generatorów.",
                    Counter("reinforced", 5, "Wzmocnione budynki")),
                Mission("36_Cave", "Jaskinia",
                    "Kolejne wstrząsy otwierają szczeliny w gruncie. Gdy odsłoni się jaskinia lawowa, wyślij tam łazik ekspedycyjny " +
                    "i zbadaj próbki w laboratorium astrobiologicznym.",
                    Signal("cave_found", "Jaskinia odkryta"),
                    Signal("fossils", "Wyniki badań próbek z jaskini"))
            };
        }

        /// <summary>Akt V · Rachunek (misje 25–30).</summary>
        private static MissionDefinition[] Act5Missions()
        {
            ObjectiveSpec spaceportOk = Build("Spaceport", 1, false, "Działający kosmoport", mustWork: true);
            ObjectiveSpec spaceportFixed = Build("Spaceport", 1, false, "Kosmoport naprawiony", mustWork: true);
            return new[]
            {
                Mission("25_BigRocket", "Duża rakieta",
                    "ARES-5 to największy statek w historii programu – leci nim ośmioro ludzi. Przygotuj łóżka dla wszystkich, " +
                    "zapasy jedzenia i sprawny kosmoport (tylko tam siądzie). Od teraz każdy statek kosztuje Fundusze (górny pasek).",
                    new ObjectiveSpec { type = ObjectiveType.BedsAtLeast, count = 22 },
                    spaceportOk,
                    new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 4, count = 1 }),
                Mission("26_Fire", "Pożar na kosmoporcie",
                    "Wybuchł zbiornik paliwa! Zaznacz kilka osób i wskaż ogień – gaszą maks. 3 osoby na ognisko, ale blisko ognia " +
                    "się parzy. Potem pochowaj zmarłych na cmentarzu i napraw kosmoport.",
                    Signal("fire_out", "Pożar ugaszony"),
                    Signal("dead_buried", "Zmarli pochowani"),
                    spaceportFixed),
                Mission("27_Bill", "Rachunek",
                    "Program potrzebuje pieniędzy. Postaw wiertnię głębinową przy odkrytym złożu diamentów (Budowa → Produkcja), " +
                    "podłącz ją kablem i rurą – wolny robot sam przyjedzie ją obsługiwać.",
                    Build("DiamondDrill", 1, true, ""),
                    new ObjectiveSpec { type = ObjectiveType.ResourceAtLeast, resource = Res("RawDiamonds"), amount = 3f, count = 1 }),
                Mission("28_Polish", "Szlif",
                    "Surowe diamenty niewiele są warte. Zbuduj szlifiernię (segment bazy), przydziel obsadę i oszlifuj pierwsze kamienie.",
                    Build("Cutter", 1, false, ""),
                    new ObjectiveSpec { type = ObjectiveType.ResourceAtLeast, resource = Res("Diamonds"), amount = 5f, count = 1 }),
                Mission("29_Export", "Pierwszy eksport",
                    "Kliknij kosmoport i wyślij kapsułę eksportową z diamentami na Ziemię – Fundusze wpłyną od razu. " +
                    "Start kosztuje energię i wodę (paliwo).",
                    Counter("exported", 5, "Wysłane diamenty (kg)")),
                Mission("30_Hotel", "Hotel Mars",
                    "Bogaci ludzie z Ziemi chcą zobaczyć Marsa na własne oczy. Zbuduj hotel (segment bazy) – goście przylecą promem " +
                    "na kosmoport. Płacą dobrze, ale jedzą, piją i oddychają jak wszyscy.",
                    Build("Hotel", 1, false, ""),
                    Counter("guests_total", 4, "Pierwsi goście"))
            };
        }

        /// <summary>Akt IV · Tajemnice Marsa (misje 19–24).</summary>
        private static MissionDefinition[] Act4Missions()
        {
            ObjectiveSpec garage2 = Build("RoverGarage", 1, false, "Garaż łazików poziom 2");
            garage2.minLevel = 2;
            return new[]
            {
                Mission("19_ResearchCenter", "Centrum badań",
                    "Świat patrzy na Marsa – od teraz liczy się poparcie Ziemi (górny pasek). Zbuduj centrum badań naukowych " +
                    "(Budowa → Produkcja), przydziel naukowców i ukończ pierwsze badanie z drzewka.",
                    Build("ScienceCenter", 1, false, ""),
                    Counter("research", 1, "Ukończone badanie")),
                Mission("20_EyesInSky", "Oczy na niebie",
                    "Postaw stację dronów (Budowa → Produkcja) i podłącz ją kablem. W panelu stacji zbuduj dwa drony – " +
                    "same polecą skanować okolicę.",
                    Build("DroneStation", 1, true, ""),
                    Counter("drones", 2, "Drony")),
                Mission("21_MapArea", "Mapa okolicy",
                    "Drony skanują kolejne sektory mapy i odsłaniają znaleziska (świecące znaczniki). Pilnuj prądu – " +
                    "drony ładują się z sieci bazy, a w burzę wracają do hangaru.",
                    Counter("sectors", 12, "Zeskanowane sektory")),
                Mission("22_Expedition", "Wyprawa",
                    "Ulepsz garaż łazików do poziomu 2 i zbuduj w nim łazik ekspedycyjny. Potem w panelu garażu wyślij go " +
                    "do odkrytego znaleziska – najlepiej do dziwnej skały.",
                    garage2,
                    Counter("expedition_rovers", 1, "Łazik ekspedycyjny"),
                    Counter("expeditions", 1, "Udana wyprawa")),
                Mission("23_StrangeRock", "Dziwna skała",
                    "Zbuduj laboratorium astrobiologiczne (segment bazy) i przydziel do niego obsadę. Laboratorium zbada próbkę " +
                    "dziwnej skały przywiezioną przez łazik. Jeśli jej jeszcze nie ma – wyślij wyprawę.",
                    Build("AstrobiologyLab", 1, false, ""),
                    Signal("life1", "Wyniki badań dziwnej skały")),
                Mission("24_Treasures", "Skarby Marsa",
                    "Drony skanują dalej – dalsze sektory kryją cenne złoża. Znajdź złoże diamentów i złoże nieznanego " +
                    "pierwiastka (zbuduj więcej dronów albo ulepsz stację, żeby szło szybciej).",
                    Signal("diamonds_found", "Złoże diamentów"),
                    Signal("element_found", "Złoże nieznanego pierwiastka"))
            };
        }

        private static MissionDefinition Mission(string file, string title, string hint, params ObjectiveSpec[] objectives)
        {
            var mission = LoadOrCreate<MissionDefinition>($"{MissionFolder}/{file}.asset");
            Set(mission, so =>
            {
                so.FindProperty("title").stringValue = title;
                so.FindProperty("hint").stringValue = hint;
                SerializedProperty list = so.FindProperty("objectives");
                list.arraySize = objectives.Length;
                for (int i = 0; i < objectives.Length; i++)
                {
                    SerializedProperty item = list.GetArrayElementAtIndex(i);
                    ObjectiveSpec o = objectives[i];
                    item.FindPropertyRelative("type").enumValueIndex = (int)o.type;
                    item.FindPropertyRelative("label").stringValue = o.label ?? "";
                    item.FindPropertyRelative("optional").boolValue = o.optional;
                    item.FindPropertyRelative("module").objectReferenceValue = o.module;
                    item.FindPropertyRelative("count").intValue = Mathf.Max(1, o.count);
                    item.FindPropertyRelative("mustBeConnected").boolValue = o.mustBeConnected;
                    item.FindPropertyRelative("mustWork").boolValue = o.mustWork;
                    item.FindPropertyRelative("minLevel").intValue = o.minLevel;
                    item.FindPropertyRelative("resource").objectReferenceValue = o.resource;
                    item.FindPropertyRelative("amount").floatValue = o.amount;
                    item.FindPropertyRelative("deliveryNumber").intValue = Mathf.Max(1, o.deliveryNumber);
                    item.FindPropertyRelative("key").stringValue = o.key ?? "";
                }
            });
            return mission;
        }

        private static void SetCargo(string capsule, params (ResourceDefinition resource, float amount)[] cargo)
        {
            var asset = AssetDatabase.LoadAssetAtPath<ScriptableObject>($"Assets/Data/Landing/{capsule}.asset");
            Set(asset, so =>
            {
                SerializedProperty list = so.FindProperty("cargo");
                list.arraySize = cargo.Length;
                for (int i = 0; i < cargo.Length; i++)
                {
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("resource").objectReferenceValue = cargo[i].resource;
                    list.GetArrayElementAtIndex(i).FindPropertyRelative("amount").floatValue = cargo[i].amount;
                }
            });
        }

        /// <summary>Skład pierwszej misji (4 osoby) i 4 koje w rakiecie.</summary>
        private static void SetStartingCrew()
        {
            SpecializationDefinition Spec(string file) =>
                AssetDatabase.LoadAssetAtPath<SpecializationDefinition>($"Assets/Data/Crew/{file}.asset");

            (string name, SpecializationDefinition spec)[] roster =
            {
                ("Ewa Kowalska", Spec("Engineer")),
                ("Marek Zieliński", Spec("Botanist")),
                ("Lena Fischer", Spec("Doctor")),
                ("Adam Nowicki", Spec("Engineer"))
            };
            var crew = AssetDatabase.LoadAssetAtPath<CrewSettings>("Assets/Data/Crew/CrewSettings.asset");
            Set(crew, so =>
            {
                SerializedProperty list = so.FindProperty("roster");
                list.arraySize = roster.Length;
                for (int i = 0; i < roster.Length; i++)
                {
                    SerializedProperty item = list.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("name").stringValue = roster[i].name;
                    item.FindPropertyRelative("specialization").objectReferenceValue = roster[i].spec;
                }
            });

            var rocket = AssetDatabase.LoadAssetAtPath<ModuleDefinition>("Assets/Data/Modules/Rocket.asset");
            Set(rocket, so => so.FindProperty("quartersCapacity").intValue = roster.Length);
        }

        private static ResourceDefinition Res(string file) =>
            AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"Assets/Data/ResourceTypes/{file}.asset");

        private static void Set(Object asset, System.Action<SerializedObject> change)
        {
            if (asset == null) return;
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
