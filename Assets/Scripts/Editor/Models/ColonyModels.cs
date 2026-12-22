using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele budynków aktu III (z kodu, low-poly): centrum kolonii i kosmoport.
    /// Wywoływane ze skryptów danych (ColonyCenterSetup, SpaceportSetup). Pivot = środek podstawy, −Z = strona bazy.
    /// </summary>
    public static partial class ModuleModels
    {
        /// <summary>
        /// Centrum kolonii (9×9 pól): okrągła hala dowodzenia z kopułą, pas okien, cztery przybudówki,
        /// wieża łączności z anteną i porty dokujące przy złączach (po 2 na bok; od strony bazy – korytarz).
        /// </summary>
        public static void ColonyCenter()
        {
            if (BlenderModels.TryModule("ColonyCenter")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int panels = b.Mat(M.Panels), steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), metal = b.Mat(M.Metal);
            int window = b.Mat(M.Window), glass = b.Mat(M.Glass), light = b.Mat(M.Light), green = b.Mat(M.StatusGreen);
            int hazard = b.Mat(M.Hazard), insulation = b.Mat(M.Insulation);
            const float hall = 3.1f, wallTop = 1.9f, floorY = 0.16f;

            Plinth(b, 4.3f, 4.3f);

            // Hala: ściany, pas okien, gzyms i kopuła ze świetlikiem.
            b.Tube(panels, new Vector3(0f, floorY, 0f), new Vector3(0f, wallTop, 0f), hall, hall, 16, false, false);
            b.Tube(window, new Vector3(0f, 1.05f, 0f), new Vector3(0f, 1.4f, 0f), hall + 0.02f, hall + 0.02f, 16, false, false);
            b.Tube(dark, new Vector3(0f, wallTop - 0.05f, 0f), new Vector3(0f, wallTop + 0.12f, 0f), hall + 0.12f, hall + 0.12f, 16, false, true);
            b.Dome(insulation, new Vector3(0f, wallTop + 0.12f, 0f), hall - 0.1f, 1.3f, 16, 5);
            b.Dome(glass, new Vector3(0f, wallTop + 1.12f, 0f), 0.9f, 0.45f, 12, 3);
            b.Tube(steel, new Vector3(0f, wallTop + 1.05f, 0f), new Vector3(0f, wallTop + 1.15f, 0f), 0.95f, 0.95f, 12, false, false);

            // Żebra na ścianie hali.
            for (int i = 0; i < 12; i++)
            {
                float a = Mathf.PI * 2f * i / 12f;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                b.Box(steel, dir * (hall + 0.04f) + Vector3.up * 1.0f, new Vector3(0.1f, 1.7f, 0.1f));
            }

            // Cztery przybudówki na przekątnych (magazyn, łączność, kwatery dowództwa, technika).
            foreach (var corner in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
            {
                var c = new Vector3(corner.x * 2.85f, 0f, corner.y * 2.85f);
                b.ChamferBox(panels, c + Vector3.up * 0.85f, new Vector3(1.9f, 1.4f, 1.9f), 0.18f);
                b.Box(dark, c + Vector3.up * 1.6f, new Vector3(1.7f, 0.1f, 1.7f));
                b.Box(window, c + new Vector3(corner.x * 0.96f, 1.05f, 0f), new Vector3(0.04f, 0.3f, 1.1f));
                b.Box(window, c + new Vector3(0f, 1.05f, corner.y * 0.96f), new Vector3(1.1f, 0.3f, 0.04f));
                b.Box(light, c + new Vector3(corner.x * 0.7f, 1.68f, corner.y * 0.7f), new Vector3(0.12f, 0.06f, 0.12f));
            }

            // Wieża łączności na przybudówce (+X, +Z): maszt, kratownica, czasza anteny i lampa.
            var towerBase = new Vector3(2.85f, 1.65f, 2.85f);
            b.Cylinder(steel, towerBase, towerBase + Vector3.up * 3.2f, 0.09f, 8);
            for (int k = 0; k < 6; k++)
            {
                float y0 = 0.5f * k, y1 = 0.5f * (k + 1);
                b.Beam(steel, towerBase + new Vector3(-0.3f, y0, 0f), towerBase + new Vector3(0.3f, y1, 0f), 0.03f);
                b.Beam(steel, towerBase + new Vector3(0f, y0, -0.3f), towerBase + new Vector3(0f, y1, 0.3f), 0.03f);
            }

            b.Push(towerBase + Vector3.up * 2.2f, Quaternion.Euler(-35f, 225f, 0f));
            b.Dome(metal, Vector3.zero, 0.75f, 0.28f, 14, 3);
            b.Cylinder(dark, Vector3.zero, Vector3.up * 0.55f, 0.03f, 6);
            b.Pop();
            b.Box(light, towerBase + Vector3.up * 3.25f, new Vector3(0.12f, 0.12f, 0.12f));

            // Porty dokujące przy złączach (po 2 na bok: ±2 pola), bez strony bazy (−Z).
            const float edge = 4.45f, portOffset = 2f;
            foreach (var side in new[] { Vector3.forward, Vector3.right, Vector3.left })
            {
                Vector3 across = new Vector3(side.z, 0f, -side.x);
                foreach (float o in new[] { -portOffset, portOffset })
                {
                    Vector3 start = across * o + side * 2.4f, end = across * o + side * edge;
                    Vector3 mid = (start + end) * 0.5f + Vector3.up * 0.62f;
                    float length = Vector3.Distance(start, end);
                    Vector3 size = side.x != 0f ? new Vector3(length, 0.8f, 0.85f) : new Vector3(0.85f, 0.8f, length);
                    b.ChamferBox(panels, mid, size, 0.12f);
                    Vector3 hatch = across * o + side * (edge + 0.02f) + Vector3.up * 0.62f;
                    b.Box(dark, hatch, side.x != 0f ? new Vector3(0.05f, 0.62f, 0.6f) : new Vector3(0.6f, 0.62f, 0.05f));
                    b.Box(hazard, hatch + Vector3.down * 0.42f, side.x != 0f ? new Vector3(0.08f, 0.06f, 0.75f) : new Vector3(0.75f, 0.06f, 0.08f));
                    b.Box(green, hatch + Vector3.up * 0.42f, new Vector3(0.1f, 0.06f, 0.1f));
                }
            }

            // Od strony bazy (−Z): szeroki korytarz do segmentu-gospodarza.
            b.Tube(panels, new Vector3(0f, 0.62f, -hall + 0.2f), new Vector3(0f, 0.62f, -5.3f), 0.5f, 0.5f, 8, false, true, 22.5f);
            foreach (float z in new[] { -hall - 0.1f, -4.5f, -5.15f })
                b.Tube(dark, new Vector3(0f, 0.62f, z + 0.05f), new Vector3(0f, 0.62f, z - 0.05f), 0.58f, 0.58f, 8, true, true, 22.5f);
            b.Box(light, new Vector3(0f, 1.2f, -hall - 0.15f), new Vector3(0.16f, 0.06f, 0.08f));

            // Nazwa na wejściu: tablica z lampkami nad korytarzem.
            b.Box(dark, new Vector3(0f, 1.55f, -hall - 0.05f), new Vector3(1.6f, 0.3f, 0.06f));
            b.Box(green, new Vector3(-0.65f, 1.55f, -hall - 0.1f), new Vector3(0.08f, 0.08f, 0.04f));
            b.Box(green, new Vector3(0.65f, 1.55f, -hall - 0.1f), new Vector3(0.08f, 0.08f, 0.04f));

            Save("ColonyCenter", b);
        }

        /// <summary>
        /// Kosmoport (12×12 pól): duża ośmiokątna płyta z podwójnym okręgiem i znakiem „K”, ściany odbojowe,
        /// wieża kontroli lotów z oszkloną kabiną, dwa zbiorniki paliwa z rurociągiem i światła brzegowe.
        /// </summary>
        public static void Spaceport()
        {
            if (BlenderModels.TryModule("Spaceport")) return; // model z Blendera – nie nadpisujemy go wersją z kodu
            var b = new ModelBuilder();
            int pad = b.Mat(M.PadSurface), hazard = b.Mat(M.Hazard), marking = b.Mat(M.PadMarking);
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel), light = b.Mat(M.Light), panels = b.Mat(M.Panels);
            int window = b.Mat(M.Window), metal = b.Mat(M.Metal), green = b.Mat(M.StatusGreen);
            const float radius = 5.0f, height = 0.24f, y = height + 0.005f;

            // Płyta: ośmiokąt ze spiekanego regolitu, boki w pasy ostrzegawcze.
            var outline = new Vector2[8];
            var topPoints = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 8f;
                outline[i] = new Vector2(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                topPoints[i] = new Vector3(outline[i].x, height, outline[i].y);
            }

            b.Extrude(hazard, Vector3.zero, outline, height, false);
            b.Polygon(pad, Vector3.up, topPoints);

            // Dwa okręgi i litera K.
            foreach ((float inner, float outer) in new[] { (2.9f, 3.15f), (3.7f, 3.85f) })
            {
                const int segments = 32;
                for (int i = 0; i < segments; i++)
                {
                    float a0 = Mathf.PI * 2f * i / segments, a1 = Mathf.PI * 2f * (i + 1) / segments;
                    b.Quad(marking, Vector3.up,
                        new Vector3(Mathf.Cos(a0) * inner, y, Mathf.Sin(a0) * inner), new Vector3(Mathf.Cos(a0) * outer, y, Mathf.Sin(a0) * outer),
                        new Vector3(Mathf.Cos(a1) * outer, y, Mathf.Sin(a1) * outer), new Vector3(Mathf.Cos(a1) * inner, y, Mathf.Sin(a1) * inner));
                }
            }

            b.Box(marking, new Vector3(-0.6f, y, 0f), new Vector3(0.34f, 0.004f, 2.2f));
            b.Push(new Vector3(0.15f, y, 0.5f), 35f);
            b.Box(marking, Vector3.zero, new Vector3(0.34f, 0.004f, 1.35f));
            b.Pop();
            b.Push(new Vector3(0.15f, y, -0.5f), -35f);
            b.Box(marking, Vector3.zero, new Vector3(0.34f, 0.004f, 1.35f));
            b.Pop();

            // Światła brzegowe.
            for (int i = 0; i < 24; i++)
            {
                float a = Mathf.PI * 2f * (i + 0.5f) / 24f;
                var p = new Vector3(Mathf.Cos(a) * (radius - 0.3f), height, Mathf.Sin(a) * (radius - 0.3f));
                b.Cylinder(dark, p, p + Vector3.up * 0.05f, 0.08f, 8);
                b.Dome(light, p + Vector3.up * 0.05f, 0.06f, 0.05f, 6, 1);
            }

            // Ściany odbojowe (od strony bazy i wieży) – chronią przed podmuchem silników.
            foreach (float angle in new[] { 200f, 250f })
            {
                b.Push(Vector3.zero, angle);
                b.ChamferBox(steel, new Vector3(0f, 0.75f, 5.55f), new Vector3(2.6f, 1.1f, 0.18f), 0.05f);
                b.Box(hazard, new Vector3(0f, 1.32f, 5.55f), new Vector3(2.6f, 0.06f, 0.2f));
                b.Pop();
            }

            // Wieża kontroli lotów w narożniku (+X, +Z).
            var tower = new Vector3(5.2f, 0f, 5.2f);
            b.ChamferBox(panels, tower + Vector3.up * 0.9f, new Vector3(0.9f, 1.8f, 0.9f), 0.1f);
            b.Box(dark, tower + Vector3.up * 1.85f, new Vector3(1.3f, 0.1f, 1.3f));
            b.Tube(window, tower + Vector3.up * 1.9f, tower + Vector3.up * 2.45f, 0.62f, 0.72f, 8, false, false, 22.5f);
            b.Tube(dark, tower + Vector3.up * 2.45f, tower + Vector3.up * 2.55f, 0.75f, 0.75f, 8, true, true, 22.5f);
            b.Cylinder(steel, tower + Vector3.up * 2.55f, tower + Vector3.up * 3.4f, 0.03f, 6);
            b.Box(light, tower + Vector3.up * 3.45f, new Vector3(0.1f, 0.1f, 0.1f));
            b.Push(tower + Vector3.up * 2.8f, Quaternion.Euler(-30f, 225f, 0f));
            b.Dome(metal, Vector3.zero, 0.35f, 0.14f, 10, 2);
            b.Pop();

            // Zbiorniki paliwa (−X, +Z) z rurociągiem do płyty.
            foreach (float x in new[] { -5.25f, -4.35f })
            {
                var c = new Vector3(x, 0f, 5.1f);
                b.Cylinder(dark, c, c + Vector3.up * 0.15f, 0.45f, 12);
                b.Cylinder(metal, c + Vector3.up * 0.15f, c + Vector3.up * 1.35f, 0.38f, 12);
                b.Dome(metal, c + Vector3.up * 1.35f, 0.38f, 0.2f, 12, 2);
                b.Box(hazard, c + Vector3.up * 0.75f, new Vector3(0.8f, 0.08f, 0.8f));
            }

            b.Cylinder(steel, new Vector3(-4.8f, 0.35f, 4.6f), new Vector3(-3.4f, 0.35f, 3.2f), 0.06f, 6);
            b.Box(dark, new Vector3(-3.3f, 0.3f, 3.1f), new Vector3(0.3f, 0.2f, 0.3f));
            b.Box(green, new Vector3(-3.3f, 0.43f, 3.1f), new Vector3(0.1f, 0.05f, 0.1f));

            Save("Spaceport", b);
        }
    }
}
