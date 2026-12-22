using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Generuje model szklarni 4×8 pól: długi tunel z łukowym, przezroczystym dachem na stalowych żebrach,
    /// z dwiema grządkami w środku i krótkim korytarzem do złącza (po stronie −Z, czyli od strony segmentu,
    /// do którego szklarnia jest podpięta).
    ///
    /// Menu: Mars Colony → Modele → Szklarnia 4×8. Nadpisuje siatkę Assets/Models/Modules/Greenhouse.asset
    /// (ten sam plik, więc prefab dalej na nią wskazuje) i ustawia materiały w prefabie.
    /// Wymiary w metrach, 1 pole = 1 m; środek modelu = środek obszaru budynku.
    /// </summary>
    public static class GreenhouseModelSetup
    {
        private const string MeshPath = "Assets/Models/Modules/Greenhouse.asset";
        private const string PrefabPath = "Assets/Prefabs/Modules/Greenhouse.prefab";
        private const string GlassPath = "Assets/Materials/Modules/M_GreenhouseGlass.mat";
        private const string SourceGlassPath = "Assets/Materials/Modules/M_Glass.mat";

        // Wymiary (m)
        private const float HalfWidth = 1.8f;   // 4 pola minus margines
        private const float HalfLength = 3.8f;  // 8 pól minus margines
        private const float PlinthHeight = 0.15f;
        private const float WallTop = 0.5f;     // niski murek, na nim łuk
        private const float ArchHeight = 1.45f; // od murka do szczytu
        private const int ArchSteps = 10;
        private const int Ribs = 7;

        // Podsiatki = materiały w prefabie
        private const int Steel = 0;
        private const int Glass = 1;
        private const int Plants = 2;
        private const int Dark = 3;

        [MenuItem("Mars Colony/Modele/Szklarnia 4×8")]
        public static void Run()
        {
            Material glass = GetOrCreateGlass();

            var builder = new MeshBuilder(4);
            BuildShell(builder);
            BuildInterior(builder);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(MeshPath);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, MeshPath);
            }

            builder.WriteTo(mesh);
            mesh.name = "Greenhouse";
            EditorUtility.SetDirty(mesh);

            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            var renderer = root.transform.Find("Model").GetComponent<MeshRenderer>();
            renderer.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer.sharedMaterials = new[]
            {
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Steel.mat"),
                glass,
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Greenhouse.mat"),
                AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_DarkMetal.mat")
            };
            CreatePlants(root);
            CreateInterior(root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            BlenderModels.TryModule("Greenhouse"); // skorupa z Blendera (wnętrze i rośliny zostają z kodu)

            AssetDatabase.SaveAssets();
            Debug.Log($"Szklarnia 4×8: {mesh.vertexCount} wierzchołków, {mesh.subMeshCount} materiały.");
        }

        // ---------- Bryła ----------

        private static void BuildShell(MeshBuilder b)
        {
            // Podstawa i niski murek po bokach.
            b.Box(Dark, new Vector3(0f, PlinthHeight / 2f, 0f), new Vector3(HalfWidth * 2f + 0.15f, PlinthHeight, HalfLength * 2f + 0.15f));
            float wallH = WallTop - PlinthHeight;
            b.Box(Steel, new Vector3(-HalfWidth + 0.06f, PlinthHeight + wallH / 2f, 0f), new Vector3(0.12f, wallH, HalfLength * 2f));
            b.Box(Steel, new Vector3(HalfWidth - 0.06f, PlinthHeight + wallH / 2f, 0f), new Vector3(0.12f, wallH, HalfLength * 2f));

            // Łukowy dach z szyby (półelipsa wzdłuż Z).
            for (int i = 0; i < ArchSteps; i++)
            {
                Vector2 p0 = ArchPoint(i, 0f);
                Vector2 p1 = ArchPoint(i + 1, 0f);
                b.Quad(Glass,
                    new Vector3(p0.x, p0.y, -HalfLength), new Vector3(p0.x, p0.y, HalfLength),
                    new Vector3(p1.x, p1.y, HalfLength), new Vector3(p1.x, p1.y, -HalfLength));
            }

            // Stalowe żebra co kawałek (łuk nieco nad szybą) i grzbiet na szczycie.
            for (int r = 0; r < Ribs; r++)
            {
                float z = Mathf.Lerp(-HalfLength, HalfLength, r / (float)(Ribs - 1));
                z = Mathf.Clamp(z, -HalfLength + 0.05f, HalfLength - 0.05f);
                Rib(b, z, 0.09f);
            }

            b.Box(Steel, new Vector3(0f, WallTop + ArchHeight + 0.03f, 0f), new Vector3(0.12f, 0.06f, HalfLength * 2f));

            // Ściany szczytowe (stal) – wachlarz pod łukiem.
            EndWall(b, -HalfLength, false);
            EndWall(b, HalfLength, true);

            // Śluza wejściowa (od strony −Z): krótki przedsionek z drzwiami – szklarnia stoi osobno, bez łącznika do bazy.
            b.Box(Steel, new Vector3(0f, 0.65f, -HalfLength - 0.1f), new Vector3(1f, 1.02f, 0.26f));
            b.Box(Dark, new Vector3(0f, 0.62f, -HalfLength - 0.24f), new Vector3(0.62f, 0.86f, 0.03f));

            // Moduł techniczny na drugim końcu (nawadnianie, oświetlenie).
            b.Box(Dark, new Vector3(0f, 0.45f, HalfLength + 0.2f), new Vector3(1.2f, 0.6f, 0.4f));
            b.Box(Steel, new Vector3(0.35f, 0.85f, HalfLength + 0.2f), new Vector3(0.25f, 0.25f, 0.25f));
        }

        /// <summary>Punkt łuku: i = 0 … ArchSteps (od lewej do prawej), offset = odsunięcie na zewnątrz.</summary>
        private static Vector2 ArchPoint(int i, float offset)
        {
            float angle = Mathf.PI * i / ArchSteps;
            float x = -Mathf.Cos(angle) * (HalfWidth + offset);
            float y = WallTop + Mathf.Sin(angle) * (ArchHeight + offset);
            return new Vector2(x, y);
        }

        private static void Rib(MeshBuilder b, float z, float width)
        {
            const float thickness = 0.06f;
            for (int i = 0; i < ArchSteps; i++)
            {
                Vector2 in0 = ArchPoint(i, 0.005f), in1 = ArchPoint(i + 1, 0.005f);
                Vector2 out0 = ArchPoint(i, thickness), out1 = ArchPoint(i + 1, thickness);
                float zf = z - width / 2f, zb = z + width / 2f;
                // Zewnętrzna powierzchnia
                b.Quad(Steel, new Vector3(out0.x, out0.y, zf), new Vector3(out0.x, out0.y, zb),
                    new Vector3(out1.x, out1.y, zb), new Vector3(out1.x, out1.y, zf));
                // Boki żebra
                b.Quad(Steel, new Vector3(in0.x, in0.y, zf), new Vector3(out0.x, out0.y, zf),
                    new Vector3(out1.x, out1.y, zf), new Vector3(in1.x, in1.y, zf));
                b.Quad(Steel, new Vector3(in1.x, in1.y, zb), new Vector3(out1.x, out1.y, zb),
                    new Vector3(out0.x, out0.y, zb), new Vector3(in0.x, in0.y, zb));
            }
        }

        private static void EndWall(MeshBuilder b, float z, bool facingPositive)
        {
            var center = new Vector3(0f, WallTop, z);
            var bottomLeft = new Vector3(-HalfWidth, PlinthHeight, z);
            var bottomRight = new Vector3(HalfWidth, PlinthHeight, z);
            for (int i = 0; i < ArchSteps; i++)
            {
                Vector2 p0 = ArchPoint(i, 0.07f);
                Vector2 p1 = ArchPoint(i + 1, 0.07f);
                var a = new Vector3(p0.x, p0.y, z);
                var c = new Vector3(p1.x, p1.y, z);
                if (facingPositive) b.Triangle(Steel, center, c, a);
                else b.Triangle(Steel, center, a, c);
            }

            // Pas pod łukiem (od podstawy do murka).
            var leftTop = new Vector3(-HalfWidth - 0.07f, WallTop, z);
            var rightTop = new Vector3(HalfWidth + 0.07f, WallTop, z);
            if (facingPositive) b.Quad(Steel, bottomLeft, bottomRight, rightTop, leftTop);
            else b.Quad(Steel, bottomRight, bottomLeft, leftTop, rightTop);
        }

        // ---------- Wnętrze: dwie grządki z roślinami ----------

        private static void BuildInterior(MeshBuilder b)
        {
            const float bedWidth = 1.0f;
            const float bedTop = 0.42f;
            float bedLength = HalfLength * 2f - 0.9f;
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                b.Box(Dark, new Vector3(x, (PlinthHeight + bedTop) / 2f, 0.1f), new Vector3(bedWidth, bedTop - PlinthHeight, bedLength));

                // Krzaczki są osobnymi obiektami (CreatePlants) – rosną w grze (PlantGrowthVisual).
            }
        }

        private const float BedTop = 0.42f;
        private const string PlantFolder = "Assets/Models/Modules/GreenhousePlants";

        /// <summary>
        /// Uprawy na grządkach jako osobne obiekty w dziecku „Plants”, żeby PlantGrowthVisual mógł je „hodować”
        /// w grze (punkt zaczepienia = podstawa, rośnie w górę):
        ///  - lewa grządka: dwa rzędy zieleniny (sałata, zioła) z zdjęciowych liści szczawiu (Poly Haven, CC0),
        ///  - prawa grządka: pomidory na tyczkach – łodyga, liście, czerwone owoce.
        /// Kilka odmian każdej rośliny, losowy obrót i wielkość – grządka nie wygląda jak „kopiuj-wklej”.
        /// </summary>
        private static void CreatePlants(GameObject root)
        {
            Transform old = root.transform.Find("Plants");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            if (!AssetDatabase.IsValidFolder(PlantFolder)) AssetDatabase.CreateFolder("Assets/Models/Modules", "GreenhousePlants");

            List<Mesh> sorrel = ExternalModels.Meshes("shrub_sorrel_01");
            Material leafMaterial = ExternalModels.Sorrel;
            Material stem = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Greenhouse.mat");
            Material steel = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Steel.mat");
            Material tomato = TomatoMaterial();
            var rng = new System.Random(17);
            float R() => (float)rng.NextDouble();

            // Zielenina: 4 odmiany, każda to 2–3 warianty szczawiu powiększone ok. 5× i zebrane w kępę.
            var greens = new List<(Mesh mesh, Material[] materials)>();
            int[][] mixes = { new[] { 3, 0, 5 }, new[] { 1, 4, 10 }, new[] { 5, 2, 3 }, new[] { 3, 4, 1 } };
            for (int g = 0; g < mixes.Length; g++)
            {
                var parts = new List<Part>();
                foreach (int v in mixes[g])
                {
                    if (v >= sorrel.Count) continue;
                    const float size = 7.5f;
                    Vector3 offset = new Vector3(R() - 0.5f, 0f, R() - 0.5f) * 0.08f;
                    var m = Matrix4x4.TRS(offset - CenterBase(sorrel[v]) * size, Quaternion.Euler(0f, R() * 360f, 0f), Vector3.one * size);
                    parts.Add(new Part(sorrel[v], 0, m * ExternalModels.FbxToGame, leafMaterial));
                }

                greens.Add(Bake($"Greens{g}", parts));
            }

            // Pomidory: 3 odmiany – tyczka, łodyga zygzakiem, liście szczawiu na piętrach i czerwone owoce.
            var tomatoes = new List<(Mesh mesh, Material[] materials)>();
            for (int t = 0; t < 3; t++)
            {
                var b = new ModelBuilder();
                int sSteel = b.Mat(steel), sStem = b.Mat(stem), sFruit = b.Mat(tomato);
                b.Cylinder(sSteel, new Vector3(0.06f, 0f, 0f), new Vector3(0.06f, 1.02f, 0f), 0.012f, 6);
                var stemPoints = new List<Vector3> { Vector3.zero };
                for (int k = 1; k <= 5; k++)
                    stemPoints.Add(new Vector3((k % 2 == 0 ? 0.03f : -0.03f) + (R() - 0.5f) * 0.03f, k * 0.19f, (R() - 0.5f) * 0.05f));
                for (int k = 0; k < stemPoints.Count - 1; k++)
                    b.Cylinder(sStem, stemPoints[k], stemPoints[k + 1], 0.016f - k * 0.002f, 6);
                int fruits = 5 + t;
                for (int f = 0; f < fruits; f++)
                {
                    Vector3 p = stemPoints[1 + f % 4] + new Vector3(R() - 0.5f, -0.06f, R() - 0.5f) * 0.18f;
                    float r = 0.032f + R() * 0.018f;
                    b.Dome(sFruit, p, r, r, 6, 2);
                    b.Push(p, Quaternion.Euler(180f, 0f, 0f));
                    b.Dome(sFruit, Vector3.zero, r, r * 0.9f, 6, 2);
                    b.Pop();
                }

                var mesh = new Mesh();
                b.WriteTo(mesh);
                var parts = new List<Part>();
                for (int s = 0; s < b.Materials.Count; s++) parts.Add(new Part(mesh, s, Matrix4x4.identity, b.Materials[s]));
                for (int k = 1; k < stemPoints.Count; k++)
                {
                    Mesh leaves = sorrel[k % 2 == 0 ? 3 : 1];
                    float scale = 4.2f - k * 0.35f;
                    var m = Matrix4x4.TRS(stemPoints[k] - CenterBase(leaves) * scale - Vector3.up * 0.06f,
                        Quaternion.Euler((R() - 0.5f) * 30f, R() * 360f, (R() - 0.5f) * 30f), Vector3.one * scale);
                    parts.Add(new Part(leaves, 0, m * ExternalModels.FbxToGame, leafMaterial));
                }

                tomatoes.Add(Bake($"Tomato{t}", parts));
                Object.DestroyImmediate(mesh);
            }

            var plants = new GameObject("Plants");
            plants.transform.SetParent(root.transform, false);
            float bedLength = HalfLength * 2f - 0.9f;
            int index = 0;

            void AddPlant((Mesh mesh, Material[] materials) kind, Vector3 position, float scale)
            {
                var plant = new GameObject($"Plant{index++}", typeof(MeshFilter), typeof(MeshRenderer));
                plant.transform.SetParent(plants.transform, false);
                plant.transform.localPosition = position;
                plant.transform.localRotation = Quaternion.Euler(0f, R() * 360f, 0f);
                plant.transform.localScale = Vector3.one * scale;
                plant.GetComponent<MeshFilter>().sharedMesh = kind.mesh;
                var renderer = plant.GetComponent<MeshRenderer>();
                renderer.sharedMaterials = kind.materials;
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // drobiazgi – bez cieni (wydajność)
            }

            // Lewa grządka: dwa rzędy zieleniny, co ok. 30 cm, rzędy przesunięte o pół kroku.
            for (int row = 0; row < 2; row++)
            {
                const int count = 17;
                for (int i = 0; i < count; i++)
                {
                    float z = Mathf.Lerp(-bedLength / 2f + 0.25f, bedLength / 2f - 0.25f, (i + row * 0.5f) / count) + 0.1f;
                    AddPlant(greens[rng.Next(greens.Count)], new Vector3(-0.85f + (row == 0 ? -0.24f : 0.24f), BedTop, z), 0.85f + R() * 0.35f);
                }
            }

            // Prawa grządka: rząd pomidorów na tyczkach.
            {
                const int count = 11;
                for (int i = 0; i < count; i++)
                {
                    float z = Mathf.Lerp(-bedLength / 2f + 0.3f, bedLength / 2f - 0.3f, i / (float)(count - 1)) + 0.1f;
                    AddPlant(tomatoes[rng.Next(tomatoes.Count)], new Vector3(0.85f + (R() - 0.5f) * 0.12f, BedTop, z), 0.85f + R() * 0.25f);
                }
            }

            if (root.GetComponent<MarsColony.Building.PlantGrowthVisual>() == null)
                root.AddComponent<MarsColony.Building.PlantGrowthVisual>();
        }

        /// <summary>Kawałek siatki do złożenia: która podsiatka, gdzie (macierz) i jakim materiałem.</summary>
        private readonly struct Part
        {
            public readonly Mesh Mesh;
            public readonly int SubMesh;
            public readonly Matrix4x4 Matrix;
            public readonly Material Material;

            public Part(Mesh mesh, int subMesh, Matrix4x4 matrix, Material material)
            {
                Mesh = mesh;
                SubMesh = subMesh;
                Matrix = matrix;
                Material = material;
            }
        }

        /// <summary>Środek podstawy siatki z FBX w układzie gry (w metrach, przy skali 1) – żeby roślina stała na ziemi.</summary>
        private static Vector3 CenterBase(Mesh fbxMesh)
        {
            Bounds b = fbxMesh.bounds;
            Vector3 min = ExternalModels.FbxToGame.MultiplyPoint3x4(b.min), max = ExternalModels.FbxToGame.MultiplyPoint3x4(b.max);
            return new Vector3((min.x + max.x) / 2f, Mathf.Min(min.y, max.y), (min.z + max.z) / 2f);
        }

        /// <summary>Składa części w jedną siatkę (jedna podsiatka na materiał) i zapisuje ją jako asset.</summary>
        private static (Mesh, Material[]) Bake(string name, List<Part> parts)
        {
            var byMaterial = new List<Material>();
            var groups = new List<List<CombineInstance>>();
            foreach (Part part in parts)
            {
                int i = byMaterial.IndexOf(part.Material);
                if (i < 0)
                {
                    byMaterial.Add(part.Material);
                    groups.Add(new List<CombineInstance>());
                    i = byMaterial.Count - 1;
                }

                groups[i].Add(new CombineInstance { mesh = part.Mesh, subMeshIndex = part.SubMesh, transform = part.Matrix });
            }

            var merged = new List<Mesh>();
            var final = new List<CombineInstance>();
            foreach (List<CombineInstance> group in groups)
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(group.ToArray(), true, true);
                merged.Add(m);
                final.Add(new CombineInstance { mesh = m, subMeshIndex = 0, transform = Matrix4x4.identity });
            }

            string path = $"{PlantFolder}/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, path);
            }

            mesh.Clear();
            mesh.CombineMeshes(final.ToArray(), false, true);
            mesh.name = name;
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            foreach (Mesh m in merged) Object.DestroyImmediate(m);
            return (mesh, byMaterial.ToArray());
        }

        /// <summary>Ciemna, wilgotna gleba (kompost z regolitem) z fakturą grudek z detalu gruntu.</summary>
        private static Material SoilMaterial()
        {
            const string path = "Assets/Materials/Modules/M_Soil.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.26f, 0.17f, 0.12f));
            material.SetFloat("_Smoothness", 0.12f);
            material.SetTexture("_DetailAlbedoMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/T_PBR_Ground_Detail.png"));
            material.SetTexture("_DetailNormalMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Textures/PBR/T_PBR_Ground_N.jpg"));
            material.SetTextureScale("_DetailAlbedoMap", new Vector2(3f, 3f));
            material.SetFloat("_DetailNormalMapScale", 0.8f);
            material.EnableKeyword("_DETAIL_MULX2");
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material TomatoMaterial()
        {
            const string path = "Assets/Materials/Modules/M_Tomato.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.82f, 0.12f, 0.06f));
            material.SetFloat("_Smoothness", 0.62f);
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Wyposażenie wnętrza ----------

        /// <summary>
        /// Wnętrze widoczne przez szklany dach (osobne dziecko „Interior”): ramy grządek i ziemia, linie kroplujące
        /// i rura zasilająca, listwy lamp do uprawy na wieszakach, pomost z kraty, wózek z sadzonkami
        /// i sukulenty w doniczkach przy wejściu.
        /// </summary>
        private static void CreateInterior(GameObject root)
        {
            Transform old = root.transform.Find("Interior");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var b = new ModelBuilder();
            int steel = b.Mat(ModuleTextures.Steel), dark = b.Mat(ModuleTextures.Dark), grating = b.Mat(ModuleTextures.Grating);
            int soil = b.Mat(SoilMaterial());
            int growLight = b.Mat(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_GrowLight.mat"));
            int seedlings = b.Mat(AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Greenhouse.mat"));
            float bedLength = HalfLength * 2f - 0.9f;
            const float bedZ = 0.1f;

            ModelDetails.Sharp(b, () =>
            {
                foreach (float x in new[] { -0.85f, 0.85f })
                {
                    // Ziemia i rama grządki.
                    b.Box(soil, new Vector3(x, BedTop + 0.005f, bedZ), new Vector3(0.92f, 0.02f, bedLength - 0.08f));
                    foreach (float side in new[] { -0.48f, 0.48f })
                        b.Box(steel, new Vector3(x + side, BedTop + 0.02f, bedZ), new Vector3(0.05f, 0.06f, bedLength));
                    foreach (float end in new[] { -bedLength / 2f, bedLength / 2f })
                        b.Box(steel, new Vector3(x, BedTop + 0.02f, bedZ + end), new Vector3(1.0f, 0.06f, 0.05f));
                }

                // Pomost z kraty między grządkami.
                b.Box(grating, new Vector3(0f, PlinthHeight + 0.015f, 0f), new Vector3(0.66f, 0.03f, HalfLength * 2f - 0.1f));
            });

            // Linie kroplujące wzdłuż grządek i rura zasilająca od modułu technicznego.
            float back = bedZ + bedLength / 2f - 0.1f, front = bedZ - bedLength / 2f + 0.1f;
            foreach (float x in new[] { -1.09f, -0.61f, 0.72f })
                b.Cylinder(dark, new Vector3(x, BedTop + 0.025f, front), new Vector3(x, BedTop + 0.025f, back), 0.012f, 6);
            ModelDetails.Pipe(b, steel, new[]
            {
                new Vector3(-1.09f, BedTop + 0.025f, back), new Vector3(-1.09f, BedTop + 0.09f, back + 0.12f),
                new Vector3(0.72f, BedTop + 0.09f, back + 0.12f), new Vector3(0.72f, BedTop + 0.025f, back)
            }, 0.022f);
            b.Cylinder(steel, new Vector3(0f, BedTop + 0.09f, back + 0.12f), new Vector3(0f, BedTop + 0.09f, HalfLength + 0.02f), 0.03f, 8);

            // Listwy lamp do uprawy nad grządkami, na wieszakach do żeber łuku.
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                float archY = WallTop + Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (HalfWidth * HalfWidth))) * ArchHeight;
                const float lampY = 1.6f;
                ModelDetails.Sharp(b, () =>
                {
                    // Wąska obudowa, a pod nią szerszy świecący pas – widać go też z góry, przez dach.
                    b.Box(dark, new Vector3(x, lampY + 0.03f, bedZ), new Vector3(0.07f, 0.04f, bedLength - 0.3f));
                    b.Box(growLight, new Vector3(x, lampY, bedZ), new Vector3(0.15f, 0.02f, bedLength - 0.35f));
                });
                for (int r = 1; r < Ribs - 1; r++)
                {
                    float z = Mathf.Lerp(-HalfLength, HalfLength, r / (float)(Ribs - 1));
                    if (Mathf.Abs(z - bedZ) > bedLength / 2f - 0.2f) continue;
                    b.Cylinder(steel, new Vector3(x, lampY + 0.05f, z), new Vector3(x, archY, z), 0.008f, 4, false);
                }
            }

            // Wózek z tackami sadzonek na pomoście przy wejściu.
            var cart = new Vector3(0f, PlinthHeight + 0.03f, -HalfLength + 0.55f);
            b.Box(steel, cart + new Vector3(0f, 0.32f, 0f), new Vector3(0.42f, 0.03f, 0.5f));
            b.Box(steel, cart + new Vector3(0f, 0.12f, 0f), new Vector3(0.42f, 0.02f, 0.5f));
            foreach (float cx in new[] { -0.19f, 0.19f })
                foreach (float cz in new[] { -0.22f, 0.22f })
                {
                    b.Cylinder(steel, cart + new Vector3(cx, 0.04f, cz), cart + new Vector3(cx, 0.32f, cz), 0.012f, 4, false);
                    b.Cylinder(dark, cart + new Vector3(cx, 0.03f, cz - 0.03f), cart + new Vector3(cx, 0.03f, cz + 0.03f), 0.03f, 8);
                }
            ModelDetails.Sharp(b, () =>
            {
                for (int i = 0; i < 2; i++)
                {
                    float z = -0.12f + i * 0.24f;
                    b.Box(dark, cart + new Vector3(0f, 0.355f, z), new Vector3(0.38f, 0.04f, 0.22f));
                    for (int k = 0; k < 8; k++)
                        b.Box(seedlings, cart + new Vector3(-0.15f + (k % 4) * 0.1f, 0.39f, z - 0.05f + (k / 4) * 0.1f), new Vector3(0.05f, 0.04f, 0.05f));
                }
            });

            // Sukulenty w doniczkach (Poly Haven, CC0) w narożnikach przy wejściu.
            Material succulent = ExternalModels.Succulent;
            ExternalModels.Append(b, b.Mat(succulent), ExternalModels.Baked("potted_plant_04"),
                new Vector3(-1.42f, PlinthHeight, -HalfLength + 0.3f), -50f, 1.8f);

            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>("Assets/Models/Modules/GreenhouseInterior.asset");
            if (mesh == null)
            {
                mesh = new Mesh();
                AssetDatabase.CreateAsset(mesh, "Assets/Models/Modules/GreenhouseInterior.asset");
            }

            b.WriteTo(mesh);
            mesh.name = "GreenhouseInterior";
            EditorUtility.SetDirty(mesh);

            var child = new GameObject("Interior", typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(root.transform, false);
            child.GetComponent<MeshFilter>().sharedMesh = mesh;
            var materials = new Material[b.Materials.Count];
            for (int i = 0; i < materials.Length; i++) materials[i] = b.Materials[i];
            var renderer = child.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // pod szkłem – cienie i tak słabe
        }

        // ---------- Materiał szyby ----------

        /// <summary>Przezroczysta, lekko zielonkawa szyba (URP Lit, Transparent).</summary>
        private static Material GetOrCreateGlass()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GlassPath);
            if (material == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>(SourceGlassPath);
                material = new Material(source);
                AssetDatabase.CreateAsset(material, GlassPath);
            }

            material.SetFloat("_Surface", 1f);   // Transparent
            material.SetFloat("_Blend", 0f);     // Alpha
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Smoothness", 0.92f);
            // Bardziej przejrzysta szyba – w środku widać uprawy (rośliny, pomidory, lampy).
            material.SetColor("_BaseColor", new Color(0.72f, 0.9f, 0.85f, 0.2f));
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Pomocnik do składania siatki (płaskie cieniowanie, low-poly) ----------

        private class MeshBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector3> normals = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int>[] triangles;

            public MeshBuilder(int subMeshes)
            {
                triangles = new List<int>[subMeshes];
                for (int i = 0; i < subMeshes; i++) triangles[i] = new List<int>();
            }

            /// <summary>Czworokąt a-b-c-d (zgodnie z ruchem wskazówek zegara patrząc od strony, którą ma być widać).</summary>
            public void Quad(int sub, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int start = vertices.Count;
                foreach (Vector3 v in new[] { a, b, c, d })
                {
                    vertices.Add(v);
                    normals.Add(normal);
                    uvs.Add(PlanarUv(v, normal));
                }

                triangles[sub].AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            public void Triangle(int sub, Vector3 a, Vector3 b, Vector3 c)
            {
                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                int start = vertices.Count;
                foreach (Vector3 v in new[] { a, b, c })
                {
                    vertices.Add(v);
                    normals.Add(normal);
                    uvs.Add(PlanarUv(v, normal));
                }

                triangles[sub].AddRange(new[] { start, start + 1, start + 2 });
            }

            public void Box(int sub, Vector3 center, Vector3 size)
            {
                Vector3 h = size / 2f;
                Vector3 P(float x, float y, float z) => center + new Vector3(x * h.x, y * h.y, z * h.z);
                Quad(sub, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1));     // góra
                Quad(sub, P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), P(-1, -1, 1)); // dół
                Quad(sub, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1)); // przód (−Z)
                Quad(sub, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1));     // tył (+Z)
                Quad(sub, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1)); // lewo
                Quad(sub, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1));     // prawo
            }

            private static Vector2 PlanarUv(Vector3 v, Vector3 n)
            {
                Vector3 a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
                if (a.y >= a.x && a.y >= a.z) return new Vector2(v.x, v.z);
                return a.x >= a.z ? new Vector2(v.z, v.y) : new Vector2(v.x, v.y);
            }

            public void WriteTo(Mesh mesh)
            {
                mesh.Clear();
                mesh.SetVertices(vertices);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.subMeshCount = triangles.Length;
                for (int i = 0; i < triangles.Length; i++) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
            }
        }
    }
}
