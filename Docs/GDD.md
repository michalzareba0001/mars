# Mars – dokument projektowy gry (GDD)

Nov 5, 2026 · @Michał

## Koncepcja

Trzech astronautów ląduje na Marsie i ma 180 soli (marsjańskich dni), żeby z rakiety i dwóch zrzutów zasobów zbudować stację gotową na przyjęcie kolejnej ekipy. To symulator przetrwania i budowy kolonii, nie gra wojenna: przeciwnikiem jest planeta, kurczące się zapasy i niepewne dostawy z Ziemi.

| Założenie | Decyzja |
| --- | --- |
| Gatunek | Symulator kolonii / przetrwania z elementami strategii (bliżej Surviving Mars i Frostpunka niż klasycznego RTS-a) |
| Platformy | PC i telefony (Android, później iOS), a w późniejszym etapie przeglądarka (Unity Web); jeden projekt |
| Styl | Izometryczny low-poly 3D, kamera ortograficzna pod stałym kątem (wizualizacja A) |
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
| Kwatery | 3 koje, ciasno | Brak prywatności obniża morale z każdym solem |
| Magazyn | Mały | Nadmiar leży na zewnątrz i niszczeje w burzy |
| Energia | Ogniwa awaryjne na kilka soli | Wymusza szybką budowę paneli |
| Życie | Ograniczony recykling tlenu i wody | Rakieta sama nie utrzyma załogi do końca etapu |
| Łączność z Ziemią | Tak | Stąd składa się zamówienia dostaw |
| Porty dokowania | 4 | Liczba portów ogranicza, ile modułów można dołączyć bezpośrednio |

Propozycja do rozważenia: rakieta nie wraca na Ziemię, więc jej puste zbiorniki paliwa można później przerobić na magazyn wody albo tlenu. To daje graczowi pierwszą decyzję o recyklingu.

### Zawartość kapsuł

Zapasy starczają 3 osobom na pierwsze ok. 180 soli (pół roku), jeśli rakieta ma prąd (odzyskuje część tlenu i wody).

| Kapsuła | Zawartość |
| --- | --- |
| A · Przetrwanie | 230 kg tlenu, 1000 L wody, 870 kg jedzenia |
| B · Budowa | 14 t materiałów budowlanych |

Kuchnia i prysznice zużywają dodatkową wodę, więc ekstraktor i tak jest potrzebny.

### Samouczek – pierwsze misje

Gra prowadzi gracza łańcuchem misji (panel w lewym górnym rogu: tytuł, podpowiedź, cele):

1. Prąd dla bazy – panele słoneczne podłączone kablem (bateria opcjonalnie).
2. Woda – ekstraktor w dolinie, podłączony kablem i rurą.
3. Sypialnia.
4. Kuchnia i higiena – kuchnia (prysznice opcjonalnie).
5. Pierwsza dostawa – przetrwać do sola 180.

## Zasoby i produkcja

Cztery zasoby utrzymują załogę przy życiu, dwa pozwalają budować, a energia napędza prawie wszystko. Na starcie wszystko pochodzi z kapsuł i rakiety; cel pierwszego etapu to produkować więcej, niż się zużywa.

| Zasób | Na start z | Produkcja | Zużywają |
| --- | --- | --- | --- |
| Tlen | Butle (kapsuła A), recykling rakiety | Generator tlenu (elektroliza wody) | Załoga, wyjścia na zewnątrz |
| Woda | Zbiorniki (kapsuła A) | Ekstraktor lodu z gruntu, recykling | Załoga, szklarnia, generator tlenu |
| Jedzenie | Racje (kapsuła A) | Szklarnia, zbiory po kilkudziesięciu solach | Załoga |
| Energia | Ogniwa awaryjne rakiety | Panele słoneczne, później reaktor | Prawie każdy moduł |
| Materiały budowlane | Kapsuła B | Warsztat (z rudy) | Budowa, kable, rury, tory |
| Ruda metali ziem rzadkich | – | Kopalnia w kraterze (dowóz torami) | Warsztat |
| Części zamienne | Zapas startowy | Warsztat (z rudy) | Naprawy awarii (bez części naprawa trwa dużo dłużej) |

### Łańcuchy, które się zazębiają

- **Lód → woda → tlen.** Ekstraktor daje wodę, generator robi z niej tlen, ale zjada dużo energii.
- **Woda + energia + światło → jedzenie.** Szklarnia daje pierwsze plony dopiero po kilkudziesięciu solach, więc trzeba ją postawić wcześnie.
- **Słońce → energia → bateria.** W czasie burzy piaskowej panele dają prawie zero, więc bateria decyduje, czy baza przetrwa.
- **Krater → ruda → warsztat → materiały i części.** Kopalnia w kraterze wysyła rudę torami (wagoniki) do warsztatu w bazie.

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
- **Morale:** zależy od warunków mieszkania, jedzenia, śmierci w załodze i sukcesów bazy. Niskie morale obniża wydajność.

### Potrzeby i życie w bazie

Każdy astronauta ma cztery potrzeby (0–100): **sen**, **jedzenie**, **higiena**, **rozrywka**. Zaspokaja je w segmentach bazy:
sypialnia (śpi, 4 łóżka), kuchnia (je posiłek, zużywa jedzenie), prysznice (bierze prysznic, zużywa wodę), pokój relaksu
(ogląda telewizję). W rakiecie da się zrobić wszystko, ale gorzej i wolniej (koja, racje, chusteczki, książka).

- Gdy nie ma pracy, astronauci siedzą w bazie i robią coś dla siebie; gdy pojawi się zadanie, wychodzą.
- Gdy potrzeba spadnie za nisko (albo przyjdzie zmęczenie), astronauta przerywa pracę – chyba że wykonuje rozkaz gracza.
- Niezaspokojone potrzeby obniżają morale, wszystkie zaspokojone – podnoszą. Liczy się też, gdzie astronauta śpi.
- Segmenty bazy są połączone – w środku astronauta przechodzi bez skafandra; na zewnątrz wychodzi najbliższym wejściem.
- Klik w bazę pokazuje panel „co robi załoga”: kafelki z awatarem, bieżącą czynnością i paskami potrzeb.

Gracz przydziela zadania ręcznie albo ustawia priorytety (np. „naprawy najpierw”), a postacie same biorą się za kolejne prace.

## Budowa

Baza to połączone segmenty (wnętrze, bez skafandra), a na zewnątrz stoją instalacje połączone z bazą kablami, rurami i torami.

### Segmenty bazy (wnętrze)

Rakieta ma 4 złącza. Każdy dobudowany segment podpina się do wolnego złącza i sam wnosi 3 nowe złącza, więc baza rośnie
łańcuchem w dowolną stronę. W środku płyną prąd i woda – segmentów nie trzeba łączyć kablami. Segmenty mają okna.

| Segment | Co daje |
| --- | --- |
| Sypialnia | Sen dla 4 osób, kwatery do celu etapu |
| Kuchnia | Posiłki (zużywa jedzenie) |
| Prysznice | Higiena (zużywa wodę) |
| Pokój relaksu | Rozrywka |
| Generator tlenu | Tlen z wody, duże zużycie energii |
| Szklarnia | Jedzenie po kilkudziesięciu solach, wymaga opieki |
| Warsztat | Z rudy robi materiały budowlane i części zamienne |

### Instalacje na zewnątrz i sieci

| Instalacja | Najlepszy teren | Połączenie z bazą |
| --- | --- | --- |
| Panele słoneczne | Wzniesienia (do 150%, w dolinie ~60%) | Kabel |
| Bateria | Dowolny | Kabel (węzeł: panele → bateria → baza) |
| Ekstraktor wody | Dno doliny (do 150%, na równinie 40%) | Kabel (prąd) + rura (woda) |
| Kopalnia | Tylko krater (do 150%) | Kabel (prąd) + tory (ruda, wagonik) |
| Lądowisko | Płaski teren | – |

- Instalacja niepodłączona do bazy stoi („niepodłączony – poprowadź kabel do bazy”), a bateria bez kabla nie daje magazynu.
- Połączenie można prowadzić przez inne budynki tego samego rodzaju sieci (np. panel → panel → bateria → baza).
- Kładzenie: „klik źródło → klik cel”, trasa sama omija budynki; koszt = materiały za każde pole trasy.
  Wybranie dwóch połączonych już budynków pozwala połączenie rozebrać (zwrot połowy kosztu).
- Przy stawianiu instalacji teren pokazuje kolorową mapę wydajności, a pasek akcji – procent w wybranym miejscu.
- Instalacje na zewnątrz mogą stać na łagodnych zboczach, segmenty bazy – tylko na płaskim.

### Poziomy budynków

Klik w budynek (albo w segment na liście w panelu bazy) otwiera panel budynku z przyciskiem „Ulepsz”.
Ulepszenie kosztuje materiały i części, a potem załoga pracuje przy nim jak przy budowie (budynek działa dalej).
Poziomy 2 i 3:

| Budynek | Co daje wyższy poziom |
| --- | --- |
| Panele, ekstraktor, generator tlenu, szklarnia, kopalnia, warsztat | Produkcja ×1,3 / ×1,6 (panele ×1,35 / ×1,7) |
| Bateria | Magazyn ×1,5 / ×2 |
| Sypialnia | 6 / 8 łóżek |
| Kuchnia, prysznice, pokój relaksu | Czynności ×1,3 / ×1,6 szybciej |
| Lądowisko | Mniejsza szansa na twarde lądowanie i katastrofę (tabela w „Dostawy z Ziemi”) |

Każde ulepszenie zmniejsza też szansę na awarię (−25% / −50%).

## Zagrożenia i zdarzenia

Głównym przeciwnikiem jest planeta. Większość zdarzeń gra zapowiada z wyprzedzeniem, żeby gracz zdążył się przygotować; bez ostrzeżenia przychodzą tylko awarie i trzęsienia ziemi.

| Zdarzenie | Ostrzeżenie | Skutki | Jak się przygotować |
| --- | --- | --- | --- |
| Burza piaskowa | 2–3 sole | Panele tracą większość mocy na kilka soli, zakaz wyjść, zapylone panele po burzy | Naładowana bateria, zapasy pod dachem, czyszczenie paneli |
| Trzęsienie ziemi | Brak | Uszkodzone moduły i korytarze, wycieki wody lub tlenu | Części zamienne, inżynier w gotowości |
| Burza słoneczna | 1 sol | Promieniowanie dla osób na zewnątrz, opóźnienie dostawy | Schron, praca wewnątrz |
| Awaria sprzętu | Brak | Moduł przestaje działać do naprawy | Regularna konserwacja zmniejsza szansę |
| Meteoryt | Brak (rzadko) | Krater, zniszczenie pojedynczego obiektu | Rozproszenie instalacji |
| Choroba / wypadek | Brak | Osoba wyłączona z pracy na kilka soli | Lekarz w załodze, apteczki |

Pierwsza burza piaskowa jest wpisana na sztywno w okolicach połowy pierwszego etapu, żeby każdy gracz sprawdził, czy baza ma zapas energii. Kolejne zdarzenia są losowane, a ich częstotliwość zależy od poziomu trudności.

## Dostawy z Ziemi

Dostawa przylatuje co ok. 180 soli i przywozi zamówiony ładunek oraz nowych ludzi. Gracz sam decyduje, co ma być na pokładzie, ale nigdy nie ma pewności, że dotrze całe i na czas.

### Zamawianie

- Zamówienie składa się z centrum w rakiecie, najpóźniej kilkadziesiąt soli przed startem z Ziemi.
- Każdy ładunek ma limit masy, a każda rzecz swoją wagę: jedzenie, części, moduły w paczkach, materiały, sprzęt.
- Ludzie też zajmują masę, więc więcej osób oznacza mniej ładunku.

### Przebieg lądowania (prototyp)

Każda dostawa przywozi zapasy (jedzenie, wodę, tlen, materiały, części), a od drugiej dostawy także 3 nowych
astronautów. Ładunek trafia do kontenera obok statku – załoga go rozładowuje.

| Wynik | Co się dzieje |
| --- | --- |
| Normalne | Cały ładunek, statek odlatuje po 2 solach |
| Twarde | 30–50% ładunku zniszczone, statek przechylony |
| Katastrofa | 70–90% ładunku zniszczone, każdy przybysz ginie z szansą 50%, spadek morale, lądowisko uszkodzone (naprawa), wrak stoi kilka soli |
| Opóźnienie | Ok. 40 soli przed terminem: szansa na przesunięcie startu o 10–30 soli |

Scenariusz: 1. dostawa ląduje twardo (nie ma jeszcze lądowiska), 2. normalnie, 3. katastrofa. Od 4. dostawy wynik jest
losowany, a szanse zależą od lądowiska:

| Lądowisko | Twarde | Katastrofa |
| --- | --- | --- |
| Brak / uszkodzone | 50% | 15% |
| Poziom 1 | 20% | 5% |
| Poziom 2 | 10% | 2% |
| Poziom 3 | 4% | 0,5% |

Misje po dostawach: postaw lądowisko → łóżka dla 6 osób → łóżka dla 9 osób (+ szklarnia) → napraw lądowisko →
ulepsz lądowisko do poziomu 2. Później gra trwa dalej: rozbudowa i kolejne dostawy co 180 soli.

Na później: zamawianie ładunku z limitem masy, rozrzucony ładunek i łazik do jego zbierania.

## Etapy gry

Gra dzieli się na trzy etapy rozdzielone progami: dostawą drugiej ekipy i samowystarczalnością bazy. Prototyp obejmuje tylko etap 1.

- **Etap 1 · Lądowanie** (sole 0–180, 3 osoby): rakieta jako centrum bazy, cel: stacja gotowa na drugą ekipę. Kroki: zrzuty i lądowanie (sol 0) → rozpakowanie kapsuł (sole 1–5) → moduły przy rakiecie (od sola ok. 5) → wyprowadzka do habitatu → pierwsza burza piaskowa (ok. połowa etapu) → dostawa i 3 osoby (sol 180).
- **Próg: dostawa i 3 osoby.**
- **Etap 2 · Rozbudowa** (6 osób): instalacje wolnostojące, cel: samowystarczalność.
- **Próg: własne zasoby.**
- **Etap 3 · Kolonia**: coraz więcej osób, nowe technologie, większe kryzysy.

**W prototypie:** gra jest ciągła – łańcuch misji (samouczek, lądowisko, łóżka, naprawy) i dostawy co 180 soli,
bez ekranu wygranej. **Porażka:** ginie cała załoga.

## Interfejs i sterowanie

Sterowanie projektujemy najpierw pod dotyk, a mysz i klawiaturę dokładamy jako skróty. Gra jest w poziomie (16:9), więc ten sam układ ekranu działa na monitorze i na telefonie. Punkt wyjścia to wizualizacja A.

### Ekran gry

- **Górny pasek:** sol i licznik do dostawy, cztery zasoby ze stanem i bilansem na sol, pauza i prędkość.
- **Prawy górny róg:** ostrzeżenia o zdarzeniach.
- **Lewy dolny róg:** karty załogi (zdrowie, zmęczenie, morale, aktualne zadanie).
- **Prawy dolny róg:** menu budowy.

### Sterowanie

| Akcja | Dotyk | PC |
| --- | --- | --- |
| Przesuwanie kamery | Przeciągnięcie jednym palcem | Przeciągnięcie, WASD, krawędź ekranu |
| Przybliżanie | Rozsunięcie dwóch palców | Kółko myszy |
| Obrót widoku | Przycisk obrotu o 90° | Q / E |
| Wybór postaci lub modułu | Stuknięcie | Klik |
| Zlecenie zadania | Stuknięcie w cel, potem akcja z menu | Prawy klik na cel |
| Budowa | Wybór z menu, przeciągnięcie na siatkę, zatwierdzenie | To samo myszką |
| Pauza | Przycisk | Spacja |

Przyciski mają co najmniej 44 px, żeby dało się w nie trafić palcem, a pauza jest zawsze pod ręką, bo w tej grze to podstawowe narzędzie planowania.

## Zakres prototypu (MVP)

Prototyp ma odpowiedzieć na jedno pytanie: czy przetrwanie pierwszych 180 soli od lądowania do dostawy wciąga. Wszystko, co nie służy temu pytaniu, czeka na później.

**W prototypie:**

- Jedna mapa z widokiem izometrycznym, złożem lodu i strefami do budowy
- Dwa zrzuty kapsuł i lądowanie rakiety (rakieta jako centrum, 4 porty)
- Trzech astronautów ze specjalizacjami: inżynier, botanik, lekarz
- Cztery zasoby życiowe (tlen, woda, jedzenie, energia) i materiały budowlane
- Moduły: panele, bateria, ekstraktor wody, generator tlenu, szklarnia, segmenty mieszkalne (sypialnia, kuchnia, prysznice, pokój relaksu), lądowisko
- Rozbudowa (dodana po kroku 9): potrzeby załogi i panel bazy, kable/rury/tory, wydajność zależna od terenu, kopalnia w kraterze i warsztat (ruda → materiały i części)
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
- Grafika docelowa, dźwięk, muzyka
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
- [ ] Czy śmierć astronauty jest ostateczna, czy można przegrać tylko całą misję?
- [ ] Ile etapów po pierwszej dostawie i czy gra ma koniec, czy jest bez końca (sandbox)?
- [ ] Czy będzie kampania z fabułą (np. komunikaty z Ziemi, decyzje moralne), czy same scenariusze?
- [ ] Model wydania: płatna gra, darmowa z dodatkami czy hobbystyczny projekt bez sprzedaży?
- [ ] Gotowe modele low-poly z Asset Store czy własne?
