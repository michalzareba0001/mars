using System;

namespace MarsColony.Audio
{
    /// <summary>Zdarzenia dźwiękowe gry.</summary>
    public enum GameSound
    {
        Click,
        Place,
        Complete,
        Notify,
        Warning,
        Alarm,
        Demolish,
        Death,
        Deny,
        /// <summary>Przyziemienie rakiety: głuchy huk i dudnienie.</summary>
        Touchdown,
        /// <summary>Katastrofa statku: wybuch.</summary>
        Explosion
    }

    /// <summary>
    /// Prosty „dzwonek” na dźwięki: dowolny skrypt woła GameSounds.Play(GameSound.Complete),
    /// a AudioManager (jeśli jest na scenie) to odtwarza. Dzięki temu logika gry nie zależy od audio.
    /// </summary>
    public static class GameSounds
    {
        public static event Action<GameSound> Requested;

        /// <summary>
        /// Głośność ryku silników rakiety 0–1 (ustawia RocketExhaust, gra AudioManager w pętli).
        /// Zerowana przy starcie sceny, żeby po wczytaniu gry nie ryczało.
        /// </summary>
        public static float EngineLevel { get; set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => EngineLevel = 0f;

        /// <summary>Wyciszenie na czas wczytywania zapisu.</summary>
        public static bool Muted { get; set; }

        public static void Play(GameSound sound)
        {
            if (!Muted) Requested?.Invoke(sound);
        }

        /// <summary>Lektor (transmisje): nagranie do odtworzenia; null = przerwij to, co gra.</summary>
        public static event Action<UnityEngine.AudioClip> VoiceRequested;

        /// <summary>Odtwarza nagranie lektora (przerywa poprzednie). null – tylko przerywa.</summary>
        public static void PlayVoice(UnityEngine.AudioClip clip) => VoiceRequested?.Invoke(clip);

        public static void StopVoice() => VoiceRequested?.Invoke(null);
    }
}
