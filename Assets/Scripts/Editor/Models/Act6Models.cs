using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>Modele aktu VI (z kodu, low-poly): dworzec (stacja przeładunkowa), stacja sejsmiczna i reaktor.</summary>
    public static partial class ModuleModels
    {
        /// <summary>Dworzec (5×5): peron z wiatą, suwnica nad torem, kontenery z urobkiem i lampy.</summary>
        public static void RailStation()
        {
            if (BlenderModels.TryModule("RailStation")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int pad = b.Mat(M.PadSurface), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), panels = b.Mat(M.Panels);
            int hazard = b.Mat(M.Hazard), metal = b.Mat(M.Metal), light = b.Mat(M.Light), glass = b.Mat(M.Glass);
            b.Box(dark, new Vector3(0f, 0.1f, 0f), new Vector3(4.8f, 0.2f, 4.8f));
            b.Box(pad, new Vector3(-0.9f, 0.32f, 0f), new Vector3(2.6f, 0.24f, 4.4f));          // peron
            b.Box(hazard, new Vector3(0.43f, 0.45f, 0f), new Vector3(0.08f, 0.02f, 4.4f));      // krawędź peronu
            foreach (float x in new[] { 1.15f, 1.85f }) b.Box(metal, new Vector3(x, 0.24f, 0f), new Vector3(0.1f, 0.08f, 4.6f)); // szyny
            for (int i = -4; i <= 4; i++) b.Box(dark, new Vector3(1.5f, 0.21f, i * 0.5f), new Vector3(1.1f, 0.04f, 0.18f));      // podkłady
            // Wiata nad peronem.
            foreach (float z in new[] { -1.8f, 0f, 1.8f })
                b.Cylinder(steel, new Vector3(-1.8f, 0.44f, z), new Vector3(-1.8f, 1.9f, z), 0.06f, 6);
            b.ChamferBox(panels, new Vector3(-1.0f, 2.0f, 0f), new Vector3(2.4f, 0.12f, 4.4f), 0.05f);
            b.Box(glass, new Vector3(-1.0f, 2.07f, 0f), new Vector3(1.6f, 0.02f, 3.6f));
            // Suwnica nad torem.
            foreach (float z in new[] { -2.1f, 2.1f })
            {
                b.Beam(steel, new Vector3(0.6f, 0.2f, z), new Vector3(0.6f, 2.6f, z), 0.1f);
                b.Beam(steel, new Vector3(2.4f, 0.2f, z), new Vector3(2.4f, 2.6f, z), 0.1f);
                b.Beam(steel, new Vector3(0.6f, 2.6f, z), new Vector3(2.4f, 2.6f, z), 0.1f);
            }

            b.Beam(hazard, new Vector3(1.5f, 2.65f, -2.1f), new Vector3(1.5f, 2.65f, 2.1f), 0.14f);
            b.Box(dark, new Vector3(1.5f, 2.45f, 0.4f), new Vector3(0.4f, 0.25f, 0.4f));
            b.Cylinder(steel, new Vector3(1.5f, 2.3f, 0.4f), new Vector3(1.5f, 1.4f, 0.4f), 0.02f, 4);
            // Kontenery z urobkiem na peronie.
            b.ChamferBox(hazard, new Vector3(-1.4f, 0.75f, 1.2f), new Vector3(0.9f, 0.6f, 1.2f), 0.05f);
            b.ChamferBox(metal, new Vector3(-1.4f, 0.75f, -0.4f), new Vector3(0.9f, 0.6f, 1.2f), 0.05f);
            b.Box(light, new Vector3(-1.8f, 1.85f, -2.0f), new Vector3(0.12f, 0.08f, 0.12f));
            b.Box(light, new Vector3(-1.8f, 1.85f, 2.0f), new Vector3(0.12f, 0.08f, 0.12f));
            Save("RailStation", b);
        }

        /// <summary>Stacja sejsmiczna (3×3): kabina z sejsmografem, maszt z anteną, czujniki wbite w grunt połączone kablami.</summary>
        public static void SeismicStation()
        {
            if (BlenderModels.TryModule("SeismicStation")) return; // model z Blendera – nie nadpisujemy go wersją z kodu

            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), window = b.Mat(M.Window);
            int light = b.Mat(M.Light), hazard = b.Mat(M.Hazard), green = b.Mat(M.StatusGreen), metal = b.Mat(M.Metal);
            b.Box(dark, new Vector3(0f, 0.08f, 0f), new Vector3(2.8f, 0.16f, 2.8f));
            b.ChamferBox(panels, new Vector3(-0.5f, 0.6f, -0.4f), new Vector3(1.3f, 0.9f, 1.2f), 0.12f);
            b.Box(window, new Vector3(-0.5f, 0.75f, 0.21f), new Vector3(0.9f, 0.25f, 0.02f));
            b.Box(green, new Vector3(-0.5f, 1.08f, -0.4f), new Vector3(0.14f, 0.06f, 0.14f));
            b.Cylinder(steel, new Vector3(0.8f, 0.16f, -0.8f), new Vector3(0.8f, 2.6f, -0.8f), 0.04f, 6);
            b.Box(light, new Vector3(0.8f, 2.65f, -0.8f), new Vector3(0.1f, 0.1f, 0.1f));
            b.Push(new Vector3(0.8f, 2.2f, -0.8f), Quaternion.Euler(-30f, 45f, 0f));
            b.Dome(metal, Vector3.zero, 0.35f, 0.13f, 10, 2);
            b.Pop();
            // Czujniki (geofony) w gruncie i kable.
            foreach (Vector3 p in new[] { new Vector3(1.1f, 0f, 1.0f), new Vector3(-1.1f, 0f, 1.1f), new Vector3(0.9f, 0f, 0.2f) })
            {
                b.Cylinder(hazard, p + Vector3.up * 0.16f, p + Vector3.up * 0.38f, 0.09f, 8);
                b.Cylinder(dark, p + Vector3.up * 0.38f, p + Vector3.up * 0.45f, 0.04f, 6);
                b.Beam(dark, p + Vector3.up * 0.18f, new Vector3(-0.5f, 0.18f, 0.2f), 0.02f);
            }

            Save("SeismicStation", b);
        }

        /// <summary>Reaktor (4×4): betonowa obudowa z kopułą, wieża chłodnicza, rury z wodą chłodzącą i lampy ostrzegawcze.</summary>
        public static void Reactor()
        {
            if (BlenderModels.TryModule("Reactor")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int hazard = b.Mat(M.Hazard), light = b.Mat(M.Light), green = b.Mat(M.StatusGreen), water = b.Mat(M.Water);
            b.Box(dark, new Vector3(0f, 0.1f, 0f), new Vector3(3.8f, 0.2f, 3.8f));
            // Obudowa reaktora: walec z kopułą i pasem ostrzegawczym.
            Vector3 core = new Vector3(-0.6f, 0f, 0.5f);
            b.Cylinder(panels, core + Vector3.up * 0.2f, core + Vector3.up * 1.5f, 1.05f, 14);
            b.Tube(hazard, core + Vector3.up * 1.15f, core + Vector3.up * 1.3f, 1.07f, 1.07f, 14, false, false);
            b.Dome(metal, core + Vector3.up * 1.5f, 1.05f, 0.7f, 14, 3);
            b.Box(light, core + new Vector3(0f, 2.25f, 0f), new Vector3(0.12f, 0.1f, 0.12f));
            // Wieża chłodnicza: przewężona w połowie, z parą (jasny pierścień) u góry.
            Vector3 tower = new Vector3(1.05f, 0f, -0.9f);
            b.Tube(steel, tower + Vector3.up * 0.2f, tower + Vector3.up * 1.3f, 0.75f, 0.48f, 12, false, false);
            b.Tube(steel, tower + Vector3.up * 1.3f, tower + Vector3.up * 2.3f, 0.48f, 0.6f, 12, false, false);
            b.Tube(water, tower + Vector3.up * 2.05f, tower + Vector3.up * 2.08f, 0.56f, 0.56f, 12, true, false);
            // Rury chłodzenia między reaktorem a wieżą.
            foreach (float y in new[] { 0.45f, 0.75f })
                b.Cylinder(metal, core + new Vector3(0.9f, y, -0.6f), tower + new Vector3(-0.6f, y, 0.35f), 0.09f, 6);
            // Szafa sterownicza z kontrolką.
            b.ChamferBox(panels, new Vector3(1.2f, 0.55f, 1.2f), new Vector3(0.8f, 0.7f, 0.6f), 0.06f);
            b.Box(green, new Vector3(1.2f, 0.75f, 0.89f), new Vector3(0.16f, 0.08f, 0.02f));
            b.Box(light, new Vector3(-1.75f, 0.45f, -1.75f), new Vector3(0.1f, 0.5f, 0.1f));
            b.Box(light, new Vector3(1.75f, 0.45f, 1.75f), new Vector3(0.1f, 0.5f, 0.1f));
            Save("Reactor", b);
        }
    }
}
