using System;
using UnityEngine;

namespace MarsColony.SaveSystem
{
    /// <summary>
    /// Ustawienia gracza (ekran „Ustawienia”): głośność, jakość grafiki, pełny ekran, autozapis.
    /// Trzymane w PlayerPrefs, wspólne dla wszystkich zapisów.
    /// </summary>
    public static class GameSettings
    {
        private const string Prefix = "MarsColony.Settings.";

        /// <summary>Możliwe odstępy autozapisu w minutach (0 = wyłączony).</summary>
        public static readonly int[] AutosaveOptions = { 0, 5, 10, 15 };

        /// <summary>Zmiana dowolnego ustawienia (dźwięk od razu dostosowuje głośność).</summary>
        public static event Action Changed;

        public static float MusicVolume
        {
            get => GetFloat("MusicVolume", 1f);
            set => SetFloat("MusicVolume", Mathf.Clamp01(value));
        }

        public static float EffectsVolume
        {
            get => GetFloat("EffectsVolume", 1f);
            set => SetFloat("EffectsVolume", Mathf.Clamp01(value));
        }

        /// <summary>Głośność lektora w transmisjach.</summary>
        public static float VoiceVolume
        {
            get => GetFloat("VoiceVolume", 1f);
            set => SetFloat("VoiceVolume", Mathf.Clamp01(value));
        }

        /// <summary>Co ile minut autozapis (domyślnie 10, 0 = wyłączony).</summary>
        public static int AutosaveMinutes
        {
            get => GetInt("AutosaveMinutes", 10);
            set => SetInt("AutosaveMinutes", Mathf.Max(0, value));
        }

        /// <summary>Czy gracz widział już intro (przy pierwszej „Nowej grze” pokazuje się samo, potem – z menu).</summary>
        public static bool IntroSeen
        {
            get => GetInt("IntroSeen", 0) == 1;
            set => SetInt("IntroSeen", value ? 1 : 0);
        }

        /// <summary>Poziom jakości z Project Settings → Quality (0 = Mobile, 1 = PC). -1 = domyślny dla platformy.</summary>
        public static int QualityLevel
        {
            get => GetInt("Quality", -1);
            set
            {
                SetInt("Quality", value);
                ApplyQuality();
            }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreen;
            set
            {
                Screen.fullScreen = value;
                SetInt("Fullscreen", value ? 1 : 0);
            }
        }

        /// <summary>Czy na tej platformie jest sens przełączać pełny ekran (PC i przeglądarka).</summary>
        public static bool CanToggleFullscreen => !Application.isMobilePlatform;

        /// <summary>Ustawienia graficzne zapisane przez gracza – raz przy starcie gry.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnLaunch()
        {
            ApplyQuality();
        }

        private static void ApplyQuality()
        {
            int level = GetInt("Quality", -1);
            if (level >= 0 && level < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != level)
            {
                QualitySettings.SetQualityLevel(level, true);
            }
        }

        private static float GetFloat(string key, float fallback)
        {
            try
            {
                return PlayerPrefs.GetFloat(Prefix + key, fallback);
            }
            catch
            {
                return fallback;
            }
        }

        private static int GetInt(string key, int fallback)
        {
            try
            {
                return PlayerPrefs.GetInt(Prefix + key, fallback);
            }
            catch
            {
                return fallback;
            }
        }

        private static void SetFloat(string key, float value)
        {
            try
            {
                PlayerPrefs.SetFloat(Prefix + key, value);
                PlayerPrefs.Save();
            }
            catch
            {
                // Bez PlayerPrefs (tryb prywatny przeglądarki) ustawienie działa do końca sesji... albo wcale – trudno.
            }

            Changed?.Invoke();
        }

        private static void SetInt(string key, int value)
        {
            try
            {
                PlayerPrefs.SetInt(Prefix + key, value);
                PlayerPrefs.Save();
            }
            catch
            {
                // jak wyżej
            }

            Changed?.Invoke();
        }
    }
}
