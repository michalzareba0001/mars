# Mars Colony – zasady projektu

Gra o przetrwaniu pierwszej kolonii na Marsie: izometryczny symulator budowy bazy i zarządzania zasobami (PC i Android, a później także przeglądarka – Unity Web). Pełna koncepcja, mechaniki i plan prototypu są w `Docs/GDD.md` – przeczytaj go przed pierwszym zadaniem i trzymaj się go. Jeśli coś w GDD jest niejasne albo sprzeczne, zapytaj, zamiast zgadywać.

## Kim jest użytkownik
- Michał jest początkujący w Unity (zna web development i JS/TS, C# słabiej).
- Rozmawiamy po polsku. Po każdym kroku wyjaśnij krótko, co zrobiłeś i co ma kliknąć/sprawdzić w edytorze.
- Wolimy małe, działające kroki niż duże zmiany naraz.

## Technologia
- Unity 6000.6.8f1, Universal Render Pipeline (URP), nowy Input System (bez starego `Input.GetAxis`).
- C#, skrypty w `Assets/Scripts/<Obszar>/` (np. `Camera`, `Building`, `Resources`, `Crew`, `Events`, `UI`), namespace `MarsColony.<Obszar>`.
- Dane do balansu (moduły, zasoby, specjalizacje, zdarzenia) jako ScriptableObject w `Assets/Data/`, żeby zmieniać liczby bez kodu.
- Kod i nazwy w kodzie po angielsku, komentarze i teksty w UI po polsku.
- Grafika na razie z prymitywów Unity / ProBuilder; modele low-poly później.
- Sterowanie projektujemy najpierw pod dotyk, mysz i klawiatura jako dodatek. Gra w poziomie 16:9.

## Wersja WWW (Unity Web) – pisz kod, który zadziała w przeglądarce
Build na Web zrobimy później, ale kod ma być z nim zgodny od początku:
- Bez własnych wątków (`System.Threading.Thread`, `Task.Run` w tle) – używaj coroutines albo `Awaitable` na głównym wątku.
- Bez `System.IO` do zapisu/odczytu plików – zapis gry przez `PlayerPrefs` (albo warstwę, którą później podmienimy).
- Bez natywnych pluginów pod konkretną platformę i bez bibliotek, które wymagają wątków.
- Oszczędnie z pamięcią i rozmiarem: lekka grafika low-poly, bez ogromnych tekstur.
- Sterowanie ma działać także myszą i dotykiem w przeglądarce.
Jeśli jakieś rozwiązanie nie zadziała na Web, powiedz o tym, zanim je zastosujesz.

## Unity MCP
- Jest skonfigurowany serwer `unity-mcp` (edytor musi być otwarty).
- Używaj go do tworzenia i ustawiania obiektów na scenie, przypinania komponentów i czytania konsoli.
- Po każdej zmianie w skryptach sprawdź konsolę Unity (błędy kompilacji i ostrzeżenia) i napraw je, zanim zgłosisz koniec kroku.

## Zasady pracy
- Pracujemy według „Planu prototypu w Unity” z `Docs/GDD.md`, krok po kroku. Nie przeskakuj do kolejnych kroków bez zgody.
- Na koniec każdego kroku podaj: listę zmienionych plików, co przetestować w trybie Play i proponowany komunikat commita.
- Nie edytuj ręcznie `Library/`, `Temp/`, `Logs/`, `UserSettings/` ani plików `.meta` (Unity tworzy je sam). `ProjectSettings/` i `Packages/manifest.json` zmieniaj tylko, gdy to konieczne, i powiedz o tym.
- Nie instaluj nowych pakietów bez pytania.
- Git: commituj tylko, gdy Michał o to poprosi; nigdy nie rób `push` ani operacji niszczących historię.
