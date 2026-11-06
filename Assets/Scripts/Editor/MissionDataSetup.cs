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
    /// Dane rozgrywki: zapasy na pierwsze 180 soli (kapsuły), misje samouczka i ustawienia dostaw.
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

            // ---------- Zapasy na pierwsze 6 miesięcy ----------
            // 3 osoby zużywają na sol: 2,55 kg tlenu, 12 L wody, 4,8 kg jedzenia; rakieta z prądem odzyskuje
            // 1,5 kg tlenu i 6 L wody. Kuchnia i prysznice potrzebują dodatkowej wody – stąd ekstraktor.
            SetCargo("CapsuleA", (oxygen, 230f), (water, 1000f), (food, 870f));
            SetCargo("CapsuleB", (materials, 14f));

            // ---------- Dostawy ----------
            var delivery = LoadOrCreate<DeliverySettings>("Assets/Data/Mission/DeliverySettings.asset");
            Set(delivery, so =>
            {
                so.FindProperty("intervalSols").intValue = 180;
                SetAmounts(so.FindProperty("cargo"), (food, 700f), (water, 300f), (oxygen, 120f), (materials, 15f), (parts, 8f));
                so.FindProperty("cargoPackages").intValue = 10;
                so.FindProperty("containerLook").objectReferenceValue =
                    AssetDatabase.LoadAssetAtPath<CapsuleDefinition>("Assets/Data/Landing/CapsuleB.asset");
                so.FindProperty("newcomersFromDelivery").intValue = 2;
                so.FindProperty("newcomersPerDelivery").intValue = 3;
                SetNewcomers(so.FindProperty("newcomers"),
                    ("Tomasz Nowak", "Engineer"), ("Aiko Tanaka", "Botanist"), ("Jan Wiśniewski", "Doctor"),
                    ("Sara Okafor", "Engineer"), ("Piotr Lewandowski", "Botanist"), ("Maria Silva", "Doctor"),
                    ("Igor Kamiński", "Engineer"), ("Nora Berg", "Botanist"), ("Leo Martin", "Doctor"));

                // Scenariusz: 1. twarde (brak lądowiska), 2. normalne, 3. katastrofa; dalej losowanie.
                SerializedProperty scripted = so.FindProperty("scriptedOutcomes");
                LandingOutcome[] script = { LandingOutcome.Hard, LandingOutcome.Normal, LandingOutcome.Catastrophe };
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
                "Budowa → Panele słoneczne. Najlepiej na wzniesieniu (zielone pola na mapie). " +
                "Potem Budowa → Kabel: kliknij panele, a potem rakietę. Bateria przechowa prąd na noc.",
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
            MissionDefinition wait = Mission("05_FirstDelivery", "Pierwsza dostawa",
                "Statek z zaopatrzeniem leci z Ziemi. Dbaj o załogę i zapasy do jego przylotu.",
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 1, count = 1 });

            MissionDefinition pad = Mission("06_LandingPad", "Lądowisko",
                "Statek wylądował twardo obok bazy i część ładunku przepadła. Postaw lądowisko – " +
                "kolejne dostawy będą lądować bezpieczniej. Rozładujcie też kontener z dostawy.",
                Build("LandingPad", 1, false, ""));
            MissionDefinition newcomers = Mission("07_Newcomers", "Nowi koloniści",
                "Z drugą dostawą przylecą 3 nowe osoby. Przygotuj łóżka dla 6 osób (sypialnia ma 4) " +
                "i zadbaj o zapasy – więcej ludzi to większe zużycie tlenu, wody i jedzenia.",
                new ObjectiveSpec { type = ObjectiveType.BedsAtLeast, count = 6, deliveryNumber = 1 },
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 2, count = 1 });
            MissionDefinition third = Mission("08_ThirdDelivery", "Rozbudowa kolonii",
                "Kolejni koloniści w drodze. Łóżka dla 9 osób, a przyda się też szklarnia – " +
                "zapasy z Ziemi nie wystarczą na zawsze.",
                new ObjectiveSpec { type = ObjectiveType.BedsAtLeast, count = 9, deliveryNumber = 1 },
                Build("Greenhouse", 1, false, "", optional: true),
                new ObjectiveSpec { type = ObjectiveType.DeliveryArrived, deliveryNumber = 3, count = 1 });
            MissionDefinition repair = Mission("09_RepairPad", "Napraw lądowisko",
                "Statek rozbił się przy lądowaniu! Lądowisko jest uszkodzone – załoga musi je naprawić " +
                "(potrzebne części zamienne), zanim przyleci następna dostawa.",
                Build("LandingPad", 1, false, "Lądowisko sprawne", mustWork: true));

            ObjectiveSpec padLevel2 = Build("LandingPad", 1, false, "");
            padLevel2.minLevel = 2;
            padLevel2.mustWork = true;
            MissionDefinition safer = Mission("10_SaferLandings", "Bezpieczniejsze lądowania",
                "Kliknij lądowisko i wybierz „Ulepsz”. Wyższy poziom lądowiska to mniejsza szansa na twarde " +
                "lądowanie i katastrofę. Ulepszać można też inne budynki – więcej produkcji, łóżek, rzadsze awarie.",
                padLevel2);

            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>("Assets/Data/Mission/MissionSettings.asset");
            Set(settings, so =>
            {
                SerializedProperty list = so.FindProperty("missions");
                MissionDefinition[] chain = { power, waterMission, bedroom, kitchen, wait, pad, newcomers, third, repair, safer };
                list.arraySize = chain.Length;
                for (int i = 0; i < chain.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = chain[i];
            });

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: misje samouczka, zapasy i dostawy gotowe.");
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
