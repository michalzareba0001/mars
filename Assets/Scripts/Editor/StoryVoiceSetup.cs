using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using MarsColony.Mission;
using UnityEditor;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Głosy transmisji: dla każdej wypowiedzi w Assets/Data/Story generuje nagranie (ElevenLabs albo Piper),
    /// dodaje efekt radia (ffmpeg) i podpina plik .ogg do wypowiedzi.
    /// Menu: Mars Colony → Dane: głosy transmisji. Przy ponownym uruchomieniu generuje tylko zmienione kwestie
    /// (zmiana tekstu, głosu albo syntezatora = nowe nagranie, czyli przy ElevenLabs zużyte kredyty).
    ///
    /// Wymaga (tylko na komputerze, który generuje nagrania – gra ich nie potrzebuje):
    ///  - ElevenLabs: klucz API w zmiennej środowiskowej ELEVENLABS_API_KEY (uprawnienie Text to Speech),
    ///  - albo Piper w ~/.local/share/mars-tts/venv (pip install piper-tts) i głosy w ~/.local/share/mars-tts/voices,
    ///  - ffmpeg w systemie.
    /// Wstawki z liczbami i imionami ({food}, {delivery}, {lost}…) nagranie zna tylko z pola „spokenText” wypowiedzi.
    /// (Skrypt edytora – nie trafia do gry, więc może uruchamiać programy i pisać pliki.)
    /// </summary>
    public static class StoryVoiceSetup
    {
        private const string StoryFolder = "Assets/Data/Story";
        private const string VoiceFolder = "Assets/Audio/Voice";

        private enum VoiceEngine { ElevenLabs, Piper }

        /// <summary>Którym syntezatorem robić nagrania (wersja 1.0: ElevenLabs; Piper – darmowy, offline, słabszy).</summary>
        private static readonly VoiceEngine Engine = VoiceEngine.ElevenLabs;

        private const string ElevenLabsKeyVariable = "ELEVENLABS_API_KEY";
        private const string ElevenLabsModel = "eleven_multilingual_v2";

        /// <summary>Głos postaci: id głosu ElevenLabs i model Pipera.</summary>
        private struct SpeakerVoice
        {
            public string ElevenLabsId;
            public string PiperModel;

            public SpeakerVoice(string elevenLabsId, string piperModel)
            {
                ElevenLabsId = elevenLabsId;
                PiperModel = piperModel;
            }

            public string Id => Engine == VoiceEngine.ElevenLabs ? ElevenLabsId : PiperModel;
        }

        /// <summary>Marta – „Alice” (ElevenLabs) / „gosia” (Piper); Tomasz – „George” / „darkman”.</summary>
        private static readonly SpeakerVoice DefaultVoice = new SpeakerVoice("Xb7hH8MSUJpSbSDYk0k2", "pl_PL-gosia-medium");

        /// <summary>Głos dla postaci (nazwa pliku postaci → głos).</summary>
        private static readonly Dictionary<string, SpeakerVoice> SpeakerVoices = new Dictionary<string, SpeakerVoice>
        {
            { "Speaker_MissionControl", new SpeakerVoice("Xb7hH8MSUJpSbSDYk0k2", "pl_PL-gosia-medium") },
            { "Speaker_SecondMission", new SpeakerVoice("JBFqnCBsd6RMkjVDRZzb", "pl_PL-darkman-medium") },
            // Igor Kamiński, dowódca ARES-4 – „Daniel” (inny męski głos niż Tomasz).
            { "Speaker_Ares4", new SpeakerVoice("onwK4e9ZLuTAKqWW03F9", "pl_PL-darkman-medium") },
            // Nora Berg, astrobiolożka – „Matilda” (inny kobiecy głos niż Marta).
            { "Speaker_Nora", new SpeakerVoice("XrExE9yKIg1WjnnlVkGX", "pl_PL-gosia-medium") },
            // Henryk Wolski, dyrektor finansowy – „Adam”.
            { "Speaker_Cfo", new SpeakerVoice("pNInz6obpgDQGcFmaJgB", "pl_PL-darkman-medium") }
        };

        [Serializable]
        private class ElevenLabsRequest
        {
            public string text;
            public string model_id;
            public string language_code;
        }

        /// <summary>Efekt radia: pasmo jak w krótkofalówce, lekka kompresja, mono.</summary>
        private const string RadioFilter = "highpass=f=300,lowpass=f=3400,acompressor=threshold=0.1:ratio=4,volume=1.4";

        private static string ToolsDir =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local/share/mars-tts");

        private static string PiperPath => Path.Combine(ToolsDir, "venv/bin/piper");

        [MenuItem("Mars Colony/Dane: głosy transmisji")]
        public static void RunFromMenu() => Generate(false);

        [MenuItem("Mars Colony/Dane: głosy transmisji (wszystkie od nowa)")]
        public static void RunAll() => Generate(true);

        /// <summary>Generuje brakujące albo zmienione nagrania. Zwraca false, gdy brakuje Pipera albo ffmpeg.</summary>
        public static bool Generate(bool force)
        {
            // Bez syntezatora nagrania zostają, jakie są (nie nadpisujemy ich innym głosem).
            if (Engine == VoiceEngine.ElevenLabs && string.IsNullOrEmpty(Environment.GetEnvironmentVariable(ElevenLabsKeyVariable)))
            {
                Debug.LogWarning($"Głosy transmisji: brak klucza ElevenLabs (zmienna {ElevenLabsKeyVariable}) – nagrania bez zmian.");
                return false;
            }

            if (Engine == VoiceEngine.Piper && !File.Exists(PiperPath))
            {
                Debug.LogWarning($"Głosy transmisji: brak syntezatora Piper ({PiperPath}) – nagrania bez zmian.");
                return false;
            }

            if (!Directory.Exists(VoiceFolder)) Directory.CreateDirectory(VoiceFolder);
            var colony = AssetDatabase.LoadAssetAtPath<Simulation.ColonySettings>("Assets/Data/ColonySettings.asset");
            string us = colony != null && !string.IsNullOrEmpty(colony.MissionName) ? colony.MissionName : "Baza";
            string them = us.EndsWith("1") ? us.Substring(0, us.Length - 1) + "2" : us + " II";

            var beats = new List<StoryBeat>();
            foreach (string guid in AssetDatabase.FindAssets("t:StoryBeat", new[] { StoryFolder }))
                beats.Add(AssetDatabase.LoadAssetAtPath<StoryBeat>(AssetDatabase.GUIDToAssetPath(guid)));

            int total = 0, made = 0, failed = 0;
            foreach (StoryBeat beat in beats) total += beat.Lines.Count;

            try
            {
                int index = 0;
                foreach (StoryBeat beat in beats)
                {
                    var so = new SerializedObject(beat);
                    SerializedProperty lines = so.FindProperty("lines");
                    for (int i = 0; i < lines.arraySize; i++, index++)
                    {
                        SerializedProperty line = lines.GetArrayElementAtIndex(i);
                        var speaker = line.FindPropertyRelative("speaker").objectReferenceValue as StorySpeaker;
                        string spoken = line.FindPropertyRelative("spokenText").stringValue;
                        if (string.IsNullOrWhiteSpace(spoken)) spoken = line.FindPropertyRelative("text").stringValue;
                        spoken = SpokenText(spoken, us, them, $"{beat.name} #{i + 1}");
                        SpeakerVoice voice = speaker != null && SpeakerVoices.TryGetValue(speaker.name, out SpeakerVoice v) ? v : DefaultVoice;
                        string hash = Hash($"{Engine}|{voice.Id}|{ElevenLabsModel}|{RadioFilter}|{spoken}");
                        string path = $"{VoiceFolder}/{beat.name}_{i + 1}.ogg";

                        EditorUtility.DisplayProgressBar("Głosy transmisji", $"{beat.name} #{i + 1}", (float)index / Mathf.Max(1, total));
                        var importer = AssetImporter.GetAtPath(path) as AudioImporter;
                        bool upToDate = !force && importer != null && importer.userData == hash;
                        if (!upToDate)
                        {
                            // Brak kredytów / zły klucz – po dwóch błędach nie próbujemy dalej, ale nieaktualne nagrania odpinamy.
                            bool skip = Engine == VoiceEngine.ElevenLabs && failed >= 2;
                            if (skip || !Synthesize(spoken, voice.Id, path))
                            {
                                if (!skip) failed++;
                                // Stare nagranie mówi inny tekst niż okno – lepiej bez lektora niż z niezgodnym.
                                line.FindPropertyRelative("voice").objectReferenceValue = null;
                                continue;
                            }

                            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
                            importer = (AudioImporter)AssetImporter.GetAtPath(path);
                            ConfigureImporter(importer, hash);
                            made++;
                        }

                        line.FindPropertyRelative("voice").objectReferenceValue = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(beat);
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.SaveAssets();
            string summary = $"Głosy transmisji: {total} kwestii, nowe/zmienione: {made}, błędy: {failed}.";
            if (failed > 0) Debug.LogError(summary);
            else Debug.Log(summary);
            return failed == 0;
        }

        /// <summary>Tekst dla lektora: nazwy misji słownie („Ares jeden”), skróty rozwinięte, wstawki bez liczb usunięte.</summary>
        private static string SpokenText(string text, string us, string them, string where)
        {
            text = text.Replace("{us}", SpokenName(us)).Replace("{them}", SpokenName(them));
            text = Regex.Replace(text, @"\bok\.\s", "około ");
            if (Regex.IsMatch(text, @"\{\w+\}"))
            {
                Debug.LogWarning($"Głosy transmisji: {where} ma wstawkę, której nagranie nie zna – wpisz „spokenText”. Lektor ją pominie.");
                text = Regex.Replace(text, @"\s*\{\w+\}", "");
            }

            return text;
        }

        /// <summary>„ARES-1” → „Ares jeden” (żeby syntezator nie literował).</summary>
        private static string SpokenName(string name)
        {
            string[] digits = { "zero", "jeden", "dwa", "trzy", "cztery", "pięć", "sześć", "siedem", "osiem", "dziewięć" };
            var result = new StringBuilder();
            foreach (string part in Regex.Split(name.Replace('-', ' '), @"(\d)"))
            {
                if (part.Length == 1 && char.IsDigit(part[0])) result.Append(' ').Append(digits[part[0] - '0']).Append(' ');
                else if (part.Length > 1 && part == part.ToUpperInvariant())
                    result.Append(char.ToUpperInvariant(part[0])).Append(part.Substring(1).ToLowerInvariant());
                else result.Append(part);
            }

            return Regex.Replace(result.ToString(), @"\s+", " ").Trim();
        }

        /// <summary>Nagranie wypowiedzi: syntezator → plik tymczasowy → efekt radia → .ogg w projekcie.</summary>
        private static bool Synthesize(string text, string voiceId, string outPath)
        {
            string raw = Path.GetFullPath(FileUtil.GetUniqueTempPathInProject()) +
                         (Engine == VoiceEngine.ElevenLabs ? ".mp3" : ".wav");
            try
            {
                bool made = Engine == VoiceEngine.ElevenLabs ? ElevenLabs(text, voiceId, raw) : Piper(text, voiceId, raw);
                if (!made) return false;

                if (!Run("ffmpeg", $"-loglevel error -y -i \"{raw}\" -af \"{RadioFilter}\" -ac 1 -c:a libvorbis -q:a 4 \"{Path.GetFullPath(outPath)}\"",
                        null, out string error))
                {
                    Debug.LogError($"Głosy transmisji: ffmpeg nie zadziałał: {error}");
                    return false;
                }

                return true;
            }
            finally
            {
                if (File.Exists(raw)) File.Delete(raw);
            }
        }

        private static bool Piper(string text, string model, string wav)
        {
            string modelPath = Path.Combine(ToolsDir, "voices", model + ".onnx");
            if (!File.Exists(modelPath))
            {
                Debug.LogError($"Głosy transmisji: brak głosu {modelPath}");
                return false;
            }

            if (Run(PiperPath, $"-m \"{modelPath}\" -f \"{wav}\" --sentence-silence 0.3", text, out string error) && File.Exists(wav)) return true;
            Debug.LogError($"Głosy transmisji: Piper nie zadziałał: {error}");
            return false;
        }

        /// <summary>ElevenLabs Text to Speech (mp3). Klucz z zmiennej środowiskowej – nigdy w projekcie.</summary>
        private static bool ElevenLabs(string text, string voiceId, string mp3)
        {
            var body = new ElevenLabsRequest { text = text, model_id = ElevenLabsModel, language_code = "pl" };
            string url = $"https://api.elevenlabs.io/v1/text-to-speech/{voiceId}?output_format=mp3_44100_128";
            using (var request = new UnityEngine.Networking.UnityWebRequest(url, "POST"))
            {
                request.uploadHandler = new UnityEngine.Networking.UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body)));
                request.downloadHandler = new UnityEngine.Networking.DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.SetRequestHeader("Accept", "audio/mpeg");
                request.SetRequestHeader("xi-api-key", Environment.GetEnvironmentVariable(ElevenLabsKeyVariable));
                request.timeout = 90;

                // Skrypt edytora: czekamy na odpowiedź w miejscu (pasek postępu pokazuje, która kwestia).
                var operation = request.SendWebRequest();
                while (!operation.isDone) System.Threading.Thread.Sleep(20);

                if (request.result == UnityEngine.Networking.UnityWebRequest.Result.Success)
                {
                    File.WriteAllBytes(mp3, request.downloadHandler.data);
                    return true;
                }

                Debug.LogError($"Głosy transmisji: ElevenLabs – błąd {request.responseCode}: {request.downloadHandler.text}");
                return false;
            }
        }

        private static bool Run(string exe, string args, string input, out string error)
        {
            var info = new ProcessStartInfo(exe, args)
            {
                UseShellExecute = false,
                RedirectStandardInput = input != null,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
                StandardInputEncoding = input != null ? new UTF8Encoding(false) : null
            };

            try
            {
                using (Process process = Process.Start(info))
                {
                    if (input != null)
                    {
                        process.StandardInput.Write(input);
                        process.StandardInput.Close();
                    }

                    process.StandardOutput.ReadToEnd();
                    error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    return process.ExitCode == 0;
                }
            }
            catch (Exception e)
            {
                error = e.Message;
                return false;
            }
        }

        /// <summary>Krótkie nagrania mowy: mono, Vorbis, skompresowane w pamięci (lekko także w przeglądarce).</summary>
        private static void ConfigureImporter(AudioImporter importer, string hash)
        {
            importer.forceToMono = true;
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = AudioClipLoadType.CompressedInMemory;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.6f;
            importer.defaultSampleSettings = settings;
            importer.userData = hash; // „odcisk” tekstu i głosu – po zmianie tekstu nagranie powstaje od nowa
            importer.SaveAndReimport();
        }

        private static string Hash(string text)
        {
            using (var md5 = MD5.Create())
                return BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-", "");
        }
    }
}
