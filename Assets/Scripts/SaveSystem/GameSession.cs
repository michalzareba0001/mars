using MarsColony.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarsColony.SaveSystem
{
    public enum LaunchMode
    {
        /// <summary>Ekran początkowy (start aplikacji, „Menu główne”).</summary>
        MainMenu,
        /// <summary>Od razu nowa gra (lądowanie) – np. „Zagraj ponownie”.</summary>
        NewGame,
        /// <summary>Scena wczytuje zapis ze slotu SlotToLoad.</summary>
        LoadSave,
        /// <summary>Trwa rozgrywka.</summary>
        Playing
    }

    /// <summary>
    /// Co ma się stać po (ponownym) załadowaniu sceny gry. Statyczne pole przeżywa zmianę sceny,
    /// więc „Wczytaj grę” ustawia tryb i slot, a potem ładuje scenę od nowa – świat startuje czysty
    /// i SaveManager odtwarza w nim zapisany stan.
    /// Mapa: przy starcie aplikacji, w menu i przy nowej grze losowane jest nowe ziarno mapy (WorldSeed),
    /// a przy wczytaniu zapisu – ziarno z zapisu (ta sama mapa co w zapisanej grze).
    /// </summary>
    public static class GameSession
    {
        public static LaunchMode Mode { get; set; } = LaunchMode.MainMenu;
        public static string SlotToLoad { get; private set; }

        public static bool IsLoadingSave => Mode == LaunchMode.LoadSave;

        // W edytorze może być wyłączone przeładowanie domeny – wtedy statyczne pola zostają z poprzedniego Play.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnLaunch()
        {
            Mode = LaunchMode.MainMenu;
            SlotToLoad = null;
            WorldSeed.Current = WorldSeed.NewRandom();
            WorldSeed.MapCells = WorldSeed.DefaultMapCells;
        }

        public static void StartNewGame() => Reload(LaunchMode.NewGame, null);

        public static void LoadGame(string slot) => Reload(LaunchMode.LoadSave, slot);

        public static void ReturnToMenu() => Reload(LaunchMode.MainMenu, null);

        private static void Reload(LaunchMode mode, string slot)
        {
            Mode = mode;
            SlotToLoad = slot;
            // Nowa gra / menu – nowa mapa; wczytanie – mapa z zapisu (stare zapisy bez ziarna: mapa ze sceny).
            if (mode == LaunchMode.LoadSave)
            {
                SaveGame game = SaveStorage.Read(slot, out _);
                WorldSeed.Current = game != null ? game.worldSeed : 0;
                // Zapisy sprzed powiększenia mapy (bez rozmiaru) – na starej mapie 192 m, żeby budynki stały na swoich polach.
                WorldSeed.MapCells = game != null && game.mapCells > 0 ? game.mapCells : WorldSeed.LegacyMapCells;
            }
            else
            {
                WorldSeed.Current = WorldSeed.NewRandom();
                WorldSeed.MapCells = WorldSeed.DefaultMapCells;
            }

            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        /// <summary>Wyjście z gry (w przeglądarce nie działa – tam przycisk jest ukryty).</summary>
        public static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Czy na tej platformie da się zamknąć grę przyciskiem (nie w przeglądarce).</summary>
        public static bool CanQuit => Application.platform != RuntimePlatform.WebGLPlayer;
    }
}
