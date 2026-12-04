using System.Collections.Generic;
using MarsColony.Mission;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Transmisje i decyzje aktów IV–VII (Docs/Scenariusz.md). Część skryptu „Dane: fabuła i transmisje” (StorySetup).
    /// </summary>
    public static partial class StorySetup
    {
        private const string DecisionFolder = "Assets/Data/Story/Decisions";

        /// <summary>Wybór decyzji: napis, opis, zmiana poparcia, Funduszy, morale i sygnał.</summary>
        private struct Choice
        {
            public string Label, Description, Signal;
            public float Support, Funds, Morale;

            public Choice(string label, string description, float support = 0f, float funds = 0f, float morale = 0f, string signal = "")
            {
                Label = label;
                Description = description;
                Support = support;
                Funds = funds;
                Morale = morale;
                Signal = signal;
            }
        }

        private static DecisionDefinition Decision(string id, string question, Choice a, Choice b)
        {
            if (!AssetDatabase.IsValidFolder(DecisionFolder)) AssetDatabase.CreateFolder("Assets/Data/Story", "Decisions");
            var decision = LoadOrCreate<DecisionDefinition>($"{DecisionFolder}/{id}.asset");
            Set(decision, so =>
            {
                so.FindProperty("id").stringValue = id;
                so.FindProperty("question").stringValue = question;
                Fill(so.FindProperty("optionA"), a);
                Fill(so.FindProperty("optionB"), b);
            });
            return decision;
        }

        private static void Fill(SerializedProperty option, Choice c)
        {
            option.FindPropertyRelative("label").stringValue = c.Label;
            option.FindPropertyRelative("description").stringValue = c.Description;
            option.FindPropertyRelative("support").floatValue = c.Support;
            option.FindPropertyRelative("funds").floatValue = c.Funds;
            option.FindPropertyRelative("morale").floatValue = c.Morale;
            option.FindPropertyRelative("signal").stringValue = c.Signal ?? "";
            option.FindPropertyRelative("gain").arraySize = 0;
            option.FindPropertyRelative("cost").arraySize = 0;
        }

        /// <summary>Transmisja po sygnale fabularnym (np. „life1”).</summary>
        private static StoryBeat OnSignal(string file, string signal, float delay, params (StorySpeaker speaker, string text, string spoken)[] lines)
        {
            StoryBeat beat = Beat(file, StoryTrigger.Signal, null, 1, 0f, delay, lines);
            Set(beat, so => so.FindProperty("signal").stringValue = signal);
            return beat;
        }

        /// <summary>Decyzja na końcu transmisji (null = bez decyzji).</summary>
        private static StoryBeat WithDecision(StoryBeat beat, DecisionDefinition decision)
        {
            Set(beat, so => so.FindProperty("decision").objectReferenceValue = decision);
            return beat;
        }

        /// <summary>Decyzja D1 przy katastrofie ARES-2 (akt II) – dopinana do istniejącej transmisji 06_Crash.</summary>
        private static DecisionDefinition DecisionD1() => Decision("D1",
            "Co zrobić z wrakiem {them}?",
            new Choice("Rozebrać do końca", "Wszystkie materiały i części z wraku – każda tona się liczy."),
            new Choice("Zostawić rufę jako pomnik", "Ok. 40% mniej materiałów, ale załoga ma gdzie wspominać poległych: " +
                                                    "stała premia do morale (+0,5/sol).", support: 3f, morale: 5f, signal: "d1_memorial"));

        // =====================================================================
        // Akt IV · Tajemnice Marsa
        // =====================================================================

        private static List<StoryBeat> Act4Beats(StorySpeaker earth, StorySpeaker nora)
        {
            DecisionDefinition d2 = Decision("D2",
                "Ogłosić światu odkrycie śladu życia?",
                new Choice("Ogłosić od razu", "Ogromny wzrost poparcia już teraz (+20%). Ale za ok. 20 soli niezależna weryfikacja – " +
                                              "50% szans, że to fałszywy alarm (−25%).", support: 20f),
                new Choice("Poczekać na potwierdzenie", "Dłuższe badanie, mniej szumu: za ok. 15 soli pewne +12% poparcia."));

            return new List<StoryBeat>
            {
                OnMission("19_ResearchCenter", "19_ResearchCenter", 2f,
                    L(earth, "{us}, mam dla was nowinę z Ziemi. Odkąd przyleciała szóstka, cały świat ogląda kolonię jak serial. " +
                             "Codziennie pytają nas: co oni tam właściwie odkryli?"),
                    L(earth, "Od teraz liczy się poparcie Ziemi – od niego zależy, ile pieniędzy dostanie program. " +
                             "Pokażcie im naukę: centrum badań naukowych i pierwsze ukończone badanie.")),

                OnMission("20_EyesInSky", "20_EyesInSky", 1.5f,
                    L(earth, "Świetnie – pierwsze wyniki już krążą po uczelniach. Teraz rozejrzyjcie się po okolicy. " +
                             "Zbudujcie stację dronów: drony zwiadowcze same przeskanują teren wokół bazy.")),

                OnMission("21_MapArea", "21_MapArea", 1.5f,
                    L(nora, "Tu Nora Berg. Dopiero się rozpakowałam, a już mam prośbę: niech drony przeszukają jak najwięcej terenu. " +
                            "Szukam skał osadowych – tam, gdzie kiedyś była woda, mogło być też życie.")),

                OnSignal("21_StrangeRock", "strange_rock_found", 1f,
                    L(nora, "Widzicie to na skanach? Ta skała ma warstwy jak przekładaniec – takich nie robi wiatr ani lawa. " +
                            "Muszę mieć z niej próbkę. Proszę!")),

                OnMission("22_Expedition", "22_Expedition", 1.5f,
                    L(earth, "Drony to nie wszystko – próbki trzeba przywieźć. Ulepszcie garaż łazików i zbudujcie łazik ekspedycyjny. " +
                             "Pojedzie do znaleziska, nawierci skałę i wróci z próbką.")),

                OnMission("23_StrangeRock", "23_StrangeRock", 1.5f,
                    L(nora, "Próbka nie może czekać w skrzynce. Potrzebuję laboratorium astrobiologicznego – czystej komory i mikroskopów. " +
                            "Postawcie je, a ja się wszystkim zajmę.")),

                WithDecision(OnSignal("23_Life", "life1", 1.5f,
                    L(nora, "{us}… patrzę na to od trzech dni i nie mam wątpliwości, że to nie jest zwykły kamień. " +
                            "W skale są mikroskopijne struktury, ułożone jak kolonie bakterii. Mogą mieć miliardy lat."),
                    L(earth, "Nora przesłała nam dane. Sala zamarła. Zanim cokolwiek powiemy, musimy zdecydować: " +
                             "ogłaszamy to światu dziś, czy czekamy na potwierdzenie z innych laboratoriów?")), d2),

                OnSignal("23_LifeFalse", "life1_false", 1f,
                    L(earth, "Mam złe wieści. Niezależne laboratoria nie potwierdziły odkrycia – struktury mogły powstać bez udziału życia. " +
                             "Prasa nie zostawia na nas suchej nitki. Trudno – nauka czasem tak wygląda.")),

                OnSignal("23_LifeConfirmed", "life1_confirmed", 1f,
                    L(earth, "Potwierdzone! Trzy niezależne laboratoria doszły do tego samego wniosku: to ślady dawnego życia. " +
                             "Nora, przejdziesz do historii. Cała kolonia też.")),

                OnMission("24_Treasures", "24_Treasures", 2f,
                    L(earth, "Po takim odkryciu rada programu chce wiedzieć, co jeszcze kryje Mars. Niech drony skanują dalej – " +
                             "geolodzy podejrzewają, że w dalszych sektorach są bardzo cenne złoża.")),

                OnSignal("24_Diamonds", "diamonds_found", 1f,
                    L(earth, "To się nie mieści w głowie: skany pokazują złoże diamentów! Głęboko, ale bogate. " +
                             "Ekonomiści już liczą, ile to może być warte na Ziemi.")),

                OnSignal("24_Element", "element_found", 1f,
                    L(nora, "Mam coś dziwniejszego niż diamenty. Kryształy z tego złoża mają widmo, którego nie ma w żadnej tablicy. " +
                            "Nowy pierwiastek. Nazwijmy go roboczo aresytem – na razie nie wiem, do czego się nada."))
            };
        }
    }
}
