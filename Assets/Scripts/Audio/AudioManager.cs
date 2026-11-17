using MarsColony.Events;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MarsColony.Audio
{
    /// <summary>
    /// Dźwięk w grze:
    ///  - muzyka w tle (pętla lo-fi), klawisz M wycisza / włącza (zapamiętane w PlayerPrefs),
    ///  - efekty na zdarzenia gry (GameSounds.Play), kliknięcia w interfejsie i komunikaty,
    ///  - wiatr w czasie burzy piaskowej – głośniejszy, im silniejsza burza,
    ///  - lektor transmisji (GameSounds.PlayVoice) – muzyka na ten czas cichnie.
    /// Źródła dźwięku tworzy sam (AudioSource na każdy rodzaj); dźwięk jest „2D” (bez położenia w świecie).
    /// Działa też w przeglądarce (dźwięk startuje po pierwszym kliknięciu – tak wymagają przeglądarki).
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        private const string MusicMutedKey = "MarsColony.MusicMuted";
        /// <summary>Komunikat tuż po innym dźwięku nie dostaje swojego „blipa” (bez kakofonii).</summary>
        private const float NotifyQuietSeconds = 0.4f;
        /// <summary>Muzyka w czasie mowy lektora (ułamek zwykłej głośności).</summary>
        private const float MusicUnderVoice = 0.35f;

        [SerializeField] private AudioLibrary library;
        [Tooltip("Burze – głośność wiatru")]
        [SerializeField] private EventManager events;
        [Tooltip("Interfejs – dźwięk kliknięć")]
        [SerializeField] private UIDocument hud;

        private AudioSource music;
        private AudioSource sfx;
        private AudioSource wind;
        private AudioSource engine;
        private AudioSource voice;
        /// <summary>Bieżące przyciszenie muzyki (1 = bez, płynnie zmienia się przy mowie).</summary>
        private float musicDuck = 1f;
        private float lastSoundTime = -10f;
        private bool musicMuted;

        private void Awake()
        {
            music = CreateSource("Music", true);
            sfx = CreateSource("Sfx", false);
            wind = CreateSource("Wind", true);
            engine = CreateSource("Rocket Engine", true);
            engine.ignoreListenerPause = true;
            voice = CreateSource("Voice", false);
            voice.ignoreListenerPause = true;
            GameSounds.EngineLevel = 0f;
            // Dźwięki grają także na pauzie (klik w menu), ale nie zależą od Time.timeScale.
            sfx.ignoreListenerPause = true;
            try
            {
                musicMuted = PlayerPrefs.GetInt(MusicMutedKey, 0) == 1;
            }
            catch
            {
                musicMuted = false;
            }
        }

        private void OnEnable()
        {
            SaveSystem.GameSettings.Changed += ApplyVolumes;
            GameSounds.Requested += Play;
            GameSounds.VoiceRequested += PlayVoice;
            MessageLog.Posted += OnMessage;
            if (hud != null) hud.rootVisualElement?.RegisterCallback<ClickEvent>(OnUiClick, TrickleDown.TrickleDown);
        }

        private void OnDisable()
        {
            SaveSystem.GameSettings.Changed -= ApplyVolumes;
            GameSounds.Requested -= Play;
            GameSounds.VoiceRequested -= PlayVoice;
            MessageLog.Posted -= OnMessage;
            if (hud != null) hud.rootVisualElement?.UnregisterCallback<ClickEvent>(OnUiClick, TrickleDown.TrickleDown);
        }

        private void Start()
        {
            if (library == null) return;
            music.clip = library.Music;
            music.volume = MusicVolume;
            if (music.clip != null) music.Play();
            wind.clip = library.Wind;
            wind.volume = 0f;
            if (wind.clip != null) wind.Play();
            engine.clip = library.Engine;
            engine.volume = 0f;
        }

        private void Update()
        {
            if (library == null) return;

            // Wiatr: głośność według siły burzy (narasta i cichnie płynnie).
            float storm = events != null ? events.StormIntensity01 : 0f;
            UpdateEngine();
            UpdateMusicDuck();
            float windTarget = storm * library.WindVolume * SaveSystem.GameSettings.EffectsVolume;
            wind.volume = Mathf.MoveTowards(wind.volume, windTarget, Time.unscaledDeltaTime * 0.5f);

            // M – wycisz / włącz muzykę.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame) ToggleMusic();
        }

        /// <summary>Czy muzyka jest wyciszona (przycisk na górnym pasku pokazuje to przygaszeniem).</summary>
        public bool MusicMuted => musicMuted;

        public void ToggleMusic()
        {
            musicMuted = !musicMuted;
            ApplyVolumes();
            try
            {
                PlayerPrefs.SetInt(MusicMutedKey, musicMuted ? 1 : 0);
                PlayerPrefs.Save();
            }
            catch
            {
                // Brak zapisu (np. tryb prywatny przeglądarki) – trudno, zadziała do końca sesji.
            }

            MessageLog.Post(musicMuted ? "Muzyka wyciszona (M – włącz)." : "Muzyka włączona (M – wycisz).", 2f);
        }

        private void Play(GameSound sound)
        {
            if (library == null) return;
            (AudioClip clip, float volume) = library.Get(sound);
            if (clip == null) return;
            sfx.PlayOneShot(clip, volume * SaveSystem.GameSettings.EffectsVolume);
            lastSoundTime = Time.unscaledTime;
        }

        /// <summary>Nagranie lektora – przerywa poprzednie; null tylko zatrzymuje.</summary>
        private void PlayVoice(AudioClip clip)
        {
            if (voice == null) return;
            voice.Stop();
            if (clip == null || GameSounds.Muted) return;
            voice.clip = clip;
            voice.volume = SaveSystem.GameSettings.VoiceVolume;
            voice.Play();
        }

        /// <summary>Muzyka płynnie cichnie, gdy mówi lektor, i wraca po jego słowach.</summary>
        private void UpdateMusicDuck()
        {
            float target = voice != null && voice.isPlaying ? MusicUnderVoice : 1f;
            if (Mathf.Approximately(musicDuck, target)) return;
            musicDuck = Mathf.MoveTowards(musicDuck, target, Time.unscaledDeltaTime * 2f);
            ApplyVolumes();
        }

        /// <summary>Ryk silników rakiety: pętla włącza się, gdy silniki pracują; wyżej i głośniej przy pełnym ciągu.</summary>
        private void UpdateEngine()
        {
            if (engine.clip == null) return;
            float level = Mathf.Clamp01(GameSounds.EngineLevel);
            float target = level * library.EngineVolume * SaveSystem.GameSettings.EffectsVolume;
            engine.volume = Mathf.MoveTowards(engine.volume, target, Time.unscaledDeltaTime * 1.5f);
            engine.pitch = 0.8f + 0.3f * level;
            if (engine.volume > 0.001f && !engine.isPlaying) engine.Play();
            else if (engine.volume <= 0.001f && engine.isPlaying) engine.Stop();
        }

        /// <summary>Głośność muzyki: z biblioteki × suwak w ustawieniach (0, gdy wyciszona klawiszem M).</summary>
        private float MusicVolume =>
            musicMuted || library == null ? 0f : library.MusicVolume * SaveSystem.GameSettings.MusicVolume * musicDuck;

        /// <summary>Zmiana w ustawieniach (suwaki) albo wyciszenie – od razu nowa głośność muzyki.</summary>
        private void ApplyVolumes()
        {
            if (music != null) music.volume = MusicVolume;
            if (voice != null) voice.volume = SaveSystem.GameSettings.VoiceVolume;
        }

        private void OnMessage(string text, float seconds, bool important)
        {
            if (Time.unscaledTime - lastSoundTime < NotifyQuietSeconds) return;
            Play(GameSound.Notify);
        }

        private void OnUiClick(ClickEvent evt) => Play(GameSound.Click);

        private AudioSource CreateSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var source = go.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            return source;
        }
    }
}
