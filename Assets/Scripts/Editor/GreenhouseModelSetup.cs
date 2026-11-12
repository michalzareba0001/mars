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
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            PrefabUtility.UnloadPrefabContents(root);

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

        /// <summary>
        /// Krzaczki na grządkach jako osobne obiekty w dziecku „Plants” (wspólna siatka, różne rozmiary),
        /// żeby PlantGrowthVisual mógł je „hodować” w grze. Punkt zaczepienia krzaczka = podstawa (rośnie w górę).
        /// </summary>
        private static void CreatePlants(GameObject root)
        {
            Transform old = root.transform.Find("Plants");
            if (old != null) Object.DestroyImmediate(old.gameObject);

            Material leaves = AssetDatabase.LoadAssetAtPath<Material>("Assets/Materials/Modules/M_Greenhouse.mat");
            var bushBuilder = new ModelBuilder();
            int leaf = bushBuilder.Mat(leaves);
            bushBuilder.Dome(leaf, Vector3.zero, 0.5f, 0.7f, 7, 2);
            bushBuilder.Dome(leaf, new Vector3(0.12f, 0.45f, 0.05f), 0.3f, 0.45f, 6, 2);
            bushBuilder.Dome(leaf, new Vector3(-0.15f, 0.35f, -0.08f), 0.25f, 0.35f, 6, 1);
            const string bushPath = "Assets/Models/Modules/GreenhouseBush.asset";
            var bush = AssetDatabase.LoadAssetAtPath<Mesh>(bushPath);
            if (bush == null)
            {
                bush = new Mesh();
                AssetDatabase.CreateAsset(bush, bushPath);
            }

            bushBuilder.WriteTo(bush);
            bush.name = "GreenhouseBush";
            EditorUtility.SetDirty(bush);

            var plants = new GameObject("Plants");
            plants.transform.SetParent(root.transform, false);
            float bedLength = HalfLength * 2f - 0.9f;
            int index = 0;
            foreach (float x in new[] { -0.85f, 0.85f })
            {
                const int count = 11;
                for (int i = 0; i < count; i++)
                {
                    float z = Mathf.Lerp(-bedLength / 2f + 0.35f, bedLength / 2f - 0.35f, i / (float)(count - 1)) + 0.1f;
                    float h = 0.3f + 0.14f * Mathf.Abs(Mathf.Sin(i * 1.7f + x));
                    float w = 0.5f + 0.12f * Mathf.Abs(Mathf.Cos(i * 2.3f + x));
                    var plant = new GameObject($"Plant{index++}", typeof(MeshFilter), typeof(MeshRenderer));
                    plant.transform.SetParent(plants.transform, false);
                    plant.transform.localPosition = new Vector3(x, BedTop, z);
                    plant.transform.localRotation = Quaternion.Euler(0f, i * 47f, 0f);
                    plant.transform.localScale = new Vector3(w, h / 0.9f, 0.45f);
                    plant.GetComponent<MeshFilter>().sharedMesh = bush;
                    var renderer = plant.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = leaves;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; // drobiazgi – bez cieni (wydajność)
                }
            }

            if (root.GetComponent<MarsColony.Building.PlantGrowthVisual>() == null)
                root.AddComponent<MarsColony.Building.PlantGrowthVisual>();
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
            material.SetColor("_BaseColor", new Color(0.72f, 0.9f, 0.85f, 0.32f));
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
