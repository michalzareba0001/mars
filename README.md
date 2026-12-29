# Mars Colony

![Czworo astronautów stoi przy rakiecie i patrzy na słońce nad marsjańską równiną](Website/img/og.jpg)

Symulator przetrwania i budowy pierwszej kolonii na Marsie. Prowadzisz czworo ludzi z zapasami na 45 soli (marsjańskich dni). Tlen, wodę, jedzenie i prąd musisz produkować na miejscu, a potem zamienić bazę przy rakiecie w miasto pod szklaną kopułą.

**Gra jest za 0 zł, teraz i zawsze.**

**[Pobierz wersję testową na Windowsa lub Linuxa](https://mars.michalzareba.pl/#pobierz)** · [Strona gry](https://mars.michalzareba.pl)

## Co jest w grze

- Około 50 budynków, które łączysz kablami, rurami i torami, obsadzasz ludźmi i ulepszasz.
- Załoga z imionami, zawodami i charakterami. Morale wpływa na tempo pracy, a śmierć jest ostateczna.
- Burze piaskowe, cyklony, trzęsienia ziemi, awarie i choroby.
- Fabuła w siedmiu aktach z ponad 40 misjami i polskim lektorem. Po finale możesz grać dalej bez końca.

Gra jest po polsku i jest jeszcze w fazie testów. Wersja na Androida jest w przygotowaniu, a wersja w przeglądarce powstanie później.

## Sterowanie

| Akcja | Mysz i klawiatura | Dotyk |
| --- | --- | --- |
| Przesuwanie kamery | przeciągnięcie, WASD, strzałki albo krawędź ekranu | przeciągnięcie palcem |
| Przybliżanie | kółko myszy | rozsunięcie dwóch palców |
| Obrót widoku | Q i E | przycisk obrotu |
| Wybór osoby lub budynku | klik | stuknięcie |
| Polecenie dla wybranych osób | prawy klik na cel | stuknięcie w cel |
| Zaznaczenie kilku osób | Shift i przeciągnięcie | przytrzymanie palca i przeciągnięcie |
| Pauza | spacja | przycisk |
| Tempo gry | 1 i 2 | przyciski |
| Okno załogi | C | przycisk „Załoga” |
| Wyłączenie muzyki | M | przycisk ♫ |

## Jak otworzyć projekt

> **Uwaga na spojlery:** kod, a zwłaszcza katalog `Docs/`, zdradza całą fabułę. Jeśli chcesz ją poznać w grze, najpierw zagraj.

1. Zainstaluj przez Unity Hub edytor **Unity 6000.6.8f1**.
2. Pobierz repozytorium: `git clone https://github.com/michalzareba0001/mars.git`
3. W Unity Hub wybierz **Add → Add project from disk** i wskaż pobrany katalog. Pierwsze otwarcie trwa dłużej, bo Unity importuje wszystkie pliki.
4. Otwórz scenę `Assets/Scenes/SampleScene.unity` i naciśnij **Play**.

Gotową grę zbudujesz z menu **Mars Colony → Build**. Wynik trafi do katalogu `Builds/`. Do budowania na inny system niż Twój potrzebujesz odpowiedniego modułu z Unity Hub.

| Katalog | Zawartość |
| --- | --- |
| `Assets/Scripts/` | kod gry w C#, podzielony na obszary |
| `Assets/Data/` | budynki, zasoby, misje i zdarzenia; tu zmienisz balans bez pisania kodu |
| `Docs/` | projekt gry i scenariusz (spojlery) |
| `Tools/` | skrypty do generowania obrazów i nagrań |
| `Website/` | strona gry |

## Błędy i pomysły

Napisz przez [formularz na stronie](https://mars.michalzareba.pl/#zgloszenia) albo załóż [zgłoszenie na GitHubie](https://github.com/michalzareba0001/mars/issues). Najbardziej pomaga opis, co się stało i jak to powtórzyć. Jeśli zdradzasz fabułę, napisz „spojler” w tytule.

Poprawki w kodzie są mile widziane jako pull requesty. Przy większej zmianie najpierw załóż zgłoszenie, żeby ją omówić.

## Głos lektora

Głos lektora: [elevenlabs.io](https://elevenlabs.io)

## Licencja

Kod gry i strony jest na licencji [MIT](LICENSE). Nagrania lektora można wykorzystywać tylko niekomercyjnie. Te i inne wyjątki są opisane w [NOTICE.md](NOTICE.md).
