using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Model rakiety kolonistów generowany z kodu (zamiast walców z prymitywów):
    ///  - gładki kadłub ze stali nierdzewnej z pierścieniami spawów i ciemniejszym, osmalonym dołem,
    ///  - ostrołukowy nos (krzywa „tangent ogive”), ciemny czubek,
    ///  - dwie duże płetwy z tyłu i dwie mniejsze z przodu, cztery nogi lądownicze ze stopami,
    ///  - trzy dysze silników pod spodem, bloki silniczków manewrowych,
    ///  - okna kabiny w ramkach, właz z lampką i drabina do gruntu,
    ///  - płyta lądowiska z regolitowych płyt.
    /// Wymiary jak w starym modelu (promień 1,6 m, wysokość ok. 13,8 m) – dodatki poziomów i rozgrywka bez zmian.
    /// Menu: Mars Colony → Modele → Rakieta (uruchamia się też w „Wszystkie moduły”).
    /// </summary>
    public static class RocketModel
    {
        private const string PrefabPath = "Assets/Prefabs/Rocket.prefab";
        private const string MeshPath = "Assets/Models/RocketModel.asset";

        private const float R = 1.6f;          // promień kadłuba
        private const float Bottom = 0.35f;    // spód kadłuba (rakieta stoi na nogach)
        private const float SkirtTop = 1.0f;   // koniec osmalonej części silnikowej
        private const float NoseStart = 10f;   // początek nosa
        private const float Top = 13.83f;      // czubek

        [MenuItem("Mars Colony/Modele/Rakieta")]
        public static void Run()
        {
            // Rakieta ma model z Blendera – nie nadpisujemy go wersją z kodu.
            if (BlenderModels.HasRocket)
            {
                BlenderModels.Rocket();
                return;
            }

            var b = new ModelBuilder();
            int hull = b.Mat(M.Load("M_RocketHull"));
            int steel = b.Mat(M.Steel);
            int dark = b.Mat(M.Dark);
            int window = b.Mat(M.Window);
            int light = b.Mat(M.Light);
            int pad = b.Mat(M.PadSurface);
            int hazard = b.Mat(M.Hazard);

            Pad(b, pad, hazard, dark);
            Hull(b, hull, steel, dark);
            Nose(b, hull, dark);
            Engines(b, dark, steel);
            Fins(b, hull, dark, light);
            Legs(b, dark, steel);
            Windows(b, window, dark);
            Hatch(b, steel, dark, light, window);
            Thrusters(b, dark, steel);
            Details(b, b.Mat(M.Load("M_HeatTiles") ?? M.Dark), dark, steel, light);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            b.WriteTo(mesh);
            mesh.name = "RocketModel";
            EditorUtility.SetDirty(mesh);

            // Prefab: w „Visual” (obrócony tak, żeby okna i właz patrzyły w stronę kamery) zostaje jedno dziecko „Model”.
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            Transform visual = root.transform.Find("Visual");
            for (int i = visual.childCount - 1; i >= 0; i--) Object.DestroyImmediate(visual.GetChild(i).gameObject);
            // Stara płyta z walca – teraz płyta jest częścią modelu.
            Transform oldPad = root.transform.Find("Cylinder");
            if (oldPad != null) Object.DestroyImmediate(oldPad.gameObject);

            var model = new GameObject("Model", typeof(MeshFilter), typeof(MeshRenderer));
            model.transform.SetParent(visual, false);
            model.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            model.GetComponent<MeshRenderer>().sharedMaterials = materials;

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            AssetDatabase.SaveAssets();
            Debug.Log($"Model rakiety: {mesh.vertexCount} wierzchołków, {materials.Length} materiałów.");
        }

        /// <summary>Kierunek poziomy pod kątem (stopnie, 0 = +Z, czyli front z oknami).</summary>
        private static Vector3 Dir(float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
        }

        private static void Pad(ModelBuilder b, int pad, int hazard, int dark)
        {
            b.Cylinder(pad, Vector3.zero, Vector3.up * 0.08f, 2.4f, 64);
            // Ostrzegawczy pierścień na krawędzi płyty.
            b.Tube(hazard, Vector3.up * 0.08f, Vector3.up * 0.085f, 2.38f, 2.38f, 64, false, true);
            b.Tube(pad, Vector3.up * 0.08f, Vector3.up * 0.09f, 2.15f, 2.15f, 64, false, true);
            // Kotwy płyty.
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = Dir(22.5f + i * 45f) * 2.25f;
                b.Cylinder(dark, p + Vector3.up * 0.08f, p + Vector3.up * 0.12f, 0.05f, 6);
            }
        }

        private static void Hull(ModelBuilder b, int hull, int steel, int dark)
        {
            // Osmalona część silnikowa – lekko zwężona ku dołowi.
            b.Tube(dark, Vector3.up * Bottom, Vector3.up * SkirtTop, R * 0.94f, R, 64, true, false);
            // Kadłub w sekcjach (pierścienie stali), między nimi wypukłe spawy.
            float[] rings = { SkirtTop, 2.5f, 4f, 5.5f, 7f, 8.5f, NoseStart };
            for (int i = 0; i < rings.Length - 1; i++)
            {
                b.Cylinder(hull, Vector3.up * rings[i], Vector3.up * rings[i + 1], R, 64, false);
            }

            for (int i = 0; i < rings.Length; i++)
            {
                b.Cylinder(steel, Vector3.up * (rings[i] - 0.025f), Vector3.up * (rings[i] + 0.025f), R + 0.012f, 64, false);
            }

            // Pas misji (ciemny) pod oknami.
            b.Cylinder(dark, Vector3.up * 8.05f, Vector3.up * 8.3f, R + 0.006f, 64, false);
        }

        /// <summary>Nos: krzywa „tangent ogive” z kilkunastu pierścieni, ciemny czubek.</summary>
        private static void Nose(ModelBuilder b, int hull, int dark)
        {
            float length = Top - NoseStart;
            float rho = (R * R + length * length) / (2f * R);
            float Radius(float fromTip) => Mathf.Sqrt(rho * rho - (length - fromTip) * (length - fromTip)) + R - rho;

            const int segments = 16;
            for (int i = 0; i < segments; i++)
            {
                float y0 = NoseStart + length * i / segments, y1 = NoseStart + length * (i + 1) / segments;
                float r0 = Radius(Top - y0), r1 = i == segments - 1 ? 0f : Radius(Top - y1);
                int material = i >= segments - 3 ? dark : hull;
                b.Tube(material, Vector3.up * y0, Vector3.up * y1, r0, r1, 64, false, false);
            }
        }

        private static void Engines(ModelBuilder b, int dark, int steel)
        {
            for (int i = 0; i < 3; i++)
            {
                Vector3 c = Dir(60f + i * 120f) * 0.72f;
                // Dysza: od gardzieli (wyżej, wąsko) do wylotu (nisko, szeroko).
                b.Tube(dark, c + Vector3.up * 0.6f, c + Vector3.up * 0.16f, 0.16f, 0.42f, 24, false, false);
                b.Tube(steel, c + Vector3.up * 0.16f, c + Vector3.up * 0.13f, 0.43f, 0.43f, 24, false, false);
            }
        }

        /// <summary>Płaska bryła z obrysu w płaszczyźnie (x na zewnątrz, y w górę) o grubości t – płetwy.</summary>
        internal static void Plate(ModelBuilder b, int sub, Vector2[] outline, float t)
        {
            int n = outline.Length;
            var front = new Vector3[n];
            var back = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                front[i] = new Vector3(outline[i].x, outline[i].y, t / 2f);
                back[i] = new Vector3(outline[i].x, outline[i].y, -t / 2f);
            }

            b.Polygon(sub, Vector3.forward, front);
            b.Polygon(sub, Vector3.back, back);
            Vector2 center = Vector2.zero;
            foreach (Vector2 p in outline) center += p / n;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                Vector2 mid = (outline[i] + outline[j]) / 2f - center;
                b.Quad(sub, new Vector3(mid.x, mid.y, 0f), front[i], front[j], back[j], back[i]);
            }
        }

        private static void Fins(ModelBuilder b, int hull, int dark, int light)
        {
            // Płetwy na ±X (jak w starym modelu): duże z tyłu, mniejsze z przodu.
            foreach (float side in new[] { 90f, 270f })
            {
                b.Push(Vector3.zero, side - 90f);
                Plate(b, hull, new[]
                {
                    new Vector2(R - 0.05f, 0.7f), new Vector2(2.75f, 0.55f), new Vector2(2.75f, 2.3f), new Vector2(R - 0.05f, 4.6f)
                }, 0.14f);
                // Siłownik płetwy (osłona przy kadłubie) i ciemna krawędź natarcia.
                b.Box(dark, new Vector3(R + 0.08f, 3.2f, 0f), new Vector3(0.22f, 1.6f, 0.34f));
                b.Box(dark, new Vector3(2.76f, 1.42f, 0f), new Vector3(0.06f, 1.78f, 0.17f));

                Plate(b, hull, new[]
                {
                    new Vector2(R - 0.05f, 9.2f), new Vector2(2.35f, 9.45f), new Vector2(2.35f, 10.4f), new Vector2(R - 0.05f, 11.3f)
                }, 0.1f);
                b.Box(dark, new Vector3(R + 0.06f, 10.4f, 0f), new Vector3(0.18f, 1.0f, 0.26f));
                // Światło pozycyjne na końcu przedniej płetwy.
                b.Box(light, new Vector3(2.38f, 10.4f, 0f), new Vector3(0.06f, 0.12f, 0.12f));
                b.Pop();
            }
        }

        private static void Legs(ModelBuilder b, int dark, int steel)
        {
            for (int i = 0; i < 4; i++)
            {
                Vector3 d = Dir(45f + i * 90f);
                Vector3 foot = d * 2.2f + Vector3.up * 0.14f;
                Vector3 top = d * (R - 0.05f) + Vector3.up * 2.4f;
                Vector3 low = d * (R - 0.05f) + Vector3.up * 1.15f;
                // Główny siłownik (grubszy, stalowy tłok w ciemnej rurze) i zastrzał.
                Vector3 mid = Vector3.Lerp(top, foot, 0.55f);
                b.Cylinder(dark, top, mid, 0.11f, 12);
                b.Cylinder(steel, mid, foot, 0.075f, 12);
                b.Cylinder(dark, low, foot, 0.06f, 10);
                // Mocowania na kadłubie.
                b.Push(top, Quaternion.LookRotation(d));
                b.Box(dark, Vector3.zero, new Vector3(0.3f, 0.3f, 0.16f));
                b.Pop();
                // Stopa.
                b.Cylinder(dark, foot - Vector3.up * 0.06f, foot + Vector3.up * 0.04f, 0.3f, 16);
                b.Tube(steel, foot + Vector3.up * 0.04f, foot + Vector3.up * 0.14f, 0.16f, 0.09f, 12, false, true);
            }
        }

        private static void Windows(ModelBuilder b, int window, int dark)
        {
            // Trzy okna kabiny z przodu (+Z), w ciemnych ramkach.
            foreach (float angle in new[] { -26f, 0f, 26f })
            {
                Vector3 d = Dir(angle);
                Vector3 c = Vector3.up * 9.9f;
                b.Cylinder(dark, c + d * (R - 0.03f), c + d * (R + 0.035f), 0.24f, 20);
                b.Cylinder(window, c + d * (R - 0.02f), c + d * (R + 0.05f), 0.175f, 20);
            }

            // Małe okienka luku towarowego.
            foreach (float angle in new[] { -150f, 150f })
            {
                Vector3 d = Dir(angle);
                b.Cylinder(dark, Vector3.up * 6.2f + d * (R - 0.03f), Vector3.up * 6.2f + d * (R + 0.03f), 0.15f, 16);
                b.Cylinder(window, Vector3.up * 6.2f + d * (R - 0.02f), Vector3.up * 6.2f + d * (R + 0.045f), 0.1f, 16);
            }
        }

        private static void Hatch(ModelBuilder b, int steel, int dark, int light, int window)
        {
            // Właz na froncie (+Z) i drabina do gruntu.
            b.Push(new Vector3(0f, 0f, R - 0.02f), 0f);
            b.Box(dark, new Vector3(0f, 3.75f, 0f), new Vector3(1.05f, 1.75f, 0.1f));
            b.Box(steel, new Vector3(0f, 3.72f, 0.04f), new Vector3(0.85f, 1.5f, 0.08f));
            b.Box(window, new Vector3(0f, 4.15f, 0.085f), new Vector3(0.3f, 0.3f, 0.02f));
            b.Box(dark, new Vector3(0.3f, 3.6f, 0.09f), new Vector3(0.08f, 0.22f, 0.04f)); // klamka
            b.Box(light, new Vector3(0f, 4.72f, 0.06f), new Vector3(0.36f, 0.07f, 0.06f));
            b.Box(dark, new Vector3(0f, 2.86f, 0.18f), new Vector3(1.1f, 0.06f, 0.42f)); // podest

            // Drabina: dwie poręcze na wspornikach i szczeble co 30 cm.
            const float ladderZ = 0.3f;
            foreach (float x in new[] { -0.28f, 0.28f })
            {
                b.Beam(steel, new Vector3(x, 0.1f, ladderZ), new Vector3(x, 3.2f, ladderZ), 0.05f);
                for (float y = 0.6f; y < 3f; y += 1.1f) b.Beam(dark, new Vector3(x, y, 0.02f), new Vector3(x, y, ladderZ), 0.03f);
            }

            for (float y = 0.35f; y < 2.9f; y += 0.3f) b.Beam(steel, new Vector3(-0.28f, y, ladderZ), new Vector3(0.28f, y, ladderZ), 0.03f);
            b.Pop();
        }

        private static void Thrusters(ModelBuilder b, int dark, int steel)
        {
            // Bloki silniczków manewrowych pod nosem (po skosie, z dala od okien i płetw).
            foreach (float angle in new[] { 45f, 135f, 225f, 315f })
            {
                b.Push(Dir(angle) * R + Vector3.up * 9.35f, Quaternion.LookRotation(Dir(angle)));
                b.Box(dark, new Vector3(0f, 0f, 0.06f), new Vector3(0.3f, 0.36f, 0.16f));
                b.Cylinder(steel, new Vector3(0f, 0.08f, 0.14f), new Vector3(0f, 0.08f, 0.22f), 0.045f, 8);
                b.Cylinder(steel, new Vector3(0.1f, -0.06f, 0.14f), new Vector3(0.1f, -0.06f, 0.22f), 0.04f, 8);
                b.Cylinder(steel, new Vector3(-0.1f, -0.06f, 0.14f), new Vector3(-0.1f, -0.06f, 0.22f), 0.04f, 8);
                b.Pop();
            }

            // Antena na nosie.
            b.Cylinder(steel, Dir(200f) * 1.3f + Vector3.up * 11.6f, Dir(200f) * 1.55f + Vector3.up * 12.5f, 0.025f, 6);
        }

        /// <summary>Czy w tym miejscu tyłu kadłuba jest coś, czego płytki nie mogą zasłonić (okienka, nogi, silniczki).</summary>
        private static bool NearPart(float angle, float y)
        {
            bool Near(float a, float spread) => Mathf.Abs(Mathf.DeltaAngle(angle, a)) < spread;
            if ((Near(150f, 9f) || Near(210f, 9f)) && Mathf.Abs(y - 6.2f) < 0.35f) return true;            // okienka luku
            if ((Near(135f, 10f) || Near(225f, 10f)) && (Mathf.Abs(y - 2.4f) < 0.35f || Mathf.Abs(y - 9.35f) < 0.4f)) return true;
            if (Near(112f, 5f) || Near(248f, 5f)) return true;                                               // korytka kablowe
            return false;
        }

        /// <summary>
        /// Detale kadłuba: ciemne płytki osłony termicznej od strony nawietrznej (tył), dwa korytka kablowe z obejmami,
        /// przewód zasilający z płyty (umbilical) i obrys luku ładunkowego nad włazem.
        /// </summary>
        private static void Details(ModelBuilder b, int tiles, int dark, int steel, int light)
        {
            ModelDetails.Sharp(b, () =>
            {
                // Płytki: rzędy co 0,3 m, kolejne rzędy przesunięte o pół płytki (jak na prawdziwych osłonach).
                const float tile = 0.28f;
                int row = 0;
                for (float y = SkirtTop + 0.15f; y < NoseStart - 0.1f; y += 0.3f, row++)
                {
                    float shift = row % 2 == 0 ? 0f : 0.5f;
                    for (int k = -7; k <= 7; k++)
                    {
                        float angle = 180f + (k + shift) * (tile / R) * Mathf.Rad2Deg * 1.02f;
                        if (Mathf.Abs(angle - 180f) > 65f) continue; // cały tył kadłuba (strona nawietrzna)
                        if (NearPart(angle, y)) continue;
                        b.Push(Dir(angle) * R + Vector3.up * y, Quaternion.LookRotation(Dir(angle)));
                        b.Box(tiles, new Vector3(0f, 0f, 0.008f), new Vector3(tile - 0.025f, 0.275f, 0.018f));
                        b.Pop();
                    }
                }

                // Korytka kablowe wzdłuż kadłuba z obejmami co metr.
                foreach (float angle in new[] { 112f, 248f })
                {
                    b.Push(Dir(angle) * R, Quaternion.LookRotation(Dir(angle)));
                    b.Box(dark, new Vector3(0f, (SkirtTop + 9.0f) / 2f, 0.035f), new Vector3(0.12f, 9.0f - SkirtTop, 0.06f));
                    for (float y = SkirtTop + 0.5f; y < 9f; y += 1f)
                        b.Box(steel, new Vector3(0f, y, 0.045f), new Vector3(0.17f, 0.05f, 0.07f));
                    b.Pop();
                }

                // Obrys luku ładunkowego nad włazem (front, +Z).
                b.Push(Dir(0f) * R, Quaternion.identity);
                foreach (float x in new[] { -0.6f, 0.6f })
                    b.Box(dark, new Vector3(x, 6.6f, 0.01f), new Vector3(0.04f, 1.6f, 0.03f));
                foreach (float y in new[] { 5.8f, 7.4f })
                    b.Box(dark, new Vector3(0f, y, 0.01f), new Vector3(1.24f, 0.04f, 0.03f));
                b.Box(light, new Vector3(0.48f, 7.25f, 0.025f), new Vector3(0.06f, 0.06f, 0.02f));
                b.Pop();
            });

            // Przewód zasilający z płyty do złącza nad osmaloną częścią kadłuba.
            Vector3 d = Dir(112f);
            ModelDetails.Pipe(b, dark, new[]
            {
                d * 2.25f + Vector3.up * 0.09f, d * 2.25f + Vector3.up * 0.7f, d * (R + 0.12f) + Vector3.up * 1.35f
            }, 0.06f);
            b.Push(d * R + Vector3.up * 1.35f, Quaternion.LookRotation(d));
            b.Box(steel, new Vector3(0f, 0f, 0.04f), new Vector3(0.3f, 0.3f, 0.08f));
            b.Pop();
        }
    }
}
