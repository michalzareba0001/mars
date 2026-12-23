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
        // Akt VII · Pod kopułą + finał
        // =====================================================================

        private static List<StoryBeat> Act7Beats(StorySpeaker earth, StorySpeaker cfo, StorySpeaker nora, StorySpeaker igor)
        {
            return new List<StoryBeat>
            {
                OnMission("37_Element", "37_Element", 2f,
                    L(nora, "Rozgryzłam aresyt! W czystej postaci ma niesamowitą cechę: stopiony z krzemionką daje szkło twardsze od stali, " +
                            "przezroczyste i odporne na promieniowanie. Wiecie, co to znaczy? Kopuły. Prawdziwe miasto pod niebem."),
                    L(earth, "Najpierw kopalnia przy złożu i rafineria. Reszta przyjdzie sama.")),

                OnMission("38_Glass", "38_Glass", 1.5f,
                    L(igor, "Huta szkła będzie gorąca i głośna, ale warto. Pierwsza tafla z marsjańskiego szkła – chcę ją oprawić w ramkę.")),

                OnMission("39_Dome", "39_Dome", 2f,
                    L(earth, "{us}, inżynierowie z całego świata przysłali projekty. Wybraliśmy jeden: kopuła geodezyjna dwanaście na dwanaście. " +
                             "Pod nią ludzie będą chodzić bez skafandrów, wśród roślin. To będzie pierwsze miasto poza Ziemią.")),

                OnMission("40_Homes", "40_Homes", 1.5f,
                    L(earth, "Kopuła stoi – zdjęcia obiegły cały świat. Teraz domy. Nie moduły, nie kajuty – domy, z oknami na ogródek. " +
                             "Pierwsze rodziny już się pakują.")),

                OnMission("41_Generation", "41_Generation", 1.5f,
                    L(earth, "Na Marsie dorasta pokolenie, które nigdy nie widziało Ziemi. Potrzebują szkoły – a my, szczerze mówiąc, " +
                             "chcemy wiedzieć, czego dzieci uczą się na innej planecie.")),

                OnMission("42_Lake", "42_Lake", 2f,
                    L(nora, "Radar penetracyjny pokazuje coś, na co czekałam całe życie: lód głęboko pod kopułą. Dużo lodu. " +
                            "A gdzie lód styka się z ciepłem z wnętrza planety, może być woda w stanie ciekłym.")),

                OnSignal("42_LakeLife", "lake_found", 1.5f,
                    L(nora, "Jest woda. Ciekła, słona, ciepła od skał. I jest w niej… życie. Żywe mikroorganizmy, nie skamieniałości. " +
                            "Mars nie umarł – po prostu schował się pod ziemią."),
                    L(earth, "Trzeci ślad życia, i tym razem żywy. Nora, {us} – zmieniliście sposób, w jaki ludzkość patrzy na wszechświat.")),

                OnMission("43_Finale", "43_Finale", 2f,
                    L(earth, "Zostało ostatnie zadanie programu ARES: kolonia, która nie potrzebuje Ziemi do przetrwania. " +
                             "Pełne magazyny, plus na każdym zasobie przez miesiąc, domy pod kopułą i pieniądze na koncie."),
                    L(cfo, "A ja dodam od siebie: pierwszy raz od lat budżet programu jest na plusie. Dzięki wam.")),

                OnSignal("43_Farewell", "finale", 1f,
                    L(earth, "{us}… a właściwie: Marsjanie. Od dziś jesteście samowystarczalną kolonią. Program ARES kończy swoją misję – " +
                             "zaczyna się wasza historia."),
                    L(earth, "Kiedy patrzę na mapę, widzę kopułę, domy, dzieci, które nazywają Marsa domem. Pamiętam dzień, w którym " +
                             "czworo ludzi wylądowało tam z jedną rakietą. Jestem z was dumna. Kontrola Misji, bez odbioru."))
            };
        }

        // =====================================================================
        // Akt VI · Niespokojna planeta + zdarzenia dodatkowe
        // =====================================================================

        private static List<StoryBeat> Act6Beats(StorySpeaker earth, StorySpeaker cfo, StorySpeaker nora, StorySpeaker igor)
        {
            DecisionDefinition d5 = Decision("D5",
                "Jak wiercić dalej?",
                new Choice("Wiercić pełną mocą", "Wiertnie dają o połowę więcej urobku (więcej Funduszy z eksportu), " +
                                                  "ale trzęsienia przychodzą dwa razy częściej."),
                new Choice("Ograniczyć wiercenia", "Trzęsienia o połowę rzadziej, ale wiertnie dają tylko 70% urobku (mniej Funduszy).",
                    support: 2f));

            return new List<StoryBeat>
            {
                OnMission("31_FarTransport", "31_FarTransport", 2f,
                    L(cfo, FarTransportOpening),
                    L(igor, "Mamy trzy wyjścia. Drony – noszą mało, ale latają same. Łazik – zabierze więcej, tylko trzeba go wysyłać. " +
                            "Albo kolej: droga w budowie, ale potem wozi wszystko sama. Wybierzcie, co wam pasuje.")),

                OnSignal("31_FirstHaul", "far_delivery_first", 1f,
                    L(igor, "Pierwszy ładunek z dalekiej wiertni jest w magazynie. Tak trzymać – każdy kilogram to pieniądze dla programu.")),

                OnMission("32_Station", "32_Station", 1.5f,
                    L(igor, "Jeśli stawiamy na kolej, potrzebny jest dworzec – suwnica, kontenery, porządny przeładunek. " +
                            "Wtedy pociąg z wiertni przywiezie o połowę więcej.")),

                OnMission("33_Quake", "33_Quake", 2f,
                    L(nora, "Mam dziwne odczyty z sejsmometrów. Od kiedy wiercimy głęboko, grunt drga coraz częściej. " +
                            "To może nic, ale wolałabym, żeby nikt nie chodził daleko od bazy.")),

                OnSignal("33_QuakeHit", "quake_first", 1f,
                    L(earth, "{us}, wszyscy cali? Nasze sejsmografy na orbicie też to zarejestrowały – pierwsze silne trzęsienie Marsa, " +
                             "jakie widziała ludzkość. Sprawdźcie budynki i naprawcie szkody.")),

                OnMission("34_Seismic", "34_Seismic", 1.5f,
                    L(nora, "Jeśli Mars się budzi, musimy go słuchać. Stacja sejsmiczna wyczuje wstrząs kilka godzin wcześniej – " +
                            "zdążymy schować ludzi.")),

                WithDecision(OnMission("35_Reinforce", "35_Reinforce", 2f,
                    L(earth, "Analiza jest jednoznaczna: im więcej wiercimy, tym częściej ziemia drży. Wzmocnijcie najważniejsze budynki."),
                    L(cfo, "A ja muszę zapytać wprost: wiercimy dalej pełną mocą, czy zwalniamy? Od tego zależą pieniądze – i wasze bezpieczeństwo.")), d5),

                OnMission("36_Cave", "36_Cave", 2f,
                    L(nora, "Po ostatnich wstrząsach na zdjęciach z dronów pojawiają się nowe szczeliny. Pod nami są puste przestrzenie – " +
                            "może tunele po dawnej lawie. Jeśli któryś się otworzy, chcę tam wjechać pierwsza.")),

                OnSignal("36_CaveFound", "cave_found", 1f,
                    L(nora, "Jest! Zapadlisko odsłoniło wejście do jaskini lawowej. Osłonięte od promieniowania od milionów lat – " +
                            "jeśli gdziekolwiek przetrwały ślady życia, to właśnie tam. Wysyłajcie łazik!")),

                OnSignal("36_Fossils", "fossils", 1.5f,
                    L(nora, "Nie mam już wątpliwości. W osadach jaskini są skamieniałe maty mikroorganizmów – całe warstwy. " +
                            "Mars kiedyś żył. Drugi ślad życia, i tym razem nikt nam tego nie odbierze."),
                    L(earth, "Nora, cała Ziemia słucha. Gratulacje dla całej kolonii – to odkrycie stulecia.")),

                // ---------- Zdarzenia dodatkowe ----------
                OnSignal("X_ConjunctionStart", "conjunction_start", 1f,
                    L(earth, "Za chwilę Słońce stanie dokładnie między Marsem a Ziemią – koniunkcja. Przez ok. dwa tygodnie nie będzie łączności. " +
                             "Jesteście zdani na siebie. Do usłyszenia po drugiej stronie Słońca.")),
                OnSignal("X_ConjunctionEnd", "conjunction_end", 1f,
                    L(earth, "{us}, słyszycie nas? Łączność wróciła! Dwa tygodnie ciszy dłużyły się tu jak rok. Dobrze was znowu widzieć.")),
                OnSignal("X_SolarStorm", "solar_storm_first", 0.5f,
                    L(earth, "Rozbłysk klasy X na Słońcu – za chwilę dotrze do was fala promieniowania. Wszyscy do środka bazy, " +
                             "nikt nie wychodzi, dopóki nie damy znać.")),
                OnSignal("X_Meteor", "meteor_first", 1f,
                    L(nora, "Meteoryt! Rzadko, ale się zdarza – Mars ma cienką atmosferę i mało co spala się po drodze. " +
                            "Jak tylko będzie bezpiecznie, chcę próbkę z krateru.")),
                OnSignal("X_FirstBirth", "first_birth", 1f,
                    L(earth, "Właśnie dostaliśmy wiadomość… na Marsie urodziło się dziecko! Pierwszy człowiek, dla którego to jest planeta domowa. " +
                             "Cała Ziemia świętuje razem z wami.")),
                OnSignal("X_Anniversary", "ares2_anniversary", 1f,
                    L(earth, "Mija marsjański rok od katastrofy {them}. Dziś o tej godzinie cała agencja stanęła w ciszy. " +
                             "Pamiętamy o nich. Wy zbudowaliście to, o czym marzyli."))
            };
        }

        /// <summary>Pierwsza kwestia misji 31 (diamenty w górach) – też dla poprawki danych bez uruchamiania całego skryptu.</summary>
        public const string FarTransportOpening =
            "Eksport działa, a geolodzy mają dobrą i złą wiadomość. Dobra: na płaskowyżu w górach jest złoże diamentów kilka razy " +
            "bogatsze niż to pod bazą. Zła: to ponad sto pięćdziesiąt metrów stąd i winda wiertni tam nie sięgnie.";

        // =====================================================================
        // Akt V · Rachunek
        // =====================================================================

        private static List<StoryBeat> Act5Beats(StorySpeaker earth, StorySpeaker cfo, StorySpeaker igor)
        {
            DecisionDefinition d3 = Decision("D3",
                "Jak odbudować kosmoport?",
                new Choice("Poprosić Ziemię o pomoc", "Od razu 100 mln Funduszy i 12 części w kapsule ratunkowej. " +
                                                       "Ale media napiszą, że kolonia sobie nie radzi (−8% poparcia).", support: -8f, funds: 100f),
                new Choice("Poradzimy sobie sami", "Odbudowa z własnych zapasów (−10 materiałów). Ziemia podziwia waszą siłę (+8% poparcia).",
                    support: 8f));
            DecisionDefinition d4 = Decision("D4",
                "Przyjąć VIP-a ponad limit hotelu?",
                new Choice("Przyjąć", "+60 mln Funduszy od razu. VIP przyleci z następną grupą, a zużywa jedzenie, wodę i tlen jak trzech gości.",
                    funds: 60f),
                new Choice("Odmówić", "Spokój w bazie, ale miliarder obrazi się w mediach (−3% poparcia).", support: -3f));

            return new List<StoryBeat>
            {
                OnMission("25_BigRocket", "25_BigRocket", 2f,
                    L(earth, "{us}, przygotujcie się na rekord: ARES-5 to największy statek, jaki kiedykolwiek wysłaliśmy. " +
                             "Osiem osób, pełne ładownie i zbiorniki paliwa na drogę powrotną dla pierwszych chętnych."),
                    L(earth, "Jest też gorsza wiadomość. Program kosztuje więcej, niż zakładano. Od teraz każdy start z Ziemi " +
                             "płacimy z Funduszy – widzicie je na górnym pasku. Bez nich statek po prostu nie poleci.")),

                OnSignal("26_Explosion", "fire_started", 0.5f,
                    L(earth, "{us}! Widzimy błysk na zdjęciach z orbity – co się dzieje na kosmoporcie?! " +
                             "Zbiornik paliwa… Boże. Gaście ogień, zanim przeskoczy na kontener i budynki!"),
                    L(earth, "Zaznaczcie kilka osób i wyślijcie je do ognisk. Niech nie stają za blisko – skafandry nie wytrzymają długo w płomieniach.")),

                WithDecision(OnSignal("26_FireOut", "fire_out", 1.5f,
                    L(earth, "Ogień ugaszony. Dziękuję wam… Komisja już pyta, jak do tego doszło – zawór przy rozładunku nie wytrzymał. " +
                             "Kosmoport trzeba odbudować."),
                    L(cfo, "Mówi Henryk Wolski, dyrektor finansowy agencji. Mogę przyspieszyć pomoc z Ziemi, " +
                           "ale media zrobią z tego dramat. Albo zrobicie to sami. Decyzja należy do was.")), d3),

                OnSignal("26_Buried", "dead_buried", 1f,
                    L(earth, "Widzieliśmy ceremonię przez kamery bazy. Cała agencja stała w ciszy. Ich nazwiska zostaną na Marsie na zawsze.")),

                OnMission("27_Bill", "27_Bill", 2f,
                    L(cfo, "Powiem wprost: zostaje nam budżet na kilka startów. Zarząd pyta, czy kolonia może zacząć na siebie zarabiać."),
                    L(cfo, "Macie złoże diamentów. Na Ziemi marsjański diament to marzenie każdego kolekcjonera. " +
                           "Postawcie wiertnię głębinową przy złożu – to może uratować cały program.")),

                OnMission("28_Polish", "28_Polish", 1.5f,
                    L(igor, "Surowe kamienie wyglądają jak szare grudki. Zbudujmy szlifiernię – lasery zrobią z nich prawdziwe brylanty. " +
                            "Sam chętnie stanę przy maszynie.")),

                OnMission("29_Export", "29_Export", 1.5f,
                    L(cfo, "Kontrakt jest podpisany: kupiec zapłaci za każdy kilogram szlifowanych diamentów. " +
                           "Wyślijcie kapsułę eksportową z kosmoportu – pieniądze przeleję w chwili startu.")),

                OnSignal("29_FirstExport", "first_export", 1f,
                    L(cfo, "Kapsuła na orbicie, pieniądze na koncie! Pierwszy w historii towar z Marsa. Zarząd po raz pierwszy od miesięcy się uśmiecha.")),

                OnMission("30_Hotel", "30_Hotel", 2f,
                    L(cfo, "Mam pomysł, który zarobi więcej niż diamenty: hotel. Kolejka chętnych na wycieczkę na Marsa ma tysiące nazwisk."),
                    L(earth, "Pamiętajcie tylko: goście nie pracują, a jedzą, piją i oddychają. Hotel musi mieć zapasy z waszej produkcji.")),

                WithDecision(OnSignal("30_Vip", "first_guests", 3f,
                    L(cfo, "Pierwsi goście zachwyceni! Ale mam tu telefon od pewnego miliardera. Chce przylecieć z najbliższą grupą, " +
                           "choć hotel nie ma już miejsc. Płaci podwójnie.")), d4),

                OnSignal("30_Illness", "tourist_illness", 1f,
                    L(earth, "Lekarze z Ziemi przeanalizowali wyniki: jeden z turystów przywiózł infekcję. Izolujcie chorych i leczcie ich w ambulatorium. " +
                             "Od dziś badamy wszystkich przed wylotem."))
            };
        }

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
                    L(earth, "{us}, mam dla was nowinę z Ziemi. Odkąd ogłosiliśmy lot szóstki, cały świat ogląda kolonię jak serial. " +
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
