using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using M = MarsColony.EditorTools.ModuleTextures;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Modele zrobione w Blenderze (FBX w Assets/Models/Blender) podpinane pod istniejące prefaby.
    /// Z Blendera bierzemy tylko geometrię; materiały z Blendera są podmieniane na nasze (shader Dusty Lit),
    /// żeby działał pył, burze i odbicia jak na reszcie bazy.
    ///
    /// Umowa eksportu z Blendera: skala gry (1 j. = 1 m), przód modelu na −Y w Blenderze (= +Z w Unity),
    /// punkt zerowy na środku spodu, części łączone w jedną siatkę na każde dziecko prefabu (np. „Model”, „Cargo”).
    /// </summary>
    public static class BlenderModels
    {
        private const string RoverFbx = "Assets/Models/Blender/Rover.fbx";

        /// <summary>Nazwa materiału w Blenderze → nazwa naszego materiału w Assets/Materials/Modules.</summary>
        private static readonly Dictionary<string, string> RoverMaterials = new()
        {
            { "Rover_WhitePaint", "M_ModulePanels" },
            { "Rover_DarkMetal", "M_DarkMetal" },
            { "Rover_Aluminium", "M_Steel" },
            { "Rover_WheelAlu", "M_Metal" },
            { "Rover_Orange", "M_RoverOrange" },
            { "Rover_Beacon", "M_Beacon" },
            { "Rover_GoldFoil", "M_AccentWorkshop" },
            { "Rover_Lens", "M_Glass" },
            { "Rover_Solar", "M_Solar" },
            { "Rover_Crystal", "M_OreCrystal" },
            { "Rover_Ore", "M_Rock" },
        };

        private const string OreDepositFbx = "Assets/Models/Blender/OreDeposit.fbx";

        private static readonly Dictionary<string, string> OreDepositMaterials = new()
        {
            { "Ore_Rock", "M_Rock" },
            { "Ore_Crystal", "M_OreCrystal" },
            { "Ore_Regolith", "M_Regolith" },
        };

        public static bool HasRover => AssetDatabase.LoadAssetAtPath<GameObject>(RoverFbx) != null;
        public static bool HasOreDeposit => AssetDatabase.LoadAssetAtPath<GameObject>(OreDepositFbx) != null;

        [MenuItem("Mars Colony/Modele/Blender: złoże rudy")]
        public static void OreDeposit()
        {
            EnsureOreCrystal();
            if (!ImportWithOurMaterials(OreDepositFbx, OreDepositMaterials)) return;
            ApplyToPrefab(OreDepositFbx, "Assets/Prefabs/OreDeposit.prefab", "Model");
            Debug.Log("Złoże rudy z Blendera podpięte pod Assets/Prefabs/OreDeposit.prefab.");
        }

        [MenuItem("Mars Colony/Modele/Blender: łazik")]
        public static void Rover()
        {
            EnsureOrangePaint();
            EnsureOreCrystal();
            if (!ImportWithOurMaterials(RoverFbx, RoverMaterials)) return;
            ApplyToPrefab(RoverFbx, "Assets/Prefabs/Rover.prefab", "Model", "Cargo");
            Debug.Log("Łazik z Blendera podpięty pod Assets/Prefabs/Rover.prefab.");
        }

        /// <summary>Pomarańczowy lakier łazika – kopia białych paneli (ten sam shader i pył), inny kolor.</summary>
        private static void EnsureOrangePaint()
        {
            if (M.Load("M_RoverOrange") != null) return;
            Material source = M.Load("M_ModulePanels");
            var orange = new Material(source) { name = "M_RoverOrange" };
            orange.SetColor("_BaseColor", new Color(0.86f, 0.36f, 0.08f));
            orange.SetFloat("_Smoothness", 0.45f);
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)).Replace('\\', '/');
            AssetDatabase.CreateAsset(orange, $"{folder}/M_RoverOrange.mat");
        }

        /// <summary>
        /// Kryształy rudy (złoże i paka łazika): stalowo-niebieski metal z połyskiem i lekką poświatą,
        /// żeby rudę było widać z daleka w pomarańczowym świetle (zwykłe M_Ore wychodzi tam brązowe).
        /// </summary>
        private static void EnsureOreCrystal()
        {
            if (M.Load("M_OreCrystal") != null) return;
            Material source = M.Load("M_Ore");
            var crystal = new Material(source) { name = "M_OreCrystal" };
            crystal.SetColor("_BaseColor", new Color(0.42f, 0.58f, 0.82f));
            crystal.SetFloat("_Metallic", 0.55f);
            crystal.SetFloat("_Smoothness", 0.82f);
            crystal.SetColor("_EmissionColor", new Color(0.05f, 0.14f, 0.32f));
            crystal.EnableKeyword("_EMISSION");
            crystal.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            string folder = System.IO.Path.GetDirectoryName(AssetDatabase.GetAssetPath(source)).Replace('\\', '/');
            AssetDatabase.CreateAsset(crystal, $"{folder}/M_OreCrystal.mat");
        }

        /// <summary>Ustawia import FBX (bez kamer, świateł i animacji) i podmienia jego materiały na nasze.</summary>
        private static bool ImportWithOurMaterials(string fbxPath, Dictionary<string, string> map)
        {
            if (AssetImporter.GetAtPath(fbxPath) is not ModelImporter importer)
            {
                Debug.LogError($"Brak modelu {fbxPath} – najpierw wyeksportuj go z Blendera.");
                return false;
            }

            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importAnimation = false;
            importer.animationType = ModelImporterAnimationType.None;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;

            foreach (KeyValuePair<string, string> pair in map)
            {
                Material ours = M.Load(pair.Value);
                if (ours == null)
                {
                    Debug.LogWarning($"Brak materiału {pair.Value} dla {pair.Key}.");
                    continue;
                }

                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key), ours);
            }

            importer.SaveAndReimport();
            return true;
        }

        /// <summary>Podmienia siatki i materiały w dzieciach prefabu na te z FBX (reszta prefabu zostaje).</summary>
        private static void ApplyToPrefab(string fbxPath, string prefabPath, params string[] children)
        {
            var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            foreach (string child in children)
            {
                // FBX z jednym obiektem: Unity kładzie siatkę na korzeniu zamiast w dziecku.
                Transform source = fbx.transform.Find(child);
                if (source == null && children.Length == 1 && fbx.GetComponent<MeshFilter>() != null) source = fbx.transform;
                Transform target = root.transform.Find(child);
                if (source == null || target == null)
                {
                    Debug.LogError($"Brak dziecka „{child}” w {fbxPath} albo w {prefabPath}.");
                    continue;
                }

                bool isRoot = source == fbx.transform;
                target.localPosition = isRoot ? Vector3.zero : source.localPosition;
                target.localRotation = isRoot ? Quaternion.identity : source.localRotation;
                target.localScale = isRoot ? Vector3.one : source.localScale;
                target.GetComponent<MeshFilter>().sharedMesh = source.GetComponent<MeshFilter>().sharedMesh;
                target.GetComponent<MeshRenderer>().sharedMaterials = source.GetComponent<MeshRenderer>().sharedMaterials;
            }

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
        }
    }
}
