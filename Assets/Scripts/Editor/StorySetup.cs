using System.Collections.Generic;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Fabuła: postacie (Kontrola Misji na Ziemi, dowódca drugiej misji), transmisje do kolejnych misji,
    /// misja „Własne materiały” (warsztat), obiekt „Story” na scenie i nagrania lektora (StoryVoiceSetup).
    /// Menu: Mars Colony → Dane: fabuła i transmisje. Można uruchomić ponownie – nadpisze teksty.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static partial class StorySetup
    {
        private const string Folder = "Assets/Data/Story";
        private const string MissionFolder = "Assets/Data/Mission/Missions";

        [MenuItem("Mars Colony/Dane: fabuła i transmisje")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Data", "Story");

            StorySpeaker earth = Speaker("Speaker_MissionControl", "Marta Zielińska", "dyrektor lotu",
                "Kontrola Misji · Ziemia", new Color(0.47f, 0.7f, 1f), true);
            StorySpeaker secondCrew = Speaker("Speaker_SecondMission", "Tomasz Nowak", "dowódca drugiej misji, {them}",
                "{them} · w drodze na Marsa", new Color(0.95f, 0.62f, 0.3f), false);
            StorySpeaker nora = Speaker("Speaker_Nora", "Nora Berg", "astrobiolożka",
                "Laboratorium · {us}", new Color(0.72f, 0.55f, 0.95f), false);
            StorySpeaker ares4 = Speaker("Speaker_Ares4", "Igor Kamiński", "dowódca ARES-4",
                "ARES-4 · w drodze na Marsa", new Color(0.55f, 0.85f, 0.55f), false);

            MissionDefinition workshop = MissionDataSetup.WorkshopMission();
            PlaceBefore(workshop, "08_LandingPad");

            var beats = new List<StoryBeat>
            {
                OnMission("01_Landing", "01_Power", 3f,
                    L(earth, "{us}, tu Kontrola Misji. Telemetria potwierdza: jesteście na powierzchni! Cała sala wstała z miejsc – " +
                            "pierwsi ludzie na Marsie. Gratulacje dla całej załogi."),
                    L(earth, "Zapasy są w dwóch kapsułach obok rakiety – zaznaczcie astronautę i wskażcie kapsułę, żeby ją rozładował. " +
                            "Butle z tlenem bez prądu starczą tylko na ok. 18 soli."),
                    L(earth, "Dlatego najpierw prąd: postawcie panele słoneczne na wzniesieniu i połączcie je kablem z rakietą. " +
                            "Wtedy rakieta zacznie odzyskiwać tlen i wodę."),
                    L(secondCrew, "{us}, tu {them}! Lecimy tuż za wami – lądujemy za {delivery}. Trzy osoby i pełne ładownie zapasów. " +
                             "Aiko pyta, czy będzie na nas czekać coś ciepłego. Trzymajcie się!",
                        "{us}, tu {them}! Lecimy tuż za wami – wylądujemy za kilka tygodni. Trzy osoby i pełne ładownie zapasów. " +
                        "Aiko pyta, czy będzie na nas czekać coś ciepłego. Trzymajcie się!")),

                OnMission("02_Water", "02_Water", 1.5f,
                    L(earth, "Mamy prąd – odczyty z rakiety są stabilne. Świetna robota! Teraz woda: radar z orbity widzi lód pod dnem " +
                            "doliny. Ekstraktor potrzebuje kabla (prąd) i rury do bazy, żeby woda trafiła do zbiorników.")),

                OnMission("03_Bedroom", "03_Bedroom", 1.5f,
                    L(earth, "Woda płynie, lekarze na Ziemi odetchnęli. Ale pytają też, jak śpicie: w rakiecie jest ciasno, " +
                            "a niewyspana załoga popełnia błędy. Dobudujcie sypialnię do rakiety.")),

                OnMission("04_Kitchen", "04_Kitchen", 1.5f,
                    L(secondCrew, "{us}, tu {them}. Widzimy już Marsa gołym okiem – czerwona kropka rośnie z dnia na dzień. " +
                             "Słyszeliśmy, że macie sypialnię. Teraz kuchnia, prosimy! Wieziemy przyprawy."),
                    L(earth, "Kuchnia to nie luksus: posiłki z kuchni są lepsze niż racje, a prysznice poprawią higienę. " +
                            "Załoga w dobrym nastroju pracuje szybciej.")),

                OnMission("05_Prepare", "05_SecondMission", 1.5f,
                    L(earth, "{them} wejdzie na orbitę za {delivery}. Na pokładzie Tomasz, Aiko i Jan oraz zapasy na kolejne miesiące. " +
                            "Przygotujcie łóżka dla siedmiu osób.",
                        "{them} wejdzie na orbitę już niedługo. Na pokładzie Tomasz, Aiko i Jan oraz zapasy na kolejne miesiące. " +
                        "Przygotujcie łóżka dla siedmiu osób."),
                    L(earth, "Przy siedmiu osobach recykling w rakiecie nie nadąży z tlenem. Generator tlenu warto postawić już teraz, " +
                            "zanim zrobi się pilnie.")),

                OnDelivery("05_Approach", 1, 2f,
                    L(secondCrew, "Tu {them}. Zaczynamy hamowanie przed wejściem na orbitę. Wszystkie systemy w normie, humory dopisują. " +
                             "Lądujemy za {delivery} – nastawcie wodę na kawę!",
                        "Tu {them}. Zaczynamy hamowanie przed wejściem na orbitę. Wszystkie systemy w normie, humory dopisują. " +
                        "Lądujemy lada chwila – nastawcie wodę na kawę!")),

                OnMission("06_Crash", "06_Crash", 4f,
                    L(earth, "{us}… straciliśmy telemetrię {them} w ostatniej fazie lądowania. Widzicie ich? " +
                            "Powtarzam: czy widzicie statek?"),
                    L(earth, "Mamy potwierdzenie z orbity. Zginęli: {lost}. Przeżyli: {saved}. Bardzo mi przykro. " +
                            "Cała Ziemia jest dziś z wami.",
                        "Mamy potwierdzenie z orbity. Są ofiary. Nazwiska widzicie na ekranie. Bardzo mi przykro. " +
                        "Cała Ziemia jest dziś z wami."),
                    L(earth, "Musimy działać dalej. Większość ładunku przepadła, ale wrak to teraz wasz magazyn: rozbierzcie go " +
                            "na materiały i części. Każda tona się liczy.")),

                OnMission("07_Alone", "07_LifeSupport", 1.5f,
                    L(earth, "Następny statek dotrze do was dopiero za {delivery}. Do tego czasu jesteście zdani na siebie.",
                        "Następny statek dotrze do was dopiero za wiele tygodni. Do tego czasu jesteście zdani na siebie."),
                    L(earth, "Według naszych obliczeń jedzenia wystarczy wam {food}. Szklarnia daje pierwsze plony po ok. 30 solach – " +
                            "zacznijcie natychmiast! I generator tlenu: rakieta nie utrzyma tylu osób.",
                        "Według naszych obliczeń jedzenia nie starczy wam na długo. Dokładną liczbę soli macie na ekranie. " +
                        "Szklarnia daje pierwsze plony po około trzydziestu solach – zacznijcie natychmiast! " +
                        "I generator tlenu: rakieta nie utrzyma tylu osób.")),

                OnMission("10_Workshop", "10_Workshop", 1.5f,
                    L(earth, "Szklarnia rośnie – brawo. Ale wrak nie wystarczy na długo, a każda tona wysłana z Ziemi kosztuje fortunę. " +
                            "Musicie robić materiały sami. Warsztat przerabia rudę na materiały budowlane."),
                    L(earth, "Rudę zbierają łaziki ze złóż w okolicy. Postawcie też garaż łazików – pierwszy łazik złoży w cenie, " +
                            "sam, bez obsługi. Wtedy kolonia zacznie budować z własnych zasobów.")),

                OnMission("08_LandingPad", "08_LandingPad", 1.5f,
                    L(earth, "Warsztat ruszył – brawo. Komisja badająca katastrofę ma wstępne wnioski: statek {them} siadł na nierównym " +
                            "gruncie. Następny statek potrzebuje lądowiska – płaskiej, utwardzonej płyty. Bez niego lądowanie to loteria.")),

                OnMission("09_SaferLandings", "09_SaferLandings", 3f,
                    L(earth, "Lądowisko stoi – po tym, co spotkało {them}, na Ziemi wszyscy odetchnęli. Ulepszcie je jeszcze " +
                            "przed przylotem dostawy: im wyższy poziom, tym mniejsza szansa na twarde lądowanie.")),

                // ---------- Akt III · Rozbudowa ----------
                OnMission("13_FirstDelivery", "13_FirstDelivery", 2f,
                    L(earth, "Mamy datę: ARES-3 z pierwszą dostawą ląduje za {delivery}. Na pokładzie Sara Okafor, Piotr Lewandowski " +
                            "i Maria Silva oraz kontener zapasów. Zróbcie miejsce w magazynach.",
                        "Mamy datę: ARES-3 z pierwszą dostawą jest już w drodze. Na pokładzie Sara Okafor, Piotr Lewandowski " +
                        "i Maria Silva oraz kontener zapasów. Zróbcie miejsce w magazynach."),
                    L(earth, "I jeszcze jedno: zarząd programu zatwierdził kolejny lot. ARES-4 będzie większy – poleci nim sześć osób. " +
                            "Kolonia musi być na to gotowa.")),

                // ARES-3 wylądował (bez katastrofy): sama wstawka-komiks, bez okna transmisji
                // (Tools/Cutscenes/ares3_landing.json, podpina Mars Colony → Dane: intro i wstawki).
                OnSignal("13b_Ares3Landed", "delivery2_landed", 3f),

                OnMission("14_ColonyCenter", "14_ColonyCenter", 2f,
                    L(earth, ColonyCenterOpening),
                    L(earth, "To duży segment: sala dowodzenia, łączność, magazyn, kantyna i kwatery. Ma osiem złączy, więc baza będzie mogła " +
                            "rosnąć we wszystkie strony. Zostawcie na nie sporo miejsca.")),

                OnMission("15_RoomForSix", "15_RoomForSix", 1.5f,
                    L(earth, "Centrum działa – widzimy was na łączach w pełnej jakości! Teraz liczymy łóżka: po przylocie ARES-4 będzie was " +
                            "około piętnaściorga. Każdy potrzebuje miejsca do spania, a dostawy – miejsca w magazynie jedzenia.")),

                OnMission("16_FeedColony", "16_FeedColony", 1.5f,
                    L(earth, "Policzyliśmy też jedzenie i wynik nam się nie podoba: przy tylu osobach same dostawy nie wystarczą. " +
                            "Produkcja musi pokrywać zużycie – więcej szklarni, a jeśli dacie radę, hodowla ryb albo kurnik.")),

                OnMission("17_Spaceport", "17_Spaceport", 1.5f,
                    L(earth, "Kolonia sama się wyżywi – to ogromny krok. Został ostatni: ARES-4 to większy statek i nie zmieści się " +
                            "na zwykłym lądowisku. Potrzebujecie kosmoportu z wieżą kontroli i instalacją paliwową."),
                    L(earth, "Bez kosmoportu załoga będzie musiała siadać obok bazy – a pamiętamy, czym to się skończyło dla {them}.")),

                OnMission("18_Six", "18_Six", 2f,
                    L(ares4, "{us}, tu ARES-4, Igor Kamiński. Sześcioro na pokładzie, wszyscy w dobrej formie. Lądujemy za {delivery}.",
                        "{us}, tu ARES-4, Igor Kamiński. Sześcioro na pokładzie, wszyscy w dobrej formie. Niedługo lądujemy."),
                    L(ares4, "Lecą ze mną Nora Berg, Leo Martin, Hana Kowalczyk, Omar Haddad i Julia Mazur. Nora wiezie sprzęt do badań " +
                            "próbek – mówi, że Mars ma jej coś do powiedzenia. Przygotujcie kosmoport – widzimy się na dole!")),

                // Tryb bez końca – po finale i „Graj dalej”.
                OnSignal("11_Colony", "endless_mode", 2f,
                    L(earth, "Tu Ziemia – wciąż słuchamy, choć już nie prowadzimy. Statki będą przylatywać, póki wystarczy Funduszy, " +
                             "a Mars będzie was jeszcze zaskakiwał. Rośnijcie dalej, Marsjanie."))
            };

            // Decyzja D1 przy katastrofie ARES-2 (akt II).
            StoryBeat crash = beats.Find(b => b != null && b.name == "06_Crash");
            if (crash != null) WithDecision(crash, DecisionD1());

            beats.AddRange(CrewLifeBeats(earth));
            beats.AddRange(Act4Beats(earth, nora));
            StorySpeaker cfo = Speaker("Speaker_Cfo", "Henryk Wolski", "dyrektor finansowy agencji",
                "Agencja kosmiczna · Ziemia", new Color(0.95f, 0.85f, 0.4f), true);
            beats.AddRange(Act5Beats(earth, cfo, ares4));
            beats.AddRange(Act6Beats(earth, cfo, nora, ares4));
            beats.AddRange(Act7Beats(earth, cfo, nora, ares4));

            SetupScene(beats);
            AssetDatabase.SaveAssets();
            // Nagrania lektora dla zmienionych tekstów (bez Pipera na komputerze – zostają stare).
            StoryVoiceSetup.Generate(false);
            Debug.Log($"Mars Colony: fabuła gotowa – {beats.Count} transmisji, misja „{workshop.Title}” w łańcuchu.");
        }

        // ---------- Dane ----------

        /// <summary>Wypowiedź: kto, tekst w oknie i (opcjonalnie) tekst dla lektora, gdy w oknie są liczby i imiona.</summary>
        private static (StorySpeaker speaker, string text, string spoken) L(StorySpeaker speaker, string text, string spoken = null) =>
            (speaker, text, spoken);

        private static StorySpeaker Speaker(string file, string name, string role, string station, Color color, bool fromEarth)
        {
            var speaker = LoadOrCreate<StorySpeaker>($"{Folder}/{file}.asset");
            Set(speaker, so =>
            {
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("role").stringValue = role;
                so.FindProperty("station").stringValue = station;
                so.FindProperty("color").colorValue = color;
                so.FindProperty("fromEarth").boolValue = fromEarth;
            });
            return speaker;
        }

        private static StoryBeat OnMission(string file, string mission, float delay, params (StorySpeaker speaker, string text, string spoken)[] lines)
        {
            var definition = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"{MissionFolder}/{mission}.asset");
            if (definition == null) Debug.LogWarning($"Fabuła: brak misji {mission}");
            return Beat(file, StoryTrigger.MissionActive, definition, 1, 0f, delay, lines);
        }

        private static StoryBeat OnDelivery(string file, int number, float solsBefore, params (StorySpeaker speaker, string text, string spoken)[] lines) =>
            Beat(file, StoryTrigger.DeliveryApproaching, null, number, solsBefore, 0.5f, lines);

        private static StoryBeat Beat(string file, StoryTrigger trigger, MissionDefinition mission, int delivery, float solsBefore,
            float delay, params (StorySpeaker speaker, string text, string spoken)[] lines)
        {
            var beat = LoadOrCreate<StoryBeat>($"{Folder}/{file}.asset");
            Set(beat, so =>
            {
                so.FindProperty("trigger").enumValueIndex = (int)trigger;
                so.FindProperty("mission").objectReferenceValue = mission;
                so.FindProperty("deliveryNumber").intValue = delivery;
                so.FindProperty("solsBefore").floatValue = solsBefore;
                so.FindProperty("delaySeconds").floatValue = delay;
                SerializedProperty list = so.FindProperty("lines");
                list.arraySize = lines.Length;
                for (int i = 0; i < lines.Length; i++)
                {
                    SerializedProperty item = list.GetArrayElementAtIndex(i);
                    item.FindPropertyRelative("speaker").objectReferenceValue = lines[i].speaker;
                    item.FindPropertyRelative("text").stringValue = lines[i].text;
                    item.FindPropertyRelative("spokenText").stringValue = lines[i].spoken ?? "";
                }
            });
            return beat;
        }

        /// <summary>Ustawia misję w łańcuchu tuż przed inną (np. warsztat przed lądowiskiem); bez niej – na końcu.</summary>
        private static void PlaceBefore(MissionDefinition mission, string beforeFile)
        {
            var before = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"{MissionFolder}/{beforeFile}.asset");
            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>("Assets/Data/Mission/MissionSettings.asset");
            Set(settings, so =>
            {
                SerializedProperty list = so.FindProperty("missions");
                var chain = new List<Object>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    Object item = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (item != mission) chain.Add(item);
                }

                int at = before != null ? chain.IndexOf(before) : -1;
                chain.Insert(at >= 0 ? at : chain.Count, mission);
                list.arraySize = chain.Count;
                for (int i = 0; i < chain.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = chain[i];
            });
        }

        // ---------- Scena ----------

        private static void SetupScene(List<StoryBeat> beats)
        {
            var manager = Object.FindAnyObjectByType<StoryManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                var go = new GameObject("Story");
                manager = go.AddComponent<StoryManager>();
            }

            var so = new SerializedObject(manager);
            so.FindProperty("clock").objectReferenceValue = Object.FindAnyObjectByType<Simulation.SolClock>();
            so.FindProperty("colony").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<Simulation.ColonySettings>("Assets/Data/ColonySettings.asset");
            so.FindProperty("mission").objectReferenceValue = Object.FindAnyObjectByType<MissionController>();
            so.FindProperty("deliveries").objectReferenceValue = Object.FindAnyObjectByType<DeliveryManager>();
            so.FindProperty("crew").objectReferenceValue = Object.FindAnyObjectByType<CrewManager>();
            so.FindProperty("resources").objectReferenceValue = Object.FindAnyObjectByType<ResourceManager>();
            so.FindProperty("landing").objectReferenceValue = Object.FindAnyObjectByType<LandingSequence>();
            so.FindProperty("menus").objectReferenceValue = Object.FindAnyObjectByType<UI.GameMenus>();
            so.FindProperty("food").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<ResourceDefinition>("Assets/Data/ResourceTypes/Food.asset");
            SerializedProperty list = so.FindProperty("beats");
            list.arraySize = beats.Count;
            for (int i = 0; i < beats.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = beats[i];
            so.ApplyModifiedPropertiesWithoutUndo();

            var hud = Object.FindAnyObjectByType<UI.GameHud>();
            if (hud != null)
            {
                var hudSo = new SerializedObject(hud);
                hudSo.FindProperty("story").objectReferenceValue = manager;
                hudSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogWarning("Fabuła: brak GameHud na scenie");

            var save = Object.FindAnyObjectByType<SaveSystem.SaveManager>();
            if (save != null)
            {
                var saveSo = new SerializedObject(save);
                saveSo.FindProperty("story").objectReferenceValue = manager;
                saveSo.ApplyModifiedPropertiesWithoutUndo();
            }
            else Debug.LogWarning("Fabuła: brak SaveManager na scenie");

            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            EditorSceneManager.SaveScene(manager.gameObject.scene);
        }

        // ---------- Pomocnicze ----------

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
