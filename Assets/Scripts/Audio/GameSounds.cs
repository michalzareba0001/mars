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
        Deny
    }

    /// <summary>
    /// Prosty „dzwonek” na dźwięki: dowolny skrypt woła GameSounds.Play(GameSound.Complete),
    /// a AudioManager (jeśli jest na scenie) to odtwarza. Dzięki temu logika gry nie zależy od audio.
    /// </summary>
    public static class GameSounds
    {
        public static event Action<GameSound> Requested;

        public static void Play(GameSound sound) => Requested?.Invoke(sound);
    }
}
