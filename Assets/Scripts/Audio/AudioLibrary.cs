using UnityEngine;

namespace MarsColony.Audio
{
    /// <summary>
    /// Wszystkie dźwięki gry w jednym miejscu (Assets/Data/Audio/AudioLibrary.asset) i ich głośności.
    /// Klipy generuje Mars Colony → Dźwięk: efekty i muzyka; można je podmienić na nagrania.
    /// </summary>
    [CreateAssetMenu(fileName = "AudioLibrary", menuName = "Mars Colony/Biblioteka dźwięków")]
    public class AudioLibrary : ScriptableObject
    {
        [Header("Efekty")]
        [SerializeField] private AudioClip click;
        [SerializeField] private AudioClip place;
        [SerializeField] private AudioClip complete;
        [SerializeField] private AudioClip notify;
        [SerializeField] private AudioClip warning;
        [SerializeField] private AudioClip alarm;
        [SerializeField] private AudioClip demolish;
        [SerializeField] private AudioClip death;
        [SerializeField] private AudioClip deny;
        [SerializeField] private AudioClip touchdown;
        [SerializeField] private AudioClip explosion;
        [Tooltip("Ryk silników rakiety (pętla)")]
        [SerializeField] private AudioClip engine;
        [SerializeField, Range(0f, 1f)] private float engineVolume = 0.9f;
        [Tooltip("Pętla wiatru w czasie burzy piaskowej")]
        [SerializeField] private AudioClip wind;

        [Header("Muzyka")]
        [SerializeField] private AudioClip music;

        [Header("Głośność")]
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 0.7f;
        [SerializeField, Range(0f, 1f)] private float clickVolume = 0.35f;
        [SerializeField, Range(0f, 1f)] private float windVolume = 0.5f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.45f;

        public AudioClip Wind => wind;
        public AudioClip Engine => engine;
        public float EngineVolume => engineVolume;
        public AudioClip Music => music;
        public float SfxVolume => sfxVolume;
        public float WindVolume => windVolume;
        public float MusicVolume => musicVolume;

        /// <summary>Klip i głośność dla zdarzenia.</summary>
        public (AudioClip clip, float volume) Get(GameSound sound) => sound switch
        {
            GameSound.Click => (click, clickVolume),
            GameSound.Place => (place, sfxVolume),
            GameSound.Complete => (complete, sfxVolume),
            GameSound.Notify => (notify, sfxVolume * 0.6f),
            GameSound.Warning => (warning, sfxVolume),
            GameSound.Alarm => (alarm, sfxVolume),
            GameSound.Demolish => (demolish, sfxVolume),
            GameSound.Death => (death, sfxVolume),
            GameSound.Deny => (deny, sfxVolume * 0.7f),
            GameSound.Touchdown => (touchdown, 1f),
            GameSound.Explosion => (explosion, 1f),
            _ => (null, 0f)
        };
    }
}
