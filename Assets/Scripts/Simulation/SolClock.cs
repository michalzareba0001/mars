using System;
using UnityEngine;
using UnityEngine.InputSystem;

// Namespace "Simulation", a nie "Time": przy "MarsColony.Time" słowo Time
// w naszym kodzie oznaczałoby namespace zamiast klasy Unity.
namespace MarsColony.Simulation
{
    public enum GameSpeed
    {
        Paused,
        Normal,
        Fast
    }

    /// <summary>
    /// Zegar gry liczony w solach (marsjańskich dniach).
    /// Prędkość ustawia Time.timeScale (0 / 1 / 3), więc wszystko, co używa Time.deltaTime,
    /// samo się zatrzymuje na pauzie. Kamera używa czasu niezależnego od pauzy, więc dalej działa.
    ///
    /// Klawisze: Spacja = pauza / wznów, 1 = ×1, 2 = ×3.
    /// DefaultExecutionOrder(-100): zegar liczy się przed resztą gry w każdej klatce.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class SolClock : MonoBehaviour
    {
        private const float HoursPerSol = 24f;

        [SerializeField] private ColonySettings settings;
        [SerializeField] private GameSpeed startSpeed = GameSpeed.Normal;

        /// <summary>Wywoływane na początku każdego nowego sola (numer sola).</summary>
        public event Action<int> SolStarted;
        public event Action<GameSpeed> SpeedChanged;

        /// <summary>Czas gry w solach od lądowania (np. 3.5 = połowa sola 3).</summary>
        public double TotalSols { get; private set; }
        public int CurrentSol => (int)Math.Floor(TotalSols);
        /// <summary>Część bieżącego sola, która już minęła (0..1).</summary>
        public float SolProgress => (float)(TotalSols - Math.Floor(TotalSols));
        /// <summary>Ile soli minęło w tej klatce (0 na pauzie). Z tego liczy się produkcja i zużycie.</summary>
        public float DeltaSols { get; private set; }
        /// <summary>Ile sekund (przy prędkości ×1) trwa jedna godzina gry.</summary>
        public float SecondsPerGameHour => settings.SecondsPerSol / 24f;
        public GameSpeed Speed { get; private set; }

        private GameSpeed speedBeforePause = GameSpeed.Normal;

        /// <summary>
        /// Natężenie światła słońca: 0 w nocy, 1 w południe. Dzień trwa od 6:00 do 18:00.
        /// </summary>
        public float Daylight => Mathf.Max(0f, Mathf.Sin(2f * Mathf.PI * (SolProgress - 0.25f)));

        /// <summary>
        /// Mnożnik produkcji paneli słonecznych. Średnio w ciągu całego sola wynosi 1,
        /// więc produkcja z definicji modułu to średnia na sol (w południe ok. ×3,14, w nocy 0).
        /// </summary>
        public float SolarMultiplier => Daylight * Mathf.PI;

        private void Awake()
        {
            TotalSols = settings.StartHour / HoursPerSol;
            Building.ModuleDefinition.BuildTimeMultiplier = settings.BuildTimeMultiplier;
            SetSpeed(startSpeed);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f; // nie zostawiamy zatrzymanego czasu np. po zmianie sceny
        }

        /// <summary>Menu na ekranie – klawisze prędkości nie działają (spacja nie wznawia gry pod menu).</summary>
        public bool InputLocked { get; set; }

        /// <summary>Wczytanie zapisu: czas gry (w solach od lądowania).</summary>
        public void RestoreTime(double totalSols)
        {
            TotalSols = System.Math.Max(0.0, totalSols);
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && !InputLocked)
            {
                if (keyboard.spaceKey.wasPressedThisFrame) TogglePause();
                if (keyboard.digit1Key.wasPressedThisFrame) SetSpeed(GameSpeed.Normal);
                if (keyboard.digit2Key.wasPressedThisFrame) SetSpeed(GameSpeed.Fast);
            }

            // Time.deltaTime uwzględnia timeScale: na pauzie 0, przy ×3 trzy razy więcej.
            int solBefore = CurrentSol;
            DeltaSols = Time.deltaTime / settings.SecondsPerSol;
            TotalSols += DeltaSols;

            if (CurrentSol != solBefore)
            {
                SolStarted?.Invoke(CurrentSol);
            }
        }

        // ---------- Sterowanie prędkością (też dla przycisków UI) ----------

        /// <summary>Czy czas jest zatrzymany na stałe (koniec gry) – przyciski prędkości nie działają.</summary>
        public bool IsFrozen { get; private set; }

        /// <summary>Zatrzymuje czas na stałe (ekran wygranej / porażki).</summary>
        public void Freeze()
        {
            SetSpeed(GameSpeed.Paused);
            IsFrozen = true;
        }

        public void SetSpeed(GameSpeed speed)
        {
            if (IsFrozen) return;
            if (speed != GameSpeed.Paused) speedBeforePause = speed;
            Speed = speed;
            Time.timeScale = speed switch
            {
                GameSpeed.Paused => 0f,
                GameSpeed.Fast => settings.FastSpeedMultiplier,
                _ => 1f
            };
            SpeedChanged?.Invoke(speed);
        }

        public void TogglePause() => SetSpeed(Speed == GameSpeed.Paused ? speedBeforePause : GameSpeed.Paused);
        public void Pause() => SetSpeed(GameSpeed.Paused);
        public void SetNormalSpeed() => SetSpeed(GameSpeed.Normal);
        public void SetFastSpeed() => SetSpeed(GameSpeed.Fast);

        /// <summary>Np. „Sol 3 · 14:20” (doba podzielona na 24 marsjańskie godziny).</summary>
        public string FormatTime()
        {
            // Liczymy od razu pełne minuty – przy pełnej godzinie (np. 7:00 = 6,99999…)
            // osobne liczenie godzin i minut dawało „07:-01”.
            int totalMinutes = Mathf.FloorToInt(SolProgress * HoursPerSol * 60f + 0.001f);
            int h = (totalMinutes / 60) % 24;
            int m = totalMinutes % 60;
            return $"Sol {CurrentSol} · {h:00}:{m:00}";
        }
    }
}
