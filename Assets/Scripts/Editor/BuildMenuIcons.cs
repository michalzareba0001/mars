using System.IO;
using MarsColony.Building;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Miniatury budynków do menu budowy: każdy prefab modułu fotografowany tymczasową kamerą daleko od mapy
    /// (własne światła), z góry pod kątem jak kamera w grze. (PreviewRenderUtility z URP wywracał edytor.) Zapisuje dwa małe PNG (128×128):
    /// kolorową miniaturę i szarą sylwetkę (budynek jeszcze niedostępny), i podpina je w ModuleDefinition.
    /// Menu: Mars Colony → Grafika: miniatury budynków. Uruchom ponownie po zmianie modeli.
    /// Przezroczyste tło: dwa zdjęcia (na czarnym i białym tle) – z różnicy liczymy przezroczystość.
    /// </summary>
    public static class BuildMenuIcons
    {
        private const string ModulesFolder = "Assets/Data/Modules";
        private const string IconFolder = "Assets/UI/BuildIcons";
        private const int Size = 128;
        private const int Supersample = 2; // renderujemy 256×256 i zmniejszamy – gładsze krawędzie

        // Miejsce na zdjęcia – daleko od mapy, żeby nic z gry nie weszło w kadr.
        private static readonly Vector3 StudioPosition = new Vector3(5000f, 0f, 5000f);

        [MenuItem("Mars Colony/Grafika: miniatury budynków (menu budowy)")]
        public static void Run()
        {
            int count = 0;
            foreach (ModuleDefinition definition in AllModules())
                if (RenderOne(definition)) count++;
            AssetDatabase.SaveAssets();
            Debug.Log($"Mars Colony: miniatury budynków gotowe ({count}).");
        }

        public static System.Collections.Generic.List<ModuleDefinition> AllModules()
        {
            var list = new System.Collections.Generic.List<ModuleDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ModuleDefinition", new[] { ModulesFolder }))
            {
                var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (definition != null && definition.Prefab != null) list.Add(definition);
            }
            return list;
        }

        /// <summary>Miniatura jednego budynku (kolor + szara sylwetka), podpięta w definicji.</summary>
        public static bool RenderOne(ModuleDefinition definition)
        {
            if (definition == null || definition.Prefab == null) return false;
            if (!AssetDatabase.IsValidFolder(IconFolder)) AssetDatabase.CreateFolder("Assets/UI", "BuildIcons");

            Texture2D color = Render(definition.Prefab);
            string iconPath = $"{IconFolder}/{definition.name}.png";
            string lockedPath = $"{IconFolder}/{definition.name}_locked.png";
            File.WriteAllBytes(iconPath, color.EncodeToPNG());
            Texture2D locked = Silhouette(color);
            File.WriteAllBytes(lockedPath, locked.EncodeToPNG());
            Object.DestroyImmediate(color);
            Object.DestroyImmediate(locked);

            AssetDatabase.ImportAsset(iconPath);
            AssetDatabase.ImportAsset(lockedPath);
            ConfigureImport(iconPath);
            ConfigureImport(lockedPath);

            var so = new SerializedObject(definition);
            so.FindProperty("icon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath);
            so.FindProperty("lockedIcon").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(lockedPath);
            so.ApplyModifiedProperties();
            EditorUtility.SetDirty(definition);
            return true;
        }

        private static Texture2D Render(GameObject prefab)
        {
            // Tymczasowe „studio”: budynek, kamera i dwa światła. Wszystko usuwamy na końcu (także przy błędzie).
            var studio = new GameObject("TMP_IconStudio") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var instance = (GameObject)Object.Instantiate(prefab, studio.transform);
                instance.hideFlags = HideFlags.HideAndDontSave;
                instance.transform.position = StudioPosition;
                instance.transform.rotation = Quaternion.identity;
                // Efekty (dym, iskry) i lampy z modelu nie pasują do miniatury.
                foreach (ParticleSystem particles in instance.GetComponentsInChildren<ParticleSystem>(true))
                    particles.gameObject.SetActive(false);
                foreach (Light lamp in instance.GetComponentsInChildren<Light>(true))
                    lamp.enabled = false;

                Bounds bounds = new Bounds(StudioPosition, Vector3.zero);
                bool any = false;
                foreach (Renderer r in instance.GetComponentsInChildren<Renderer>())
                {
                    if (!r.enabled || r is ParticleSystemRenderer) continue;
                    if (any) bounds.Encapsulate(r.bounds);
                    else { bounds = r.bounds; any = true; }
                }

                // Słońce z góry i miękkie światło z drugiej strony, żeby ściany nie były czarne.
                AddLight(studio, Quaternion.Euler(50f, 150f, 0f), 2.2f, new Color(1f, 0.96f, 0.9f));
                AddLight(studio, Quaternion.Euler(25f, 280f, 0f), 0.8f, new Color(0.85f, 0.9f, 1f));

                // Kamera od przodu-prawej, z góry (ok. jak w grze), ortograficzna – wszystko w kadrze.
                var camObject = new GameObject("TMP_IconCamera") { hideFlags = HideFlags.HideAndDontSave };
                camObject.transform.SetParent(studio.transform, false);
                Camera cam = camObject.AddComponent<Camera>();
                cam.enabled = false; // renderujemy ręcznie
                cam.orthographic = true;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 200f;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.aspect = 1f;
                Quaternion rotation = Quaternion.Euler(32f, 215f, 0f);
                cam.transform.rotation = rotation;
                cam.transform.position = bounds.center - rotation * Vector3.forward * (bounds.extents.magnitude + 20f);
                cam.orthographicSize = FitSize(cam, bounds) * 1.06f;

                int big = Size * Supersample;
                Color[] onBlack = Shoot(cam, big, Color.black);
                Color[] onWhite = Shoot(cam, big, Color.white);
                return Combine(onBlack, onWhite, big);
            }
            finally
            {
                Object.DestroyImmediate(studio);
            }
        }

        private static void AddLight(GameObject parent, Quaternion rotation, float intensity, Color color)
        {
            var go = new GameObject("TMP_IconLight") { hideFlags = HideFlags.HideAndDontSave };
            go.transform.SetParent(parent.transform, false);
            go.transform.rotation = rotation;
            Light light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = intensity;
            light.color = color;
            light.shadows = LightShadows.None;
        }

        /// <summary>Z różnicy teł: alfa = 1 - (biały - czarny); kolor = czarny / alfa. Potem zmniejszamy 2×.</summary>
        private static Texture2D Combine(Color[] onBlack, Color[] onWhite, int big)
        {
            var full = new Color[big * big];
            for (int i = 0; i < full.Length; i++)
            {
                Color b = onBlack[i], w = onWhite[i];
                float alpha = Mathf.Clamp01(1f - ((w.r - b.r) + (w.g - b.g) + (w.b - b.b)) / 3f);
                full[i] = alpha > 0.001f ? new Color(b.r / alpha, b.g / alpha, b.b / alpha, alpha) : Color.clear;
            }

            var result = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                // Średnia z alfą (premultiplied), żeby krawędzie nie robiły ciemnej obwódki.
                float r = 0f, g = 0f, bl = 0f, a = 0f;
                for (int sy = 0; sy < Supersample; sy++)
                for (int sx = 0; sx < Supersample; sx++)
                {
                    Color c = full[(y * Supersample + sy) * big + x * Supersample + sx];
                    r += c.r * c.a; g += c.g * c.a; bl += c.b * c.a; a += c.a;
                }

                pixels[y * Size + x] = a > 0.0001f
                    ? new Color(r / a, g / a, bl / a, a / (Supersample * Supersample))
                    : Color.clear;
            }

            result.SetPixels(pixels);
            result.Apply();
            return result;
        }

        /// <summary>Połowa wysokości kadru, w której mieszczą się wszystkie rogi bryły (kadr kwadratowy).</summary>
        private static float FitSize(Camera cam, Bounds bounds)
        {
            float half = 0.1f;
            Vector3 c = bounds.center, e = bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3(c.x + ((i & 1) == 0 ? -e.x : e.x), c.y + ((i & 2) == 0 ? -e.y : e.y), c.z + ((i & 4) == 0 ? -e.z : e.z));
                Vector3 local = cam.transform.InverseTransformPoint(corner);
                half = Mathf.Max(half, Mathf.Abs(local.x), Mathf.Abs(local.y));
            }
            return half;
        }

        private static Color[] Shoot(Camera cam, int size, Color background)
        {
            cam.backgroundColor = background;
            var rt = RenderTexture.GetTemporary(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;
            cam.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            Color[] pixels = tex.GetPixels();
            Object.DestroyImmediate(tex);
            return pixels;
        }

        /// <summary>Szara sylwetka: kształt z miniatury, jeden szary kolor z lekkim cieniowaniem (jaśniej u góry).</summary>
        private static Texture2D Silhouette(Texture2D source)
        {
            Color[] pixels = source.GetPixels();
            for (int i = 0; i < pixels.Length; i++)
            {
                float y = (i / Size) / (float)Size;
                float shade = Mathf.Lerp(0.38f, 0.55f, y) + pixels[i].grayscale * 0.08f;
                pixels[i] = new Color(shade, shade, shade, pixels[i].a);
            }

            var result = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            result.SetPixels(pixels);
            result.Apply();
            return result;
        }

        private static void ConfigureImport(string path)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Default;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.maxTextureSize = Size;
            importer.isReadable = false;
            importer.SaveAndReimport();
        }
    }
}
