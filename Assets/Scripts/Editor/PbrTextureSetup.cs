using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Tekstury PBR (krok 2 poprawy grafiki): prawdziwe zdjęciowe tekstury z Poly Haven (CC0) w Assets/Textures/PBR.
    ///  - Większość materiałów dostaje je jako „detal” (Detail Inputs): drobne rysy, zacieki, splot tkaniny, kamyki.
    ///    Detal jest szary (średnio 0,5), więc nie zmienia koloru – zostają spoiny paneli, oznaczenia i kolory budynków.
    ///  - Skały dostają pełny zestaw: kolor, normal mapę, gładkość i okluzję.
    ///  - Teren bierze detal w GroundGrid (pola „Tekstura detalu”), bo tam tekstury podstawia skrypt.
    /// Rozmiary: 1024 na PC, 512 na telefonie i w przeglądarce (mniej pamięci i szybsze pobieranie).
    /// Menu: Mars Colony → Grafika: tekstury PBR. Można uruchomić ponownie – nadpisze ustawienia.
    /// </summary>
    public static class PbrTextureSetup
    {
        private const string Folder = "Assets/Textures/PBR";

        /// <summary>Zestaw detalu: tekstury, co ile kafli na 2 m (UV 1 = 2 m) i siła wypukłości.</summary>
        private struct DetailSet
        {
            public string Name;
            public float Tiling;
            public float NormalScale;
            public string[] Materials;
        }

        private static readonly DetailSet[] Sets =
        {
            new DetailSet
            {
                Name = "Metal", Tiling = 1f, NormalScale = 0.35f,
                Materials = new[]
                {
                    "M_ModulePanels", "M_Habitat", "M_ModuleMetal", "M_Metal", "M_Steel", "M_DarkMetal", "M_RocketHull",
                    "M_Battery", "M_Extractor", "M_Oxygen", "M_CartBody", "M_Hazard", "M_HeatTiles",
                    "M_Accent", "M_AccentBedroom", "M_AccentGym", "M_AccentKitchen", "M_AccentMed", "M_AccentRelax",
                    "M_AccentResearch", "M_AccentScience", "M_AccentShowers", "M_AccentWorkshop"
                }
            },
            new DetailSet
            {
                Name = "Fabric", Tiling = 6f, NormalScale = 0.6f,
                Materials = new[] { "M_Insulation", "M_Suit", "M_SuitDark", "M_SuitAccent" }
            },
            new DetailSet
            {
                Name = "Concrete", Tiling = 1f, NormalScale = 0.6f,
                Materials = new[] { "M_PadSurface", "M_PadMarking" }
            },
            new DetailSet
            {
                Name = "Ground", Tiling = 1.5f, NormalScale = 0.8f,
                Materials = new[] { "M_Regolith" }
            }
        };

        [MenuItem("Mars Colony/Grafika: tekstury PBR")]
        public static void Run()
        {
            ImportSettings();

            foreach (DetailSet set in Sets)
            {
                var albedo = Load($"T_PBR_{set.Name}_Detail.png");
                var normal = Load($"T_PBR_{set.Name}_N.jpg");
                foreach (string name in set.Materials)
                {
                    Material material = FindMaterial(name);
                    if (material == null) continue;
                    ApplyDetail(material, albedo, normal, set.Tiling, set.NormalScale);
                }
            }

            ApplyRock();
            ApplyGround();

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: tekstury PBR ustawione.");
        }

        // ---------- Import ----------

        private static void ImportSettings()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                string file = System.IO.Path.GetFileNameWithoutExtension(path);
                bool isNormal = file.EndsWith("_N");
                bool isColor = file.EndsWith("_A"); // pełny kolor (skała)

                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                // Detal i maska to dane, nie kolor – bez konwersji sRGB (detal 0,5 = „bez zmiany”).
                importer.sRGBTexture = isColor;
                importer.mipmapEnabled = true;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.anisoLevel = 8;
                importer.maxTextureSize = 1024;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;
                if (file.EndsWith("_Detail")) importer.textureCompression = TextureImporterCompression.Compressed;

                foreach (string platform in new[] { "Android", "WebGL" })
                {
                    TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                    settings.overridden = true;
                    settings.maxTextureSize = 512;
                    settings.format = TextureImporterFormat.Automatic;
                    settings.textureCompression = TextureImporterCompression.Compressed;
                    importer.SetPlatformTextureSettings(settings);
                }

                importer.SaveAndReimport();
            }
        }

        // ---------- Materiały ----------

        private static void ApplyDetail(Material material, Texture2D albedo, Texture2D normal, float tiling, float normalScale)
        {
            if (!material.HasProperty("_DetailAlbedoMap")) return;
            material.SetTexture("_DetailAlbedoMap", albedo);
            material.SetTextureScale("_DetailAlbedoMap", new Vector2(tiling, tiling));
            material.SetTexture("_DetailNormalMap", normal);
            material.SetFloat("_DetailAlbedoMapScale", 1f);
            material.SetFloat("_DetailNormalMapScale", normalScale);
            // Maska detalu: biała = detal wszędzie (null zostawia domyślną białą teksturę shadera).
            material.SetTexture("_DetailMask", null);
            material.EnableKeyword("_DETAIL_MULX2");
            material.DisableKeyword("_DETAIL_SCALED");
            // Normal mapa detalu działa tylko z włączonym _NORMALMAP (bez głównej normal mapy shader bierze płaską).
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }

        /// <summary>Skały: pełny zestaw PBR (kolor, wypukłości, gładkość w kanale A, okluzja w kanale G).</summary>
        private static void ApplyRock()
        {
            Material rock = FindMaterial("M_Rock");
            if (rock == null) return;
            var mask = Load("T_PBR_Rock_M.png");
            rock.SetTexture("_BaseMap", Load("T_PBR_Rock_A.png"));
            rock.SetColor("_BaseColor", Color.white);
            rock.SetTexture("_BumpMap", Load("T_PBR_Rock_N.jpg"));
            rock.SetFloat("_BumpScale", 1f);
            rock.EnableKeyword("_NORMALMAP");
            rock.SetTexture("_MetallicGlossMap", mask);
            rock.SetFloat("_Smoothness", 0.55f); // mnożnik gładkości z maski – skała matowa
            rock.SetFloat("_Metallic", 0f);
            rock.EnableKeyword("_METALLICSPECGLOSSMAP");
            rock.SetTexture("_OcclusionMap", mask);
            rock.SetFloat("_OcclusionStrength", 1f);
            rock.EnableKeyword("_OCCLUSIONMAP");
            EditorUtility.SetDirty(rock);
        }

        /// <summary>Teren: detal i jego normal mapa w GroundGrid (tekstury mapy liczy skrypt w czasie gry).</summary>
        private static void ApplyGround()
        {
            var ground = Object.FindAnyObjectByType<MarsColony.World.GroundGrid>();
            if (ground == null) return;
            var so = new SerializedObject(ground);
            so.FindProperty("detailAlbedoTexture").objectReferenceValue = Load("T_PBR_Ground_Detail.png");
            so.FindProperty("detailNormalTexture").objectReferenceValue = Load("T_PBR_Ground_N.jpg");
            so.FindProperty("detailTileMeters").floatValue = 2.5f;
            so.FindProperty("detailNormalStrength").floatValue = 0.9f;
            so.ApplyModifiedProperties();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(ground.gameObject.scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(ground.gameObject.scene);
        }

        private static Texture2D Load(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{Folder}/{file}");

        private static Material FindMaterial(string name)
        {
            foreach (string guid in AssetDatabase.FindAssets($"{name} t:Material", new[] { "Assets/Materials" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (System.IO.Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<Material>(path);
            }

            Debug.LogWarning($"Mars Colony: brak materiału {name} – pomijam.");
            return null;
        }
    }
}
