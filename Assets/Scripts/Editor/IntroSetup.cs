using System;
using System.IO;
using System.Linq;
using MarsColony.Audio;
using MarsColony.Mission;
using MarsColony.UI;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Intro i wstawki (komiksy): dla każdego pliku Tools/Cutscenes/*.json (poza common.json) składa plik danych
    /// („asset”) z kadrów „textures”/&lt;id&gt;.jpg, nagrań „audio”/&lt;id&gt;.ogg (brak nagrania = sam napis)
    /// i napisów z JSON-a, a gdy podano „storyBeat” – podpina wstawkę pod tę transmisję.
    /// Ustawia też import kadrów (bez skalowania do potęgi 2 i bez mipmap – obrazy na cały ekran).
    /// Uruchom ponownie po wygenerowaniu nowych kadrów albo nagrań (Tools/Cutscenes/*.py).
    /// Liczby czasu i ruchu w plikach danych nie są nadpisywane.
    /// </summary>
    public static class IntroSetup
    {
        private const string JsonFolder = "Tools/Cutscenes";

        [Serializable]
        private class PanelJson
        {
            public string id;
            public string narration;
            public string sound;
        }

        [Serializable]
        private class ComicJson
        {
            public string id;
            public string asset;
            public string textures;
            public string audio;
            public string storyBeat;
            public PanelJson[] panels;
        }

        [MenuItem("Mars Colony/Dane: intro i wstawki")]
        public static void Run()
        {
            // Pliki spoza Assets – czytane tylko w edytorze (gra ich nie potrzebuje).
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath) ?? ".", JsonFolder);
            if (!Directory.Exists(folder))
            {
                Debug.LogError($"Intro: brak folderu {JsonFolder}.");
                return;
            }

            foreach (string file in Directory.GetFiles(folder, "*.json").OrderBy(f => f, StringComparer.Ordinal))
            {
                if (Path.GetFileName(file) == "common.json") continue;
                Build(JsonUtility.FromJson<ComicJson>(File.ReadAllText(file)), Path.GetFileName(file));
            }

            AssetDatabase.SaveAssets();
        }

        private static void Build(ComicJson data, string fileName)
        {
            if (data?.panels == null || data.panels.Length == 0 || string.IsNullOrEmpty(data.asset))
            {
                Debug.LogError($"Intro: {fileName} nie ma kadrów albo pola „asset”.");
                return;
            }

            EnsureFolder(Path.GetDirectoryName(data.asset)?.Replace('\\', '/'));
            var comic = AssetDatabase.LoadAssetAtPath<IntroSequence>(data.asset);
            if (comic == null)
            {
                comic = ScriptableObject.CreateInstance<IntroSequence>();
                AssetDatabase.CreateAsset(comic, data.asset);
            }

            comic.panels.Clear();
            int voices = 0;
            foreach (PanelJson json in data.panels.OrderBy(p => p.id, StringComparer.Ordinal))
            {
                string texturePath = $"{data.textures}/{json.id}.jpg";
                ConfigureTexture(texturePath);
                var panel = new IntroSequence.Panel
                {
                    id = json.id,
                    subtitle = json.narration,
                    image = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath),
                    voice = AssetDatabase.LoadAssetAtPath<AudioClip>($"{data.audio}/{json.id}.ogg")
                };
                if (!string.IsNullOrEmpty(json.sound))
                {
                    if (Enum.TryParse(json.sound, out GameSound sound))
                    {
                        panel.playSound = true;
                        panel.sound = sound;
                    }
                    else
                    {
                        Debug.LogWarning($"Intro: {fileName}/{json.id} – nieznany dźwięk „{json.sound}”.");
                    }
                }

                if (panel.image == null) Debug.LogWarning($"Intro: brak kadru {texturePath}.");
                if (panel.voice != null) voices++;
                comic.panels.Add(panel);
            }

            EditorUtility.SetDirty(comic);

            string beatInfo = "";
            if (!string.IsNullOrEmpty(data.storyBeat))
            {
                var beat = AssetDatabase.LoadAssetAtPath<StoryBeat>(data.storyBeat);
                if (beat == null)
                {
                    Debug.LogError($"Intro: {fileName} – brak transmisji {data.storyBeat}.");
                }
                else
                {
                    var so = new SerializedObject(beat);
                    so.FindProperty("cutscene").objectReferenceValue = comic;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    beatInfo = $", przed transmisją {beat.name}";
                }
            }

            Debug.Log($"Intro: {data.id} – {comic.panels.Count} kadrów, nagrań lektora: {voices}{beatInfo}.");
        }

        private static void EnsureFolder(string path)
        {
            if (string.IsNullOrEmpty(path) || AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        private static void ConfigureTexture(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            bool changed = importer.textureType != TextureImporterType.Default
                           || importer.npotScale != TextureImporterNPOTScale.None
                           || importer.mipmapEnabled
                           || importer.maxTextureSize != 2048
                           || importer.wrapMode != TextureWrapMode.Clamp;
            if (!changed) return;
            importer.textureType = TextureImporterType.Default;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 2048;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }
}
