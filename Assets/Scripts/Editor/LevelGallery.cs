using System.Collections.Generic;
using System.IO;
using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Galeria poziomów: każdy budynek z ulepszeniami na poziomach 1, 2 i 3 obok siebie – do oceny wyglądu
    /// bez trybu Play. Budynki stawia na chwilę z dala od mapy, robi zdjęcia własną kamerą (jak w grze:
    /// ortograficzna, z góry pod kątem) i składa je w arkusze PNG (po kilka budynków na arkusz).
    /// Nic nie zapisuje się w scenie. Menu: Mars Colony → Grafika: galeria poziomów → Builds/Gallery/.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class LevelGallery
    {
        private const int Tile = 360;
        private const int PerSheet = 6;
        private static readonly Vector3 Stage = new Vector3(2000f, 0f, 2000f);

        [MenuItem("Mars Colony/Grafika: galeria poziomów")]
        public static void RunMenu() => Run("Builds/Gallery", null);

        /// <summary>Robi arkusze; only = nazwy plików budynków (null = wszystkie z ulepszeniami).</summary>
        public static List<string> Run(string folder, ICollection<string> only)
        {
            Directory.CreateDirectory(folder);
            var defs = new List<ModuleDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ModuleDefinition", new[] { "Assets/Data/Modules" }))
            {
                var def = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (def == null || def.Prefab == null) continue;
                if (only != null && !only.Contains(def.name)) continue;
                defs.Add(def);
            }

            defs.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var sheets = new List<string>();
            var camGo = new GameObject("TEMP_GalleryCamera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.36f, 0.2f, 0.13f);
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 200f;
            cam.enabled = false;
            var rt = new RenderTexture(Tile, Tile, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };

            try
            {
                for (int start = 0; start < defs.Count; start += PerSheet)
                {
                    int rows = Mathf.Min(PerSheet, defs.Count - start);
                    var sheet = new Texture2D(Tile * 3, Tile * rows, TextureFormat.RGB24, false);
                    for (int r = 0; r < rows; r++)
                    {
                        ModuleDefinition def = defs[start + r];
                        for (int level = 1; level <= 3; level++)
                        {
                            Texture2D shot = Shoot(def, level, cam, rt);
                            sheet.SetPixels(Tile * (level - 1), Tile * (rows - 1 - r), Tile, Tile, shot.GetPixels());
                            Object.DestroyImmediate(shot);
                        }
                    }

                    sheet.Apply();
                    string path = $"{folder}/levels_{start / PerSheet + 1}.png";
                    File.WriteAllBytes(path, sheet.EncodeToPNG());
                    Object.DestroyImmediate(sheet);
                    sheets.Add(path);
                }
            }
            finally
            {
                rt.Release();
                Object.DestroyImmediate(camGo);
            }

            Debug.Log($"Mars Colony: galeria poziomów – {sheets.Count} arkuszy w {folder}.");
            return sheets;
        }

        private static Texture2D Shoot(ModuleDefinition def, int level, Camera cam, RenderTexture rt)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(def.Prefab);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.transform.position = Stage;
            ApplyLevel(go, level);

            // Kadr: obrys budynku (z wyposażeniem) widziany jak w grze – z góry pod kątem 35°, od strony +X+Z... −Z.
            var bounds = new Bounds(Stage, Vector3.one);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>()) bounds.Encapsulate(r.bounds);
            cam.transform.rotation = Quaternion.Euler(35f, -135f, 0f);
            cam.transform.position = bounds.center - cam.transform.forward * 60f;
            cam.orthographicSize = Mathf.Max(bounds.extents.magnitude * 0.85f, 1.5f);
            cam.targetTexture = rt;
            cam.Render();
            cam.targetTexture = null;

            var resolved = RenderTexture.GetTemporary(Tile, Tile, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(rt, resolved);
            RenderTexture.active = resolved;
            var tex = new Texture2D(Tile, Tile, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, Tile, Tile), 0, 0);
            tex.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(resolved);
            Object.DestroyImmediate(go);
            return tex;
        }

        /// <summary>Jak ModuleRuntime.ApplyLevelVisual: części „LevelN” do poziomu włącznie, piętra wieżowca.</summary>
        private static void ApplyLevel(GameObject go, int level)
        {
            var tower = go.GetComponent<BedroomTower>();
            if (tower != null) tower.SetFloors(level);
            foreach (Transform child in go.transform)
            {
                if (!child.name.StartsWith("Level") || !int.TryParse(child.name.Substring(5), out int n)) continue;
                child.gameObject.SetActive(n <= level);
            }
        }
    }
}
