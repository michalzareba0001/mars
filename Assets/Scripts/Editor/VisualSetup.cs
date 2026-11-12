using System.IO;
using MarsColony.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Wygląd: tekstury stali (szczotkowana stal na rakietę, płyty stalowe na budynki) z normal mapami,
    /// współrzędne UV dla modeli (rzut prostopadły, 1 kafel tekstury = 2 m), materiały, kamienie,
    /// marsjańskie niebo (odbicia na metalu i światło otoczenia).
    /// Menu: Mars Colony → Grafika: tekstury i materiały. Można uruchomić ponownie.
    /// (Skrypt edytora – nie trafia do gry; tekstury zapisuje jako zwykłe pliki PNG w Assets/Textures.)
    /// </summary>
    public static class VisualSetup
    {
        private const string TextureFolder = "Assets/Textures";
        private const string Materials = "Assets/Materials/Modules";
        internal const int Size = 512;
        /// <summary>Ile metrów obejmuje jeden kafel tekstury.</summary>
        private const float TileMeters = 2f;

        [MenuItem("Mars Colony/Grafika: tekstury i materiały")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(TextureFolder)) AssetDatabase.CreateFolder("Assets", "Textures");

            // ---------- Tekstury ----------
            Texture2D brushed = SaveTexture("T_BrushedSteel", BrushedSteel(), false);
            Texture2D brushedNormal = SaveTexture("T_BrushedSteel_N", NormalFromHeight(BrushedSteelHeight(), 0.3f), true);
            Texture2D panels = SaveTexture("T_SteelPanels", SteelPanels(out float[] panelHeight), false);
            Texture2D panelsNormal = SaveTexture("T_SteelPanels_N", NormalFromHeight(panelHeight, 2f), true);

            // ---------- UV dla modeli ----------
            foreach (string guid in AssetDatabase.FindAssets("t:Mesh", new[] { "Assets/Models" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (mesh == null) continue;
                if (path.Contains("StarshipHull")) CylinderUV(mesh);
                else BoxUV(mesh);
                EditorUtility.SetDirty(mesh);
            }

            // ---------- Materiały ----------
            // Rakieta: stal nierdzewna, szczotkowana.
            Steel("M_RocketHull", brushed, brushedNormal, new Color(0.9f, 0.91f, 0.93f), 0.55f, 0.7f, 0.3f);
            Steel("M_Steel", brushed, brushedNormal, new Color(0.9f, 0.91f, 0.93f), 0.5f, 0.62f, 0.3f);
            Steel("M_DarkMetal", brushed, brushedNormal, new Color(0.24f, 0.24f, 0.26f), 0.45f, 0.45f, 0.3f);
            // Budynki: płyty stalowe ze spoinami.
            Steel("M_Habitat", panels, panelsNormal, new Color(0.88f, 0.89f, 0.9f), 0.45f, 0.5f, 0.6f);
            Steel("M_Metal", panels, panelsNormal, new Color(0.58f, 0.59f, 0.61f), 0.45f, 0.45f, 0.6f);
            // Kolorowe moduły: malowana stal (kolor zostaje, dochodzą płyty i spoiny).
            foreach (string colored in new[] { "M_Battery", "M_Extractor", "M_Oxygen" })
            {
                var material = Load<Material>($"{Materials}/{colored}.mat");
                if (material == null) continue;
                Steel(colored, panels, panelsNormal, material.GetColor("_BaseColor"), 0.25f, 0.45f, 0.6f);
            }

            // Kamienie
            string rockPath = $"{Materials}/M_Rock.mat";
            var rock = Load<Material>(rockPath);
            if (rock == null)
            {
                rock = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(rock, rockPath);
            }

            rock.SetColor("_BaseColor", new Color(0.98f, 0.94f, 0.92f)); // kolor daje tekstura T_Rock (ModuleTextures)
            rock.SetFloat("_Smoothness", 0.12f);
            rock.SetFloat("_Metallic", 0f);
            rock.enableInstancing = true;
            EditorUtility.SetDirty(rock);

            // Grunt: normal mapa ustawiana z kodu (GroundGrid) – materiał musi mieć włączone słowo kluczowe.
            var ground = Load<Material>("Assets/Materials/MarsGround.mat");
            if (ground != null)
            {
                ground.EnableKeyword("_NORMALMAP");
                ground.SetTexture("_BumpMap", Texture2D.normalTexture);
                ground.SetFloat("_Smoothness", 0.08f);
                EditorUtility.SetDirty(ground);
            }

            // ---------- Niebo Marsa ----------
            string skyPath = "Assets/Materials/M_MarsSky.mat";
            var sky = Load<Material>(skyPath);
            if (sky == null)
            {
                sky = new Material(Shader.Find("Skybox/Procedural"));
                AssetDatabase.CreateAsset(sky, skyPath);
            }

            sky.SetColor("_SkyTint", new Color(0.86f, 0.62f, 0.45f));
            sky.SetColor("_GroundColor", new Color(0.42f, 0.24f, 0.14f));
            sky.SetFloat("_AtmosphereThickness", 1.25f);
            sky.SetFloat("_Exposure", 1.1f);
            EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: tekstury, UV i materiały gotowe.");
        }

        // ---------- Materiały ----------

        internal static void Steel(string name, Texture2D albedo, Texture2D normal, Color color, float metallic,
            float smoothness, float bump)
        {
            var material = Load<Material>($"{Materials}/{name}.mat");
            if (material == null) return;
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", Vector2.one);
            material.SetColor("_BaseColor", color);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", bump);
            material.EnableKeyword("_NORMALMAP");
            // Realistyczne parametry PBR (metal/połysk) – jedna tabela w RealisticLookSetup.
            RealisticLookSetup.OverridePbr(name, ref metallic, ref smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
        }

        // ---------- Tekstury ----------

        /// <summary>Szczotkowana stal: jasne tło z poziomymi rysami i delikatnymi przebarwieniami.</summary>
        private static Color[] BrushedSteel()
        {
            float[] height = BrushedSteelHeight();
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float stain = TileableNoise.Fbm(u * 3f, v * 3f, 3, 3, 41);
                    float value = 0.82f + (height[y * Size + x] - 0.5f) * 0.06f + (stain - 0.5f) * 0.1f;
                    // Spoiny pierścieni co pół kafla (1 m – na rakiecie poziome szwy blach), delikatne.
                    if (y % (Size / 2) < 2) value *= 0.82f;
                    pixels[y * Size + x] = new Color(value, value, value * 1.01f, 1f);
                }
            }

            return pixels;
        }

        private static float[] BrushedSteelHeight()
        {
            var height = new float[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    // Rysy: szum mocno rozciągnięty w poziomie.
                    float streaks = TileableNoise.Fbm(u * 2f, v * 32f, 2, 2, 11);
                    height[y * Size + x] = streaks;
                }
            }

            return height;
        }

        /// <summary>Płyty stalowe 1 × 0,5 m (na kaflu 2 m: 2 × 4 płyty) ze spoinami, nitami i lekkim szczotkowaniem.</summary>
        internal static Color[] SteelPanels(out float[] height)
        {
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            int plateW = Size / 2, plateH = Size / 4;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    // Płyty w każdym rzędzie przesunięte o pół (jak cegły).
                    int row = y / plateH;
                    int px = TileableNoise.Mod(x + (row % 2) * plateW / 2, Size);
                    int lx = px % plateW, ly = y % plateH;
                    int edge = Mathf.Min(Mathf.Min(lx, plateW - 1 - lx), Mathf.Min(ly, plateH - 1 - ly));

                    float plateTone = TileableNoise.Hash(px / plateW, row, 77) * 0.08f;
                    float brushed = TileableNoise.Fbm(u * 2f, v * 24f, 2, 2, 23);
                    float stain = TileableNoise.Fbm(u * 4f, v * 4f, 4, 3, 29);
                    float value = 0.84f - plateTone + (brushed - 0.5f) * 0.04f + (stain - 0.5f) * 0.08f;
                    float h = 0.6f;

                    if (edge < 3)
                    {
                        // Spoina: ciemniejsza, zagłębiona.
                        value *= 0.6f;
                        h = 0.1f;
                    }
                    else if (edge < 5)
                    {
                        h = 0.45f; // fazka przy krawędzi płyty
                    }

                    // Nity w narożnikach płyt.
                    if (IsRivet(lx, ly, plateW, plateH))
                    {
                        value *= 0.85f;
                        h = 0.95f;
                    }

                    height[y * Size + x] = h;
                    pixels[y * Size + x] = new Color(value, value, value * 1.01f, 1f);
                }
            }

            return pixels;
        }

        private static bool IsRivet(int lx, int ly, int plateW, int plateH)
        {
            const int inset = 12, radius = 3;
            foreach (int cx in new[] { inset, plateW - 1 - inset })
            {
                foreach (int cy in new[] { inset, plateH - 1 - inset })
                {
                    int dx = lx - cx, dy = ly - cy;
                    if (dx * dx + dy * dy <= radius * radius) return true;
                }
            }

            return false;
        }

        internal static Color[] NormalFromHeight(float[] height, float strength)
        {
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float hl = height[y * Size + TileableNoise.Mod(x - 1, Size)];
                    float hr = height[y * Size + TileableNoise.Mod(x + 1, Size)];
                    float hd = height[TileableNoise.Mod(y - 1, Size) * Size + x];
                    float hu = height[TileableNoise.Mod(y + 1, Size) * Size + x];
                    var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    pixels[y * Size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            return pixels;
        }

        /// <summary>Zapisuje PNG i ustawia import (normal mapa, rozmiar 512, kompresja).</summary>
        internal static Texture2D SaveTexture(string name, Color[] pixels, bool isNormal)
        {
            string path = $"{TextureFolder}/{name}.png";
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false, isNormal);
            texture.SetPixels(pixels);
            texture.Apply();
            File.WriteAllBytes(path, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.maxTextureSize = Size;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.anisoLevel = 4;
            importer.textureCompression = TextureImporterCompression.Compressed;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        // ---------- UV ----------

        /// <summary>
        /// UV z rzutu prostopadłego: każda ściana dostaje rzut na płaszczyznę najbliższą jej ustawieniu
        /// (w metrach / TileMeters), więc tekstura ma tę samą skalę na całym budynku.
        /// </summary>
        private static void BoxUV(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                Vector3 n = normals.Length > i ? normals[i] : Vector3.up;
                float ax = Mathf.Abs(n.x), ay = Mathf.Abs(n.y), az = Mathf.Abs(n.z);
                Vector2 projected = ay >= ax && ay >= az ? new Vector2(p.x, p.z)
                    : ax >= az ? new Vector2(p.z, p.y)
                    : new Vector2(p.x, p.y);
                uv[i] = projected / TileMeters;
            }

            mesh.uv = uv;
        }

        /// <summary>UV walca (kadłub rakiety): u = obwód, v = wysokość, w metrach / TileMeters.</summary>
        private static void CylinderUV(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            var uv = new Vector2[vertices.Length];
            for (int i = 0; i < vertices.Length; i++)
            {
                Vector3 p = vertices[i];
                float angle = Mathf.Atan2(p.z, p.x); // −π..π
                const float radius = 1.6f;
                uv[i] = new Vector2(angle * radius, p.y) / TileMeters;
            }

            mesh.uv = uv;
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);
    }
}
