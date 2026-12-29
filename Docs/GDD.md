# Mars – dokument projektowy gry (GDD)

Nov 5, 2026 · @Michał

## Koncepcja

Czterech astronautów pierwszej misji ląduje na Marsie z zapasami na ok. 45 soli (marsjańskich dni). Za 30 soli przylatuje druga misja, ale jej lądowanie kończy się katastrofą – od tej chwili kolonia musi sama produkować tlen, wodę i jedzenie, a kolejne dostawy przylatują co 90 soli. Gra ma 7 aktów – od przetrwania, przez badania Marsa i zarabianie na siebie, po miasto pod szklanymi kopułami – a po finale toczy się dalej bez końca (pełny scenariusz: `Docs/Scenariusz.md`). To symulator przetrwania i budowy kolonii, nie gra wojenna: przeciwnikiem jest planeta, kurczące się zapasy i niepewne dostawy z Ziemi.

| Założenie | Decyzja |
| --- | --- |
| Gatunek | Symulator kolonii / przetrwania z elementami strategii (bliżej Surviving Mars i Frostpunka niż klasycznego RTS-a) |
| Platformy | PC i telefony (Android, później iOS), a w późniejszym etapie przeglądarka (Unity Web); jeden projekt |
| Styl | Izometryczny 3D, kamera ortograficzna pod stałym kątem (wizualizacja A). Kierunek: realizm – teren jak na zdjęciach z łazików, metal odbijający otoczenie, filmowe światło (szczegóły w „Wygląd i grafika”) |
| Silnik | Unity 6, język C# |
| Tempo | Czas płynie w solach; pauza oraz prędkości ×1 i ×3 |
| Poziom realizmu | Przystępny: proste paski i liczby zamiast prawdziwej fizyki |
| Walka | Brak lub marginalna; zagrożenia to katastrofy naturalne, awarie i dostawy |

Filar gry: każdy zasób i każda godzina pracy załogi są na wagę złota, więc gracz ciągle wybiera, co jest ważniejsze teraz, a co może poczekać.

## Start kolonii

Gra zaczyna się od dwóch zrzutów zasobów i lądowania rakiety, która przez pierwsze tygodnie jest jedynym domem załogi i centrum bazy (odpowiednik town hall). Wszystkie pierwsze moduły dokuje się bezpośrednio do rakiety; instalacje wolnostojące przychodzą później.

### Kolejność otwarcia

1. **Zrzuty (sol 0).** Z orbity spadają dwie kapsuły z zasobami. Lądują w losowym promieniu od celu, więc jedna może spaść bliżej, druga dalej albo w trudnym terenie.
2. **Lądowanie rakiety (sol 0).** Gracz wybiera miejsce lądowania w zaznaczonej strefie. Od tego wyboru zależy odległość do kapsuł, złóż lodu i płaskiego terenu pod budowę.
3. **Rozpakowanie (sole 1–5).** Astronauci docierają do kapsuł pieszo i przenoszą ładunek do rakiety. To pierwszy samouczek: przydzielanie zadań, czas marszu, zmęczenie.
4. **Pierwsze moduły przy rakiecie (od sola ok. 5).** Panele słoneczne, ekstraktor wody, generator tlenu i habitat dokowane do portów rakiety.
5. **Wyprowadzka z rakiety.** Gdy habitat jest gotowy, załoga przenosi się do niego, a rakieta zostaje centrum dowodzenia i magazynem.

### Rakieta jako centrum bazy

| Funkcja | Na starcie | Uwagi |
| --- | --- | --- |
| Kwatery | 4 koje, ciasno | Brak prywatności obniża morale z każdym solem |
| Magazyn | Mały | Nadmiar leży na zewnątrz i niszczeje w burzy |
| Energia | Ogniwa awaryjne na kilka soli | Wymusza szybką budowę paneli |
| Życie | Ograniczony recykling tlenu i wody | Rakieta sama nie utrzyma załogi do końca etapu |
| Łączność z Ziemią | Tak | Stąd składa się zamówienia dostaw |
| Porty dokowania | 4 | Liczba portów ogranicza, ile modułów można dołączyć bezpośrednio |

Propozycja do rozważenia: rakieta nie wraca na Ziemię, więc jej puste zbiorniki paliwa można później przerobić na magazyn wody albo tlenu. To daje graczowi pierwszą decyzję o recyklingu.

### Zawartość kapsuł

Zapasy starczają 4 osobom na ok. 45 soli, jeśli rakieta ma prąd (odzyskuje część tlenu i wody). Bez prądu tlen kończy się po ok. 23 solach – dlatego energia jest najważniejszym zasobem: bez niej nie działa nic, co produkuje tlen, wodę i jedzenie, a burza piaskowa (panele bez mocy) to realne zagrożenie.

| Kapsuła | Zawartość |
| --- | --- |
| A · Przetrwanie | 80 kg tlenu, 450 L wody, 290 kg jedzenia (4 osoby × ok. 45 soli przy działającej rakiecie) |
| B · Budowa | 24 t materiałów budowlanych i 10 części zamiennych (do tego 3 części w rakiecie) |

Kuchnia i prysznice zużywają dodatkową wodę, więc ekstraktor i tak jest potrzebny.

### Scenariusz i misje

Pełny scenariusz (akty, wszystkie misje, postacie, decyzje, nowe budynki) jest w **`Docs/Scenariusz.md`** – tu skrót.

Jesteśmy pierwszą misją na Marsie (ARES-1, 4 osoby: dwóch inżynierów, botanik, lekarz). Po miesiącu (sol 30) ma przylecieć druga misja (3 osoby), ale jej statek się rozbija.
Udaje się odzyskać tylko część zasobów (kontener z resztkami ładunku, wrak do rozbiórki), a część nowej załogi ginie (zawsze co najmniej jedna osoba, co najmniej jedna przeżywa). Następna dostawa przylatuje za 90 soli (sol 120) – czy wyląduje bez problemów, zależy od szczęścia i od lądowiska. Kolejne dostawy co 90 soli.

**Akty** (ok. 43 misje). Gdy zaczyna się pierwsza misja nowego aktu, gra pokazuje **planszę aktu** („AKT II” + tytuł +
krótki wstęp; gra stoi, „Dalej”, stuknięcie, Enter lub spacja), a dopiero potem transmisje tej misji. Nazwa aktu jest
też nad tytułem misji w panelu misji. Dane: `Assets/Data/Mission/Acts` (ScriptableObject „Akt”), misja wskazuje swój akt;
zapis gry pamięta, które plansze już były.

| Akt | Sole | Misje | O czym |
| --- | --- | --- | --- |
| I · Pierwsi | 0–30 | 1–7 (są) | Lądowanie, pierwsze moduły, przygotowania na ARES-2 |
| II · Sami | 30–120 | 8–12 (są) | Katastrofa ARES-2, samotność, własny przemysł, lądowisko |
| III · Rozbudowa | 120–210 | 13–18 | Pierwsza dostawa (3 os.), centrum kolonii, kosmoport, przylot 6 osób |

**Akt III – jak działa (wdrożone):** statki nazywają się ARES-2, ARES-3, ARES-4… (`ColonySettings.ShipName`); ile osób leci
którym statkiem – `DeliverySettings → Newcomers By Delivery` (3, 3, 6). **Centrum kolonii** – segment bazy 9×9 z 8 złączami
(po 2 na bok), magazyn (jedzenie, woda, tlen, materiały, części, energia), kantyna, kwatery dowództwa (4 łóżka), +1 morale/sol;
klik otwiera panel bazy jak rakieta; wymaga warsztatu i kuchni. **Kosmoport** – płyta 12×12 z wieżą i instalacją paliwową
(kabel + rura, zużywa prąd i wodę); duży statek (od 6 osób, `Large Ship Crew`) ląduje tylko na nim, bez niego – obok bazy
z ryzykiem jak bez lądowiska; zwykłe dostawy wolą lądowisko. Nowe cele misji: „Rozładunek” (kontener dostawy pusty)
i „Produkcja pokrywa zużycie” (bilans zasobu na sol ≥ 0). **Czekanie na statek nie blokuje misji:** misja z „Continue
While Waiting” („Pierwsza dostawa”, „Sześcioro”), której zostało już tylko czekanie na statek (≥ 5 soli, `MissionSettings`),
przechodzi w tło – następna zaczyna się od razu, a ta kończy się sama po przylocie i rozładunku (panel misji: „W tle · …”).
W międzyczasie misje dla załogi: **„Życie w bazie”** (po pierwszej dostawie: siłownia, pokój relaksu, opcjonalnie pokój
relaksu poz. 2) i **„Wieczory na Marsie”** (po wyżywieniu kolonii: taras widokowy, opcjonalnie kino).

**Akt IV – jak działa (wdrożone):** od aktu IV na górnym pasku jest **poparcie Ziemi** (start 60%; + udane lądowania,
odkrycia, narodziny; − katastrofy, śmierci; powoli wraca do 50%), od aktu V **Fundusze**. Mapa ma 8×8 sektorów (po 24 pola).
**Stacja dronów** (Produkcja, wymaga centrum badań) buduje drony (2 na stację, +1 na poziom) – same lecą nad najbliższy
niezbadany sektor, krążą nad nim 6 h gry i odsłaniają znaleziska (dziwne skały, meteoryty, złoże diamentów, złoże aresytu;
jaskinia czeka na trzęsienie w akcie VI). **Garaż łazików poz. 2** buduje łazik ekspedycyjny – w panelu garażu wysyłasz go
do odkrytego znaleziska, pracuje tam 10 h i wraca z próbką. **Laboratorium astrobiologiczne** (segment bazy, obsada 1–2) bada
próbki; dziwna skała = ślad życia #1 i decyzja D2. **Decyzje** pojawiają się w oknie transmisji jako dwa przyciski (D1 przy
katastrofie ARES-2: pomnik z rufy → −40% materiałów z wraku, +0,5 morale/sol). Nowe cele misji: licznik (drony, sektory,
wyprawy, badania…) i sygnał fabularny.

**Akt V – jak działa (wdrożone):** od aktu V **Fundusze** (start 100 mln, budżet agencji co 30 soli = poparcie × 0,5);
każdy statek z Ziemi kosztuje 80 mln – przy braku Funduszy start przesuwa się (kolejna próba po 10 solach). ARES-5 (8 osób)
ląduje na kosmoporcie, a 0,3 sola później **wybucha zbiornik paliwa**: ofiary wśród przybyłych i przy rozładunku, 40% ładunku
przepada, kosmoport uszkodzony, 3 ogniska. **Pożar** gasi załoga (zadanie „Gaszenie pożaru”, do 3 osób, rozkaz: zaznacz i wskaż
ogień), blisko ognia traci się zdrowie. Po ugaszeniu decyzja D3. **Wiertnia głębinowa** (tylko przy odkrytym złożu diamentów,
kabel, operator) daje surowe diamenty; **szlifiernia** (segment, obsada) – szlifowane. **Eksport**: panel kosmoportu → kapsuła
zwrotna (do 10 kg, 12 mln/kg, koszt: energia i woda, co 4 sole). **Hotel Mars** (segment, 4 gości +3/poziom): co 20 soli prom
z turystami (opłata 15 mln + 1,5 mln/sol, zużywają jak załoga), goście spacerują po bazie, w nocy i w burzę siedzą w hotelu;
od drugiej grupy 25% szans na chorobę; decyzja D4 (VIP ponad limit).

**Akt VI – jak działa (wdrożone):** wiertnia odkłada urobek na miejscu (magazyn 8 kg); jej winda dowozi sama 30%, resztę:
**drony** w trybie transportu (przełącznik w panelu stacji; 0,6 kg na kurs) albo **kolej** (tory wiertnia–baza: 100% automatycznie, z **dworcem** +50%). **Diamenty w górach**: od misji 31 na płaskowyżu w górach (~155 m od lądowania) jest bogate złoże – wiertnia tam daje ×3, ale jej winda nie sięga bazy (cały urobek wywozi transport); misja 31 liczy tylko urobek z gór. Złoże pod bazą z aktu V zostaje jako małe. **Posterunek w górach** (w budowie): kable i rury mogą prowadzić do bazy albo do własnej sieci, w której jest źródło i odbiorca (panele, ujęcie wody obok wiertni) – w górach można stawiać też magazyny czy fabrykę robotów; wiertnia potrzebuje prądu i wody. Wiertnię obsługuje **robot** (nie astronauta): wolny robot sam do niej jedzie i zostaje na stałe (nie bierze innych prac), bez robota wiertnia stoi. Łazik ekspedycyjny nie wozi urobku. **Kolej na długiej trasie jest droga**: pierwsze 40 pól toru w normalnej cenie (0,06 materiału i 0,4 h na pole), każde dalsze ×6 kosztu i ×5 pracy – tory z bazy w góry (~160 pól) to ok. 46 materiałów i 256 h pracy, ale wożą cały urobek. **Ruda w górach**: razem z diamentami (od misji 31) geolodzy wskazują bogate złoże rudy na innym płaskowyżu. Stoi przy nim **kopalnia górska** (3×3, robot-operator, prąd 6/sol z kabla do bazy albo własnych paneli, 12 materiałów + 4 części, 40 h): 2 t/sol × 3 = 6 t/sol (z robotem 80% – ok. 4,8 t/sol), ruda zbiera się na miejscu (20 t) i wywożą ją kolej albo drony. Licznik misji 31 liczy tylko diamenty z gór. Kolej, winda wiertni i drony biorą tylko tyle, ile zmieści magazyn bazy (ruda: 4 t bez magazynu, magazyn +12/18/24 t) – reszta czeka w wiertni/kopalni (komunikat „Magazyn bazy pełny”), przepada dopiero, gdy zapełni się jej własny magazyn. **Trzęsienia ziemi**: pierwsze
w misji 33, jedno z kolejnych odsłania jaskinię (misja 36), potem losowo co ~45 soli (częściej przy większej liczbie wiertni,
decyzja D5 ×2 albo ×0,5); uszkadzają losowe budynki (30%, wzmocnione 5%), ranią ludzi na zewnątrz, czasem wzniecają pożar.
**Stacja sejsmiczna** ostrzega 8 h wcześniej (załoga chowa się). **Wzmocnienie** budynku – przycisk w panelu (po pierwszym
trzęsieniu). **Zdarzenia dodatkowe**: koniunkcja słoneczna (sol ~420–470, 14 soli bez transmisji), burza słoneczna (od sol 220,
co 90–150 soli: wszyscy do środka, promieniowanie na zewnątrz), meteoryty (od sol 160, co 120–200 soli), pierwsze dziecko
i rocznica katastrofy ARES-2 (transmisje).

**Akt VII – jak działa (wdrożone):** **wiertnia pierwiastka** przy złożu aresytu daje rudę, **rafineria** robi z niej aresyt,
**huta szkła** – szkło. **Kopuła** (12×12, szkło + aresyt) to osłonięte wnętrze: budynki w środku nie potrzebują kabli ani rur
(zasila je kopuła podłączona do bazy), trzęsienia uszkadzają je o połowę rzadziej, a mieszkańcy mają lepsze morale.
Tylko pod kopułą stawia się **domy** (6 łóżek) i **głęboki odwiert** (40 wody/sol; po 2 solach pracy odkrywa podziemne jezioro –
finał wątku życia). **Finał** (misja 43): 25 mieszkańców, 30 soli samowystarczalności (jedzenie, woda, tlen i energia na plusie),
3 domy pod kopułą i dodatnie Fundusze → pożegnanie Ziemi, ekran podsumowania ze statystykami i przycisk „Graj dalej” (gra bez końca).
| IV · Tajemnice Marsa | 210–300 | 19–24 | Centrum badań, drony i skany, łazik ekspedycyjny, ślad życia, diamenty i nowy pierwiastek; poparcie Ziemi |
| V · Rachunek | 300–390 | 25–30 | Duża rakieta – wybuch zbiornika paliwa przy rozładunku; Fundusze, wiertnia, szlifiernia, eksport, hotel |
| VI · Niespokojna planeta | 390–480 | 31–36 | Transport z dalekich złóż, trzęsienia ziemi (częstsze przy wierceniach), stacja sejsmiczna, jaskinia lawowa |
| VII · Pod kopułą | 480+ | 37–43 | Rafineria nowego pierwiastka, huta szkła, kopuły i domy, finał „Marsjanie” → gra bez końca |

**Decyzje fabularne** (5, wybór w oknie transmisji, zapisywane w grze): wrak ARES-2 – materiały czy pomnik; ogłosić ślad
życia od razu czy czekać; po pożarze – pomoc Ziemi czy sami; VIP ponad limit hotelu; wiercić pełną mocą czy ograniczyć.
**Poparcie Ziemi** (0–100, od aktu IV) wpływa na budżet; **Fundusze** (od aktu V) opłacają ładunek dostaw.

Łańcuch misji (panel w lewym górnym rogu: tytuł, podpowiedź, cele) – zaimplementowane akty I–II:

1. Prąd dla bazy – panele podłączone kablem (bateria opcjonalnie).
2. Woda – ekstraktor w dolinie, podłączony kablem i rurą.
3. Sypialnia.
4. Kuchnia i higiena – kuchnia (prysznice opcjonalnie).
5. Przed burzą – wiatrak i stacja meteo (najlepiej na wzniesieniu), oba podłączone kablem.
6. Ambulatorium – segment bazy.
7. Przygotowania na drugą misję – łóżka dla 7 osób i generator tlenu (oba opcjonalne), przylot statku.
8. Katastrofa – rozebrać wrak na materiały.
9. Trzy miesiące samotności – szklarnia i generator tlenu.
10. Własny przemysł – warsztat, garaż łazików, laboratorium i fabryka robotów (wszystkie podłączone kablem).
11. Lądowisko – gotowe na przylot pierwszej dostawy.
12. Bezpieczniejsze lądowania – lądowisko na poziomie 2.

**Fabuła – transmisje.** Historię opowiadają transmisje radiowe w oknie na dole ekranu (gra stoi, dopóki gracz nie
przeczyta; „Dalej”, stuknięcie w okno, Enter lub spacja). Mówią dwie postacie:
- **Marta Zielińska, dyrektor lotu (Kontrola Misji, Ziemia)** – główna narratorka całej gry; okno pokazuje opóźnienie sygnału (4–24 min).
- **Tomasz Nowak, dowódca drugiej misji** – odzywa się z lotu (po lądowaniu, przy kuchni, 2 sole przed przylotem),
  żeby jego katastrofa była dla gracza czymś osobistym. Nie jest głównym bohaterem: przeżyje albo zginie według przebiegu katastrofy.
- Później dochodzą (patrz `Docs/Scenariusz.md`): astrobiolożka z ARES-4 (akt IV) i dyrektor finansowy agencji (akt V).

Kolejność: lądowanie (gratulacje, kapsuły, prąd) → woda → sypialnia → kuchnia → przygotowania na drugą misję →
podejście do lądowania → katastrofa (kto zginął, kto przeżył – z prawdziwego przebiegu) → „jedzenia starczy wam na ok. X soli”
(liczone z zapasów) – szklarnia i tlen → warsztat i garaż łazików (wrak nie wystarczy, materiały z Ziemi są drogie) →
lądowisko (wnioski komisji) → ulepszenie lądowiska → pożegnanie Kontroli Misji po ostatniej misji. Presja czasu jest tylko w słowach – bez twardych terminów i kar.
Nazwy statków biorą się z nazwy misji (ARES-1 → druga misja ARES-2). Każda transmisja pojawia się raz na grę (zapis to pamięta).
Teksty i warunki są w danych (`Assets/Data/Story`), menu: Mars Colony → Dane: fabuła i transmisje.
Lektor czyta każdą wypowiedź (nagrania .ogg z efektem radia w `Assets/Audio/Voice`, ok. 2 MB): ElevenLabs, model
Multilingual v2 (Marta: głos „Alice”, Tomasz: „George”); zapasowo syntezator Piper offline („gosia”, „darkman”).
Nagrania z darmowego planu ElevenLabs nie mają licencji komercyjnej – przed wydaniem gry wygenerować je na płatnym planie. Wstawek z liczbami i imionami nagranie nie zna –
lektor mówi wtedy ogólniej („za kilka tygodni”), dokładna liczba jest w oknie. Muzyka cichnie, gdy ktoś mówi; osobny suwak „Głos”
w ustawieniach. Nagrania odświeża menu Mars Colony → Dane: głosy transmisji (tylko zmienione kwestie).

**Intro** (wdrożone): 8 kadrów komiksu – rok 2035, czworo z ARES-1 (Ewa, Adam, Marek, Lena), start, lot, za nimi leci ARES-2,
lądowanie. Lektor: Marta (głos „Alice”, bez efektu radia), napisy na dole, powolny najazd na kadry, „Pomiń” / Esc, stuknięcie – następny kadr.
Pokazuje się przed każdą „Nową grą” (spacja albo klik – następny kadr, „Pomiń” – od razu lądowanie), a także z przycisku „Intro” w menu. Kadry generuje n8n + Gemini
(`Tools/Cutscenes/generate_panels.py`), lektora ElevenLabs (`Tools/Cutscenes/generate_voice.py`), teksty w `Tools/Cutscenes/intro.json`;
dane w grze składa menu Mars Colony → Dane: intro i wstawki (`Assets/Data/Intro/Intro.asset`). Bez nagrań kadr trwa tyle, ile czytanie napisu.
**Wstawki** (wdrożone: katastrofa ARES-2, przylot ARES-3, ślady życia potwierdzone, wybuch zbiornika ARES-5, pierwsze trzęsienie, odkrycie jaskini, skamieniałości, finał): krótkie komiksy (2–4 kadry, lektor Marta) podpięte pod transmisję (`StoryBeat.cutscene`) –
lecą przed jej oknem, raz na grę (jak transmisja). Każda ma swój plik w `Tools/Cutscenes/` (pole `storyBeat` wskazuje transmisję).
Katastrofa nie pokazuje ofiar – kto zginął, mówi dopiero transmisja.
Przylot ARES-3: sygnał `delivery2_landed` (DeliveryManager zgłasza `deliveryN_landed` po każdym lądowaniu bez katastrofy),
transmisja `13b_Ares3Landed` bez kwestii – sama wstawka; gdy ARES-3 się rozbije, wstawki nie ma.
Ślady życia: wstawka przed `23_LifeConfirmed` (tylko gdy odkrycie potwierdzone; fałszywy alarm – bez wstawki).
Wybuch ARES-5: wstawka przed `26_Explosion` (sygnał `fire_started`); bez ofiar w kadrach – kto zginął, mówi komunikat w grze.
Pierwsze trzęsienie: wstawka przed `33_QuakeHit` (sygnał `quake_first`); kadry ogólne (szkody losowe – konkretne podaje komunikat), w kadrze 2 dudnienie `Touchdown`.
Jaskinia: wstawka przed `36_CaveFound` (sygnał `cave_found`) – dron nad zapadliskiem, zejście, tunel lawowy; bez ludzi, bo wyprawa łazikiem dopiero przed graczem.
Skamieniałości: wstawka przed `36_Fossils` (sygnał `fossils`, po zbadaniu próbki z jaskini) – łazik w tunelu, rdzeń skały, Nora przy mikroskopie.
Finał: wstawka przed `43_Farewell` (sygnał `finale`) – sol pierwszy, miasto pod kopułą, dzieci i Ziemia jako gwiazda, budowa drugiej kopuły; przesłanie „historia Marsjan dopiero się zaczyna”, bo po ekranie zakończenia gra toczy się dalej („Graj dalej”).
Wygląd Nory i innych postaci do kadrów: `Tools/Cutscenes/common.json` → `cast`.
Wstawki pokazują tylko to, co dzieje się w każdej rozgrywce: bez elementów opcjonalnych (np. kolei – transport urobku do wyboru), bez konkretnych ofiar i szkód. **Nora Berg jest postacią fabularną** (`CrewSettings.storyCharacters`): nie ginie – ani w katastrofie ARES-4, ani w wybuchu, chorobie, burzy czy z braku zasobów (zostaje przy 1 pkt zdrowia), chyba że umrą wszyscy inni.

Wrak (25 t materiałów, 8 części) i puste kapsuły (po 2 t) załoga rozbiera, gdy nie ma pilniejszej pracy albo gdy wskaże je gracz.

## Zasoby i produkcja

Cztery zasoby utrzymują załogę przy życiu, dwa pozwalają budować, a energia napędza prawie wszystko. Na starcie wszystko pochodzi z kapsuł i rakiety; cel pierwszego etapu to produkować więcej, niż się zużywa.

| Zasób | Na start z | Produkcja | Zużywają |
| --- | --- | --- | --- |
| Tlen | Butle (kapsuła A), recykling rakiety | Generator tlenu (elektroliza wody) | Załoga, wyjścia na zewnątrz |
| Woda | Zbiorniki (kapsuła A) | Ekstraktor lodu z gruntu (28,75 L/sol na poz. 1), recykling | Załoga, szklarnia, generator tlenu |
| Jedzenie | Racje (kapsuła A) | Szklarnia (z kompostownikiem +25%), hodowla grzybów, kurnik (jajka), hodowla ryb | Załoga |
| Energia | Ogniwa awaryjne rakiety | Panele słoneczne, wiatraki (dzień i noc, mocniej w burzy), później reaktor | Prawie każdy moduł |
| Materiały budowlane | Kapsuła B | Warsztat (z rudy: 1,2 t → 1 t/sol) | Budowa, kable, rury, tory, laboratorium |
| Ruda metali ziem rzadkich | – | Łaziki ze złóż (ok. 0,4 t na kurs), kopalnia w kraterze (4 t/sol – tyle co kilka łazików, torami do warsztatu) | Warsztat |
| Części zamienne | Zapas startowy | Tylko laboratorium (z materiałów: 0,3 t → 2 części/sol) | Naprawy awarii (bez części naprawa trwa dużo dłużej), ulepszenia, droższe budynki |

### Łańcuchy, które się zazębiają

- **Lód → woda → tlen.** Ekstraktor daje wodę, generator robi z niej tlen, ale zjada dużo energii.
- **Woda + energia + światło → jedzenie.** Szklarnia daje pierwsze plony dopiero po kilkudziesięciu solach, więc trzeba ją postawić wcześnie.
- **Kompostownik → szklarnia +25%.** Odpadów i nawozu nie ma (zrezygnowaliśmy). Kompostownik (2×2, kabel, bez obsługi)
  zwiększa plony **jednej** szklarni o 25% – dwie szklarnie potrzebują dwóch kompostowników (status „kompostownik +25%” /
  „bez: kompostownik (+25%)”). Hodowla grzybów robi jedzenie z wody i prądu (w ciemności – 3,5 kg/sol, pierwszy zbiór po
  5 solach), kurnik daje jajka (2 kg/sol) z wody i tlenu, a zwierzęta poprawiają nastrój całej załogi (+0,5 morale/sol).
- **Słońce i wiatr → energia → bateria.** W czasie burzy piaskowej panele dają prawie zero – przetrwanie zależy od baterii
  i wiatraków (na co dzień połowa mocy panelu, w burzy ×1,5).
- **Złoża / krater → ruda → warsztat → materiały → laboratorium → części.** Łaziki zbierają rudę ze złóż, a kopalnia w kraterze wydobywa
  jej dużo więcej i wysyła torami (wagonik) do warsztatu. Warsztat robi z rudy tylko materiały budowlane, a części zamienne
  robi wyłącznie laboratorium (z materiałów). Stali i huty nie ma (zrezygnowaliśmy).
- **Zasoby podstawowe** (każdy ma własny kafelek w górnym pasku): tlen, woda, jedzenie, energia, materiały, części, ruda.
  (Odpadów i nawozu już nie ma.)

Zasada przystępności: gracz widzi przy każdym zasobie stan i bilans na sol (np. „Woda 412 L, −3 / sol”) oraz ostrzeżenie, za ile soli się skończy.

## Załoga

Każdy astronauta to postać z imieniem, która może wykonać każde zadanie, ale w swojej specjalizacji robi to szybciej i lepiej. Przy trzech osobach czas pracy jest drugim najrzadszym zasobem po tlenie.

### Specjalizacje (propozycja)

| Specjalizacja | Bonus | Przykład |
| --- | --- | --- |
| Inżynier | Budowa i naprawy +25% | Szybciej naprawi ekstraktor po trzęsieniu ziemi |
| Botanik | Uprawy +30% | Większe plony w szklarni |
| Lekarz | Leczenie +40%, wolniejszy spadek morale załogi | Szybciej stawia na nogi po wypadku |
| Naukowiec | Badania i analiza +30%, naprawy elektroniki +15% | Odblokowuje nowe technologie |
| Pilot / operator | Jeździ łazikiem szybciej, odzysk ładunku +25% | Zbiera rozrzucony ładunek przed burzą |

Pierwsza ekipa to trzy z tych pięciu specjalizacji; dwie pozostałe mogą przylecieć z drugą ekipą. Kogo zaprosić, to kolejna decyzja gracza.

### Statystyki postaci

- **Zdrowie:** spada przy wypadkach, promieniowaniu i niedoborach. Zero oznacza śmierć.
- **Zmęczenie:** rośnie z każdą godziną pracy. Zmęczona osoba pracuje wolniej i częściej popełnia błędy.
- **Morale:** dąży do **średniej ważonej zadowolenia z pięciu potrzeb** (sen, jedzenie, higiena, rozrywka, praca – wagi
  z charakteru osoby). Potrzeba od 70 w górę daje pełne zadowolenie, do 10 – żadne. Premie i kary na sol (kwatery, budynki
  socjalne, tęsknota, niepochowane ciała, braki zasobów, potrzeba poniżej 30: −5/sol) przesuwają ten cel o 2× swoją wartość
  (np. tęsknota −3/sol → −6 punktów); morale co sol nadrabia połowę różnicy do celu (CrewSettings → „Dążenie morale”).
  Jednorazowe wstrząsy (śmierć kolegi, katastrofa, narodziny) działają chwilowo i z czasem wygasają.
  Morale wpływa na tempo każdej pracy
  (budowa, naprawy, szklarnia, warsztat): od 60 w górę normalnie (do +10% przy 100), poniżej 60 coraz wolniej, aż do połowy
  tempa przy 0. Opis zadania pokazuje wtedy „niskie morale (praca −X%)”.
- **Praca (0–100):** zadowolenie z pracy. Przy pracy zgodnej ze specjalizacją (inżynier buduje i naprawia, botanik uprawia
  i obsługuje produkcję, lekarz leczy) rośnie do 100, przy cudzej (np. botanik na budowie) spada do 35, przy pracy niczyjej
  (rozładunek, badania) dąży do 65, bez pracy – do 55 (3 punkty na godzinę). Dzieci jej nie mają.
- **Charakter:** każdy ma jedną potrzebę ważniejszą (waga ×1,6 w morale, spada ×1,3 szybciej – „Pedant”, „Smakosz”, „Śpioch”,
  „Dusza towarzystwa”, „Pracuś”) i jedną mniej ważną (×0,6, spada ×0,8 wolniej). Charakter wynika z imienia, więc postać
  fabularna ma zawsze ten sam.
  Morale podnoszą budynki socjalne – działają na całą kolonię, gdy są sprawne i mają prąd (pokój relaksu +1/sol,
  siłownia +0,5/sol, kino +2/sol, szkoła +1,5/sol).
  Budynki socjalne przyspieszają też odpoczynek całej załogi (zmęczenie znika szybciej): pokój relaksu +15%, siłownia +10%,
  kino +15%, taras widokowy +25%. Premie się sumują i rosną z poziomem budynku (najwyżej sen 2× szybciej).
  Panel bazy (klik w rakietę) pokazuje aktualną premię.

### Potrzeby i życie w bazie

Każdy astronauta ma cztery potrzeby (0–100): **sen**, **jedzenie**, **higiena**, **rozrywka**. Zaspokaja je w segmentach bazy:
sypialnia (śpi, 3 miejsca na piętro), kuchnia (je posiłek, zużywa jedzenie), prysznice (bierze prysznic, zużywa wodę), pokój relaksu
(ogląda telewizję). W rakiecie da się zrobić wszystko, ale gorzej i wolniej (koja, racje, chusteczki, książka).

- Gdy nie ma pracy, astronauci siedzą w bazie i robią coś dla siebie; gdy pojawi się zadanie, wychodzą.
- Gdy potrzeba spadnie za nisko (albo przyjdzie zmęczenie), astronauta przerywa pracę – chyba że wykonuje rozkaz gracza.
- Potrzeby (i praca) składają się na morale – patrz wyżej. Liczy się też, gdzie astronauta śpi.
- **Długi pobyt na Marsie** (liczony osobno od przylotu każdej osoby): rozrywka spada coraz szybciej – ×1,5 po 100 solach,
  do ×2,5 po 300 solach – a tęsknota za Ziemią obniża morale (−1/sol po 100 solach, do −3/sol). Równoważą ją budynki socjalne.
- **Higiena:** w rakiecie (chusteczki) da się ją podnieść najwyżej do 50. Prysznice obsługują 4 osoby na poziom (12 na poz. 3);
  gdy mieszkańców jest więcej, prysznic trwa dłużej, a higiena spada szybciej (do ×2). Ostrzeżenie: „Prysznice: X osób, miejsca dla Y”.
- Segmenty bazy są połączone – w środku astronauta przechodzi bez skafandra; na zewnątrz wychodzi najbliższym wejściem.
- Klik w bazę pokazuje panel „co robi załoga”: kafelki z awatarem, bieżącą czynnością i paskami potrzeb.

Załoga sama dzieli się pracą: najpierw zadania, którymi nikt się nie zajmuje; przy jednym zadaniu samodzielnie pracują najwyżej 2 osoby (3 przy większej załodze), więcej tylko na polecenie gracza.

Gracz przydziela zadania ręcznie albo oznacza zadania jako **priorytet** (np. „najpierw prąd”), a postacie same biorą się za kolejne prace.

**Priorytety:** przycisk „Zadania” (obok „Budowa”) otwiera listę prac załogi – budowy, naprawy, czyszczenie paneli, ulepszenia,
kable i rury, rozbiórki, rozładunek kapsuł – z przyciskiem „Priorytet” przy każdej. To samo w panelu budynku („Oznacz jako priorytet”),
gdy budynek ma naprawę, czyszczenie albo ulepszenie. Zadanie z priorytetem: wolni astronauci i ci przy zwykłej pracy przechodzą do niego
najpierw (może pracować pełna obsada, np. 3 osoby przy budowie), roboty też biorą je jako pierwsze. Priorytet znika sam po zakończeniu zadania.

### Choroby, kontuzje i leczenie

- **Kontuzje** zdarzają się przy pracy (budowa, naprawy, rozładunek, praca w hali): ok. 0,15% na godzinę pracy, u zmęczonego do 2,5× częściej.
  Lekkie: skręcona kostka, rozcięta dłoń; poważne: złamana ręka, uraz głowy (od razu −30/−40 zdrowia).
- **Choroby** przychodzą losowo: ok. 1,2% na sol na osobę, 2× częściej przy brudzie (higiena < 30) i 2× przy brakach jedzenia, wody albo tlenu.
  Lekkie: przeziębienie, zatrucie pokarmowe; poważna: zapalenie płuc od pyłu.
- **Chory nie pracuje** (karta: „Choroba: … – nie pracuje”). Idzie do **łóżka w ambulatorium**: leży, ma opiekę (posiłki, mycie, sen),
  zdrowie mu nie spada. Leczenie trwa 18–110 godzin; tempo: bez obsługi ×0,5, z obsługą ok. ×1,5–3 (lekarz +40%, wyższy poziom szybciej).
- **Bez łóżka** (brak ambulatorium albo wszystkie zajęte) choruje w bazie: lekkie mijają powoli (×0,3), poważne nie mijają wcale,
  a zdrowie spada (2–7 na sol) – poważna choroba bez leczenia może zabić. Ciężej chory może zająć łóżko lżej chorego.
- Ostrzeżenia: „X: złamana ręka – brak wolnego łóżka w ambulatorium” / „– zbuduj ambulatorium”. Panel ambulatorium pokazuje łóżka i pacjentów.
- Liczby są w `Assets/Data/Crew/MedicalSettings`. Skróty testowe: F9 – zaznaczony choruje / ma wypadek, F10 – zaznaczony umiera.

### Śmierć i cmentarz

- Śmierć jest ostateczna. Ciało zostaje tam, gdzie astronauta zmarł. **Niepochowane ciało obniża morale wszystkich** (−2 na sol za każde, najwyżej 3).
- Bez cmentarza ciała nie zostają w bazie: kto zmarł w środku (baza, hala) albo leży tuż przy bazie, tego załoga **wynosi poza bazę**
  („Wynieś ciało”: przygotowanie 0,5 h i przeniesienie) na miejsce dla zmarłych po drugiej stronie rakiety niż segmenty – ciała leżą
  tam w rzędzie i czekają na cmentarz (wciąż obniżają morale). Ciała daleko w terenie zostają, gdzie są.
- Gdy stoi **cmentarz** z wolnym miejscem, na tablicy zadań pojawia się „Pochówek”: astronauta przygotowuje ciało (0,5 h), niesie je
  na cmentarz i chowa (2 h). Pojawia się grób z nagrobkiem, a cała załoga dostaje +3 morale (pożegnanie).
- Cmentarz ma 3 poziomy po 12 miejsc: groby w ziemi, nisze w ścianie kolumbarium, nisze przy pawilonie pamięci.
  Pełny cmentarz – trzeba go ulepszyć albo zbudować kolejny.
- Ofiary katastrofy statku (ciał nie odnaleziono) są upamiętnione na pomniku – panel cmentarza wymienia pochowanych i upamiętnionych.

### Narodziny i dzieci

W każdym półroczu (180 soli) rodzi się **1 dziecko na każde 10 mieszkańców**: przy 10 osobach 1 dziecko, przy 20 – 2,
przy 30 – 3 itd. Dziecko przychodzi na świat w losowym momencie półrocza (pod koniec szansa rośnie, więc limit zwykle się
wypełnia), ale tylko wtedy, gdy średnie morale jest co najmniej 40 i niczego nie brakuje (tlen, woda, jedzenie).
Narodziny podnoszą morale wszystkich o 5.
- Dziecko je, śpi, myje się i bawi w bazie (zużywa połowę racji), ale nie pracuje: nie bierze zadań, nie da się go przydzielić
  do budynku, a rozkaz gracza może je tylko przeprowadzić albo wysłać do kuchni, sypialni itp.
- Po ok. **360 solach** (rok marsjański to ok. 670 soli, ale gra skraca dorastanie) dziecko staje się dorosłym członkiem kolonii
  z wybranym zawodem i pełną racją. **Szkoła przyspiesza dorastanie o 50%.** W panelu szkoły wybierasz każdemu dziecku
  przyszły zawód (kliknięcie zmienia zawód po kolei); jeśli nikt nie wybierze, zawód jest losowy.
- Karta postaci pokazuje „Dziecko · dorasta X%”; panel bazy liczy dzieci osobno.
- Dzieci liczą się do liczby mieszkańców (odblokowania: hodowla ryb od 6, kino od 8). Szkoła odblokowuje się po narodzinach pierwszego dziecka.

### Centrum badań naukowych i drzewko badań

Duży budynek na zewnątrz (6×6 pól, kabel, 12 kWh/sol), jeden na kolonię, od laboratorium i 8 mieszkańców.
Obsługa do **5 osób**; poziom 2 dokłada drugie piętro (do 8 osób), poziom 3 – trzecie piętro z obserwatorium (do 12 osób).
Żadna specjalizacja nie bada szybciej.
- Gracz wybiera w panelu centrum **jedno badanie naraz**. Postęp to osobo-sole pracy obsady (z jej wydajnością),
  więc więcej osób = szybciej. Postęp rozpoczętego badania nie przepada przy zmianie wyboru. Bez wyboru centrum nie bada.
- **Gałęzie** (każda: poziom I → II → III, kolejny wymaga poprzedniego): energia, tlen, woda, jedzenie, materiały, części.
  Premie do całej produkcji danego zasobu: **+3% / +5% / +10%** (razem +18%).
- Tempo (celowo wolne): poziom I = 150 osobo-soli (ok. 30 soli przy 5 osobach), II = 225 (45 soli), III = 300 (60 soli).
- **Badania jednorazowe** (po poziomie I gałęzi, 120 osobo-soli): +500 kg jedzenia, +20 t materiałów, +10 części,
  +300 L wody, +80 kg tlenu. Nadmiar ponad magazyn przepada.
- Dane: `Assets/Data/Research/` (ScriptableObject „Badanie”), lista w `ResearchManager` na scenie; zapis gry pamięta
  ukończone badania, postęp i bieżące badanie.

### Obsługa budynków

Niektóre budynki działają tylko z przydzieloną obsługą: **szklarnia 1–3 osoby**, **warsztat 1–2 osoby** (później kolejne).
Gracz przydziela ludzi w panelu budynku (albo zaznacza astronautę i klika budynek). Przydzielony pracuje w budynku
cały dzień i przerywa tylko na potrzeby (sen, jedzenie...) – wtedy produkcja spada. Produkcja i zużycie rosną z liczbą osób
na miejscu (szklarnia: 1 z 3 = 1/3 plonów), a specjalizacja daje bonus (botanik w szklarni +30%, inżynier w warsztacie +25%).
Poniżej minimum budynek stoi. Zepsuty budynek przydzieleni naprawiają sami. Astronauci bez przydziału zajmują się budową
i resztą prac.

### Panel załogi i rozkazy

Klik w rakietę albo Centrum kolonii (także przycisk „Załoga” na dole i klawisz C) otwiera panel **„Załoga – co robi i rozkazy”**:
kafelek każdej osoby z portretem, bieżącą czynnością, przydziałem (np. „przydział: Szklarnia”), paskami potrzeb, pracy, zdrowia i morale.
- Klik w kafelek otwiera **szczegóły osoby**: duży portret (CrewSettings → Portrety: plik nazwany imieniem i nazwiskiem; dzieci
  i osoby bez zdjęcia – stały wybór z puli; bez portretów – inicjały), charakter, zawód z premiami, wszystkie paski z liczbami
  i dopiskami (zadowolenie, waga z charakteru, czy pracuje w zawodzie), rozbicie morale (średnia z potrzeb, premie i kary, cel)
  oraz **listę zadań z tablicy** (budowa, naprawy, ulepszenia, rozładunek, pochówek...). „← Wróć do listy załogi” wraca do kafelków.
- Wybrane zadanie to **rozkaz** – priorytet tej osoby: idzie od razu (pilną potrzebę, np. sen z wyczerpania, najpierw kończy),
  przerywa tylko na potrzeby i do rozkazu wraca. Nie przejmuje jej podział pracy ani przydział do budynku.
- Po wykonaniu komunikat „rozkaz wykonany – wraca do pracy: Szklarnia” i osoba wraca do swojej pracy.
- „Odwołaj rozkaz” – od razu wraca do swojej pracy; „Pokaż na mapie” – zaznacza astronautę.
- Chorzy i dzieci nie dostają rozkazów; w burzę rozkaz na zewnątrz czeka. Rozkazy nie są zapisywane w zapisie gry.

## Budowa

Baza to połączone segmenty (wnętrze, bez skafandra), a na zewnątrz stoją instalacje połączone z bazą kablami, rurami i torami.

### Segmenty bazy (wnętrze)

Rakieta ma 4 złącza. Każdy dobudowany segment podpina się do wolnego złącza i sam wnosi 3 nowe złącza, więc baza rośnie
łańcuchem w dowolną stronę. W środku płyną prąd i woda – segmentów nie trzeba łączyć kablami. Segmenty mają okna.

**Segmenty bazy wokół rakiety to tylko budynki mieszkalne**: sypialnia, kuchnia, prysznice, pokój relaksu, siłownia,
ambulatorium. Każdego typu można mieć tylko jeden – wyjątkiem są sypialnie (marsjańskie wieżowce: 3 osoby na piętro,
pięter tyle, ile poziom danej sypialni – do 10).
Budynki produkcyjne i magazyny (szklarnia, warsztat, generator tlenu, recykler wody, magazyny) stoją osobno na zewnątrz
i łączy się je z bazą kablem/rurą. Nie mają łącznika do bazy – mają własną śluzę wejściową (przedsionek z drzwiami). Ludzie chodzą do nich do pracy (pracują w środku hali) i wracają do bazy jeść, spać
i odpoczywać. Kto w chwili burzy jest w hali, zostaje i pracuje; na zewnątrz nikt nie wyjdzie.

| Segment | Co daje |
| --- | --- |
| Sypialnia | Sen dla 4 osób, kwatery do celu etapu |
| Kuchnia | Posiłki (zużywa jedzenie) |
| Prysznice | Higiena (zużywa wodę) |
| Pokój relaksu | Rozrywka; duża kopuła 6×6 pól |
| Generator tlenu | Tlen z wody, duże zużycie energii (na zewnątrz: kabel + rura) |
| Szklarnia | Na zewnątrz (kabel + rura). Stałe plony (bez czekania na zbiory; w szklarni widać, jak rośliny rosną i są zbierane). Jeden pracownik = 3,7/sol, czyli jedzenie dla ok. 2 osób (osoba je 1,6/sol); wymaga obsługi (1–3 osoby). Większa od innych segmentów: 4×8 pól (długi przeszklony tunel) |
| Warsztat | Na zewnątrz (kabel; rudę dowożą łaziki). Z rudy robi materiały budowlane (części zamienne robi laboratorium), wymaga obsługi (1–2 osoby). Duży: 4×8 pól (hala z bramą, biuro z oknami) |

Nowe segmenty (rozbudowa):

| Segment | Co daje |
| --- | --- |
| Siłownia | Trening: rozrywka, morale i trochę zdrowia (mięśnie słabną przy niskiej grawitacji) |
| Ambulatorium | Łóżka dla chorych i rannych: 1 na poziomie 1, +1 z każdym poziomem ambulatorium (do 5). Obsługa 1–2 osoby (lekarz +40%) – leczenie w łóżku szybsze; cała załoga szybciej wraca do zdrowia (do ×2,5) |
| Cmentarz (na zewnątrz, 6×6) | Bez prądu. 12 grobów, poz. 2 – kolumbarium (+12 nisz), poz. 3 – pawilon pamięci i druga ściana (+12 nisz); załoga przenosi tu i chowa zmarłych; pomnik upamiętnia ofiary katastrof. Cmentarza z grobami nie da się rozebrać |
| Magazyn rudy | +12 t miejsca na rudę (baza bez magazynu mieści 4 t) |
| Magazyn jedzenia | Chłodzona spiżarnia: +400 kg jedzenia (rakieta mieści 300 kg) |
| Hodowla ryb (na zewnątrz, 6×6) | 6 jedzenia/sol na pracownika (1–2 os.), ale 40 wody/sol (ok. 2 ekstraktory) + prąd; od 6 mieszkańców |
| Taras widokowy (segment bazy, 6×6) | Szklana kopuła na podniesionej podłodze: ławki, rośliny, teleskop. Czynność „podziwia widok” (rozrywka, dużo morale), +1,5 morale/sol dla całej kolonii; dostępny, gdy pokój relaksu ma poziom 2; jeden na bazę |
| Kompostownik (na zewnątrz, 2×2) | Kabel; bez obsługi. Każdy działający kompostownik daje +25% plonów jednej szklarni |
| Hodowla grzybów (na zewnątrz, 4×4) | Kabel + rura. Hala bez okien: 4 L wody → 3,5 kg jedzenia/sol, pierwszy zbiór po 5 solach; obsługa 1–2 os. (botanik) |
| Kurnik (na zewnątrz, 4×4) | Kabel + rura (woda, tlen). Kury pod szklaną kopułą: 3 L wody + 0,5 kg tlenu → 2 kg jedzenia (jajka) na sol, +0,5 morale/sol dla wszystkich; obsługa 1 os. |
| Recykler wody | Woda z prądu (odzysk z pryszniców i kuchni), odciąża ekstraktor |
| Laboratorium (na zewnątrz, 4×4; dawniej „Centrum badań”) | Laboratoria i drukarki 3D: z materiałów robi części zamienne (2/sol przy pełnej obsadzie, 1–2 osoby, inżynier +25%). Jedyne stałe źródło części. Kabel. Koszt bez części (3 t materiałów) |
| Kino (4×4) | Wieczorny seans: rozrywka; +2 morale/sol dla całej kolonii; jedno na kolonię, od 8 mieszkańców |
| Szkoła | +1,5 morale/sol; dzieci dorastają o 50% szybciej; wybór zawodu dla dzieci; jedna na kolonię, od narodzin pierwszego dziecka |

### Menu budowy i odblokowywanie

Menu ma zakładki: **Energia, Życie, Żywność, Załoga, Produkcja, Logistyka, Sieci**. Budynek odblokowuje się, gdy stoją
wymagane budynki (zablokowana karta jest szara z opisem „Wymaga: …”, a po odblokowaniu gra ogłasza „Odblokowano: …”):

| Budynek | Wymaga |
| --- | --- |
| Panele, Sypialnia | – (od początku) |
| Bateria, Ekstraktor wody, Lądowisko | Panele |
| Generator tlenu, Szklarnia | Ekstraktor wody |
| Kuchnia | Sypialnia |
| Prysznice | Sypialnia + Ekstraktor wody |
| Pokój relaksu | Sypialnia + Prysznice + Kuchnia |
| Siłownia | Sypialnia + Prysznice |
| Ambulatorium | Sypialnia + Kuchnia |
| Recykler wody | Prysznice + Ekstraktor wody |
| Warsztat | Sypialnia + Panele |
| Magazyn rudy, Garaż łazików, Laboratorium | Warsztat |
| Centrum badań naukowych | Warsztat + Garaż łazików + Laboratorium + Fabryka robotów + co najmniej 8 mieszkańców |
| Magazyn jedzenia | Kuchnia |
| Zbiornik tlenu | Ekstraktor wody |
| Fabryka robotów | Garaż łazików |
| Hodowla ryb | Szklarnia + ekstraktor wody + co najmniej 6 mieszkańców |
| Kompostownik | Szklarnia |
| Hodowla grzybów, kurnik | Szklarnia |
| Taras widokowy | Pokój relaksu poz. 2 |
| Wieża ciśnień | Ekstraktor wody |
| Kino | Pokój relaksu + co najmniej 8 mieszkańców |
| Szkoła | Sypialnia + Kuchnia + narodziny pierwszego dziecka |
| Stacja meteo | Panele + Bateria |
| Wiatrak | Panele |
| Kopalnia | Warsztat na poziomie 2 |

### Łaziki i złoża rudy

Na początku rudę zbierają łaziki, a kopalnia w kraterze przychodzi później (warsztat poz. 2).
- Po wylądowaniu złoża rudy (po 4–8 t) są na całej mapie: 16 w okolicy lądowania (12–60 pól), dalej mniej więcej jedno
  na kwadrat 40×40 pól (bez gór – tam jest osobne bogate złoże – i bez kraterów). Złoża się wyczerpują, więc łaziki
  jeżdżą coraz dalej, a kurs trwa coraz dłużej.
- Łazik jedzie powoli (2,5 m/s, wolniej niż pieszy astronauta): przy złożu ok. 30 m od bazy przywozi ok. 0,4 t/sol,
  przy 100 m ok. 0,14 t/sol. Warsztat zużywa 1,2 t/sol, dlatego opłaca się mieć kilka łazików.
- Łazik buduje się w warsztacie albo w garażu łazików (klik w budynek → „Zbuduj łazik”): koszt płacony od razu.
  W warsztacie składanie idzie tylko z obsługą, garaż składa sam (bez obsługi). Pierwszy łazik jest w cenie garażu –
  zaczyna się składać sam zaraz po zbudowaniu (gdy garaż ma prąd). Limit: 3 łaziki na warsztat, garaż dodaje 2
  (ulepszony 3 / 4).
- Łaziki zaczynają zbierać rudę same, od razu po złożeniu – nic nie trzeba włączać. **Magazyn rudy nie jest potrzebny**:
  bez niego ruda trafia do rakiety (4 t), a magazyn tylko zwiększa limit rudy (+12 t, ulepszony ×1,5 / ×2).
- Łazik sam jeździ do najbliższego złoża (rozkładają się po różnych złożach), ładuje rudę, wraca do warsztatu lub garażu
  i oddaje ją do magazynu. Zużywa prąd w czasie jazdy; bez prądu staje, w burzę wraca do bazy, przy pełnym magazynie rudy czeka.

### Magazyny

Jedzenie, woda, tlen, ruda i energia mają ograniczone miejsce: rakieta mieści 300 kg jedzenia, 500 L wody, 120 kg tlenu i 4 t rudy.
Więcej wody zmieści **wieża ciśnień** (+800 L), stojąca osobno i połączona z bazą rurą.
Co się nie zmieści (rozładunek dostawy, łazik z rudą), przepada – gra mówi, ile przepadło i jaki magazyn zbudować.
Dostawa co 90 soli przywozi więcej, niż zmieści sama rakieta, więc magazyny trzeba postawić wcześniej.

### Łaziki transportowe

Fabryka robotów buduje też łaziki transportowe (do 2 na fabrykę). Gdy astronauta albo robot ma iść dalej niż ok. 25 m
(np. na daleką budowę), wolny łazik podjeżdża, zabiera go – i innych czekających w tym samym miejscu, jadących w to samo
miejsce (do 3 pasażerów) – i wysadza przy celu, po czym wraca do fabryki. Bez wolnego łazika idzie się pieszo.
W burzę łaziki nie jeżdżą. Gracz nic nie musi klikać.

### Roboty

Fabryka robotów (po garażu łazików) składa roboty, gdy ma obsługę. Robot sam bierze z tablicy zadań budowę, ulepszenie,
układanie kabli i rur, naprawy i czyszczenie paneli. **Pracuje także w czasie burzy piaskowej** (ludzie wtedy siedzą w bazie),
nie je i nie śpi, ale zużywa prąd i pracuje trochę wolniej niż człowiek (80%). Limit: 4 roboty na fabrykę.

### Instalacje na zewnątrz i sieci

| Instalacja | Najlepszy teren | Połączenie z bazą |
| --- | --- | --- |
| Panele słoneczne | Wzniesienia (do 150%, w dolinie ~60%) | Kabel |
| Bateria | Dowolny | Kabel (węzeł: panele → bateria → baza) |
| Wiatrak | Wzniesienia (jak panele) | Kabel; 2×2 pola, prąd dzień i noc: 9 kWh/sol (połowa średniej panelu), w burzy i cyklonie ×1,5 (13,5 kWh/sol); koszt 2 t materiałów + 1 część (panel: 1 t) |
| Ekstraktor wody | Dno doliny (do 150%, na równinie 40%) | Kabel (prąd) + rura (woda) |
| Kopalnia | Tylko krater (do 150%) | Kabel (prąd) + tory **do warsztatu** (ruda, wagonik); 4 t rudy/sol; dostępna od warsztatu poz. 2 |
| Warsztat | Dowolny (4×8) | Kabel; tory z kopalni przyjmuje, ale ich nie wymaga (rudę dowożą też łaziki) |
| Lądowisko | Płaski teren | –; płyta 10×10 pól |
| Stacja meteo | Najlepiej wzniesienie | Kabel; alarm ok. 3 h przed burzą (na wzniesieniu do 4 h, w dolinie krócej), prognoza burzy o 3 sole wcześniej i burza krótsza o 1 sol (min. 1 sol) |
| Garaż łazików | Dowolny | Kabel (ładowanie); pierwszy łazik w cenie garażu (składa się sam), kolejne zleca się ręcznie (bez obsługi); +2 łaziki, baza dla łazików |
| Zbiornik tlenu | Dowolny (4×4, kula na nogach, ok. 8 m – podobny do wieży ciśnień) | Rura (tlen płynie rurami); +400 kg tlenu (rakieta mieści 120 kg) |
| Wieża ciśnień | Dowolny (4×4, ok. 8,6 m wysokości) | Rura; +800 L wody (rakieta mieści 500 L) |
| Fabryka robotów | Płaski teren | Kabel; obsługa 1–2 osoby, składa roboty (do 4 na fabrykę) |

- Instalacja niepodłączona do bazy stoi („niepodłączony – poprowadź kabel do bazy”), a bateria bez kabla nie daje magazynu.
- **Budynki stykające się ścianami są połączone bez kabla i rury** – prąd, woda i tlen przechodzą z budynku na budynek
  (np. garaż postawiony przy podłączonym warsztacie od razu ma prąd). Wystarczy wspólna krawędź pola, sam narożnik nie wystarcza.
- Połączenie można prowadzić przez inne budynki tego samego rodzaju sieci (np. panel → panel → bateria → baza).
- Kładzenie: „klik źródło → klik cel”, trasa sama omija budynki; koszt = materiały za każde pole trasy, a załoga układa je pole po polu (działa po ułożeniu całości).
  Wybranie dwóch połączonych już budynków pozwala zlecić rozbiórkę połączenia (zwrot połowy kosztu).
- Przy stawianiu instalacji teren pokazuje kolorową mapę wydajności, a pasek akcji – procent w wybranym miejscu.
- Instalacje na zewnątrz mogą stać na łagodnych zboczach, segmenty bazy – tylko na płaskim.
- Ludzie, roboty i łaziki wchodzą na zbocza do 45° (zbocza doliny mają miejscami 37–45°), więc do dna doliny schodzą
  prosto, bez obchodzenia jej naokoło.
- Kable i rury leżą na powierzchni (kabel na gruncie, rura na podporach) i podążają za rzeźbą terenu.
- **Skrzyżowania z torami:** rura nad torami wznosi się na mostek (ok. 1 m, wyższe podpory po obu stronach toru, żadnej podpory
  na torach), kabel chowa się pod podkłady. Wagonik przejeżdża pod rurą.
- **Wagonik:** podwozie z kołami (kręcą się w czasie jazdy), pomarańczowa skrzynia lejowa, zderzaki, lampka. Jedzie pełny
  od nadawcy (bryły rudy z kopalni) i wraca pusty; stoi, gdy nadawca nie pracuje.
- Mapa ma 192×192 pola (złoża rudy, kratery i wzgórza rozsiane szerzej).
- **Każda gra ma inną mapę** (losowe ziarno przy starcie i przy nowej grze; zapis gry pamięta ziarno, więc wczytana gra
  ma tę samą mapę). Każda mapa zawsze ma:
  - płaskie miejsce na rakietę i pierwsze moduły w środku,
  - dolinę z wodą blisko bazy (oś doliny 25–35 m od rakiety; żaden krater jej nie przecina),
  - co najmniej 2 wzgórza 25–45 m od bazy (panele, wiatraki) i 2 kratery 30–60 m od bazy, o promieniu od 5 m (kopalnia),
  - resztę wzgórz i kraterów w losowych miejscach (ich liczba też się trochę zmienia), inne kamienie i złoża rudy.

### Rozbiórka

- Panel budynku ma przycisk „Rozbierz” (drugie kliknięcie potwierdza). Budynek od razu przestaje działać, a załoga go rozbiera
  (połowa czasu budowy) i odzyskuje 50% kosztu budowy i opłaconych ulepszeń; po rozbiórce pola są wolne.
- Połączenia rozbieranego budynku znikają od razu z takim samym zwrotem.
- Panel budynku pokazuje też jego kable, rury i tory – każde można rozebrać osobno (załoga zwija je pole po polu, zwrot 50%;
  nieukończone połączenie znika od razu z pełnym zwrotem).
- Nie da się rozebrać rakiety, segmentu, do którego podpięte są dalsze segmenty, ani lądowiska ze statkiem.

### Poziomy budynków

**Każdy budynek ulepsza się osobno** – także segmenty połączone z bazą (sypialnie, kuchnia, prysznice, ambulatorium…)
i sama rakieta: klik w budynek → „Ulepsz”. Nie ma wspólnego poziomu bazy. Większość budynków ma 3 poziomy, wyjątki:
- **Sypialnie rosną w górę:** każdy poziom sypialni to kolejne piętro, na piętrze mieszkają **3 osoby**, najwyżej
  **10 pięter** (30 osób w jednej sypialni) – marsjańskie wieżowce. Koszt rośnie z wysokością (poz. 2: 2 t materiałów, 10 h …
  poz. 10: 6 t, 3 części, 26 h).
- **Ambulatorium** ma 5 poziomów: +1 łóżko dla chorych na poziom (1 → 5) i szybsze leczenie (×1,3 / ×1,6 / ×1,8 / ×2).
- **Rakieta** ma 3 poziomy: lepszy recykling tlenu i wody (×1,3 / ×1,6).

Ulepszenie kosztuje materiały i części, a potem załoga (albo robot) pracuje przy nim jak przy budowie (budynek działa dalej).
Poziomy 2 i 3:

| Budynek | Co daje wyższy poziom |
| --- | --- |
| Panele, ekstraktor, generator tlenu, szklarnia, kopalnia, warsztat, hodowla ryb, recykler wody, laboratorium | Produkcja ×1,3 / ×1,6 (panele ×1,35 / ×1,7) |
| Bateria, magazyn rudy, magazyn jedzenia, zbiornik tlenu, wieża ciśnień | Magazyn ×1,5 / ×2 |
| Sypialnia | Poziom = liczba pięter, 3 osoby na piętro (do 10 pięter) |
| Habitat | 8 / 10 miejsc |
| Kuchnia, prysznice | Czynności ×1,3 / ×1,6 szybciej |
| Pokój relaksu, kino | Czynności ×1,3 / ×1,6 szybciej, morale kolonii ×1,25 / ×1,5 |
| Siłownia | Czynności ×1,3 / ×1,6 szybciej, morale kolonii ×1,5 / ×2 |
| Szkoła | Morale kolonii i tempo dorastania dzieci ×1,25 / ×1,5 |
| Ambulatorium | +1 łóżko dla chorych na poziom, leczenie ×1,3 / ×1,6 / ×1,8 / ×2 (do poz. 5) |
| Rakieta | Recykling tlenu i wody ×1,3 / ×1,6 |
| Stacja meteo | Prognoza 4 / 5 soli wcześniej, burza krótsza o 1,3 / 1,7 sola |
| Centrum badań naukowych | Kolejne piętro: obsada 8 / 12 osób, awarie −25% / −50% |
| Garaż łazików | +1 / +2 łaziki |
| Fabryka robotów | +1 / +2 roboty i łaziki transportowe, składanie ×1,3 / ×1,6 szybciej |
| Lądowisko | Mniejsza szansa na twarde lądowanie i katastrofę (tabela w „Dostawy z Ziemi”) |

Każde ulepszenie zmniejsza też szansę na awarię (−25% / −50%).

**Wygląd poziomów.** Każdy budynek ma co najmniej 3 poziomy, a każdy poziom wyraźnie zmienia jego sylwetkę widzianą z góry
(części dopasowują się do kształtu dachu i nie wystają poza budynek):
- **poziom 2 – rozbudowa:** nadbudówka na dachu (kabina z oknami, drzwiami i wywietrznikami; na krzywym dachu na podeście
  z nogami), barierka dookoła płaskiego dachu z drabiną po ścianie, maszt z czerwonym światłem, klimatyzator,
- **poziom 3 – pełne wyposażenie:** duże białe radiatory (skrzydła w kształcie V), kratownicowa wieża łączności z anteną
  satelitarną i światłem, zadaszenie z paneli słonecznych, reflektory na słupach przy budynku,
- **poziom 4–5** (ambulatorium): ogródek pod szkłem na dachu, potem duża antena na wieżyczce,
- **instalacje i budynki szklane** (panele, bateria, ekstraktor, szklarnia, taras, kurnik, wieże...): wyposażenie stoi na wolnym
  gruncie dookoła – szafa sterownicza, lampy, maszt, potem wieża łączności i reflektory,
- **rakieta:** poz. 2 – zbiorniki recyklingu przy płycie, poz. 3 – wieża serwisowa z ramieniem i reflektor,
- **lądowisko:** poz. 2 – światła podejścia, kabina kontroli lotów, reflektor; poz. 3 – maszty z reflektorami, wieża radaru, zbiorniki paliwa,
- **cmentarz:** poz. 2 – kolumbarium, poz. 3 – pawilon pamięci z wiecznym zniczem i druga ściana nisz,
- **sypialnia:** każdy poziom to kolejne piętro.
Podgląd wszystkich budynków na poziomach 1–3: Mars Colony → Grafika: galeria poziomów (arkusze w Builds/Gallery).

**Detale przy budynkach.** Przy ścianach leży nawiany czerwony pył (płaskie kopczyki regolitu), a pod ścianami, z dala od wejścia,
stoją skrzynie, butle z gazem i rura z zaworem wchodząca w ścianę. Generuje je ten sam skrypt co wygląd poziomów (część „Details”).

**Światła nocą.** Po zmroku (i w ciemnej burzy) okna budynków i nadbudówek świecą ciepłym światłem, okna rakiety i lampy
jaśnieją, a szklarnia lekko się żarzy na zielono – płynnie według jasności dnia (NightLights obok DayNightCycle,
ustawienia: Mars Colony → Grafika: światła nocą).

## Zagrożenia i zdarzenia

Głównym przeciwnikiem jest planeta. Większość zdarzeń gra zapowiada z wyprzedzeniem, żeby gracz zdążył się przygotować; bez ostrzeżenia przychodzą tylko awarie i trzęsienia ziemi.

| Zdarzenie | Ostrzeżenie | Skutki | Jak się przygotować |
| --- | --- | --- | --- |
| Burza piaskowa | Prognoza 2–3 sole; alarm „nadciąga” – bez stacji meteo 0,5 h, ze stacją ok. 3 h (na wzniesieniu do 4 h): załoga rzuca pracę i biegnie do bazy albo najbliższej hali | Średnio 2 razy w miesiącu, trwa 2–5 soli: panele nie dają prądu (wiatraki ×1,5), zakaz wyjść i budowy na zewnątrz; zwykła burza paneli nie uszkadza ani nie zasypuje; kto zostanie poza bazą (nie w hali ani łaziku), traci 10 zdrowia/h i ginie po 6 h (w cyklonie 2× szybciej) | Naładowana bateria, wiatraki, zapasy pod dachem |
| Cyklon piaskowy | 2–3 sole (stacja meteo +3) | Co 3–6 miesięcy (90–180 soli) zamiast zwykłej burzy; trwa 5–7 soli (meteo nie skróci poniżej 5): panele bez prądu, zakaz wyjść, ok. 35% budynków się psuje (dłuższa naprawa), ok. 35% kabli, rur i torów zostaje rozerwanych w połowie – trzeba je ułożyć ponownie; po cyklonie panele całkiem zasypane | Pełne baterie, części zamienne, roboty (naprawiają mimo cyklonu) |
| Trzęsienie ziemi | Brak | Uszkodzone moduły i korytarze, wycieki wody lub tlenu | Części zamienne, inżynier w gotowości |
| Burza słoneczna | 1 sol | Promieniowanie dla osób na zewnątrz, opóźnienie dostawy | Schron, praca wewnątrz |
| Awaria sprzętu | Brak | Moduł przestaje działać do naprawy | Regularna konserwacja zmniejsza szansę |
| Meteoryt | Brak (rzadko) | Krater, zniszczenie pojedynczego obiektu | Rozproszenie instalacji |
| Choroba / wypadek | Brak | Osoba wyłączona z pracy na 1–5 soli (patrz „Choroby, kontuzje i leczenie”) | Ambulatorium z lekarzem, higiena, wypoczęta załoga |

Pierwsza burza piaskowa jest wpisana na sztywno ok. sola 35 (zaraz po przylocie drugiej misji), żeby każdy gracz wcześnie sprawdził, czy baza ma zapas energii; potem burze wracają średnio 2 razy w miesiącu, a co 3–6 miesięcy zamiast burzy przychodzi cyklon (nie wcześniej niż 3 sole po poprzedniej burzy). Kolejne zdarzenia są losowane, a ich częstotliwość zależy od poziomu trudności.

## Dostawy z Ziemi

Dostawa przylatuje co ok. 90 soli i przywozi zamówiony ładunek oraz nowych ludzi. Gracz sam decyduje, co ma być na pokładzie, ale nigdy nie ma pewności, że dotrze całe i na czas.

### Zamawianie

- Zamówienie składa się z centrum w rakiecie, najpóźniej kilkadziesiąt soli przed startem z Ziemi.
- Każdy ładunek ma limit masy, a każda rzecz swoją wagę: jedzenie, części, moduły w paczkach, materiały, sprzęt.
- Ludzie też zajmują masę, więc więcej osób oznacza mniej ładunku.

### Przebieg lądowania (prototyp)

**Burza piaskowa a loty:** w czasie burzy piaskowej (i cyklonu) statki nie lądują ani nie startują. Statek, który przylatuje
w burzy, krąży na orbicie (komunikat, w górnym pasku „statek czeka na koniec burzy”) i siada zaraz po burzy. Statek stojący
na lądowisku czeka z odlotem do końca burzy. Przypomnienie przed lądowaniem ostrzega, gdy prognoza zapowiada burzę.

Każdy statek przywozi zapasy (jedzenie, wodę, tlen, materiały, części) i 3 nowych astronautów. Ładunek trafia do kontenera obok statku – załoga go rozładowuje.

| Wynik | Co się dzieje |
| --- | --- |
| Normalne | Cały ładunek, statek odlatuje po 2 solach |
| Twarde | 30–50% ładunku zniszczone, statek przechylony |
| Katastrofa | 70–90% ładunku zniszczone, każdy przybysz ginie z szansą 50%, spadek morale, lądowisko uszkodzone (naprawa), wrak zostaje do rozbiórki |
| Opóźnienie | Ok. 40 soli przed terminem: szansa na przesunięcie startu o 10–30 soli |

Scenariusz: statek drugiej misji się rozbija, pierwsza dostawa ląduje normalnie, jeśli stoi lądowisko. Pozostałe lądowania są
losowane, a szanse zależą od lądowiska:

| Lądowisko | Twarde | Katastrofa |
| --- | --- | --- |
| Brak / uszkodzone | 50% | 15% |
| Poziom 1 | 20% | 5% |
| Poziom 2 | 10% | 2% |
| Poziom 3 | 4% | 0,5% |

**Lądowanie to kluczowy moment misji:**

- **Przypomnienia:** 5 soli przed terminem i 1 sol przed (ważny komunikat z dźwiękiem ostrzeżenia), ze stanem lądowiska i szansami na twarde lądowanie / katastrofę. Po opóźnieniu startu przypomnienia przychodzą od nowa.
- **Kamera** sama przesuwa się nad miejsce lądowania, gdy statek zaczyna schodzić.
- **Zejście (8 s):** spadek na słabym ciągu, potem pełne hamowanie silnikami: trzy płomienie z dysz, słup ognia, pomarańczowa poświata, smuga dymu; nisko nad ziemią silniki zdmuchują pył, a ogień rozlewa się po gruncie. Ryk silników narasta z ciągiem.
- **Przyziemienie:** fala uderzeniowa – pierścień pyłu rozchodzi się na boki, nad miejscem wznosi się chmura, rozbłysk ognia, huk i wstrząs kamery; silniki gasną. Twarde lądowanie: statek chwieje się przed przyziemieniem, mocniejszy wstrząs.
- **Katastrofa:** od połowy zejścia statek traci panowanie (przechył, dławiący się płomień, znoszenie w stronę upadku), potem wybuch – kula ognia, iskry, błysk, fala pyłu, mocny wstrząs; wrak jest osmalony, płonie ok. 30 s, a słup czarnego dymu tli się jeszcze dłużej.
- **Start po 2 solach:** rozruch na ziemi (statek drży, pył i ogień), potem statek odrywa się i przyspiesza.
- Ta sama oprawa (silniki, pył, fala, huk) jest przy lądowaniu pierwszej rakiety.

Na później: zamawianie ładunku z limitem masy, rozrzucony ładunek i łazik do jego zbierania.

## Etapy gry

Gra dzieli się na **7 aktów** (tabela w „Scenariusz i misje”, szczegóły w `Docs/Scenariusz.md`). Akty I–II (sole 0–120,
4 osoby: zrzuty i lądowanie → moduły przy rakiecie → katastrofa drugiej misji (sol 30) → pierwsza burza (ok. sol 35) →
własny przemysł → pierwsza dostawa (sol 120)) są zaimplementowane; akty III–VII to kolejne etapy prac.

**Koniec gry:** po misji 43 „Marsjanie” (samowystarczalna kolonia pod kopułami) – transmisja pożegnalna i ekran
zakończenia ze statystykami, potem „Graj dalej” (tryb bez końca: losowe zdarzenia, dostawy co 90 soli).
**Porażka:** ginie cała załoga.

## Wygląd i grafika

Kierunek: realistyczny Mars, czytelny z kamery izometrycznej.

Krok 1 – planeta, światło, atmosfera:
- **Teren:** gładka powierzchnia i tekstura całej mapy liczona z rzeźby terenu – rdzawo-beżowy regolit i jasny pył,
  ciemny bazaltowy piasek na dnie doliny i kraterów oraz w smugach wiatru, skała z warstwami na stromych zboczach,
  jasne promienie wyrzutów wokół kraterów, przyciemnienie w zagłębieniach; na wierzchu drobna tekstura ziarna i kamyków.
- **Światło i atmosfera:** ciepłe słońce nisko nad horyzontem (długie cienie), maślano-rdzawe niebo, pył w powietrzu
  (mgiełka; w nocy ciemna, w burzy gęsta i ruda), filmowe mapowanie tonów (ACES), korekta kolorów (chłodne cienie,
  ciepłe światła), delikatna poświata, winieta i ziarno.
- **Materiały:** prawdziwe parametry PBR – stal nierdzewna i metal odbijają otoczenie (sonda odbić odświeżana co kilka
  sekund), panele malowane i tkanina są matowe, szkło i ogniwa słoneczne błyszczą.
- **Jakość:** wygładzanie krawędzi (MSAA 4× na PC, 2× na telefonie), cienie 4096 px, okluzja otoczenia (SSAO) na PC.
  Przeglądarka/telefon: lżejsze ustawienia (tekstura mapy 512 px, bez SSAO).

Krok 2 – pył na budynkach: shader „Dusty Lit” (kopia URP Lit + warstwa pyłu) na budynkach, pojazdach i skałach –
kurz na dole ścian (do ok. 0,9 m, nierówny), pył na dachach i półkach, ciemne zacieki na ścianach. W czasie burzy pyłu
przybywa, po burzy powoli opada. Szkło, ogniwa słoneczne, lampki i skafandry zostają czyste.

Krok 3 – astronauci: realistyczny skafander – gładkie bryły z fakturą tkaniny, hełm ze złotą lustrzaną szybą i lampkami,
panel sterowania na piersi z przewodami do plecaka podtrzymywania życia, metalowe łożyska w barkach, nadgarstkach i pasie,
harmonijki na kolanach i łokciach, rękawice, masywne buty, opaski w kolorze specjalizacji.

Krok 4 – skały i efekty: głazy bazaltowe (nieregularne bryły z płaskimi przełamaniami, przysypane pyłem), pył spod kół
łazików i robotów, burza piaskowa na ekranie (kłęby pyłu i smugi piasku niesione wiatrem; cyklon gęstszy).

Krok 5 – więcej detali i lepsza jakość:
- **Światło:** mocne słońce i słabe światło otoczenia (rzadka atmosfera) – głębokie cienie i wyraźna bryła; mocniejsze
  SSAO, większy kontrast, chłodniejsza korekta kolorów (grunt „maślany”, nie pomarańczowy). Noc niebieskawa, ale grywalna.
- **Modele:** walce i kopuły są gładkie i gęste (zamiast kanciastych), skrzynki mają wąskie fazki na krawędziach
  (łapią światło jak blacha) – dotyczy wszystkich budynków, pojazdów i robotów.
- **Rakieta:** nowy model z kodu – srebrna stal nierdzewna, spawy między sekcjami, ostrołukowy nos, płetwy, cztery nogi
  lądownicze, trzy dysze, silniczki manewrowe, okna w ramkach, właz z lampką, drabina i płyta lądowiska.
- **Grunt:** płaty jasnej skały macierzystej popękanej na płyty, zmarszczki wiatru na ciemnym piasku, jaśniejsze zbocza.
- **Kamienie:** tysiące drobnych kamieni (8–40 cm) w skupiskach na całej mapie, także przy bazie, plus głazy na zboczach;
  tekstura bazaltu (rdzawy nalot, pęknięcia, pęcherzyki). Kamienie z jednego fragmentu mapy 16×16 m są złączone w jedną
  siatkę (wydajność); pod budynkiem znikają. Telefon i przeglądarka: 40% drobnych i 60% dużych kamieni.
- **Pył przy gruncie:** przy spokojnej pogodzie nisko nad terenem płyną delikatne smugi pyłu.

Wszystko ustawia menu Mars Colony → Grafika: realistyczny wygląd; podgląd bez trybu Play: Grafika: podgląd bazy.

## Interfejs i sterowanie

Sterowanie projektujemy najpierw pod dotyk, a mysz i klawiaturę dokładamy jako skróty. Gra jest w poziomie (16:9), więc ten sam układ ekranu działa na monitorze i na telefonie. Punkt wyjścia to wizualizacja A.

### Ekran gry

- **Górny pasek:** sol i licznik do dostawy, cztery zasoby ze stanem i bilansem na sol, pauza i prędkość.
- **Prawy górny róg:** ostrzeżenia o zdarzeniach.
- **Załoga:** bez stałej listy na ekranie (przy kilkunastu osobach zasłaniała mapę). Okno załogi otwiera przycisk „Załoga” na dole (obok „Zadania” i „Budowa”, klawisz C) albo klik w rakietę / Centrum kolonii: kafelki osób (paski potrzeb, zadanie, przydział) i rozkazy. Wszystkie paski: więcej = lepiej; sen = 100 − zmęczenie, rośnie, gdy astronauta śpi albo odpoczywa.
- **Prawy dolny róg:** menu budowy.

### Sterowanie

Obrót kamery: mysz – przeciągnięcie środkowym albo lewym i prawym przyciskiem naraz; dotyk – kręcenie dwoma palcami.

| Akcja | Dotyk | PC |
| --- | --- | --- |
| Przesuwanie kamery | Przeciągnięcie jednym palcem | Przeciągnięcie, WASD, krawędź ekranu |
| Przybliżanie | Rozsunięcie dwóch palców | Kółko myszy |
| Obrót widoku | Przycisk obrotu o 90° | Q / E |
| Wybór postaci lub modułu | Stuknięcie | Klik |
| Zaznaczenie kilku postaci | Przytrzymanie palca (0,4 s) i przeciągnięcie – ramka | Shift + przeciąganie – ramka; Shift + klik dodaje / usuwa |
| Zlecenie zadania (jednej osobie albo grupie) | Stuknięcie w cel | Prawy klik na cel (w miejscu celu miga znacznik) |
| Budowa | Wybór z menu, przeciągnięcie na siatkę, zatwierdzenie | To samo myszką |
| Pauza | Przycisk | Spacja |

Przyciski mają co najmniej 44 px, żeby dało się w nie trafić palcem, a pauza jest zawsze pod ręką, bo w tej grze to podstawowe narzędzie planowania.

### Ekran początkowy i menu gry

- **Ekran początkowy** (po uruchomieniu gry): Kontynuuj (najnowszy zapis, z opisem: sol, liczba osób, data) / Nowa gra / Wczytaj grę / Ustawienia / Wyjdź z gry. W tle powoli obraca się mapa Marsa; lądowanie zaczyna się dopiero po „Nowa gra”.
- **Menu pauzy** (przycisk „Menu” na górnym pasku albo Esc / przycisk wstecz na Androidzie, gdy nie ma otwartego panelu): Wróć do gry / Zapisz grę / Wczytaj grę / Ustawienia / Menu główne / Wyjdź z gry. Gdy menu jest otwarte, czas stoi.
- **Ustawienia:** głośność muzyki i efektów, pełny ekran (PC i przeglądarka), autozapis (wyłączony / 5 / 10 / 15 min). Jakość grafiki – tylko gdy platforma ma więcej niż jeden poziom.
- W przeglądarce nie ma przycisku „Wyjdź z gry” (strony nie da się zamknąć z gry).

### Zapis gry

- **Sloty:** 5 ręcznych + autozapis. Ręczny zapis nadpisuje slot po potwierdzeniu; każdy zapis można usunąć.
- **Autozapis:** domyślnie co 10 minut prawdziwego czasu gry (pauza się nie liczy), na telefonie także przy zejściu aplikacji w tło.
- **Kiedy nie można zapisać:** przed wylądowaniem rakiety, w trakcie podchodzenia statku do lądowania (kilka sekund) i po końcu gry. Autozapis czeka wtedy na pierwszą możliwą chwilę.
- **Co jest zapisywane:** czas, zasoby, wszystkie budynki (place budowy z postępem, działające z poziomem, awarią, kurzem, uprawą, ulepszaniem, rozbiórki w toku, groby na cmentarzu), kable, rury i tory (z ułożoną częścią), kapsuły i kontenery, wraki, złoża rudy, załoga (potrzeby, zdrowie, morale, dzieci, przydziały, niesione paczki, choroby z postępem leczenia, niepochowane ciała, upamiętnieni), roboty, łaziki i ich budowy, misja, dostawy (także statek stojący na lądowisku), burze i cyklony, priorytety zadań, widok kamery.
- **Czego nie zapisujemy:** bieżących czynności załogi i pojazdów – po wczytaniu każdy sam wybiera, co robić (tablica zadań odbudowuje się ze stanu świata).
- **Technicznie:** JSON w PlayerPrefs (działa też w przeglądarce, gdzie limit to ok. 1 MB – zapis bazy z prototypu ma ok. 8 KB). Wczytanie ładuje scenę od nowa i odtwarza w niej świat.

## Zakres prototypu (MVP)

Prototyp ma odpowiedzieć na jedno pytanie: czy przetrwanie pierwszych 120 soli – od lądowania, przez katastrofę drugiej misji, do pierwszej dostawy – wciąga. Wszystko, co nie służy temu pytaniu, czeka na później.

**W prototypie:**

- Jedna mapa z widokiem izometrycznym, złożem lodu i strefami do budowy
- Dwa zrzuty kapsuł i lądowanie rakiety (rakieta jako centrum, 4 porty)
- Czterech astronautów ze specjalizacjami: dwóch inżynierów (Ewa Kowalska, Adam Nowicki), botanik, lekarz
- Cztery zasoby życiowe (tlen, woda, jedzenie, energia) i materiały budowlane
- Moduły: panele, bateria, ekstraktor wody, generator tlenu, szklarnia, segmenty mieszkalne (sypialnia, kuchnia, prysznice, pokój relaksu), lądowisko
- Rozbudowa (dodana po kroku 9): potrzeby załogi i panel bazy, kable/rury/tory, wydajność zależna od terenu, kopalnia w kraterze i warsztat (ruda → materiały; części robi laboratorium)
- Dwa zdarzenia: burza piaskowa i awaria sprzętu
- Jedna dostawa na koniec z możliwymi wynikami „udana” i „opóźniona”
- Warunki wygranej i porażki pierwszego etapu
- Sterowanie myszką i dotykiem, eksport na PC i Androida

**Poza prototypem (na później):**

- Korytarze między odległymi częściami bazy
- Łazik i odzysk rozrzuconego ładunku
- Zamawianie ładunku z limitem masy
- Trzęsienia ziemi, burze słoneczne, meteoryty, choroby
- Badania i drzewko technologii
- Druga ekipa i kolejne etapy kolonii
- Grafika docelowa; nagrane dźwięki i muzyka (na razie są generowane z kodu: efekty na zdarzenia, wiatr w burzy,
  spokojny kosmiczny ambient w tle – przycisk ♫ albo klawisz M wycisza muzykę)
- Wersja WWW (build Unity Web); kod od początku piszemy zgodnie z jej ograniczeniami: bez własnych wątków, bez zapisu plików przez System.IO (zapis przez PlayerPrefs), bez natywnych pluginów, z umiarkowanym zużyciem pamięci

## Plan prototypu w Unity

Budujemy w dziesięciu krokach, a po każdym z nich da się coś uruchomić i sprawdzić. Do końca prototypu zamiast modeli używamy prostych brył (kostki, walce z ProBuilder albo prymitywy Unity); ładne modele low-poly wchodzą dopiero, gdy rozgrywka działa.

1. **Projekt i kamera.** Nowy projekt Unity 6 z URP, teren z siatką, kamera ortograficzna w widoku izometrycznym. Przesuwanie, przybliżanie i obrót dla myszy i dotyku (nowy Input System).
2. **Siatka budowy.** Podświetlanie pola pod kursorem lub palcem, podgląd budynku, stawianie i blokada zajętych pól. Rakieta z czterema portami dokowania.
3. **Czas i zasoby.** Zegar soli z pauzą i przyspieszeniem, menedżer zasobów z bilansem na sol. Definicje modułów jako ScriptableObject (koszt, produkcja, zużycie), żeby balans zmieniać bez kodu.
4. **Moduły.** Sześć modułów z MVP, każdy produkuje i zużywa zasoby co sol. Prosta sieć energii: moduł bez prądu stoi.
5. **Astronauci.** Ruch po NavMesh, kolejka zadań (idź, zbuduj, napraw, upraw, odpocznij), specjalizacje z bonusem, zdrowie, zmęczenie i morale.
6. **Start kolonii.** Spadające kapsuły, lądowanie rakiety, przenoszenie ładunku do rakiety, mieszkanie w rakiecie do czasu habitatu.
7. **Interfejs.** Górny pasek zasobów, karty załogi, menu budowy i ostrzeżenia według wizualizacji A.
8. **Zdarzenia.** System zdarzeń z ostrzeżeniem: burza piaskowa (spadek mocy paneli, zakaz wyjść) i losowe awarie modułów.
9. **Dostawa i koniec etapu.** Odliczanie do dostawy, wynik udana albo opóźniona, ekran wygranej i porażki.
10. **Buildy i test.** Eksport na PC i Androida, test na prawdziwym telefonie (wydajność, wielkość przycisków), pierwsze poprawki balansu.

Kroki 1–4 to fundament i warto je zrobić dokładnie w tej kolejności. Od kroku 5 kolejność można zmieniać.

## Otwarte pytania

- Kable, rury i tory powstają od razu po zapłaceniu – czy mają wymagać pracy załogi?
- Tempo chodzenia: przy 30 s na sol astronauta pokonuje ok. 3 m na godzinę gry, więc dalekie instalacje (krater ~30 m) długo się obsługuje.

- [ ] Tytuł gry i nazwa misji (w wizualizacji robocze „Ares-1”)
- [ ] Czy gracz wybiera skład pierwszej ekipy, czy jest stały?
- [x] Czy śmierć astronauty jest ostateczna, czy można przegrać tylko całą misję? – Ostateczna (cmentarz, morale); misję przegrywa się, gdy zginą wszyscy.
- [x] Ile etapów po pierwszej dostawie i czy gra ma koniec, czy jest bez końca (sandbox)? – 7 aktów, finał z ekranem zakończenia, potem gra bez końca.
- [x] Czy będzie kampania z fabułą (np. komunikaty z Ziemi, decyzje moralne), czy same scenariusze? – Kampania z transmisjami, 5 decyzjami fabularnymi i poparciem Ziemi (`Docs/Scenariusz.md`).
- [ ] Model wydania: płatna gra, darmowa z dodatkami czy hobbystyczny projekt bez sprzedaży?
- [ ] Gotowe modele low-poly z Asset Store czy własne?
