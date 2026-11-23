using System.Collections.Generic;
using MarsColony.Simulation;
using MarsColony.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Realistyczny wygląd (krok 1): światło Marsa, atmosfera, post-processing, odbicia na metalu
    /// i prawdziwe parametry materiałów (stal nierdzewna, malowane panele, szkło, tkanina skafandra).
    /// Menu: Mars Colony → Grafika: realistyczny wygląd. Można uruchomić ponownie – nadpisze ustawienia.
    ///
    /// Przeglądarka i telefon: SSAO i MSAA 4× są tylko w ustawieniach PC; profil „Mobile” dostaje lżejsze
    /// MSAA 2× i bez SSAO. Wszystko inne (mgła, kolory, sonda odbić odświeżana co kilka sekund) jest tanie.
    /// </summary>
    public static class RealisticLookSetup
    {
        /// <summary>
        /// Metaliczność i gładkość materiałów (0–1). Metal = 0,8–0,95 (odbija otoczenie w kolorze metalu),
        /// farba, tkanina i grunt = 0–0,1 (odbicia tylko przy dużej gładkości, np. szkło).
        /// </summary>
        private static readonly Dictionary<string, (float metallic, float smoothness)> Pbr = new Dictionary<string, (float, float)>
        {
            // Metale
            ["M_RocketHull"] = (0.4f, 0.8f),     // stal nierdzewna rakiety (mniej metalu = srebrna, a nie ruda od odbić gruntu)
            ["M_Steel"] = (0.72f, 0.66f),
            ["M_Metal"] = (0.82f, 0.52f),
            ["M_ModuleMetal"] = (0.82f, 0.52f),
            ["M_DarkMetal"] = (0.75f, 0.42f),
            ["M_Grating"] = (0.85f, 0.42f),
            ["M_Ore"] = (0.75f, 0.6f),
            ["M_Visor"] = (1f, 0.95f),           // złocona szyba hełmu
            // Malowane powierzchnie i urządzenia
            ["M_ModulePanels"] = (0.05f, 0.5f),  // białe panele kompozytowe
            ["M_Habitat"] = (0.08f, 0.5f),
            ["M_Battery"] = (0.3f, 0.5f),
            ["M_Extractor"] = (0.3f, 0.5f),
            ["M_Oxygen"] = (0.3f, 0.5f),
            ["M_Hazard"] = (0.1f, 0.45f),
            ["M_Accent"] = (0.1f, 0.55f),
            ["M_AccentBedroom"] = (0.1f, 0.55f),
            ["M_AccentKitchen"] = (0.1f, 0.55f),
            ["M_AccentShowers"] = (0.1f, 0.55f),
            ["M_AccentRelax"] = (0.1f, 0.55f),
            ["M_AccentWorkshop"] = (0.1f, 0.55f),
            ["M_AccentGym"] = (0.1f, 0.55f),
            ["M_AccentMed"] = (0.1f, 0.55f),
            ["M_AccentResearch"] = (0.1f, 0.55f),
            ["M_PadMarking"] = (0f, 0.3f),
            ["M_PortMarker"] = (0f, 0.3f),
            // Szkło i ogniwa
            ["M_Glass"] = (0.1f, 0.95f),
            ["M_GreenhouseGlass"] = (0.1f, 0.95f),
            ["M_Window"] = (0.1f, 0.93f),
            ["M_ModuleWindow"] = (0.1f, 0.88f),
            ["M_Solar"] = (0.25f, 0.93f),
            ["M_Water"] = (0f, 0.95f),
            // Matowe: izolacja, osłony, beton lądowiska, skały, tkanina skafandra
            ["M_Insulation"] = (0f, 0.25f),
            ["M_HeatTiles"] = (0f, 0.3f),
            ["M_PadSurface"] = (0f, 0.15f),
            ["M_Rock"] = (0f, 0.18f),
            ["M_Suit"] = (0f, 0.3f),
            ["M_SuitDark"] = (0.1f, 0.35f),
            ["M_SuitAccent"] = (0.05f, 0.45f),
            ["MarsGround"] = (0f, 0.12f)
        };

        /// <summary>Generatory materiałów (VisualSetup, ModuleTextures) biorą parametry PBR stąd.</summary>
        public static void OverridePbr(string material, ref float metallic, ref float smoothness)
        {
            if (!Pbr.TryGetValue(material, out var values)) return;
            metallic = values.metallic;
            smoothness = values.smoothness;
        }

        [MenuItem("Mars Colony/Grafika: realistyczny wygląd")]
        public static void Run()
        {
            ApplyMaterials();
            ApplyDustyShader();
            ApplyPipeline();
            ApplyPostProcessing();
            ApplyScene();
            ApplyEffects();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: realistyczny wygląd ustawiony.");
        }

        // ---------- Materiały ----------

        private static void ApplyMaterials()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null || !Pbr.TryGetValue(material.name, out var values)) continue;
                material.SetFloat("_Metallic", values.metallic);
                material.SetFloat("_Smoothness", values.smoothness);
                EditorUtility.SetDirty(material);
            }

            var rocketHull = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_RocketHull.mat");
            if (rocketHull != null)
            {
                rocketHull.SetColor("_BaseColor", new Color(0.95f, 0.96f, 0.98f));
                EditorUtility.SetDirty(rocketHull);
            }

            // Teren: tekstura całej mapy + drobna tekstura ziarna (Detail inputs). Tekstury podstawia GroundGrid
            // w czasie gry; tu tylko „zaślepki”, żeby Unity nie wyłączyło słów kluczowych normal map i detali.
            var ground = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/MarsGround.mat");
            if (ground != null)
            {
                var placeholder = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/T_RegolithTiles.png");
                var placeholderNormal = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/T_RegolithTiles_N.png");
                if (ground.GetTexture("_BumpMap") == null) ground.SetTexture("_BumpMap", placeholderNormal);
                ground.SetTexture("_DetailAlbedoMap", placeholder);
                ground.SetTexture("_DetailNormalMap", placeholderNormal);
                ground.SetTexture("_DetailMask", null);
                ground.SetFloat("_DetailAlbedoMapScale", 1f);
                ground.SetFloat("_DetailNormalMapScale", 1f);
                ground.EnableKeyword("_NORMALMAP");
                ground.EnableKeyword("_DETAIL_MULX2");
                ground.SetColor("_BaseColor", Color.white);
                EditorUtility.SetDirty(ground);
            }
        }

        // ---------- Pył na budynkach, pojazdach, skafandrach i skałach ----------

        private const string DustNoisePath = "Assets/Textures/T_DustNoise.png";

        /// <summary>Materiały, które zostają czyste (szkło, lampki, ogniwa, rośliny, woda, nakładki).</summary>
        private static readonly HashSet<string> CleanMaterials = new HashSet<string>
        {
            "M_Light", "M_StatusGreen", "M_ModuleWindow", "M_Window", "M_Glass", "M_GreenhouseGlass", "M_Water",
            "M_Visor", "M_Solar", "M_Greenhouse", "M_PortMarker", "PlacementOverlay", "MarsGround",
            "M_Beacon", "M_GrowLight", // świecące lampy – bez kurzu
            // Skafander: części ciała mają środki w stawach (biodro, kolano), więc pył „przy ziemi” wyszedłby na całych nogach.
            "M_Suit", "M_SuitDark", "M_SuitAccent"
        };

        /// <summary>Nieprzezroczyste materiały dostają shader „MarsColony/Dusty Lit” (te same parametry co URP Lit + pył).</summary>
        private static void ApplyDustyShader()
        {
            Shader dusty = Shader.Find("MarsColony/Dusty Lit");
            if (dusty == null)
            {
                Debug.LogWarning("Mars Colony: brak shadera MarsColony/Dusty Lit – pomijam pył.");
                return;
            }

            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/Materials" }))
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (material == null) continue;
                if (CleanMaterials.Contains(material.name))
                {
                    if (material.shader == dusty)
                    {
                        material.shader = Shader.Find("Universal Render Pipeline/Lit");
                        EditorUtility.SetDirty(material);
                    }

                    continue;
                }

                string shaderName = material.shader != null ? material.shader.name : "";
                if (shaderName != "Universal Render Pipeline/Lit" && shaderName != dusty.name) continue;
                if (material.HasProperty("_Surface") && material.GetFloat("_Surface") > 0.5f) continue; // przezroczyste
                if (material.shader != dusty)
                {
                    material.shader = dusty;
                    EditorUtility.SetDirty(material);
                }

                count++;
            }

            Debug.Log($"Mars Colony: pył na {count} materiałach.");
        }

        /// <summary>Tekstura szumu pyłu (powtarza się bez szwów): R = plamy, G = pionowe zacieki.</summary>
        private static Texture2D CreateDustNoise()
        {
            const int size = 256;
            var pixels = new Color32[size * size];
            float inv = 1f / size;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv, v = y * inv;
                    float patches = TileableNoise.Fbm(u * 4f, v * 4f, 4, 5, 77);
                    float streaks = TileableNoise.Fbm(u * 16f, v * 2f, 16, 3, 91) * 0.7f + TileableNoise.Value(u * 32f, v * 4f, 32, 93) * 0.3f;
                    pixels[y * size + x] = new Color32((byte)(Mathf.Clamp01(patches) * 255f), (byte)(Mathf.Clamp01(streaks) * 255f), 0, 255);
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(DustNoisePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(DustNoisePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(DustNoisePath);
            importer.sRGBTexture = false; // dane, nie kolor
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(DustNoisePath);
        }

        // ---------- Efekty: pył spod kół, burza ----------

        private const string PuffTexturePath = "Assets/Textures/T_DustPuff.png";
        private const string PuffMaterialPath = "Assets/Materials/M_DustPuff.mat";

        internal static void ApplyEffects()
        {
            Material puff = CreatePuffMaterial();

            foreach (string path in new[] { "Assets/Prefabs/Rover.prefab", "Assets/Prefabs/TransportRover.prefab", "Assets/Prefabs/Robot.prefab" })
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                var trail = root.GetComponent<DustTrail>();
                if (trail == null) trail = root.AddComponent<DustTrail>();
                var so = new SerializedObject(trail);
                so.FindProperty("material").objectReferenceValue = puff;
                bool robot = path.Contains("Robot");
                so.FindProperty("perMeter").floatValue = robot ? 1.5f : 3f;
                so.FindProperty("size").vector2Value = robot ? new Vector2(0.2f, 0.45f) : new Vector2(0.35f, 0.8f);
                so.FindProperty("offset").vector3Value = robot ? new Vector3(0f, 0.08f, -0.2f) : new Vector3(0f, 0.12f, -0.6f);
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
                PrefabUtility.UnloadPrefabContents(root);
            }

            var storm = Object.FindAnyObjectByType<StormDust>();
            if (storm == null) storm = new GameObject("Storm Dust").AddComponent<StormDust>();
            var stormSo = new SerializedObject(storm);
            stormSo.FindProperty("events").objectReferenceValue = Object.FindAnyObjectByType<MarsColony.Events.EventManager>();
            stormSo.FindProperty("dust").objectReferenceValue = Object.FindAnyObjectByType<MarsDust>();
            stormSo.FindProperty("material").objectReferenceValue = puff;
            stormSo.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }

        /// <summary>Miękki obłoczek pyłu: przezroczysty materiał cząsteczek (oświetlany, więc w nocy ciemnieje).</summary>
        private static Material CreatePuffMaterial()
        {
            const int size = 64;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float noise = TileableNoise.Fbm(x / (float)size * 4f, y / (float)size * 4f, 4, 3, 5);
                    float alpha = Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d) * (0.6f + 0.8f * noise);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(alpha) * 255f));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            texture.Apply();
            System.IO.File.WriteAllBytes(PuffTexturePath, texture.EncodeToPNG());
            Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(PuffTexturePath);
            var importer = (TextureImporter)AssetImporter.GetAtPath(PuffTexturePath);
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();

            var material = AssetDatabase.LoadAssetAtPath<Material>(PuffMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Simple Lit"));
                AssetDatabase.CreateAsset(material, PuffMaterialPath);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(PuffTexturePath));
            material.SetColor("_BaseColor", Color.white);
            // Przezroczystość (alpha blend), bez zapisu głębi.
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Jakość renderowania ----------

        private static void ApplyPipeline()
        {
            var pc = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (pc != null)
            {
                var so = new SerializedObject(pc);
                so.FindProperty("m_MSAA").intValue = 4;                       // gładkie krawędzie
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096; // ostrzejsze cienie
                so.FindProperty("m_ShadowDistance").floatValue = 100f; // w grze dopasowuje go OrthoShadowFitter
                // Kamera stoi ok. 60 m od terenu, więc pierwsze ~40% zasięgu cieni to „puste powietrze” –
                // kaskady zaczynamy dalej, żeby szczegółowe cienie trafiły na teren.
                so.FindProperty("m_ShadowCascadeCount").intValue = 4;
                so.FindProperty("m_Cascade4Split").vector3Value = new Vector3(0.42f, 0.58f, 0.76f);
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(pc);
            }

            var mobile = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/Mobile_RPAsset.asset");
            if (mobile != null)
            {
                var so = new SerializedObject(mobile);
                so.FindProperty("m_MSAA").intValue = 2;
                // Telefon i przeglądarka: 2 kaskady, mapa 2048, miękkie cienie w niskiej jakości.
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 2048;
                so.FindProperty("m_ShadowDistance").floatValue = 100f;
                so.FindProperty("m_ShadowCascadeCount").intValue = 2;
                so.FindProperty("m_Cascade2Split").floatValue = 0.6f;
                so.FindProperty("m_SoftShadowsSupported").boolValue = true;
                so.ApplyModifiedProperties();
                EditorUtility.SetDirty(mobile);
            }

            // Odbicia aktualizowane w czasie gry (sonda odbić nad bazą) – tylko poziom jakości „PC”.
            // Telefon i przeglądarka: wyłączone (wydajność) – metal odbija wtedy samo niebo.
            int current = QualitySettings.GetQualityLevel();
            int pcLevel = System.Array.IndexOf(QualitySettings.names, "PC");
            if (pcLevel >= 0)
            {
                QualitySettings.SetQualityLevel(pcLevel, false);
                QualitySettings.realtimeReflectionProbes = true;
                QualitySettings.SetQualityLevel(current, false);
            }

            // Okluzja otoczenia (SSAO): kontaktowe cienie przy ziemi, w zagłębieniach i między budynkami.
            var renderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>("Assets/Settings/PC_Renderer.asset");
            if (renderer != null)
            {
                foreach (ScriptableRendererFeature feature in renderer.rendererFeatures)
                {
                    if (feature == null || feature.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                    var so = new SerializedObject(feature);
                    so.FindProperty("m_Settings.Intensity").floatValue = 2f;
                    so.FindProperty("m_Settings.DirectLightingStrength").floatValue = 0.3f;
                    so.FindProperty("m_Settings.Radius").floatValue = 0.7f;
                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(feature);
                }
            }
        }

        // ---------- Post-processing ----------

        private static void ApplyPostProcessing()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/SampleSceneProfile.asset");
            if (profile == null) return;
            profile.components.RemoveAll(c => c == null); // puste wpisy po efektach, które się nie zapisały

            // Filmowe mapowanie tonów (ACES) – naturalne światła i cienie zamiast „płaskiego” obrazu.
            Get<Tonemapping>(profile).mode.Override(TonemappingMode.ACES);

            var color = Get<ColorAdjustments>(profile);
            // Mocne słońce i słabe światło otoczenia (rzadka atmosfera) – głębokie cienie, wyraźna bryła.
            color.postExposure.Override(0.4f);
            color.contrast.Override(22f);
            color.saturation.Override(-10f);

            Get<WhiteBalance>(profile).temperature.Override(-4f); // lekko chłodniej – grunt „maślany”, nie pomarańczowy

            // Cienie lekko chłodne, światła ciepłe – jak na zdjęciach z łazików.
            var split = Get<SplitToning>(profile);
            split.shadows.Override(new Color(0.45f, 0.5f, 0.58f));
            split.highlights.Override(new Color(1f, 0.92f, 0.82f));
            split.balance.Override(-15f);

            var bloom = Get<Bloom>(profile);
            bloom.threshold.Override(1f);
            bloom.intensity.Override(0.45f);
            bloom.scatter.Override(0.65f);

            var vignette = Get<Vignette>(profile);
            vignette.intensity.Override(0.18f);
            vignette.smoothness.Override(0.45f);

            var grain = Get<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.12f);

            EditorUtility.SetDirty(profile);
        }

        private static T Get<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(true);
                // Nowy efekt trzeba zapisać w pliku profilu – inaczej zniknie po przeładowaniu skryptów
                // i nie trafi do builda (zostaje tylko w pamięci edytora).
                component.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
                AssetDatabase.AddObjectToAsset(component, profile);
            }

            component.active = true;
            EditorUtility.SetDirty(component);
            return component;
        }

        // ---------- Scena: słońce, niebo, mgła, odbicia ----------

        /// <summary>Siła światła otoczenia w dzień – słaba, bo na Marsie rzadka atmosfera mało rozprasza światło.</summary>
        private const float DayAmbient = 0.65f;

        private static void ApplyScene()
        {
            // Słońce niżej i z boku – dłuższe cienie, wyraźniejsza rzeźba terenu.
            var day = Object.FindAnyObjectByType<DayNightCycle>();
            if (day != null)
            {
                day.transform.rotation = Quaternion.Euler(36f, 305f, 0f);
                var sun = day.GetComponent<Light>();
                sun.shadows = LightShadows.Soft;
                sun.shadowStrength = 0.92f;
                sun.intensity = 3.4f;
                sun.color = new Color(1f, 0.9f, 0.78f);
                var so = new SerializedObject(day);
                so.FindProperty("dayIntensity").floatValue = 3.4f;
                so.FindProperty("nightIntensity").floatValue = 0.9f; // noc ma być grywalna (niebieskawa poświata)
                so.FindProperty("dayColor").colorValue = new Color(1f, 0.9f, 0.78f);
                so.FindProperty("dayAmbient").floatValue = DayAmbient;
                so.FindProperty("nightAmbient").floatValue = 0.42f;
                so.ApplyModifiedProperties();
            }

            // Niebo Marsa: maślano-rdzawe w dzień (od pyłu w atmosferze). Daje światło otoczenia i odbicia.
            var sky = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/M_MarsSky.mat");
            if (sky != null)
            {
                sky.SetColor("_SkyTint", new Color(0.8f, 0.58f, 0.42f));
                sky.SetColor("_GroundColor", new Color(0.36f, 0.22f, 0.15f));
                sky.SetFloat("_AtmosphereThickness", 1.7f);
                sky.SetFloat("_Exposure", 1.2f);
                EditorUtility.SetDirty(sky);
                RenderSettings.skybox = sky;
            }

            // Światło otoczenia: trzy jawne kolory (niebo / horyzont / grunt) zamiast liczenia z nieba w tle –
            // ten sam wygląd w edytorze, buildzie i przeglądarce. W grze steruje nimi DayNightCycle (noc, burza).
            var ambientSky = new Color(0.73f, 0.74f, 0.77f);
            var ambientEquator = new Color(0.63f, 0.61f, 0.585f);
            var ambientGround = new Color(0.34f, 0.21f, 0.12f);
            const float dayAmbient = DayAmbient;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = (ambientSky.linear * dayAmbient).gamma;
            RenderSettings.ambientEquatorColor = (ambientEquator.linear * dayAmbient).gamma;
            RenderSettings.ambientGroundColor = (ambientGround.linear * dayAmbient).gamma;
            if (day != null)
            {
                var daySo = new SerializedObject(day);
                daySo.FindProperty("ambientSky").colorValue = ambientSky;
                daySo.FindProperty("ambientEquator").colorValue = ambientEquator;
                daySo.FindProperty("ambientGround").colorValue = ambientGround;
                daySo.ApplyModifiedProperties();
            }

            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            RenderSettings.reflectionIntensity = 1f;

            // Grunt: rdzawo-beżowy jak na zdjęciach z łazików (mniej nasycony niż „pomarańczowy”).
            var groundGrid = Object.FindAnyObjectByType<GroundGrid>();
            if (groundGrid != null)
            {
                var so = new SerializedObject(groundGrid);
                so.FindProperty("dustColor").colorValue = new Color(0.8f, 0.64f, 0.5f);
                so.FindProperty("regolithColor").colorValue = new Color(0.66f, 0.46f, 0.34f);
                so.FindProperty("darkSandColor").colorValue = new Color(0.32f, 0.26f, 0.23f);
                so.FindProperty("rockColor").colorValue = new Color(0.62f, 0.49f, 0.39f);
                so.FindProperty("oxideColor").colorValue = new Color(0.64f, 0.38f, 0.24f);
                so.FindProperty("pebbleCount").intValue = 30; // drobne kropki – prawdziwe kamienie robi RockScatter
                so.ApplyModifiedProperties();
            }

            // Kamienie: dużo drobnych wszędzie (PC; telefon i przeglądarka biorą 40%).
            var rocks = Object.FindAnyObjectByType<RockScatter>();
            if (rocks != null)
            {
                var so = new SerializedObject(rocks);
                so.FindProperty("pebbleCount").intValue = 20000;
                so.ApplyModifiedProperties();
            }

            // Pył w powietrzu: dalsze części mapy lekko giną w rdzawej mgiełce.
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.7f, 0.5f, 0.37f);
            RenderSettings.fogStartDistance = 50f;
            RenderSettings.fogEndDistance = 230f;

            // Zasięg cieni dopasowany do widoku kamery z góry (inaczej cienie nie sięgały terenu).
            Camera mainCamera = Camera.main;
            if (mainCamera != null && mainCamera.GetComponent<MarsColony.CameraControl.OrthoShadowFitter>() == null)
                mainCamera.gameObject.AddComponent<MarsColony.CameraControl.OrthoShadowFitter>();

            // Sonda odbić nad całą mapą (metal odbija niebo i rudy teren).
            var probe = Object.FindAnyObjectByType<ReflectionProbe>();
            if (probe == null)
            {
                var go = new GameObject("Reflection Probe");
                probe = go.AddComponent<ReflectionProbe>();
            }

            probe.transform.position = new Vector3(0f, 6f, 0f);
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            probe.size = new Vector3(220f, 80f, 220f);
            probe.resolution = 128;
            probe.hdr = true;
            probe.boxProjection = false;
            probe.clearFlags = ReflectionProbeClearFlags.Skybox;
            probe.importance = 1;
            if (probe.GetComponent<ReflectionProbeUpdater>() == null) probe.gameObject.AddComponent<ReflectionProbeUpdater>();

            // Pył na budynkach: globalne ustawienia dla shadera Dusty Lit.
            var dust = Object.FindAnyObjectByType<MarsDust>();
            if (dust == null) dust = new GameObject("Mars Dust").AddComponent<MarsDust>();
            var dustSo = new SerializedObject(dust);
            dustSo.FindProperty("noise").objectReferenceValue = CreateDustNoise();
            dustSo.FindProperty("dustColor").colorValue = new Color(0.74f, 0.53f, 0.39f);
            dustSo.FindProperty("bottomHeight").floatValue = 0.9f;
            dustSo.FindProperty("bottomStrength").floatValue = 0.7f;
            dustSo.FindProperty("topStrength").floatValue = 0.28f;
            dustSo.FindProperty("grimeStrength").floatValue = 0.7f;
            dustSo.ApplyModifiedProperties();

            DynamicGI.UpdateEnvironment();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
        }
    }
}
