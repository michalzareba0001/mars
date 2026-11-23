using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele pobrane z Poly Haven (CC0, Assets/Models/External): rośliny i meble do wnętrz widocznych przez szkło.
    ///  - ustawia import tekstur (normal mapy, 1024 na PC / 512 na telefonie i w przeglądarce),
    ///  - tworzy materiały URP w Assets/Materials/External (liście: dwustronne, z przycinaniem przezroczystości),
    ///  - podaje siatki z plików FBX w metrach i z osią Y w górę (FBX z Blendera ma oś Z w górę i skalę 100).
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    internal static class ExternalModels
    {
        private const string Folder = "Assets/Models/External";
        private const string MaterialFolder = "Assets/Materials/External";

        /// <summary>Przekształcenie siatki z FBX (Z w górę, centymetry) na układ gry (Y w górę, metry).</summary>
        public static readonly Matrix4x4 FbxToGame = Matrix4x4.TRS(Vector3.zero, Quaternion.Euler(-90f, 0f, 0f), Vector3.one * 100f);

        public static Material Sorrel => GetMaterial("M_Ext_Sorrel", "shrub_sorrel_01", "shrub_sorrel_01_diffa_1k.png", true);
        public static Material Succulent => GetMaterial("M_Ext_Succulent", "potted_plant_04", "potted_plant_04_diff_1k.jpg", false);
        public static Material Sofa => GetMaterial("M_Ext_Sofa", "Sofa_01", "Sofa_01_diff_1k.jpg", false);
        public static Material Television => GetMaterial("M_Ext_Television", "Television_01", "Television_01_diff_1k.jpg", false);

        /// <summary>Wszystkie siatki z pliku FBX (np. warianty szczawiu „shrub_sorrel_01_a” … „_k”), według nazwy.</summary>
        public static List<Mesh> Meshes(string id)
        {
            var list = new List<Mesh>();
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath($"{Folder}/{id}/{id}_1k.fbx"))
            {
                if (asset is Mesh mesh) list.Add(mesh);
            }

            list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            return list;
        }

        /// <summary>Model FBX jako GameObject (do wstawiania całych modeli, np. sofy).</summary>
        public static GameObject Model(string id) => AssetDatabase.LoadAssetAtPath<GameObject>($"{Folder}/{id}/{id}_1k.fbx");

        private static readonly Dictionary<string, Mesh> baked = new Dictionary<string, Mesh>();

        /// <summary>
        /// Cały model z FBX jako jedna siatka w układzie gry (Y w górę, metry), ze środkiem podstawy w zerze –
        /// stoi na ziemi tam, gdzie go postawimy. Tymczasowa (w pamięci), do doklejania w ModelBuilderze.
        /// </summary>
        public static Mesh Baked(string id)
        {
            if (baked.TryGetValue(id, out Mesh cached) && cached != null) return cached;
            var instances = new List<CombineInstance>();
            GameObject model = Model(id);
            if (model != null)
            {
                // Części modelu z pełnym ułożeniem z pliku (skala 100 i obrót z Blendera są w transformach) –
                // wychodzą metry i Y w górę; potem przesuwamy model tak, żeby środek podstawy był w zerze.
                foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
                {
                    Matrix4x4 m = filter.transform.localToWorldMatrix;
                    for (int s = 0; s < filter.sharedMesh.subMeshCount; s++)
                        instances.Add(new CombineInstance { mesh = filter.sharedMesh, subMeshIndex = s, transform = m });
                }
            }

            var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, hideFlags = HideFlags.DontSave };
            mesh.CombineMeshes(instances.ToArray(), true, true);
            Bounds b = mesh.bounds;
            var vertices = mesh.vertices;
            var shift = new Vector3(b.center.x, b.min.y, b.center.z);
            for (int i = 0; i < vertices.Length; i++) vertices[i] -= shift;
            mesh.vertices = vertices;
            mesh.RecalculateBounds();
            baked[id] = mesh;
            return mesh;
        }

        /// <summary>
        /// Dokleja gotową siatkę do ModelBuildera (wszystkie podsiatki jako jeden materiał sub), postawioną w punkcie
        /// position, obróconą o yaw i przeskalowaną. Normalne i UV z siatki.
        /// </summary>
        public static void Append(ModelBuilder b, int sub, Mesh mesh, Vector3 position, float yaw, float scale)
        {
            b.Push(position, Quaternion.Euler(0f, yaw, 0f), Vector3.one * scale);
            b.AddMesh(sub, mesh.vertices, mesh.normals, mesh.uv, mesh.triangles);
            b.Pop();
        }

        private static Material GetMaterial(string name, string id, string colorFile, bool foliage)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets/Materials", "External");
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            Texture2D color = Texture($"{Folder}/{id}/{colorFile}", false, foliage);
            Texture2D normal = Texture($"{Folder}/{id}/{id}_nor_gl_1k.exr", true, false);
            material.SetTexture("_BaseMap", color);
            material.SetColor("_BaseColor", Color.white);
            if (normal != null)
            {
                material.SetTexture("_BumpMap", normal);
                material.EnableKeyword("_NORMALMAP");
            }

            material.SetFloat("_Metallic", 0f);
            material.SetFloat("_Smoothness", foliage ? 0.35f : 0.3f);
            if (foliage)
            {
                // Liście: wycinane z tekstury (alfa) i widoczne z obu stron.
                material.SetFloat("_AlphaClip", 1f);
                material.SetFloat("_Cutoff", 0.45f);
                material.EnableKeyword("_ALPHATEST_ON");
                material.SetFloat("_Cull", 0f);
                material.doubleSidedGI = true;
                material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D Texture(string path, bool isNormal, bool hasAlpha)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool changed = false;
            if (isNormal && importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                changed = true;
            }

            if (hasAlpha && !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                changed = true;
            }

            if (importer.maxTextureSize != 1024)
            {
                importer.maxTextureSize = 1024;
                changed = true;
            }

            foreach (string platform in new[] { "Android", "WebGL" })
            {
                TextureImporterPlatformSettings settings = importer.GetPlatformTextureSettings(platform);
                if (settings.overridden && settings.maxTextureSize == 512) continue;
                settings.overridden = true;
                settings.maxTextureSize = 512;
                settings.format = TextureImporterFormat.Automatic;
                importer.SetPlatformTextureSettings(settings);
                changed = true;
            }

            if (changed) importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
