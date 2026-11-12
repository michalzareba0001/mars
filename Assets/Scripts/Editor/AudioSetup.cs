using System;
using System.IO;
using MarsColony.Audio;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Efekty dźwiękowe i muzyka generowane z kodu (synteza), zapisywane jako WAV w Assets/Audio.
    /// Unity kompresuje je przy imporcie (Vorbis), więc w grze to zwykłe klipy – działają też w przeglądarce.
    /// Menu: Mars Colony → Dźwięk: efekty i muzyka. Można uruchomić ponownie (te same pliki).
    /// Później można podmienić pliki na nagrania – wystarczy zachować nazwy albo przepiąć je w AudioLibrary.
    /// (Skrypt edytora – System.IO jest tu w porządku, nie trafia do gry.)
    /// </summary>
    public static class AudioSetup
    {
        private const int Rate = 22050;
        private const string SfxFolder = "Assets/Audio/Sfx";
        private const string MusicFolder = "Assets/Audio/Music";
        private const string LibraryPath = "Assets/Data/Audio/AudioLibrary.asset";

        [MenuItem("Mars Colony/Dźwięk: efekty i muzyka")]
        public static void Run()
        {
            EnsureFolder("Assets", "Audio");
            EnsureFolder("Assets/Audio", "Sfx");
            EnsureFolder("Assets/Audio", "Music");
            EnsureFolder("Assets/Data", "Audio");

            var library = AssetDatabase.LoadAssetAtPath<AudioLibrary>(LibraryPath);
            if (library == null)
            {
                library = ScriptableObject.CreateInstance<AudioLibrary>();
                AssetDatabase.CreateAsset(library, LibraryPath);
            }

            var so = new SerializedObject(library);
            so.FindProperty("click").objectReferenceValue = Save(SfxFolder, "ui_click", Click(), false);
            so.FindProperty("place").objectReferenceValue = Save(SfxFolder, "build_place", Place(), false);
            so.FindProperty("complete").objectReferenceValue = Save(SfxFolder, "build_complete", Complete(), false);
            so.FindProperty("notify").objectReferenceValue = Save(SfxFolder, "notify", Notify(), false);
            so.FindProperty("warning").objectReferenceValue = Save(SfxFolder, "warning", Warning(), false);
            so.FindProperty("alarm").objectReferenceValue = Save(SfxFolder, "alarm", Alarm(), false);
            so.FindProperty("demolish").objectReferenceValue = Save(SfxFolder, "demolish", Demolish(), false);
            so.FindProperty("death").objectReferenceValue = Save(SfxFolder, "death", Death(), false);
            so.FindProperty("deny").objectReferenceValue = Save(SfxFolder, "deny", Deny(), false);
            so.FindProperty("wind").objectReferenceValue = Save(SfxFolder, "storm_wind_loop", Wind(), true);
            so.FindProperty("touchdown").objectReferenceValue = Save(SfxFolder, "rocket_touchdown", Touchdown(), false);
            so.FindProperty("explosion").objectReferenceValue = Save(SfxFolder, "rocket_explosion", Explosion(), false);
            so.FindProperty("engine").objectReferenceValue = Save(SfxFolder, "rocket_engine_loop", EngineRoar(), true);
            so.FindProperty("music").objectReferenceValue = Save(MusicFolder, "space_ambient_loop", SpaceAmbient(), true);
            // Stara pętla lo-fi (zastąpiona ambientem).
            if (AssetDatabase.LoadAssetAtPath<AudioClip>($"{MusicFolder}/lofi_mars_loop.wav") != null)
                AssetDatabase.DeleteAsset($"{MusicFolder}/lofi_mars_loop.wav");
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(library);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: dźwięki i muzyka gotowe (Assets/Audio).");
        }

        // =====================================================================
        // Efekty
        // =====================================================================

        /// <summary>Kliknięcie w przycisk: krótki, miękki „tik”.</summary>
        private static float[] Click()
        {
            float[] s = Buffer(0.06f);
            var rnd = new System.Random(1);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 90f);
                s[i] = (Mathf.Sin(2f * Mathf.PI * 1400f * t) * 0.6f + (float)(rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 600f) * 0.4f) * env * 0.5f;
            }

            return s;
        }

        /// <summary>Postawienie budynku: dwa tony w górę.</summary>
        private static float[] Place()
        {
            float[] s = Buffer(0.32f);
            AddTone(s, 0f, 0.14f, Note(72), 0.35f, 2);
            AddTone(s, 0.12f, 0.2f, Note(79), 0.35f, 2);
            return s;
        }

        /// <summary>Ukończenie budowy: dzwoneczek (arpeggio C-E-G-C).</summary>
        private static float[] Complete()
        {
            float[] s = Buffer(1.2f);
            int[] notes = { 72, 76, 79, 84 };
            for (int i = 0; i < notes.Length; i++) AddBell(s, i * 0.09f, 0.9f, Note(notes[i]), 0.28f);
            return s;
        }

        /// <summary>Powiadomienie: krótki, cichy „blip”.</summary>
        private static float[] Notify()
        {
            float[] s = Buffer(0.25f);
            AddBell(s, 0f, 0.22f, Note(81), 0.22f);
            AddBell(s, 0.06f, 0.18f, Note(88), 0.12f);
            return s;
        }

        /// <summary>Ostrzeżenie (prognoza burzy): dwa opadające tony.</summary>
        private static float[] Warning()
        {
            float[] s = Buffer(0.7f);
            AddTone(s, 0f, 0.28f, Note(76), 0.35f, 3);
            AddTone(s, 0.3f, 0.35f, Note(69), 0.35f, 3);
            return s;
        }

        /// <summary>Alarm (burza, awaria): trzy pulsujące sygnały.</summary>
        private static float[] Alarm()
        {
            float[] s = Buffer(1.0f);
            for (int k = 0; k < 3; k++)
            {
                float start = k * 0.3f;
                AddTone(s, start, 0.2f, Note(74), 0.3f, 5);
                AddTone(s, start, 0.2f, Note(81), 0.15f, 5);
            }

            return LowPass(s, 0.35f);
        }

        /// <summary>Rozbiórka: niski łomot i szum.</summary>
        private static float[] Demolish()
        {
            float[] s = Buffer(0.6f);
            var rnd = new System.Random(7);
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(110f, 40f, Mathf.Clamp01(t * 4f)) * t) * Mathf.Exp(-t * 9f);
                float noise = (float)(rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 7f) * 0.5f;
                s[i] = (thump + noise) * 0.5f;
            }

            return LowPass(s, 0.25f);
        }

        /// <summary>Śmierć astronauty: smutny, niski akord molowy.</summary>
        private static float[] Death()
        {
            float[] s = Buffer(2.2f);
            foreach (int n in new[] { 45, 52, 57, 60 }) AddPad(s, 0f, 2.1f, Note(n), 0.16f);
            return LowPass(s, 0.2f);
        }

        /// <summary>Odmowa (brak zasobów, zablokowany budynek): krótki brzęczyk.</summary>
        private static float[] Deny()
        {
            float[] s = Buffer(0.2f);
            AddTone(s, 0f, 0.17f, Note(50), 0.3f, 7);
            return LowPass(s, 0.3f);
        }

        /// <summary>Wiatr burzy piaskowej (pętla 6 s): szum filtrowany, który wolno „faluje”.</summary>
        private static float[] Wind()
        {
            float[] s = Buffer(6f);
            var rnd = new System.Random(11);
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float gust = 0.55f + 0.3f * Mathf.Sin(2f * Mathf.PI * t / 3f) + 0.15f * Mathf.Sin(2f * Mathf.PI * t / 1.5f + 1f);
                float white = (float)(rnd.NextDouble() * 2 - 1);
                float cutoff = 0.02f + 0.05f * gust;
                lp1 += cutoff * (white - lp1);
                lp2 += cutoff * (lp1 - lp2);
                s[i] = lp2 * gust * 3.2f;
            }

            return MakeLoop(s, 0.5f);
        }

        // =====================================================================
        // Rakiety
        // =====================================================================

        /// <summary>
        /// Ryk silników rakiety (pętla 4 s): głęboki, dudniący szum (podwójnie filtrowany), trzaski spalania
        /// i niski pulsujący pomruk. Głośność i wysokość zmienia w grze ciąg silników.
        /// </summary>
        private static float[] EngineRoar()
        {
            float[] s = Buffer(4.5f);
            var rnd = new System.Random(21);
            float lp1 = 0f, lp2 = 0f, lp3 = 0f, mid = 0f, crackle = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)(rnd.NextDouble() * 2 - 1);
                // Dudnienie: szum mocno przefiltrowany (prawie sam bas).
                lp1 += 0.05f * (white - lp1);
                lp2 += 0.05f * (lp1 - lp2);
                lp3 += 0.08f * (lp2 - lp3);
                // Szum średnich tonów – „syk” wylotu.
                mid += 0.3f * (white - mid);
                // Trzaski: krótkie losowe impulsy, które szybko gasną.
                if (rnd.NextDouble() < 0.0025) crackle = (float)(rnd.NextDouble() * 0.8 + 0.4) * (rnd.NextDouble() < 0.5 ? -1f : 1f);
                crackle *= 0.985f;
                float pulse = 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 7f * t) * Mathf.Sin(2f * Mathf.PI * 0.5f * t);
                float rumble = Mathf.Sin(2f * Mathf.PI * 38f * t) * 0.25f + Mathf.Sin(2f * Mathf.PI * 55f * t) * 0.15f;
                s[i] = (lp3 * 9f + mid * 0.22f + crackle * 0.35f + rumble) * pulse;
            }

            return Normalize(MakeLoop(LowPass(s, 0.45f), 0.6f), 0.85f);
        }

        /// <summary>Przyziemienie: głuchy huk (niski „bum” opadający w dół) i długie dudnienie pyłu.</summary>
        private static float[] Touchdown()
        {
            float[] s = Buffer(3f);
            var rnd = new System.Random(31);
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(70f, 28f, Mathf.Clamp01(t * 2.5f)) * t) * Mathf.Exp(-t * 3.2f);
                float white = (float)(rnd.NextDouble() * 2 - 1);
                lp += 0.06f * (white - lp);
                lp2 += 0.06f * (lp - lp2);
                float rumble = lp2 * 6f * Mathf.Exp(-t * 1.2f) * Mathf.Clamp01(t * 20f);
                s[i] = boom * 0.9f + rumble;
            }

            return LowPass(s, 0.5f);
        }

        /// <summary>Wybuch: ostry trzask, potężne „bum” i długi, trzeszczący pomruk ognia.</summary>
        private static float[] Explosion()
        {
            float[] s = Buffer(5f);
            var rnd = new System.Random(41);
            float lp = 0f, lp2 = 0f, crackle = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float white = (float)(rnd.NextDouble() * 2 - 1);
                float crack = white * Mathf.Exp(-t * 30f) * 0.8f;
                float boom = Mathf.Sin(2f * Mathf.PI * Mathf.Lerp(55f, 22f, Mathf.Clamp01(t * 1.5f)) * t) * Mathf.Exp(-t * 1.6f);
                lp += 0.04f * (white - lp);
                lp2 += 0.04f * (lp - lp2);
                float roar = lp2 * 9f * Mathf.Exp(-t * 0.7f);
                if (rnd.NextDouble() < 0.004 * Mathf.Exp(-t * 0.6f)) crackle = (float)(rnd.NextDouble() * 0.6 + 0.2);
                crackle *= 0.97f;
                s[i] = crack + boom + roar + crackle * 0.4f;
            }

            return LowPass(s, 0.4f);
        }

        // =====================================================================
        // Muzyka: kosmiczny ambient
        // =====================================================================

        /// <summary>
        /// Kosmiczny ambient (ok. 64 s, pętla bez szwu): powolne, rozstrojone pady Dm9 → B♭maj7 → Fmaj7 → C/E
        /// (po 16 s), głęboki dron D, delikatne „migoczące” arpeggio dzwonków z długim echem, rzadkie wysokie
        /// „gwiazdki” i cichy szum wiatru słonecznego. Bez perkusji – spokojne tło do planowania.
        /// </summary>
        private static float[] SpaceAmbient()
        {
            const float length = 64f;
            const float chordSeconds = 16f;
            float[] pads = Buffer(length);
            float[] bells = Buffer(length);
            float[] bed = Buffer(length);
            var rnd = new System.Random(4242);

            int[][] chords =
            {
                new[] { 50, 57, 60, 64, 65 }, // Dm9 (D A C E F)
                new[] { 46, 53, 57, 62, 65 }, // B♭maj7 (B♭ F A D F)
                new[] { 41, 53, 57, 60, 64 }, // Fmaj7 (F F A C E)
                new[] { 40, 52, 55, 60, 62 }  // C/E (E E G C D)
            };

            // Pady: każdy akord narasta 5 s i zachodzi na następny (przenikanie), pętla przekręca się na początek.
            for (int c = 0; c < chords.Length; c++)
            {
                float start = c * chordSeconds;
                foreach (int note in chords[c]) AddSpacePad(pads, start, chordSeconds + 6f, Note(note), 0.05f, rnd);
            }

            // Dron: D1 + D2, powoli „oddycha”.
            for (int i = 0; i < bed.Length; i++)
            {
                float t = i / (float)Rate;
                float breath = 0.75f + 0.25f * Mathf.Sin(2f * Mathf.PI * t / length * 2f);
                bed[i] += (Mathf.Sin(2f * Mathf.PI * Note(38) * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * Note(26) * t) * 0.35f) * 0.12f * breath;
            }

            // Arpeggio dzwonków: co 0,5 s nuta z akordu (dwie oktawy wyżej), cicho, z długim echem.
            for (int step = 0; step < (int)(length / 0.5f); step++)
            {
                if (rnd.NextDouble() < 0.35) continue; // przerwy – oddech
                float t = step * 0.5f;
                int[] chord = chords[(int)(t / chordSeconds) % chords.Length];
                int note = chord[1 + rnd.Next(chord.Length - 1)] + 24;
                AddSpaceBell(bells, t, 2.5f, Note(note), 0.035f + (float)rnd.NextDouble() * 0.02f);
            }

            // Rzadkie, wysokie „gwiazdki”.
            for (int k = 0; k < 10; k++)
            {
                float t = (float)rnd.NextDouble() * length;
                int[] chord = chords[(int)(t / chordSeconds) % chords.Length];
                AddSpaceBell(bells, t, 4f, Note(chord[rnd.Next(chord.Length)] + 36), 0.02f);
            }

            bells = Echo(bells, 0.75f, 0.55f, 7);
            pads = Echo(pads, 1.1f, 0.3f, 3);

            // Wiatr słoneczny: bardzo cichy, filtrowany szum, który wolno narasta i opada.
            float lp1 = 0f, lp2 = 0f;
            for (int i = 0; i < bed.Length; i++)
            {
                float t = i / (float)Rate;
                lp1 += 0.01f * ((float)(rnd.NextDouble() * 2 - 1) - lp1);
                lp2 += 0.01f * (lp1 - lp2);
                float swell = 0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * t / (length / 2f));
                bed[i] += lp2 * 0.5f * swell;
            }

            var music = new float[pads.Length];
            for (int i = 0; i < music.Length; i++) music[i] = pads[i] + bells[i] + bed[i];
            music = LowPass(music, 0.6f);
            return Normalize(music, 0.6f);
        }

        /// <summary>Pad: trzy rozstrojone głosy (sinus + słabe harmoniczne), wolne narastanie i wybrzmienie, „oddychająca” barwa.</summary>
        private static void AddSpacePad(float[] s, float start, float duration, float freq, float volume, System.Random rnd)
        {
            int from = (int)(start * Rate), count = (int)(duration * Rate);
            float phase = (float)rnd.NextDouble() * 6.28f;
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float env = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / 5f)) * Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((duration - t) / 6f));
                float brightness = 0.25f + 0.2f * Mathf.Sin(2f * Mathf.PI * 0.07f * t + phase);
                float tone = 0f;
                foreach (float detune in new[] { 0.997f, 1f, 1.004f })
                {
                    float f = freq * detune;
                    tone += Mathf.Sin(2f * Mathf.PI * f * t + phase) + brightness * Mathf.Sin(4f * Mathf.PI * f * t)
                            + brightness * 0.4f * Mathf.Sin(6f * Mathf.PI * f * t);
                }

                s[index] += tone / 3f * env * volume;
            }
        }

        /// <summary>Szklany dzwonek: sinus + nieharmoniczny alikwot, długie wybrzmienie.</summary>
        private static void AddSpaceBell(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)(duration * Rate);
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 300f) * Mathf.Exp(-t * 2.2f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.3f * Mathf.Sin(2f * Mathf.PI * freq * 2.41f * t) * Mathf.Exp(-t * 5f);
                s[index] += tone * env * volume;
            }
        }

        // =====================================================================
        // (Stara) muzyka lo-fi – zostawiona na wypadek powrotu
        // =====================================================================

        /// <summary>
        /// Pętla lo-fi „kosmiczna”: 72 BPM, 16 taktów (ok. 53 s). Akordy elektrycznego pianina
        /// Am9 → Fmaj7 → Cmaj7 → Em7 (po 2 takty, dwa razy), miękki bas, perkusja z „bujaniem” (swing),
        /// rzadka melodia z pentatoniki a-moll z echem, trzaski winylu i ciepły filtr.
        /// </summary>
        private static float[] LofiMusic()
        {
            const float bpm = 72f;
            const int bars = 16;
            float beat = 60f / bpm;
            float bar = beat * 4f;
            float length = bar * bars;
            float[] music = Buffer(length);
            float[] keys = Buffer(length);
            float[] lead = Buffer(length);
            var rnd = new System.Random(2026);

            int[][] chords =
            {
                new[] { 57, 60, 64, 67, 71 }, // Am9 (A C E G B)
                new[] { 53, 57, 60, 64 },     // Fmaj7
                new[] { 48, 55, 59, 64 },     // Cmaj7 (C G B E)
                new[] { 52, 55, 59, 62 }      // Em7
            };
            int[] roots = { 45, 41, 36, 40 };
            int[] pentatonic = { 69, 72, 74, 76, 79, 81, 84 };

            for (int b = 0; b < bars; b++)
            {
                int chord = (b / 2) % 4;
                float barStart = b * bar;

                // Pianino: akord na „raz” i cichszy na „trzy”, lekko rozstrzelony (strum).
                for (int n = 0; n < chords[chord].Length; n++)
                {
                    float strum = n * 0.018f;
                    AddEPiano(keys, barStart + strum, bar * 0.95f, Note(chords[chord][n]), 0.07f);
                    if (b % 2 == 1) AddEPiano(keys, barStart + beat * 2f + strum, beat * 1.8f, Note(chords[chord][n] + 12), 0.03f);
                }

                // Bas: pryma na 1 i 3 (na 3 czasem kwinta).
                AddBass(music, barStart, beat * 1.6f, Note(roots[chord]), 0.32f);
                AddBass(music, barStart + beat * 2f, beat * 1.4f, Note(roots[chord] + (b % 2 == 0 ? 7 : 0)), 0.26f);

                // Perkusja z swingiem.
                for (int k = 0; k < 8; k++)
                {
                    float swing = k % 2 == 1 ? beat * 0.12f : 0f;
                    float t = barStart + k * beat / 2f + swing;
                    AddHat(music, t, k % 2 == 0 ? 0.05f : 0.032f, rnd);
                }

                AddKick(music, barStart, 0.55f);
                AddKick(music, barStart + beat * 1.5f + beat * 0.12f, 0.35f);
                AddKick(music, barStart + beat * 2f, 0.5f);
                AddSnare(music, barStart + beat, 0.22f, rnd);
                AddSnare(music, barStart + beat * 3f, 0.22f, rnd);

                // Melodia: 2–3 nuty na takt (nie w każdym takcie), pentatonika – zawsze pasuje do akordów.
                if (b >= 2 && b % 4 != 3)
                {
                    int count = 2 + rnd.Next(2);
                    for (int m = 0; m < count; m++)
                    {
                        float t = barStart + beat * (rnd.Next(8) * 0.5f);
                        int note = pentatonic[rnd.Next(pentatonic.Length)];
                        AddLead(lead, t, beat * (0.8f + (float)rnd.NextDouble()), Note(note), 0.06f);
                    }
                }
            }

            // Kosmiczny pogłos: echo na melodii i pianinie.
            lead = Echo(lead, beat * 0.75f, 0.45f, 5);
            keys = Echo(keys, beat * 1.5f, 0.25f, 3);
            for (int i = 0; i < music.Length; i++) music[i] += keys[i] + lead[i];

            // Trzaski winylu i delikatny szum taśmy.
            for (int i = 0; i < music.Length; i++)
            {
                if (rnd.NextDouble() < 0.00025) music[i] += (float)(rnd.NextDouble() * 2 - 1) * 0.25f;
                music[i] += (float)(rnd.NextDouble() * 2 - 1) * 0.004f;
            }

            // Wszystkie nuty przekręcają się na początek (indeks % długość), więc pętla jest bez szwu – bez przycinania.
            music = LowPass(music, 0.42f);
            return Normalize(music, 0.7f);
        }

        // ---------- Instrumenty ----------

        private static void AddEPiano(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)((duration + 0.6f) * Rate);
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length; // przekręcamy na początek – pętla bez przerwy
                float t = i / (float)Rate;
                float env = Mathf.Exp(-t * 1.6f) * Mathf.Clamp01(t * 200f) * (t > duration ? Mathf.Exp(-(t - duration) * 8f) : 1f);
                float tremolo = 1f + 0.15f * Mathf.Sin(2f * Mathf.PI * 4.5f * t);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.25f * Mathf.Sin(2f * Mathf.PI * freq * 2.003f * t) * Mathf.Exp(-t * 4f)
                             + 0.1f * Mathf.Sin(2f * Mathf.PI * freq * 3f * t) * Mathf.Exp(-t * 6f);
                s[index] += tone * env * tremolo * volume;
            }
        }

        private static void AddBass(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)((duration + 0.2f) * Rate);
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 80f) * Mathf.Exp(-t * 1.2f) * (t > duration ? Mathf.Exp(-(t - duration) * 20f) : 1f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.15f * Mathf.Sin(2f * Mathf.PI * freq * 2f * t);
                s[index] += tone * env * volume;
            }
        }

        private static void AddLead(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)((duration + 0.4f) * Rate);
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float vibrato = 1f + 0.004f * Mathf.Sin(2f * Mathf.PI * 5f * t) * Mathf.Clamp01(t * 3f);
                float env = Mathf.Clamp01(t * 25f) * (t > duration ? Mathf.Exp(-(t - duration) * 6f) : Mathf.Exp(-t * 0.8f));
                float tone = Mathf.Sin(2f * Mathf.PI * freq * vibrato * t) + 0.2f * Mathf.Sin(4f * Mathf.PI * freq * vibrato * t);
                s[index] += tone * env * volume;
            }
        }

        private static void AddKick(float[] s, float start, float volume)
        {
            int from = (int)(start * Rate), count = (int)(0.35f * Rate);
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float freq = Mathf.Lerp(110f, 42f, Mathf.Clamp01(t * 12f));
                phase += 2f * Mathf.PI * freq / Rate;
                s[index] += Mathf.Sin(phase) * Mathf.Exp(-t * 11f) * volume;
            }
        }

        private static void AddSnare(float[] s, float start, float volume, System.Random rnd)
        {
            int from = (int)(start * Rate), count = (int)(0.25f * Rate);
            float lp = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                lp += 0.35f * ((float)(rnd.NextDouble() * 2 - 1) - lp);
                float body = Mathf.Sin(2f * Mathf.PI * 190f * t) * Mathf.Exp(-t * 30f) * 0.4f;
                s[index] += (lp * Mathf.Exp(-t * 16f) + body) * volume;
            }
        }

        private static void AddHat(float[] s, float start, float volume, System.Random rnd)
        {
            int from = (int)(start * Rate), count = (int)(0.06f * Rate);
            float last = 0f;
            for (int i = 0; i < count; i++)
            {
                int index = (from + i) % s.Length;
                float t = i / (float)Rate;
                float white = (float)(rnd.NextDouble() * 2 - 1);
                float high = white - last; // prosty filtr górnoprzepustowy
                last = white;
                s[index] += high * Mathf.Exp(-t * 70f) * volume;
            }
        }

        // ---------- Proste tony do efektów ----------

        /// <summary>Ton z łagodnym narastaniem i wybrzmieniem; harmonics = ile nieparzystych harmonicznych (barwa).</summary>
        private static void AddTone(float[] s, float start, float duration, float freq, float volume, int harmonics)
        {
            int from = (int)(start * Rate), count = (int)(duration * Rate);
            for (int i = 0; i < count && from + i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 150f) * Mathf.Clamp01((duration - t) * 25f);
                float tone = 0f;
                for (int h = 0; h < harmonics; h++)
                {
                    int k = 2 * h + 1;
                    tone += Mathf.Sin(2f * Mathf.PI * freq * k * t) / k;
                }

                s[from + i] += tone * env * volume;
            }
        }

        private static void AddBell(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)(duration * Rate);
            for (int i = 0; i < count && from + i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 400f) * Mathf.Exp(-t * 5f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + 0.4f * Mathf.Sin(2f * Mathf.PI * freq * 2.76f * t) * Mathf.Exp(-t * 9f);
                s[from + i] += tone * env * volume;
            }
        }

        private static void AddPad(float[] s, float start, float duration, float freq, float volume)
        {
            int from = (int)(start * Rate), count = (int)(duration * Rate);
            for (int i = 0; i < count && from + i < s.Length; i++)
            {
                float t = i / (float)Rate;
                float env = Mathf.Clamp01(t * 4f) * Mathf.Clamp01((duration - t) * 2f);
                float tone = Mathf.Sin(2f * Mathf.PI * freq * t) + Mathf.Sin(2f * Mathf.PI * freq * 1.004f * t) * 0.7f;
                s[from + i] += tone * env * volume;
            }
        }

        // ---------- Obróbka ----------

        private static float Note(int midi) => 440f * Mathf.Pow(2f, (midi - 69) / 12f);

        private static float[] Buffer(float seconds) => new float[Mathf.CeilToInt(seconds * Rate)];

        /// <summary>Filtr dolnoprzepustowy (ciepły, „lo-fi” dźwięk). amount 0..1 – im mniej, tym ciemniej.</summary>
        private static float[] LowPass(float[] s, float amount)
        {
            float y = 0f;
            for (int i = 0; i < s.Length; i++)
            {
                y += amount * (s[i] - y);
                s[i] = y;
            }

            return s;
        }

        /// <summary>Echo (opóźnienie ze sprzężeniem), przekręcane na początek – pętla bez przerwy.</summary>
        private static float[] Echo(float[] s, float delaySeconds, float feedback, int repeats)
        {
            var result = (float[])s.Clone();
            int delay = (int)(delaySeconds * Rate);
            float gain = feedback;
            for (int r = 1; r <= repeats; r++)
            {
                int offset = delay * r;
                for (int i = 0; i < s.Length; i++) result[(i + offset) % s.Length] += s[i] * gain;
                gain *= feedback;
            }

            return result;
        }

        /// <summary>Wygładza miejsce sklejenia pętli (krótkie przenikanie końca w początek).</summary>
        private static float[] MakeLoop(float[] s, float fadeSeconds)
        {
            int fade = Mathf.Min((int)(fadeSeconds * Rate), s.Length / 4);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                int end = s.Length - fade + i;
                s[i] = s[i] * k + s[end] * (1f - k);
            }

            var trimmed = new float[s.Length - fade];
            Array.Copy(s, trimmed, trimmed.Length);
            return trimmed;
        }

        private static float[] Normalize(float[] s, float peak)
        {
            float max = 0.0001f;
            foreach (float v in s) max = Mathf.Max(max, Mathf.Abs(v));
            float gain = peak / max;
            for (int i = 0; i < s.Length; i++) s[i] *= gain;
            return s;
        }

        // ---------- Zapis WAV i import ----------

        private static AudioClip Save(string folder, string name, float[] samples, bool isLong)
        {
            if (!isLong) samples = Normalize(samples, 0.8f);
            string path = $"{folder}/{name}.wav";
            WriteWav(path, samples);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            importer.forceToMono = true;
            importer.loadInBackground = isLong;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = isLong ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = isLong ? 0.45f : 0.7f;
            settings.preloadAudioData = true;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
        }

        private static void WriteWav(string path, float[] samples)
        {
            using var stream = new FileStream(path, FileMode.Create);
            using var writer = new BinaryWriter(stream);
            int dataSize = samples.Length * 2;
            writer.Write(new[] { 'R', 'I', 'F', 'F' });
            writer.Write(36 + dataSize);
            writer.Write(new[] { 'W', 'A', 'V', 'E', 'f', 'm', 't', ' ' });
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)1);
            writer.Write(Rate);
            writer.Write(Rate * 2);
            writer.Write((short)2);
            writer.Write((short)16);
            writer.Write(new[] { 'd', 'a', 't', 'a' });
            writer.Write(dataSize);
            foreach (float v in samples) writer.Write((short)(Mathf.Clamp(v, -1f, 1f) * 32767f));
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
