# Mars – dokument projektowy gry (GDD)

Nov 5, 2026 · @Michał

## Koncepcja

Trzech astronautów pierwszej misji ląduje na Marsie z zapasami na ok. 45 soli (marsjańskich dni). Za 30 soli przylatuje druga misja, ale jej lądowanie kończy się katastrofą – od tej chwili kolonia musi sama produkować tlen, wodę i jedzenie, a kolejne dostawy przylatują co 90 soli. To symulator przetrwania i budowy kolonii, nie gra wojenna: przeciwnikiem jest planeta, kurczące się zapasy i niepewne dostawy z Ziemi.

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
| Kwatery | 3 koje, ciasno | Brak prywatności obniża morale z każdym solem |
| Magazyn | Mały | Nadmiar leży na zewnątrz i niszczeje w burzy |
| Energia | Ogniwa awaryjne na kilka soli | Wymusza szybką budowę paneli |
| Życie | Ograniczony recykling tlenu i wody | Rakieta sama nie utrzyma załogi do końca etapu |
| Łączność z Ziemią | Tak | Stąd składa się zamówienia dostaw |
| Porty dokowania | 4 | Liczba portów ogranicza, ile modułów można dołączyć bezpośrednio |

Propozycja do rozważenia: rakieta nie wraca na Ziemię, więc jej puste zbiorniki paliwa można później przerobić na magazyn wody albo tlenu. To daje graczowi pierwszą decyzję o recyklingu.

### Zawartość kapsuł

Zapasy starczają 3 osobom na ok. 45 soli, jeśli rakieta ma prąd (odzyskuje część tlenu i wody). Bez prądu tlen kończy się po ok. 18 solach – dlatego energia jest najważniejszym zasobem: bez niej nie działa nic, co produkuje tlen, wodę i jedzenie, a burza piaskowa (panele bez mocy) to realne zagrożenie.

| Kapsuła | Zawartość |
| --- | --- |
| A · Przetrwanie | 50 kg tlenu, 300 L wody, 220 kg jedzenia (3 osoby × 45 soli przy działającej rakiecie) |
| B · Budowa | 14 t materiałów budowlanych |

Kuchnia i prysznice zużywają dodatkową wodę, więc ekstraktor i tak jest potrzebny.

### Scenariusz i misje

Jesteśmy pierwszą misją na Marsie. Po miesiącu (sol 30) ma przylecieć druga misja (3 osoby), ale jej statek się rozbija.
Udaje się odzyskać tylko część zasobów (kontener z resztkami ładunku, wrak do rozbiórki), a część nowej załogi ginie (zawsze co najmniej jedna osoba, co najmniej jedna przeżywa). Następna dostawa przylatuje za 90 soli (sol 120) – czy wyląduje bez problemów, zależy od szczęścia i od lądowiska. Kolejne dostawy co 90 soli.
Potem gra trwa dalej: rozbudowa bazy i kolejne dostawy.

Łańcuch misji (panel w lewym górnym rogu: tytuł, podpowiedź, cele):

1. Prąd dla bazy – panele podłączone kablem (bateria opcjonalnie).
2. Woda – ekstraktor w dolinie, podłączony kablem i rurą.
3. Sypialnia.
4. Kuchnia i higiena – kuchnia (prysznice opcjonalnie).
5. Przygotowania na drugą misję – łóżka dla 6 osób i generator tlenu (oba opcjonalne), przylot statku.
6. Katastrofa – rozebrać wrak na materiały.
7. Trzy miesiące samotności – szklarnia i generator tlenu.
8. Lądowisko – gotowe na przylot pierwszej dostawy.
9. Bezpieczniejsze lądowania – lądowisko na poziomie 2.

Wrak (25 t materiałów, 8 części) i puste kapsuły (po 2 t) załoga rozbiera, gdy nie ma pilniejszej pracy albo gdy wskaże je gracz.

## Zasoby i produkcja

Cztery zasoby utrzymują załogę przy życiu, dwa pozwalają budować, a energia napędza prawie wszystko. Na starcie wszystko pochodzi z kapsuł i rakiety; cel pierwszego etapu to produkować więcej, niż się zużywa.

| Zasób | Na start z | Produkcja | Zużywają |
| --- | --- | --- | --- |
| Tlen | Butle (kapsuła A), recykling rakiety | Generator tlenu (elektroliza wody) | Załoga, wyjścia na zewnątrz |
| Woda | Zbiorniki (kapsuła A) | Ekstraktor lodu z gruntu (28,75 L/sol na poz. 1), recykling | Załoga, szklarnia, generator tlenu |
| Jedzenie | Racje (kapsuła A) | Szklarnia, zbiory po kilkudziesięciu solach | Załoga |
| Energia | Ogniwa awaryjne rakiety | Panele słoneczne, wiatraki (dzień i noc, mocniej w burzy), później reaktor | Prawie każdy moduł |
| Materiały budowlane | Kapsuła B | Warsztat (z rudy: 1,2 t → 1 t/sol) | Budowa, kable, rury, tory, centrum badań |
| Ruda metali ziem rzadkich | – | Łaziki ze złóż, później kopalnia w kraterze | Warsztat |
| Części zamienne | Zapas startowy | Centrum badań (z materiałów: 0,3 t → 2 części/sol przy pełnej obsadzie) | Naprawy awarii (bez części naprawa trwa dużo dłużej), ulepszenia, droższe budynki |

### Łańcuchy, które się zazębiają

- **Lód → woda → tlen.** Ekstraktor daje wodę, generator robi z niej tlen, ale zjada dużo energii.
- **Woda + energia + światło → jedzenie.** Szklarnia daje pierwsze plony dopiero po kilkudziesięciu solach, więc trzeba ją postawić wcześnie.
- **Słońce i wiatr → energia → bateria.** W czasie burzy piaskowej panele dają prawie zero – przetrwanie zależy od baterii
  i wiatraków (na co dzień połowa mocy panelu, ale w burzy trzy razy więcej).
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
- **Morale:** zależy od warunków mieszkania, jedzenia, śmierci w załodze i sukcesów bazy. Morale wpływa na tempo każdej pracy
  (budowa, naprawy, szklarnia, warsztat): od 60 w górę normalnie (do +10% przy 100), poniżej 60 coraz wolniej, aż do połowy
  tempa przy 0. Karta astronauty pokazuje wtedy „niskie morale (praca −X%)”.
  Morale podnoszą budynki socjalne – działają na całą kolonię, gdy są sprawne i mają prąd (pokój relaksu +1/sol,
  siłownia +0,5/sol, kino +2/sol, szkoła +1,5/sol).

### Potrzeby i życie w bazie

Każdy astronauta ma cztery potrzeby (0–100): **sen**, **jedzenie**, **higiena**, **rozrywka**. Zaspokaja je w segmentach bazy:
sypialnia (śpi, 3 miejsca na piętro), kuchnia (je posiłek, zużywa jedzenie), prysznice (bierze prysznic, zużywa wodę), pokój relaksu
(ogląda telewizję). W rakiecie da się zrobić wszystko, ale gorzej i wolniej (koja, racje, chusteczki, książka).

- Gdy nie ma pracy, astronauci siedzą w bazie i robią coś dla siebie; gdy pojawi się zadanie, wychodzą.
- Gdy potrzeba spadnie za nisko (albo przyjdzie zmęczenie), astronauta przerywa pracę – chyba że wykonuje rozkaz gracza.
- Niezaspokojone potrzeby obniżają morale, wszystkie zaspokojone – podnoszą. Liczy się też, gdzie astronauta śpi.
- Segmenty bazy są połączone – w środku astronauta przechodzi bez skafandra; na zewnątrz wychodzi najbliższym wejściem.
- Klik w bazę pokazuje panel „co robi załoga”: kafelki z awatarem, bieżącą czynnością i paskami potrzeb.

Załoga sama dzieli się pracą: najpierw zadania, którymi nikt się nie zajmuje; przy jednym zadaniu samodzielnie pracują najwyżej 2 osoby (3 przy większej załodze), więcej tylko na polecenie gracza.

Gracz przydziela zadania ręcznie albo oznacza zadania jako **priorytet** (np. „najpierw prąd”), a postacie same biorą się za kolejne prace.

**Priorytety:** przycisk „Zadania” (obok „Budowa”) otwiera listę prac załogi – budowy, naprawy, czyszczenie paneli, ulepszenia,
kable i rury, rozbiórki, rozładunek kapsuł – z przyciskiem „Priorytet” przy każdej. To samo w panelu budynku („Oznacz jako priorytet”),
gdy budynek ma naprawę, czyszczenie albo ulepszenie. Zadanie z priorytetem: wolni astronauci i ci przy zwykłej pracy przechodzą do niego
najpierw (może pracować pełna obsada, np. 3 osoby przy budowie), roboty też biorą je jako pierwsze. Priorytet znika sam po zakończeniu zadania.

### Narodziny i dzieci

Gdy kolonia ma co najmniej **10 mieszkańców**, zaczynają się rodzić dzieci: średnio jedno na 40 soli, ale tylko wtedy, gdy
średnie morale jest co najmniej 40 i niczego nie brakuje (tlen, woda, jedzenie). Narodziny podnoszą morale wszystkich o 5.
- Dziecko je, śpi, myje się i bawi w bazie (zużywa połowę racji), ale nie pracuje: nie bierze zadań, nie da się go przydzielić
  do budynku, a rozkaz gracza może je tylko przeprowadzić albo wysłać do kuchni, sypialni itp.
- Po ok. **360 solach** (rok marsjański to ok. 670 soli, ale gra skraca dorastanie) dziecko staje się dorosłym członkiem kolonii
  z losową specjalizacją i pełną racją. **Szkoła przyspiesza dorastanie o 50%.**
- Karta postaci pokazuje „Dziecko · dorasta X%”; panel bazy liczy dzieci osobno.
- Dzieci liczą się do liczby mieszkańców (odblokowania: hodowla ryb od 6, kino od 8, szkoła od 12).

### Obsługa budynków

Niektóre budynki działają tylko z przydzieloną obsługą: **szklarnia 1–3 osoby**, **warsztat 1–2 osoby** (później kolejne).
Gracz przydziela ludzi w panelu budynku (albo zaznacza astronautę i klika budynek). Przydzielony pracuje w budynku
cały dzień i przerywa tylko na potrzeby (sen, jedzenie...) – wtedy produkcja spada. Produkcja i zużycie rosną z liczbą osób
na miejscu (szklarnia: 1 z 3 = 1/3 plonów), a specjalizacja daje bonus (botanik w szklarni +30%, inżynier w warsztacie +25%).
Poniżej minimum budynek stoi. Zepsuty budynek przydzieleni naprawiają sami. Astronauci bez przydziału zajmują się budową
i resztą prac.

## Budowa

Baza to połączone segmenty (wnętrze, bez skafandra), a na zewnątrz stoją instalacje połączone z bazą kablami, rurami i torami.

### Segmenty bazy (wnętrze)

Rakieta ma 4 złącza. Każdy dobudowany segment podpina się do wolnego złącza i sam wnosi 3 nowe złącza, więc baza rośnie
łańcuchem w dowolną stronę. W środku płyną prąd i woda – segmentów nie trzeba łączyć kablami. Segmenty mają okna.

**Segmenty bazy wokół rakiety to tylko budynki mieszkalne**: sypialnia, kuchnia, prysznice, pokój relaksu, siłownia,
ambulatorium. Każdego typu można mieć tylko jeden – wyjątkiem są sypialnie (marsjańskie wieżowce: 3 osoby na piętro,
pięter tyle, ile poziom bazy – do 10).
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
| Szklarnia | Na zewnątrz (kabel + rura). Stałe plony (bez czekania na zbiory; w szklarni widać, jak rośliny rosną i są zbierane). Jeden pracownik = 7,4/sol, czyli jedzenie dla 4 osób z zapasem +1/sol; wymaga obsługi (1–3 osoby; jedna osoba wyżywi ok. 4 astronautów). Większa od innych segmentów: 4×8 pól (długi przeszklony tunel) |
| Warsztat | Na zewnątrz (kabel; rudę dowożą łaziki). Z rudy robi materiały budowlane (części zamienne robi centrum badań), wymaga obsługi (1–2 osoby). Duży: 4×8 pól (hala z bramą, biuro z oknami) |

Nowe segmenty (rozbudowa):

| Segment | Co daje |
| --- | --- |
| Siłownia | Trening: rozrywka, morale i trochę zdrowia (mięśnie słabną przy niskiej grawitacji) |
| Ambulatorium | Obsługa 1 osoba (lekarz +40%); cała załoga leczy się szybciej (do ×2,5 z pełną obsadą) |
| Magazyn rudy | +12 t miejsca na rudę (baza bez magazynu mieści 4 t) |
| Magazyn jedzenia | Chłodzona spiżarnia: +400 kg jedzenia (rakieta mieści 300 kg) |
| Hodowla ryb (na zewnątrz, 6×6) | 12 jedzenia/sol na pracownika (1–2 os.), ale 40 wody/sol (ok. 2 ekstraktory) + prąd; od 6 mieszkańców. Później: kurnik i hodowla zwierząt pod szklanymi kopułami, gdy baza urośnie |
| Recykler wody | Woda z prądu (odzysk z pryszniców i kuchni), odciąża ekstraktor |
| Centrum badań (na zewnątrz, 4×4) | Laboratoria i drukarki 3D: z materiałów robi części zamienne (2/sol przy pełnej obsadzie, 1–2 osoby, inżynier +25%). Jedyne stałe źródło części. Kabel. Koszt bez części (3 t materiałów) |
| Kino (4×4) | Wieczorny seans: rozrywka; +2 morale/sol dla całej kolonii; jedno na kolonię, od 8 mieszkańców |
| Szkoła | +1,5 morale/sol; dzieci dorastają o 50% szybciej; jedna na kolonię, od 12 mieszkańców |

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
| Magazyn rudy, Garaż łazików, Centrum badań | Warsztat |
| Magazyn jedzenia | Kuchnia |
| Zbiornik tlenu | Ekstraktor wody |
| Fabryka robotów | Garaż łazików |
| Hodowla ryb | Szklarnia + ekstraktor wody + co najmniej 6 mieszkańców |
| Wieża ciśnień | Ekstraktor wody |
| Kino | Pokój relaksu + co najmniej 8 mieszkańców |
| Szkoła | Sypialnia + Kuchnia + co najmniej 12 mieszkańców |
| Stacja meteo | Panele + Bateria |
| Wiatrak | Panele |
| Kopalnia | Warsztat na poziomie 2 |

### Łaziki i złoża rudy

Na początku rudę zbierają łaziki, a kopalnia w kraterze przychodzi później (warsztat poz. 2).
- Po wylądowaniu na mapie pojawia się kilka złóż rudy na powierzchni (po 4–8 t). Złoża się wyczerpują.
- Łazik buduje się w warsztacie albo w garażu łazików (klik w budynek → „Zbuduj łazik”): koszt płacony od razu.
  W warsztacie składanie idzie tylko z obsługą, garaż składa sam (bez obsługi). Pierwszy łazik jest w cenie garażu –
  zaczyna się składać sam zaraz po zbudowaniu (gdy garaż ma prąd). Limit: 3 łaziki na warsztat, garaż dodaje 2
  (ulepszony 3 / 4).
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
| Wiatrak | Wzniesienia (jak panele) | Kabel; 2×2 pola, prąd dzień i noc: 9 kWh/sol (połowa średniej panelu), w burzy i cyklonie ×3 (27 kWh/sol); koszt 2 t materiałów + 1 część (panel: 1 t) |
| Ekstraktor wody | Dno doliny (do 150%, na równinie 40%) | Kabel (prąd) + rura (woda) |
| Kopalnia | Tylko krater (do 150%) | Kabel (prąd) + tory (ruda, wagonik); dostępna od warsztatu poz. 2 |
| Lądowisko | Płaski teren | –; płyta 10×10 pól |
| Stacja meteo | Dowolny | Kabel; prognoza burzy o 3 sole wcześniej i burza krótsza o 1 sol (min. 1 sol) |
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
- Kable i rury leżą na powierzchni (kabel na gruncie, rura na podporach) i podążają za rzeźbą terenu.
- Mapa ma 192×192 pola (złoża rudy, kratery i wzgórza rozsiane szerzej).

### Rozbiórka

- Panel budynku ma przycisk „Rozbierz” (drugie kliknięcie potwierdza). Budynek od razu przestaje działać, a załoga go rozbiera
  (połowa czasu budowy) i odzyskuje 50% kosztu budowy i opłaconych ulepszeń; po rozbiórce pola są wolne.
- Połączenia rozbieranego budynku znikają od razu z takim samym zwrotem.
- Panel budynku pokazuje też jego kable, rury i tory – każde można rozebrać osobno (załoga zwija je pole po polu, zwrot 50%;
  nieukończone połączenie znika od razu z pełnym zwrotem).
- Nie da się rozebrać rakiety, segmentu, do którego podpięte są dalsze segmenty, ani lądowiska ze statkiem.

### Poziomy budynków i poziom bazy

Są dwa rodzaje ulepszeń:
- **Budynki wolnostojące** (panele, ekstraktor, szklarnia, warsztat, magazyny, garaż...) ulepsza się **każdy z osobna** –
  klik w budynek → „Ulepsz”.
- **Segmenty połączone z bazą** (sypialnie, kuchnia, prysznice, pokój relaksu, siłownia, ambulatorium, kino, szkoła)
  mają **wspólny poziom bazy** (1–10). Ulepsza się go z panelu dowolnego segmentu („Ulepsz bazę”), a załoga pracuje przy
  rakiecie (centrum bazy). Nowo zbudowany segment od razu ma poziom bazy. Koszt rośnie z poziomem (poz. 2: 3 t materiałów,
  1 część, 14 h pracy … poz. 10: 9 t, 5 części, 38 h).
- **Sypialnie rosną w górę:** każdy poziom bazy to kolejne piętro, na piętrze mieszkają **3 osoby**, najwyżej **10 pięter**
  (30 osób w jednej sypialni) – marsjańskie wieżowce. Pozostałe segmenty mają z poziomem bazy lepsze efekty (do poz. 3).

Ulepszenie kosztuje materiały i części, a potem załoga (albo robot) pracuje przy nim jak przy budowie (budynek działa dalej).
Poziomy 2 i 3:

| Budynek | Co daje wyższy poziom |
| --- | --- |
| Panele, ekstraktor, generator tlenu, szklarnia, kopalnia, warsztat, hodowla ryb, recykler wody, centrum badań | Produkcja ×1,3 / ×1,6 (panele ×1,35 / ×1,7) |
| Bateria, magazyn rudy, magazyn jedzenia, zbiornik tlenu, wieża ciśnień | Magazyn ×1,5 / ×2 |
| Sypialnia | Poziom bazy = liczba pięter, 3 osoby na piętro (do 10 pięter) |
| Habitat | 8 / 10 miejsc (poziom bazy) |
| Kuchnia, prysznice (poziom bazy) | Czynności ×1,3 / ×1,6 szybciej |
| Pokój relaksu, kino | Czynności ×1,3 / ×1,6 szybciej, morale kolonii ×1,25 / ×1,5 |
| Siłownia | Czynności ×1,3 / ×1,6 szybciej, morale kolonii ×1,5 / ×2 |
| Szkoła | Morale kolonii i tempo dorastania dzieci ×1,25 / ×1,5 |
| Ambulatorium | Leczenie ×1,3 / ×1,6 |
| Stacja meteo | Prognoza 4 / 5 soli wcześniej, burza krótsza o 1,3 / 1,7 sola |
| Garaż łazików | +1 / +2 łaziki |
| Fabryka robotów | +1 / +2 roboty i łaziki transportowe, składanie ×1,3 / ×1,6 szybciej |
| Lądowisko | Mniejsza szansa na twarde lądowanie i katastrofę (tabela w „Dostawy z Ziemi”) |

Każde ulepszenie zmniejsza też szansę na awarię (−25% / −50%).

**Wygląd poziomów.** Ulepszony budynek wygląda inaczej – na dachu przybywa wyposażenia (dopasowanego do kształtu dachu):
- poziom 2: maszt anteny z lampą ostrzegawczą i klimatyzator,
- poziom 3: dodatkowo antena satelitarna, mały panel słoneczny, drugi klimatyzator i lampy na narożnikach.
Instalacje bez dachu (panele, lądowisko, kopalnia, ekstraktor, hodowla ryb) dostają lampy na narożnikach, skrzynki
przyłączeniowe i maszt na krawędzi. Później można zamienić to na osobne modele poziomów dla wybranych budynków.

## Zagrożenia i zdarzenia

Głównym przeciwnikiem jest planeta. Większość zdarzeń gra zapowiada z wyprzedzeniem, żeby gracz zdążył się przygotować; bez ostrzeżenia przychodzą tylko awarie i trzęsienia ziemi.

| Zdarzenie | Ostrzeżenie | Skutki | Jak się przygotować |
| --- | --- | --- | --- |
| Burza piaskowa | 2–3 sole | Średnio 2 razy w miesiącu, trwa 2–5 soli: panele nie dają prądu (wiatraki ×3), zakaz wyjść i budowy na zewnątrz; zwykła burza paneli nie uszkadza ani nie zasypuje | Naładowana bateria, wiatraki, zapasy pod dachem |
| Cyklon piaskowy | 2–3 sole (stacja meteo +3) | Co 3–6 miesięcy (90–180 soli) zamiast zwykłej burzy; trwa 5–7 soli (meteo nie skróci poniżej 5): panele bez prądu, zakaz wyjść, ok. 35% budynków się psuje (dłuższa naprawa), ok. 35% kabli, rur i torów zostaje rozerwanych w połowie – trzeba je ułożyć ponownie; po cyklonie panele całkiem zasypane | Pełne baterie, części zamienne, roboty (naprawiają mimo cyklonu) |
| Trzęsienie ziemi | Brak | Uszkodzone moduły i korytarze, wycieki wody lub tlenu | Części zamienne, inżynier w gotowości |
| Burza słoneczna | 1 sol | Promieniowanie dla osób na zewnątrz, opóźnienie dostawy | Schron, praca wewnątrz |
| Awaria sprzętu | Brak | Moduł przestaje działać do naprawy | Regularna konserwacja zmniejsza szansę |
| Meteoryt | Brak (rzadko) | Krater, zniszczenie pojedynczego obiektu | Rozproszenie instalacji |
| Choroba / wypadek | Brak | Osoba wyłączona z pracy na kilka soli | Lekarz w załodze, apteczki |

Pierwsza burza piaskowa jest wpisana na sztywno ok. sola 35 (zaraz po przylocie drugiej misji), żeby każdy gracz wcześnie sprawdził, czy baza ma zapas energii; potem burze wracają średnio 2 razy w miesiącu, a co 3–6 miesięcy zamiast burzy przychodzi cyklon (nie wcześniej niż 3 sole po poprzedniej burzy). Kolejne zdarzenia są losowane, a ich częstotliwość zależy od poziomu trudności.

## Dostawy z Ziemi

Dostawa przylatuje co ok. 90 soli i przywozi zamówiony ładunek oraz nowych ludzi. Gracz sam decyduje, co ma być na pokładzie, ale nigdy nie ma pewności, że dotrze całe i na czas.

### Zamawianie

- Zamówienie składa się z centrum w rakiecie, najpóźniej kilkadziesiąt soli przed startem z Ziemi.
- Każdy ładunek ma limit masy, a każda rzecz swoją wagę: jedzenie, części, moduły w paczkach, materiały, sprzęt.
- Ludzie też zajmują masę, więc więcej osób oznacza mniej ładunku.

### Przebieg lądowania (prototyp)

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

Gra dzieli się na trzy etapy rozdzielone progami: dostawą drugiej ekipy i samowystarczalnością bazy. Prototyp obejmuje tylko etap 1.

- **Etap 1 · Lądowanie** (sole 0–120, 3 osoby): rakieta jako centrum bazy, cel: stacja gotowa na drugą ekipę. Kroki: zrzuty i lądowanie (sol 0) → rozpakowanie kapsuł (sole 1–5) → moduły przy rakiecie (od sola ok. 5) → wyprowadzka do habitatu → pierwsza burza piaskowa (ok. sol 35, potem 2 razy w miesiącu) → katastrofa drugiej misji (sol 30) → pierwsza dostawa (sol 120).
- **Próg: dostawa i 3 osoby.**
- **Etap 2 · Rozbudowa** (6 osób): instalacje wolnostojące, cel: samowystarczalność.
- **Próg: własne zasoby.**
- **Etap 3 · Kolonia**: coraz więcej osób, nowe technologie, większe kryzysy.

**W prototypie:** gra jest ciągła – łańcuch misji (samouczek, lądowisko, łóżka, naprawy) i dostawy co 90 soli,
bez ekranu wygranej. **Porażka:** ginie cała załoga.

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
- **Lewy dolny róg:** karty załogi (zdrowie, zmęczenie, morale, aktualne zadanie).
- **Prawy dolny róg:** menu budowy.

### Sterowanie

Obrót kamery: mysz – przeciągnięcie środkowym albo lewym i prawym przyciskiem naraz; dotyk – kręcenie dwoma palcami.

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

### Ekran początkowy i menu gry

- **Ekran początkowy** (po uruchomieniu gry): Kontynuuj (najnowszy zapis, z opisem: sol, liczba osób, data) / Nowa gra / Wczytaj grę / Ustawienia / Wyjdź z gry. W tle powoli obraca się mapa Marsa; lądowanie zaczyna się dopiero po „Nowa gra”.
- **Menu pauzy** (przycisk „Menu” na górnym pasku albo Esc / przycisk wstecz na Androidzie, gdy nie ma otwartego panelu): Wróć do gry / Zapisz grę / Wczytaj grę / Ustawienia / Menu główne / Wyjdź z gry. Gdy menu jest otwarte, czas stoi.
- **Ustawienia:** głośność muzyki i efektów, pełny ekran (PC i przeglądarka), autozapis (wyłączony / 5 / 10 / 15 min). Jakość grafiki – tylko gdy platforma ma więcej niż jeden poziom.
- W przeglądarce nie ma przycisku „Wyjdź z gry” (strony nie da się zamknąć z gry).

### Zapis gry

- **Sloty:** 5 ręcznych + autozapis. Ręczny zapis nadpisuje slot po potwierdzeniu; każdy zapis można usunąć.
- **Autozapis:** domyślnie co 10 minut prawdziwego czasu gry (pauza się nie liczy), na telefonie także przy zejściu aplikacji w tło.
- **Kiedy nie można zapisać:** przed wylądowaniem rakiety, w trakcie podchodzenia statku do lądowania (kilka sekund) i po końcu gry. Autozapis czeka wtedy na pierwszą możliwą chwilę.
- **Co jest zapisywane:** czas, zasoby, wszystkie budynki (place budowy z postępem, działające z poziomem, awarią, kurzem, uprawą, ulepszaniem, rozbiórki w toku), kable, rury i tory (z ułożoną częścią), kapsuły i kontenery, wraki, złoża rudy, załoga (potrzeby, zdrowie, morale, dzieci, przydziały, niesione paczki), roboty, łaziki i ich budowy, misja, dostawy (także statek stojący na lądowisku), burze i cyklony, priorytety zadań, widok kamery.
- **Czego nie zapisujemy:** bieżących czynności załogi i pojazdów – po wczytaniu każdy sam wybiera, co robić (tablica zadań odbudowuje się ze stanu świata). Zmarłych nie odtwarzamy.
- **Technicznie:** JSON w PlayerPrefs (działa też w przeglądarce, gdzie limit to ok. 1 MB – zapis bazy z prototypu ma ok. 8 KB). Wczytanie ładuje scenę od nowa i odtwarza w niej świat.

## Zakres prototypu (MVP)

Prototyp ma odpowiedzieć na jedno pytanie: czy przetrwanie pierwszych 120 soli – od lądowania, przez katastrofę drugiej misji, do pierwszej dostawy – wciąga. Wszystko, co nie służy temu pytaniu, czeka na później.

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
- [ ] Czy śmierć astronauty jest ostateczna, czy można przegrać tylko całą misję?
- [ ] Ile etapów po pierwszej dostawie i czy gra ma koniec, czy jest bez końca (sandbox)?
- [ ] Czy będzie kampania z fabułą (np. komunikaty z Ziemi, decyzje moralne), czy same scenariusze?
- [ ] Model wydania: płatna gra, darmowa z dodatkami czy hobbystyczny projekt bez sprzedaży?
- [ ] Gotowe modele low-poly z Asset Store czy własne?
