using System.Collections.Generic;
using System.IO;
using MarsColony.Crew;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Portrety załogi (okno załogi → szczegóły osoby): ustawia import obrazków z Assets/Art/Portraits
    /// (512 px, bez mipmap, kompresja) i wpisuje je do CrewSettings:
    /// Portraits/*.jpg – własne zdjęcia postaci (nazwa pliku = imię i nazwisko),
    /// Portraits/Pool/*.jpg – pula dla osób bez własnego zdjęcia, Portraits/Children/*.jpg – pula dzieci.
    /// Uruchom ponownie po wygenerowaniu nowych portretów (Tools/Portraits/generate_portraits.py).
    /// </summary>
    public static class PortraitSetup
    {
        private const string Folder = "Assets/Art/Portraits";
        private const string SettingsPath = "Assets/Data/Crew/CrewSettings.asset";

        [MenuItem("Mars Colony/Dane: portrety załogi")]
        public static void Run()
        {
            var settings = AssetDatabase.LoadAssetAtPath<CrewSettings>(SettingsPath);
            if (settings == null)
            {
                Debug.LogError($"Brak {SettingsPath}.");
                return;
            }

            List<Texture2D> own = Load(Folder);
            List<Texture2D> pool = Load(Folder + "/Pool");
            List<Texture2D> children = Load(Folder + "/Children");

            var so = new SerializedObject(settings);
            Fill(so.FindProperty("portraits"), own);
            Fill(so.FindProperty("portraitPool"), pool);
            Fill(so.FindProperty("childPortraitPool"), children);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"Portrety: {own.Count} postaci, pula {pool.Count}, dzieci {children.Count}.");
        }

        /// <summary>Obrazki z jednego folderu (bez podfolderów), posortowane po nazwie, z ustawionym importem.</summary>
        private static List<Texture2D> Load(string folder)
        {
            var result = new List<Texture2D>();
            if (!AssetDatabase.IsValidFolder(folder)) return result;
            foreach (string file in Directory.GetFiles(folder, "*.jpg"))
            {
                string path = file.Replace('\\', '/');
                SetImport(path);
                var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (texture != null) result.Add(texture);
            }

            result.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return result;
        }

        private static void Fill(SerializedProperty list, List<Texture2D> textures)
        {
            list.arraySize = textures.Count;
            for (int i = 0; i < textures.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = textures[i];
        }

        private static void SetImport(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer)) return;
            bool changed = importer.textureType != TextureImporterType.Default
                           || importer.mipmapEnabled
                           || importer.maxTextureSize != 512
                           || importer.wrapMode != TextureWrapMode.Clamp;
            if (!changed) return;
            importer.textureType = TextureImporterType.Default;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 512;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
        }
    }
}
