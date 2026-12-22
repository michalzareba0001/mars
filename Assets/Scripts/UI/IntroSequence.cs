using System;
using System.Collections.Generic;
using MarsColony.Audio;
using UnityEngine;

namespace MarsColony.UI
{
    /// <summary>
    /// Komiks z napisami i lektorem: intro gry albo krótka wstawka fabularna (podpięta pod transmisję
    /// w StoryBeat – leci przed oknem transmisji). Odtwarza IntroPlayer.
    /// Kadry i nagrania robią skrypty w Tools/Cutscenes (n8n + Gemini, ElevenLabs), a ten plik
    /// uzupełnia menu Mars Colony → Dane: intro i wstawki. Liczby poniżej można stroić bez kodu.
    /// </summary>
    [CreateAssetMenu(menuName = "Mars Colony/Intro lub wstawka (komiks)", fileName = "Cutscene")]
    public class IntroSequence : ScriptableObject
    {
        [Serializable]
        public class Panel
        {
            [Tooltip("Identyfikator kadru (jak w Tools/Cutscenes/*.json)")]
            public string id;
            public Texture2D image;
            [Tooltip("Lektor; bez nagrania kadr trwa tyle, ile potrzeba na przeczytanie napisu")]
            public AudioClip voice;
            [TextArea(2, 4)] public string subtitle;
            [Tooltip("Czy na początku kadru zagrać efekt (np. wybuch)")]
            public bool playSound;
            public GameSound sound = GameSound.Explosion;
        }

        public List<Panel> panels = new List<Panel>();

        [Header("Czas")]
        [Tooltip("Najkrótszy czas kadru (s)")]
        public float minPanelSeconds = 4f;
        [Tooltip("Czas czytania napisu bez nagrania (s na znak)")]
        public float secondsPerCharacter = 0.07f;
        [Tooltip("Cisza po nagraniu, zanim przyjdzie następny kadr (s)")]
        public float pauseAfterVoice = 0.9f;
        [Tooltip("Przenikanie kadrów i wyciemnienie na końcu (s)")]
        public float fadeSeconds = 0.8f;

        [Header("Ruch kamery")]
        [Tooltip("Ile kadr się przybliża w czasie wyświetlania (1,1 = o 10%)")]
        public float zoom = 1.1f;
        [Tooltip("Przesunięcie kadru w bok w czasie wyświetlania (część szerokości)")]
        public float pan = 0.03f;

        /// <summary>Ile trwa kadr: nagranie + cisza, a bez nagrania – czas na przeczytanie napisu.</summary>
        public float DurationOf(Panel panel)
        {
            if (panel.voice != null) return Mathf.Max(minPanelSeconds, panel.voice.length + pauseAfterVoice);
            int chars = string.IsNullOrEmpty(panel.subtitle) ? 0 : panel.subtitle.Length;
            return Mathf.Max(minPanelSeconds, chars * secondsPerCharacter);
        }
    }
}
