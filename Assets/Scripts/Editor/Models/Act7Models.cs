using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>Modele aktu VII (z kodu, low-poly): rafineria aresytu, huta szkła, kopuła, dom, głęboki odwiert.</summary>
    public static partial class ModuleModels
    {
        public static void Act7All()
        {
            Refinery();
            Glassworks();
            Dome();
            House();
            DeepWell();
        }

        /// <summary>Rafineria (segment 4×4): hala z kolumnami destylacyjnymi i rurami, zielonkawe zbiorniki aresytu.</summary>
        public static void Refinery()
        {
            if (BlenderModels.TryModule("Refinery")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int crystal = b.Mat(M.Load("M_Oxygen") ?? M.Glass), light = b.Mat(M.Light), window = b.Mat(M.Window);
            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.7f, -0.5f), new Vector3(3.3f, 1.1f, 2.2f), 0.15f);
            b.Box(window, new Vector3(0f, 0.85f, 0.61f), new Vector3(2.4f, 0.25f, 0.02f));
            foreach (float x in new[] { -1.0f, 0f, 1.0f })
            {
                b.Cylinder(metal, new Vector3(x, 0.16f, 1.1f), new Vector3(x, 2.4f, 1.1f), 0.28f, 12);
                b.Dome(metal, new Vector3(x, 2.4f, 1.1f), 0.28f, 0.15f, 12, 2);
                b.Tube(crystal, new Vector3(x, 1.0f, 1.1f), new Vector3(x, 1.3f, 1.1f), 0.29f, 0.29f, 12, false, false);
                b.Beam(steel, new Vector3(x, 2.0f, 1.1f), new Vector3(x, 1.2f, 0.1f), 0.06f);
            }

            b.Box(light, new Vector3(1.4f, 1.3f, -1.4f), new Vector3(0.1f, 0.06f, 0.1f));
            Corridor(b, -1.6f);
            Save("Refinery", b);
        }

        /// <summary>Huta szkła (segment 4×4): piec z kominem i żarem, taśma z taflami szkła.</summary>
        public static void Glassworks()
        {
            if (BlenderModels.TryModule("Glassworks")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), glass = b.Mat(M.Glass);
            int light = b.Mat(M.Light), hazard = b.Mat(M.Hazard), metal = b.Mat(M.Metal);
            Plinth(b, 1.8f, 1.8f);
            b.ChamferBox(panels, new Vector3(0f, 0.85f, 0f), new Vector3(3.3f, 1.4f, 3.3f), 0.2f);
            b.ChamferBox(dark, new Vector3(-0.8f, 1.9f, 0.6f), new Vector3(1.2f, 0.7f, 1.2f), 0.1f);   // piec na dachu
            b.Box(light, new Vector3(-0.8f, 1.8f, 1.22f), new Vector3(0.6f, 0.25f, 0.02f));           // żar
            b.Cylinder(metal, new Vector3(-0.8f, 2.25f, 0.6f), new Vector3(-0.8f, 3.3f, 0.6f), 0.18f, 10);
            b.Box(hazard, new Vector3(-0.8f, 3.1f, 0.6f), new Vector3(0.4f, 0.06f, 0.4f));
            for (int i = 0; i < 4; i++)
                b.Box(glass, new Vector3(0.5f + i * 0.3f, 1.75f, -0.6f), new Vector3(0.04f, 0.5f, 0.8f));  // tafle
            b.Box(steel, new Vector3(0.95f, 1.56f, -0.6f), new Vector3(1.3f, 0.06f, 1.0f));
            Corridor(b, -1.65f);
            Save("Glassworks", b);
        }

        /// <summary>Kopuła (12×12): niski pierścień fundamentu, szklana kopuła z żebrami geodezyjnymi, śluza i światła.</summary>
        public static void Dome()
        {
            if (BlenderModels.TryModule("Dome")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), panels = b.Mat(M.Panels), light = b.Mat(M.Light);
            int glass = b.Mat(M.Load("M_GreenhouseGlass") ?? M.Glass), hazard = b.Mat(M.Hazard);
            const float r = 5.8f, h = 4.6f;
            const int sides = 20;
            b.Tube(dark, new Vector3(0f, 0f, 0f), new Vector3(0f, 0.35f, 0f), r + 0.2f, r + 0.1f, sides, false, false);
            b.Tube(panels, new Vector3(0f, 0.35f, 0f), new Vector3(0f, 0.6f, 0f), r + 0.05f, r, sides, false, false);
            b.Dome(glass, new Vector3(0f, 0.6f, 0f), r, h, sides, 8);
            // Żebra: południki i równoleżniki.
            for (int i = 0; i < 10; i++)
            {
                float a = Mathf.PI * 2f * i / 10f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                for (int k = 0; k < 8; k++)
                {
                    float t0 = Mathf.PI / 2f * k / 8f, t1 = Mathf.PI / 2f * (k + 1) / 8f;
                    Vector3 p0 = new Vector3(0f, 0.6f, 0f) + dir * Mathf.Cos(t0) * (r + 0.03f) + Vector3.up * Mathf.Sin(t0) * (h + 0.03f);
                    Vector3 p1 = new Vector3(0f, 0.6f, 0f) + dir * Mathf.Cos(t1) * (r + 0.03f) + Vector3.up * Mathf.Sin(t1) * (h + 0.03f);
                    b.Beam(steel, p0, p1, 0.07f);
                }
            }

            foreach (float t in new[] { 0.3f, 0.6f, 0.85f })
            {
                float a = t * Mathf.PI / 2f;
                float ringR = Mathf.Cos(a) * (r + 0.03f), y = 0.6f + Mathf.Sin(a) * (h + 0.03f);
                b.Tube(steel, new Vector3(0f, y - 0.04f, 0f), new Vector3(0f, y + 0.04f, 0f), ringR, ringR, sides * 2, false, false);
            }

            // Śluza od strony −Z i światła na pierścieniu.
            b.ChamferBox(panels, new Vector3(0f, 0.8f, -r - 0.3f), new Vector3(1.4f, 1.3f, 0.9f), 0.12f);
            b.Box(dark, new Vector3(0f, 0.75f, -r - 0.76f), new Vector3(0.8f, 1.0f, 0.04f));
            b.Box(hazard, new Vector3(0f, 0.12f, -r - 0.85f), new Vector3(1.2f, 0.06f, 0.2f));
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                b.Box(light, new Vector3(Mathf.Cos(a) * (r + 0.12f), 0.5f, Mathf.Sin(a) * (r + 0.12f)), new Vector3(0.12f, 0.08f, 0.12f));
            }

            Save("Dome", b);
        }

        /// <summary>Dom pod kopułą (3×3): parterowy dom z tarasem, oknami, ogródkiem w donicach i lampką.</summary>
        public static void House()
        {
            if (BlenderModels.TryModule("House")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), dark = b.Mat(M.Dark), window = b.Mat(M.Window), light = b.Mat(M.Light);
            int accent = b.Mat(M.Load("M_AccentRelax") ?? M.Metal), soil = b.Mat(M.Ore), leaf = b.Mat(M.Plants);
            b.Box(dark, new Vector3(0f, 0.06f, 0f), new Vector3(2.8f, 0.12f, 2.8f));
            b.ChamferBox(panels, new Vector3(0f, 0.65f, 0.3f), new Vector3(2.2f, 1.05f, 1.8f), 0.18f);
            b.ChamferBox(accent, new Vector3(0f, 1.25f, 0.3f), new Vector3(2.4f, 0.16f, 2.0f), 0.06f); // dach
            b.Box(window, new Vector3(-0.5f, 0.75f, -0.61f), new Vector3(0.7f, 0.4f, 0.02f));
            b.Box(window, new Vector3(1.11f, 0.75f, 0.3f), new Vector3(0.02f, 0.4f, 0.9f));
            b.Box(dark, new Vector3(0.5f, 0.55f, -0.61f), new Vector3(0.45f, 0.8f, 0.03f));                // drzwi
            b.Box(light, new Vector3(0.5f, 1.05f, -0.64f), new Vector3(0.1f, 0.05f, 0.04f));
            foreach (float x in new[] { -1.0f, -0.3f })
            {
                b.Box(soil, new Vector3(x, 0.22f, -1.1f), new Vector3(0.55f, 0.2f, 0.4f));
                b.Dome(leaf, new Vector3(x, 0.32f, -1.1f), 0.24f, 0.25f, 6, 2);
            }

            Save("House", b);
        }

        /// <summary>Głęboki odwiert (3×3): smukła wieża wiertnicza z rurą, pompa i zbiornik wody.</summary>
        public static void DeepWell()
        {
            if (BlenderModels.TryModule("DeepWell")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal), water = b.Mat(M.Water), light = b.Mat(M.Light);
            b.Box(dark, new Vector3(0f, 0.08f, 0f), new Vector3(2.8f, 0.16f, 2.8f));
            Vector3[] feet = { new Vector3(-0.5f, 0.16f, -0.5f), new Vector3(0.5f, 0.16f, -0.5f), new Vector3(0.5f, 0.16f, 0.5f), new Vector3(-0.5f, 0.16f, 0.5f) };
            var top = new Vector3(0f, 3.2f, 0f);
            foreach (Vector3 f in feet) b.Beam(steel, f, Vector3.Lerp(f, top, 0.9f), 0.06f);
            b.Cylinder(metal, new Vector3(0f, 0.16f, 0f), new Vector3(0f, 2.9f, 0f), 0.09f, 8);
            b.Box(light, new Vector3(0f, 3.0f, 0f), new Vector3(0.1f, 0.1f, 0.1f));
            b.Cylinder(metal, new Vector3(0.9f, 0.16f, 0.8f), new Vector3(0.9f, 1.1f, 0.8f), 0.4f, 12);
            b.Tube(water, new Vector3(0.9f, 0.6f, 0.8f), new Vector3(0.9f, 0.9f, 0.8f), 0.41f, 0.41f, 12, false, false);
            b.ChamferBox(dark, new Vector3(-0.9f, 0.4f, 0.8f), new Vector3(0.6f, 0.5f, 0.5f), 0.05f);
            Save("DeepWell", b);
        }
    }
}
