using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Detale budynków wielokrotnego użytku (krok 3 poprawy grafiki): okna we wnękach, żebra konstrukcji,
    /// listwy, rury z kolankami i uchwytami, kratki wentylacyjne, skrzynki elektryczne z kablem do gruntu,
    /// wymienniki ciepła z wentylatorami, anteny, drabinki, barierki, lampy ścienne.
    ///
    /// Zasada: bryła budynku daje sylwetkę, a detale – skalę i „prawdziwość” (cień pod parapetem, rura na ścianie,
    /// żebro co metr). Drobne elementy mają ostre krawędzie (bez fazki) – mniej wierzchołków, ważne na telefonie
    /// i w przeglądarce (sypialnia ma do 10 pięter).
    ///
    /// Układ jak w ModelBuilder: metry, Y w górę. Ściany podaje się punktem i kierunkiem „na zewnątrz” (poziomym).
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    internal static class ModelDetails
    {
        /// <summary>Rysuje coś bez fazek (drobne detale – 20 zamiast ~100 wierzchołków na skrzynkę).</summary>
        public static void Sharp(ModelBuilder b, System.Action draw)
        {
            float bevel = b.Bevel;
            b.Bevel = 0f;
            draw();
            b.Bevel = bevel;
        }

        /// <summary>
        /// Wykładzina wnętrz (jasne panele, dwustronna): ściany od środka budynków z przezroczystymi szybami –
        /// przez szybę widać wnętrze, a nie teren „na wylot” (ściany z ModelBuildera są jednostronne).
        /// </summary>
        public static Material InteriorLining()
        {
            const string path = "Assets/Materials/Modules/M_InteriorLining.mat";
            var material = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                UnityEditor.AssetDatabase.CreateAsset(material, path);
            }

            Material panels = M.Panels;
            if (panels != null && panels.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", panels.GetTexture("_BaseMap"));
            material.SetColor("_BaseColor", new Color(0.86f, 0.84f, 0.8f));
            material.SetFloat("_Smoothness", 0.35f);
            material.SetFloat("_Cull", 0f);
            material.doubleSidedGI = true;
            UnityEditor.EditorUtility.SetDirty(material);
            return material;
        }

        private static Quaternion Facing(Vector3 outward) =>
            Quaternion.LookRotation(new Vector3(outward.x, 0f, outward.z).normalized, Vector3.up);

        // ---------- Okna ----------

        /// <summary>
        /// Okno we wnęce: wystająca rama (głębokość 10 cm), parapet, daszek nad oknem, szyba cofnięta do ściany
        /// i szprosy w dużych oknach. Pozycja = środek okna na powierzchni ściany, yaw jak w Window (0 = +Z).
        /// </summary>
        public static void RecessedWindow(ModelBuilder b, Vector3 position, float yaw, float width, float height, bool hood = true)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), glass = b.Mat(M.Window);
            const float frame = 0.055f, depth = 0.09f;
            float hw = width / 2f, hh = height / 2f;
            b.Push(position, yaw);
            Sharp(b, () =>
            {
                // Rama – cztery listwy dookoła szyby.
                b.Box(steel, new Vector3(0f, hh + frame / 2f, depth / 2f), new Vector3(width + frame * 2f, frame, depth));
                b.Box(steel, new Vector3(0f, -hh - frame / 2f, depth / 2f), new Vector3(width + frame * 2f, frame, depth));
                b.Box(steel, new Vector3(-hw - frame / 2f, 0f, depth / 2f), new Vector3(frame, height, depth));
                b.Box(steel, new Vector3(hw + frame / 2f, 0f, depth / 2f), new Vector3(frame, height, depth));
                // Parapet (rzuca cień na ścianę) i daszek.
                b.Box(steel, new Vector3(0f, -hh - frame - 0.012f, depth + 0.02f), new Vector3(width + frame * 2f + 0.06f, 0.024f, 0.1f));
                if (hood) b.Box(dark, new Vector3(0f, hh + frame + 0.015f, depth + 0.02f), new Vector3(width + frame * 2f + 0.04f, 0.02f, 0.12f));
                // Szyba cofnięta w głąb ramy.
                b.Box(glass, new Vector3(0f, 0f, 0.012f), new Vector3(width, height, 0.02f));
                // Szprosy w większych oknach.
                if (width > 0.5f) b.Box(steel, new Vector3(0f, 0f, 0.03f), new Vector3(0.022f, height, 0.02f));
                if (height > 0.5f) b.Box(steel, new Vector3(0f, 0f, 0.03f), new Vector3(width, 0.022f, 0.02f));
            });
            b.Pop();
        }

        // ---------- Ściany ----------

        /// <summary>
        /// Pionowe żebra konstrukcji na ścianie od punktu a do b (u podstawy), co ok. spacing metrów (także na końcach),
        /// wysokie na height. outward = kierunek na zewnątrz ściany.
        /// </summary>
        public static void WallRibs(ModelBuilder b, int sub, Vector3 a, Vector3 end, Vector3 outward, float height,
            float spacing = 0.95f, float width = 0.07f, float depth = 0.035f, bool ends = true)
        {
            float length = Vector3.Distance(a, end);
            int count = Mathf.Max(1, Mathf.RoundToInt(length / spacing));
            Quaternion facing = Facing(outward);
            for (int i = ends ? 0 : 1; i <= (ends ? count : count - 1); i++)
            {
                Vector3 p = Vector3.Lerp(a, end, (float)i / count);
                b.Push(p, facing);
                Sharp(b, () => b.Box(sub, new Vector3(0f, height / 2f, depth / 2f), new Vector3(width, height, depth)));
                b.Pop();
            }
        }

        /// <summary>Pozioma listwa na ścianie od a do b na wysokości (względem a) y.</summary>
        public static void WallRail(ModelBuilder b, int sub, Vector3 a, Vector3 end, Vector3 outward, float y,
            float height = 0.06f, float depth = 0.05f)
        {
            float length = Vector3.Distance(a, end);
            b.Push((a + end) / 2f, Facing(outward));
            Sharp(b, () => b.Box(sub, new Vector3(0f, y, depth / 2f), new Vector3(length, height, depth)));
            b.Pop();
        }

        // ---------- Rury ----------

        /// <summary>
        /// Rura po łamanej: odcinki, złączki na kolankach i kołnierze na końcach. Gdy podano wall (kierunek do ściany),
        /// co ok. 0,6 m są uchwyty (obejma + wspornik do ściany o długości standoff).
        /// </summary>
        public static void Pipe(ModelBuilder b, int sub, Vector3[] points, float radius, int bracketSub = -1,
            Vector3 wall = default, float standoff = 0.08f)
        {
            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector3 p0 = points[i], p1 = points[i + 1];
                b.Cylinder(sub, p0, p1, radius, 8, false);
                Vector3 dir = (p1 - p0).normalized;
                // Złączka (kolanko) – nieco grubszy krótki odcinek przy każdym punkcie.
                b.Cylinder(sub, p0 - dir * 0.001f, p0 + dir * radius * 1.6f, radius * 1.3f, 8);
                b.Cylinder(sub, p1 - dir * radius * 1.6f, p1 + dir * 0.001f, radius * 1.3f, 8);

                if (bracketSub < 0 || wall == Vector3.zero) continue;
                float length = Vector3.Distance(p0, p1);
                int brackets = Mathf.FloorToInt(length / 0.6f);
                for (int k = 1; k <= brackets; k++)
                {
                    Vector3 p = Vector3.Lerp(p0, p1, k / (brackets + 1f));
                    b.Cylinder(bracketSub, p - dir * 0.02f, p + dir * 0.02f, radius * 1.35f, 8);
                    int bs = bracketSub;
                    Sharp(b, () => b.Beam(bs, p, p + wall.normalized * (standoff + radius), radius * 0.8f));
                }
            }
        }

        // ---------- Urządzenia na ścianie ----------

        /// <summary>Kratka wentylacyjna: ciemna rama i pochylone żaluzje. Pozycja na ścianie, yaw jak w oknie.</summary>
        public static void Vent(ModelBuilder b, Vector3 position, float yaw, float width, float height)
        {
            int dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            b.Push(position, yaw);
            Sharp(b, () =>
            {
                b.Box(dark, new Vector3(0f, 0f, 0.02f), new Vector3(width + 0.06f, height + 0.06f, 0.04f));
                int slats = Mathf.Max(2, Mathf.RoundToInt(height / 0.07f));
                for (int i = 0; i < slats; i++)
                {
                    float y = -height / 2f + (i + 0.5f) * height / slats;
                    b.Push(new Vector3(0f, y, 0.05f), Quaternion.Euler(-35f, 0f, 0f));
                    b.Box(steel, Vector3.zero, new Vector3(width, 0.012f, height / slats * 1.1f));
                    b.Pop();
                }
            });
            b.Pop();
        }

        /// <summary>
        /// Skrzynka elektryczna na ścianie: obudowa, szczelina drzwiczek, zielona kontrolka i kabel w peszlu do gruntu.
        /// position = środek skrzynki na ścianie, groundY = wysokość gruntu/cokołu pod nią.
        /// </summary>
        public static void ElectricalBox(ModelBuilder b, Vector3 position, float yaw, float width, float height, float groundY)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), status = b.Mat(M.StatusGreen);
            b.Push(position, yaw);
            const float depth = 0.12f;
            b.Box(steel, new Vector3(0f, 0f, depth / 2f), new Vector3(width, height, depth));
            Sharp(b, () =>
            {
                b.Box(dark, new Vector3(0f, 0f, depth + 0.002f), new Vector3(0.012f, height * 0.85f, 0.006f));     // szczelina drzwiczek
                b.Box(dark, new Vector3(width * 0.3f, -height * 0.05f, depth + 0.01f), new Vector3(0.03f, 0.06f, 0.02f)); // zamek
                b.Box(status, new Vector3(-width * 0.3f, height * 0.35f, depth + 0.008f), new Vector3(0.035f, 0.035f, 0.016f));
            });
            float bottom = -height / 2f, ground = groundY - position.y;
            b.Cylinder(dark, new Vector3(width * 0.25f, bottom, depth * 0.5f), new Vector3(width * 0.25f, ground, depth * 0.5f), 0.022f, 6);
            b.Cylinder(dark, new Vector3(-width * 0.2f, bottom, depth * 0.5f), new Vector3(-width * 0.2f, ground, depth * 0.5f), 0.016f, 6);
            b.Pop();
        }

        /// <summary>Lampa ścienna nad drzwiami: wspornik i świecąca oprawa (nocą jaśnieje razem z innymi lampami).</summary>
        public static void WallLamp(ModelBuilder b, Vector3 position, float yaw)
        {
            int dark = b.Mat(M.Dark), light = b.Mat(M.Light);
            b.Push(position, yaw);
            Sharp(b, () =>
            {
                b.Box(dark, new Vector3(0f, 0f, 0.05f), new Vector3(0.05f, 0.05f, 0.1f));
                b.Box(dark, new Vector3(0f, 0.01f, 0.12f), new Vector3(0.2f, 0.04f, 0.1f));
                b.Box(light, new Vector3(0f, -0.02f, 0.12f), new Vector3(0.17f, 0.02f, 0.08f));
            });
            b.Pop();
        }

        // ---------- Dach i otoczenie ----------

        /// <summary>
        /// Wymiennik ciepła / klimatyzator: obudowa, dwa wentylatory od góry (ciemna tarcza, piasta, krzyż osłony),
        /// żebra radiatora po bokach i nóżki. baseCenter = środek podstawy, yaw = obrót.
        /// </summary>
        public static void HeatExchanger(ModelBuilder b, Vector3 baseCenter, float yaw, float length = 0.9f, float width = 0.5f, float height = 0.32f)
        {
            int metal = b.Mat(M.Metal), dark = b.Mat(M.Dark), steel = b.Mat(M.Steel);
            b.Push(baseCenter, yaw);
            const float legs = 0.06f;
            b.Box(metal, new Vector3(0f, legs + height / 2f, 0f), new Vector3(length, height, width));
            float top = legs + height;
            float fanR = Mathf.Min(width * 0.38f, length * 0.2f);
            foreach (float x in new[] { -length * 0.24f, length * 0.24f })
            {
                b.Cylinder(dark, new Vector3(x, top - 0.01f, 0f), new Vector3(x, top + 0.02f, 0f), fanR, 12);
                b.Cylinder(steel, new Vector3(x, top + 0.02f, 0f), new Vector3(x, top + 0.035f, 0f), fanR * 0.22f, 8);
                Sharp(b, () =>
                {
                    b.Box(steel, new Vector3(x, top + 0.03f, 0f), new Vector3(fanR * 2f, 0.012f, 0.015f));
                    b.Box(steel, new Vector3(x, top + 0.03f, 0f), new Vector3(0.015f, 0.012f, fanR * 2f));
                });
            }

            Sharp(b, () =>
            {
                int fins = Mathf.RoundToInt(length / 0.06f);
                for (int i = 0; i < fins; i++)
                {
                    float x = -length / 2f + (i + 0.5f) * length / fins;
                    b.Box(steel, new Vector3(x, legs + height * 0.45f, width / 2f + 0.01f), new Vector3(0.01f, height * 0.7f, 0.02f));
                    b.Box(steel, new Vector3(x, legs + height * 0.45f, -width / 2f - 0.01f), new Vector3(0.01f, height * 0.7f, 0.02f));
                }

                foreach (float x in new[] { -length / 2f + 0.05f, length / 2f - 0.05f })
                    foreach (float z in new[] { -width / 2f + 0.05f, width / 2f - 0.05f })
                        b.Box(dark, new Vector3(x, legs / 2f, z), new Vector3(0.05f, legs, 0.05f));
            });
            b.Pop();
        }

        /// <summary>Antena: maszt z poprzeczkami, mały talerz pochylony w stronę nieba i świecąca końcówka.</summary>
        public static void Antenna(ModelBuilder b, Vector3 basePoint, float height, float yaw = 0f, bool dish = true)
        {
            int steel = b.Mat(M.Steel), dark = b.Mat(M.Dark), light = b.Mat(M.Light);
            b.Push(basePoint, yaw);
            b.Cylinder(dark, Vector3.zero, new Vector3(0f, 0.06f, 0f), 0.06f, 8);
            b.Cylinder(steel, Vector3.zero, new Vector3(0f, height, 0f), 0.018f, 6);
            Sharp(b, () =>
            {
                b.Box(steel, new Vector3(0f, height * 0.7f, 0f), new Vector3(0.22f, 0.012f, 0.012f));
                b.Box(steel, new Vector3(0f, height * 0.85f, 0f), new Vector3(0.012f, 0.012f, 0.16f));
                b.Box(light, new Vector3(0f, height + 0.015f, 0f), new Vector3(0.03f, 0.03f, 0.03f));
            });
            if (dish)
            {
                // Talerz: płytki stożek (szeroki brzeg z przodu, wąski tył) na wysięgniku, pochylony do nieba,
                // z ramieniem i głowicą odbiorczą przed talerzem.
                Vector3 mount = new Vector3(0f, height * 0.45f, 0f);
                b.Beam(dark, mount, mount + new Vector3(0f, 0f, 0.1f), 0.025f);
                Vector3 center = mount + new Vector3(0f, 0.04f, 0.14f);
                Vector3 normal = new Vector3(0f, 0.7f, 0.71f).normalized; // w stronę nieba i do przodu
                b.Tube(steel, center + normal * 0.03f, center - normal * 0.04f, 0.17f, 0.05f, 16);
                Vector3 feed = center + normal * 0.2f;
                b.Cylinder(dark, center + normal * 0.03f, feed, 0.008f, 6, false);
                b.Cylinder(dark, feed, feed + normal * 0.04f, 0.022f, 8);
            }

            b.Pop();
        }

        /// <summary>Drabinka po ścianie: dwie poręcze i szczeble co 25 cm. bottom/top = środek u dołu i u góry.</summary>
        public static void Ladder(ModelBuilder b, Vector3 bottom, Vector3 top, Vector3 outward, float width = 0.34f)
        {
            int steel = b.Mat(M.Steel);
            Vector3 side = Vector3.Cross(Vector3.up, outward.normalized) * (width / 2f);
            Vector3 off = outward.normalized * 0.08f;
            b.Cylinder(steel, bottom + side + off, top + side + off + Vector3.up * 0.3f, 0.016f, 6);
            b.Cylinder(steel, bottom - side + off, top - side + off + Vector3.up * 0.3f, 0.016f, 6);
            float h = top.y - bottom.y;
            int rungs = Mathf.FloorToInt(h / 0.25f);
            for (int i = 1; i <= rungs; i++)
            {
                Vector3 p = Vector3.Lerp(bottom, top, i / (rungs + 1f)) + off;
                b.Cylinder(steel, p - side, p + side, 0.012f, 6, false);
            }
        }

        /// <summary>Barierka po łamanej (np. krawędź dachu): słupki co ok. 0,6 m, poręcz i listwa w połowie.</summary>
        public static void Railing(ModelBuilder b, Vector3[] points, float height = 0.42f, bool closed = false)
        {
            int steel = b.Mat(M.Steel);
            int n = points.Length;
            int segments = closed ? n : n - 1;
            for (int i = 0; i < segments; i++)
            {
                Vector3 p0 = points[i], p1 = points[(i + 1) % n];
                float length = Vector3.Distance(p0, p1);
                int posts = Mathf.Max(1, Mathf.RoundToInt(length / 0.6f));
                for (int k = 0; k < posts; k++)
                {
                    Vector3 p = Vector3.Lerp(p0, p1, (float)k / posts);
                    b.Cylinder(steel, p, p + Vector3.up * height, 0.014f, 6, false);
                }

                b.Cylinder(steel, p0 + Vector3.up * height, p1 + Vector3.up * height, 0.016f, 6);
                b.Cylinder(steel, p0 + Vector3.up * height * 0.5f, p1 + Vector3.up * height * 0.5f, 0.01f, 6, false);
            }

            if (!closed) b.Cylinder(steel, points[n - 1], points[n - 1] + Vector3.up * height, 0.014f, 6, false);
        }

        /// <summary>Skrzynia transportowa z ryflowaniem i okuciami narożników (tło przy budynkach).</summary>
        public static void Crate(ModelBuilder b, Vector3 baseCenter, float yaw, Vector3 size, int bodySub)
        {
            int dark = b.Mat(M.Dark);
            b.Push(baseCenter, yaw);
            b.Box(bodySub, new Vector3(0f, size.y / 2f, 0f), size);
            Sharp(b, () =>
            {
                // Obręcze i narożniki.
                b.Box(dark, new Vector3(0f, size.y * 0.25f, 0f), new Vector3(size.x + 0.02f, 0.03f, size.z + 0.02f));
                b.Box(dark, new Vector3(0f, size.y * 0.75f, 0f), new Vector3(size.x + 0.02f, 0.03f, size.z + 0.02f));
                foreach (float x in new[] { -size.x / 2f, size.x / 2f })
                    foreach (float z in new[] { -size.z / 2f, size.z / 2f })
                        b.Box(dark, new Vector3(x, size.y / 2f, z), new Vector3(0.04f, size.y + 0.01f, 0.04f));
            });
            b.Pop();
        }
    }
}
