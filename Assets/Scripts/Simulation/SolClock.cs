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
        public GameSpeed Speed { get; private set; }

        private GameSpeed speedBeforePause = GameSpeed.Normal;

        private void Awake()
        {
            SetSpeed(startSpeed);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f; // nie zostawiamy zatrzymanego czasu np. po zmianie sceny
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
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

        public void SetSpeed(GameSpeed speed)
        {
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
            float hours = SolProgress * HoursPerSol;
            int h = Mathf.FloorToInt(hours);
            int m = Mathf.FloorToInt((hours - h) * 60f);
            return $"Sol {CurrentSol} · {h:00}:{m:00}";
        }
    }
}
