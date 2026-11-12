using MarsColony.World;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Dodatkowe tekstury i materiały dla modeli modułów (generowane z kodu, bez plików z zewnątrz):
    ///  - izolacja pikowana (miękkie poduszki termiczne – sypialnia, pokój relaksu),
    ///  - ogniwa słoneczne (niebieskie ogniwa ze srebrnymi ścieżkami),
    ///  - pasy ostrzegawcze (żółto-czarne, przetarte),
    ///  - krata stalowa (pomosty, kopalnia),
    ///  - płyty ze spiekanego regolitu (lądowisko),
    ///  - poszycie modułów (płyty 1 × 1 m, cienkie spoiny, nity),
    ///  - okna modułów (ciemna szyba z lekką poświatą wnętrza),
    ///  - materiały świecące (lampki, kontrolki).
    /// Każda tekstura 512 px = 2 m, powtarzalna; zapis jako PNG w Assets/Textures (jak VisualSetup).
    /// </summary>
    public static class ModuleTextures
    {
        private const string Folder = "Assets/Materials/Modules";
        private const int Size = VisualSetup.Size;

        public static Material Steel => Load("M_Steel");
        public static Material Panels => Load("M_ModulePanels");
        public static Material Metal => Load("M_ModuleMetal");
        public static Material Dark => Load("M_DarkMetal");
        public static Material Window => Load("M_ModuleWindow");
        public static Material Glass => Load("M_Glass");
        public static Material Insulation => Load("M_Insulation");
        public static Material Solar => Load("M_Solar");
        public static Material Hazard => Load("M_Hazard");
        public static Material Grating => Load("M_Grating");
        public static Material PadSurface => Load("M_PadSurface");
        public static Material PadMarking => Load("M_PadMarking");
        public static Material Light => Load("M_Light");
        public static Material StatusGreen => Load("M_StatusGreen");
        public static Material Rock => Load("M_Rock");
        public static Material Ore => Load("M_Ore");
        public static Material Water => Load("M_Water");
        public static Material Plants => Load("M_Greenhouse");
        public static Material Battery => Load("M_Battery");
        public static Material Extractor => Load("M_Extractor");
        public static Material Oxygen => Load("M_Oxygen");

        public static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>($"{Folder}/{name}.mat");

        [MenuItem("Mars Colony/Modele/Tekstury i materiały modułów")]
        public static void Run()
        {
            Texture2D insulation = VisualSetup.SaveTexture("T_Insulation", InsulationTexture(out float[] insulationHeight), false);
            Texture2D insulationN = VisualSetup.SaveTexture("T_Insulation_N", VisualSetup.NormalFromHeight(insulationHeight, 3f), true);
            Texture2D cells = VisualSetup.SaveTexture("T_SolarCells", SolarCells(out float[] cellHeight), false);
            Texture2D cellsN = VisualSetup.SaveTexture("T_SolarCells_N", VisualSetup.NormalFromHeight(cellHeight, 1.5f), true);
            Texture2D hazard = VisualSetup.SaveTexture("T_Hazard", HazardStripes(), false);
            Texture2D grating = VisualSetup.SaveTexture("T_Grating", GratingTexture(out float[] gratingHeight), false);
            Texture2D gratingN = VisualSetup.SaveTexture("T_Grating_N", VisualSetup.NormalFromHeight(gratingHeight, 4f), true);
            Texture2D pad = VisualSetup.SaveTexture("T_RegolithTiles", RegolithTiles(out float[] padHeight), false);
            Texture2D padN = VisualSetup.SaveTexture("T_RegolithTiles_N", VisualSetup.NormalFromHeight(padHeight, 2.5f), true);
            Texture2D panelsN = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/T_SteelPanels_N.png");
            Texture2D hull = VisualSetup.SaveTexture("T_HullPanels", HullPanels(out float[] hullHeight), false);
            Texture2D hullN = VisualSetup.SaveTexture("T_HullPanels_N", VisualSetup.NormalFromHeight(hullHeight, 2f), true);

            Lit("M_ModulePanels", hull, hullN, new Color(0.93f, 0.93f, 0.94f), 0.35f, 0.5f, 0.8f);
            Lit("M_ModuleMetal", hull, hullN, new Color(0.55f, 0.56f, 0.58f), 0.45f, 0.45f, 0.8f);
            Lit("M_Insulation", insulation, insulationN, Color.white, 0f, 0.22f, 1f);
            Lit("M_Solar", cells, cellsN, Color.white, 0.35f, 0.88f, 0.5f);
            Lit("M_Hazard", hazard, panelsN, Color.white, 0.25f, 0.4f, 0.4f);
            Lit("M_Grating", grating, gratingN, new Color(0.62f, 0.63f, 0.65f), 0.6f, 0.45f, 1f);
            Lit("M_PadSurface", pad, padN, Color.white, 0f, 0.12f, 1f);
            Texture2D rock = VisualSetup.SaveTexture("T_Rock", RockTexture(out float[] rockHeight), false);
            Texture2D rockN = VisualSetup.SaveTexture("T_Rock_N", VisualSetup.NormalFromHeight(rockHeight, 3f), true);
            Lit("M_Rock", rock, rockN, new Color(0.98f, 0.94f, 0.92f), 0f, 0.18f, 1.2f);
            Emissive("M_Light", new Color(1f, 0.86f, 0.62f), 2.2f);
            // Okno: ciemna, mało lustrzana szyba (inaczej odbija pomarańczowe niebo i wygląda jak beż)
            // z lekką, ciepłą poświatą – w środku ktoś mieszka.
            Material window = Lit("M_ModuleWindow", null, null, new Color(0.06f, 0.09f, 0.14f), 0f, 0.7f, 1f);
            window.EnableKeyword("_EMISSION");
            window.SetColor("_EmissionColor", new Color(0.55f, 0.48f, 0.32f) * 0.45f);
            window.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(window);
            Emissive("M_StatusGreen", new Color(0.35f, 1f, 0.45f), 1.8f);
            Lit("M_AccentGym", null, null, new Color(0.9f, 0.25f, 0.22f), 0.2f, 0.5f, 1f);
            Lit("M_AccentMed", null, null, new Color(0.2f, 0.8f, 0.45f), 0.2f, 0.5f, 1f);
            Lit("M_AccentResearch", null, null, new Color(0.5f, 0.35f, 0.95f), 0.2f, 0.5f, 1f);
            // Woda w basenach: ciemny turkus, gładka, z lekką poświatą (żeby było widać ją w nocy).
            Material water = Lit("M_Water", null, null, new Color(0.08f, 0.38f, 0.48f), 0f, 0.95f, 1f);
            water.EnableKeyword("_EMISSION");
            water.SetColor("_EmissionColor", new Color(0.05f, 0.25f, 0.3f) * 0.6f);
            EditorUtility.SetDirty(water);
            // Ruda: ciemne, metaliczne grudki z niebieskawym połyskiem.
            Lit("M_Ore", null, null, new Color(0.22f, 0.26f, 0.34f), 0.75f, 0.6f, 1f);

            // Warsztat: przemysłowy żółty akcent (wcześniej niebieski – mylił się z sypialnią).
            Material workshop = Load("M_AccentWorkshop");
            if (workshop != null)
            {
                workshop.SetColor("_BaseColor", new Color(0.95f, 0.72f, 0.12f));
                EditorUtility.SetDirty(workshop);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: tekstury i materiały modułów gotowe.");
        }

        // ---------- Materiały ----------

        private static Material Lit(string name, Texture2D albedo, Texture2D normal, Color color, float metallic, float smoothness, float bump)
        {
            Material material = Load(name);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, $"{Folder}/{name}.mat");
            }

            material.SetTexture("_BaseMap", albedo);
            material.SetColor("_BaseColor", color);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.SetFloat("_BumpScale", bump);
                material.EnableKeyword("_NORMALMAP");
            }

            // Realistyczne parametry PBR (metal/połysk) – jedna tabela w RealisticLookSetup.
            RealisticLookSetup.OverridePbr(name, ref metallic, ref smoothness);
            material.SetFloat("_Metallic", metallic);
            material.SetFloat("_Smoothness", smoothness);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Lampki i kontrolki: świecą same z siebie (bez prawdziwego światła – tanie na telefonie i w przeglądarce).</summary>
        private static void Emissive(string name, Color color, float intensity)
        {
            Material material = Lit(name, null, null, color, 0f, 0.6f, 1f);
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", color * intensity);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            EditorUtility.SetDirty(material);
        }

        // ---------- Tekstury ----------

        /// <summary>Poszycie modułów: płyty 1 × 1 m z cienkimi spoinami, nitami wzdłuż krawędzi i lekkim kurzem.</summary>
        private static Color[] HullPanels(out float[] height)
        {
            const int plate = Size / 2;
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    int lx = x % plate, ly = y % plate;
                    int edge = Mathf.Min(Mathf.Min(lx, plate - 1 - lx), Mathf.Min(ly, plate - 1 - ly));
                    float tone = TileableNoise.Hash(x / plate, y / plate, 601) * 0.05f;
                    float brushed = TileableNoise.Fbm(u * 2f, v * 48f, 2, 2, 607);
                    float dust = TileableNoise.Fbm(u * 4f, v * 4f, 4, 4, 613);
                    float value = 0.86f - tone + (brushed - 0.5f) * 0.05f;
                    float h = 0.6f;
                    if (edge < 2)
                    {
                        value *= 0.72f;
                        h = 0.2f;
                    }
                    else if (edge == 2)
                    {
                        h = 0.45f;
                    }

                    // Nity co 1/8 płyty wzdłuż krawędzi.
                    if (edge >= 7 && edge <= 9 && ((lx + 16) % 32 < 3 || (ly + 16) % 32 < 3)
                        && (lx < 11 || lx > plate - 12 || ly < 11 || ly > plate - 12))
                    {
                        value *= 0.88f;
                        h = 0.9f;
                    }

                    var color = new Color(value, value, value * 1.01f);
                    color = Color.Lerp(color, new Color(0.66f, 0.45f, 0.33f), Mathf.Clamp01(dust - 0.55f) * 0.7f);
                    height[y * Size + x] = h;
                    pixels[y * Size + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>Pikowana izolacja: poduszki 0,5 × 0,5 m, przeszycia, kurz marsjański przy szwach.</summary>
        private static Color[] InsulationTexture(out float[] height)
        {
            const int cell = Size / 4;
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float lx = (x % cell) / (float)cell, ly = (y % cell) / (float)cell;
                    float pillow = Mathf.Pow(Mathf.Sin(lx * Mathf.PI) * Mathf.Sin(ly * Mathf.PI), 0.45f);
                    float dust = TileableNoise.Fbm(u * 6f, v * 6f, 6, 4, 101);
                    float fabric = TileableNoise.Fbm(u * 64f, v * 64f, 64, 1, 103);
                    float seam = 1f - Mathf.Clamp01(pillow * 3f);
                    float value = 0.9f - seam * 0.25f + (fabric - 0.5f) * 0.05f;
                    var color = new Color(value, value * 0.98f, value * 0.94f);
                    // Rdzawy pył osiada w przeszyciach.
                    color = Color.Lerp(color, new Color(0.62f, 0.4f, 0.28f), Mathf.Clamp01(seam * 0.5f + (dust - 0.55f)) * 0.6f);
                    height[y * Size + x] = pillow;
                    pixels[y * Size + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>Ogniwa 0,25 m: ciemnoniebieski krzem z „kryształkami”, srebrne ścieżki, jasne szczeliny między ogniwami.</summary>
        private static Color[] SolarCells(out float[] height)
        {
            const int cell = Size / 8;
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    int lx = x % cell, ly = y % cell;
                    int cx = x / cell, cy = y / cell;
                    Color color;
                    float h = 0.5f;
                    if (lx < 2 || ly < 2)
                    {
                        color = new Color(0.78f, 0.8f, 0.84f); // szczelina – biała folia pod ogniwami
                        h = 0.3f;
                    }
                    else if (lx == cell / 3 || lx == 2 * cell / 3)
                    {
                        color = new Color(0.72f, 0.74f, 0.78f); // srebrna ścieżka (busbar)
                        h = 0.6f;
                    }
                    else
                    {
                        float crystal = TileableNoise.Value(x / 6f, y / 6f, Size / 6 + 1, 211 + cx * 7 + cy);
                        float tone = TileableNoise.Hash(cx, cy, 223) * 0.04f;
                        color = new Color(0.05f + tone, 0.1f + crystal * 0.05f + tone, 0.3f + crystal * 0.12f);
                        if (ly % 6 == 0) color *= 1.15f; // cieniutkie poziome ścieżki
                    }

                    height[y * Size + x] = h;
                    pixels[y * Size + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>Pasy ostrzegawcze 45°: żółty / czarny, przetarte do metalu na krawędziach.</summary>
        private static Color[] HazardStripes()
        {
            const int stripe = Size / 8;
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    bool yellow = ((x + y) / stripe) % 2 == 0;
                    Color color = yellow ? new Color(0.95f, 0.72f, 0.1f) : new Color(0.09f, 0.09f, 0.1f);
                    float wear = TileableNoise.Fbm(u * 8f, v * 8f, 8, 4, 307);
                    if (wear > 0.68f) color = Color.Lerp(color, new Color(0.55f, 0.55f, 0.57f), (wear - 0.68f) * 4f);
                    float dust = TileableNoise.Fbm(u * 3f, v * 3f, 3, 3, 311);
                    color = Color.Lerp(color, new Color(0.6f, 0.38f, 0.26f), Mathf.Clamp01(dust - 0.5f) * 0.5f);
                    pixels[y * Size + x] = color;
                }
            }

            return pixels;
        }

        /// <summary>Krata pomostowa: pręty co 4 cm, w dziurach ciemno.</summary>
        private static Color[] GratingTexture(out float[] height)
        {
            const int pitch = 16;
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    bool barX = x % pitch < 4, barY = y % (pitch * 2) < 3;
                    float grime = TileableNoise.Fbm(u * 5f, v * 5f, 5, 3, 401);
                    float value;
                    float h;
                    if (barX || barY)
                    {
                        value = 0.8f - grime * 0.2f;
                        h = barX && barY ? 1f : 0.85f;
                    }
                    else
                    {
                        value = 0.12f;
                        h = 0f;
                    }

                    height[y * Size + x] = h;
                    pixels[y * Size + x] = new Color(value, value, value * 1.02f);
                }
            }

            return pixels;
        }

        /// <summary>
        /// Skała bazaltowa: szaro-brązowa z rdzawym nalotem w plamach, ciemne pęknięcia, pęcherzyki po gazie
        /// (małe dołki) i jasne kryształki. Kolor neutralny – odcień daje materiał M_Rock.
        /// </summary>
        private static Color[] RockTexture(out float[] height)
        {
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            var basalt = new Color(0.33f, 0.3f, 0.28f);
            var rust = new Color(0.6f, 0.38f, 0.25f);
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    float patches = TileableNoise.Fbm(u * 3f, v * 3f, 3, 4, 601);
                    float detail = TileableNoise.Fbm(u * 24f, v * 24f, 24, 3, 607);
                    // Pęknięcia: wąskie doliny szumu (|n − 0,5| bliskie zera).
                    float crackNoise = TileableNoise.Fbm(u * 6f, v * 6f, 6, 3, 613);
                    float crack = 1f - Mathf.Clamp01(Mathf.Abs(crackNoise - 0.5f) * 28f);
                    float speck = TileableNoise.Hash(x / 2, y / 2, 619);

                    Color color = Color.Lerp(basalt, rust, Mathf.Clamp01((patches - 0.42f) * 3f));
                    color *= 0.82f + detail * 0.36f;
                    if (speck > 0.985f) color = Color.Lerp(color, new Color(0.78f, 0.74f, 0.68f), 0.6f);
                    else if (speck < 0.02f) color *= 0.6f;
                    color = Color.Lerp(color, color * 0.45f, crack * 0.8f);

                    height[y * Size + x] = patches * 0.35f + detail * 0.45f - crack * 0.35f;
                    pixels[y * Size + x] = new Color(color.r, color.g, color.b, 1f);
                }
            }

            // Pęcherzyki: małe okrągłe dołki z ciemnym dnem.
            for (int i = 0; i < 260; i++)
            {
                float cx = TileableNoise.Hash(i, 1, 631) * Size, cy = TileableNoise.Hash(i, 2, 631) * Size;
                float radius = 1.5f + TileableNoise.Hash(i, 3, 631) * 3.5f;
                int r = Mathf.CeilToInt(radius);
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                        if (d >= 1f) continue;
                        int px = TileableNoise.Mod((int)cx + dx, Size), py = TileableNoise.Mod((int)cy + dy, Size);
                        int k = py * Size + px;
                        float depth = Mathf.Sqrt(1f - d * d);
                        height[k] -= depth * 0.25f;
                        pixels[k] *= 1f - depth * 0.45f;
                        pixels[k].a = 1f;
                    }
                }
            }

            return pixels;
        }

        /// <summary>Płyty ze spiekanego regolitu 0,5 m (rzędy przesunięte), osmalenia od silników.</summary>
        private static Color[] RegolithTiles(out float[] height)
        {
            const int tile = Size / 4;
            height = new float[Size * Size];
            var pixels = new Color[Size * Size];
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float u = (float)x / Size, v = (float)y / Size;
                    int row = y / tile;
                    int px = TileableNoise.Mod(x + (row % 2) * tile / 2, Size);
                    int lx = px % tile, ly = y % tile;
                    int edge = Mathf.Min(Mathf.Min(lx, tile - 1 - lx), Mathf.Min(ly, tile - 1 - ly));
                    float tone = TileableNoise.Hash(px / tile, row, 503) * 0.1f;
                    float grain = TileableNoise.Fbm(u * 32f, v * 32f, 32, 2, 509);
                    float scorch = TileableNoise.Fbm(u * 2f, v * 2f, 2, 4, 521);
                    var color = new Color(0.56f - tone, 0.42f - tone * 0.8f, 0.35f - tone * 0.6f) * (0.9f + grain * 0.2f);
                    color = Color.Lerp(color, new Color(0.16f, 0.13f, 0.12f), Mathf.Clamp01(scorch - 0.55f) * 1.4f);
                    float h = 0.7f + grain * 0.1f;
                    if (edge < 3)
                    {
                        color *= 0.55f;
                        h = 0.1f;
                    }

                    height[y * Size + x] = h;
                    pixels[y * Size + x] = new Color(color.r, color.g, color.b, 1f);
                }
            }

            return pixels;
        }
    }
}
