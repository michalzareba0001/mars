using MarsColony.Building;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Przemysł: ruda → warsztat → materiały albo części.
    ///  - rudę zbierają łaziki ze złóż, a kopalnia w kraterze wydobywa jej dużo więcej (4 t/sol) i wysyła torami do warsztatu,
    ///  - warsztat robi z rudy do wyboru materiały budowlane albo części zamienne (przepisy – przełącznik w panelu),
    ///  - tory muszą prowadzić kopalnia → warsztat (warsztat przyjmuje tory, ale ich nie wymaga – rudę dowożą też łaziki),
    ///  - ruda to zasób podstawowy (własny kafelek w górnym pasku); łaziki zbierają ją same, magazyn rudy tylko zwiększa limit,
    ///  - materiały wagonika.
    /// Usuwa też hutę i stal z poprzedniej wersji (rezygnacja ze stali).
    /// Menu: Mars Colony → Dane: warsztat i tory. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class IndustrySetup
    {
        private const string ModuleFolder = "Assets/Data/Modules";
        private const string ResourceFolder = "Assets/Data/ResourceTypes";

        [MenuItem("Mars Colony/Dane: warsztat i tory")]
        public static void Run()
        {
            RemoveSmelterAndSteel();
            SetSecondary("Ore", false);

            ResourceDefinition ore = Res("Ore"), energy = Res("Energy"), materials = Res("Materials"), parts = Res("SpareParts");

            Edit(Module("Workshop"), so =>
            {
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem. Z rudy robi do wyboru: materiały budowlane (1,2 t rudy → 1 t) albo części zamienne " +
                    "(0,6 t rudy → 3 szt.) – przełączasz w panelu. Rudę dowożą łaziki, a z kopalni przyjeżdża torami. " +
                    "Składa też łaziki. Obsługa 1–2 osoby (inżynier +25%).";
                SetAmounts(so.FindProperty("production"));
                SetAmounts(so.FindProperty("consumption"), (energy, 10f));
                SerializedProperty recipes = so.FindProperty("recipes");
                recipes.arraySize = 2;
                Recipe(recipes.GetArrayElementAtIndex(0), "Materiały budowlane", (ore, 1.2f), (materials, 1f));
                Recipe(recipes.GetArrayElementAtIndex(1), "Części zamienne", (ore, 0.6f), (parts, 3f));
                so.FindProperty("overrideConnections").boolValue = true;
                SerializedProperty required = so.FindProperty("requiredConnections");
                required.arraySize = 1;
                required.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Cable;
                SerializedProperty optional = so.FindProperty("optionalConnections");
                optional.arraySize = 1;
                optional.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Rail;
                so.FindProperty("railPartners").arraySize = 0;
            });

            Edit(Module("Mine"), so =>
            {
                so.FindProperty("description").stringValue =
                    "Tylko w kraterze. Wydobywa dużo rudy (4 t/sol – tyle co kilka łazików). Podłącz kablem (prąd) " +
                    "i poprowadź tory do warsztatu: wagonik wozi rudę.";
                SetAmounts(so.FindProperty("production"), (ore, 4f));
                SetPartners(so, "Workshop");
            });

            CartMaterials();
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: warsztat, kopalnia i tory gotowe (bez huty i stali).");
        }

        /// <summary>Usuwa hutę i stal (definicje, model, prefab, materiał, wpisy w scenie).</summary>
        private static void RemoveSmelterAndSteel()
        {
            var smelter = AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{ModuleFolder}/Smelter.asset");
            var steel = AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"{ResourceFolder}/Steel.asset");

            var hud = Object.FindAnyObjectByType<MarsColony.UI.GameHud>();
            if (hud != null && smelter != null) RemoveFromList(hud, "buildableModules", smelter);
            var manager = Object.FindAnyObjectByType<ResourceManager>();
            if (manager != null && steel != null) RemoveFromList(manager, "resources", steel);

            foreach (string path in new[]
                     {
                         $"{ModuleFolder}/Smelter.asset", $"{ResourceFolder}/Steel.asset", "Assets/Prefabs/Modules/Smelter.prefab",
                         "Assets/Models/Modules/Smelter.asset", "Assets/Materials/Modules/M_Molten.mat"
                     })
            {
                if (AssetDatabase.LoadMainAssetAtPath(path) != null) AssetDatabase.DeleteAsset(path);
            }
        }

        private static void RemoveFromList(Object owner, string property, Object item)
        {
            var so = new SerializedObject(owner);
            SerializedProperty list = so.FindProperty(property);
            for (int i = list.arraySize - 1; i >= 0; i--)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue != item) continue;
                list.GetArrayElementAtIndex(i).objectReferenceValue = null;
                list.DeleteArrayElementAtIndex(i);
            }

            so.ApplyModifiedProperties();
            var component = owner as Component;
            if (component == null) return;
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
            EditorSceneManager.SaveScene(component.gameObject.scene);
        }

        private static void SetSecondary(string name, bool secondary)
        {
            ResourceDefinition resource = Res(name);
            if (resource == null) return;
            var so = new SerializedObject(resource);
            so.FindProperty("secondary").boolValue = secondary;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(resource);
        }

        /// <summary>Dopisuje zasób do listy ResourceManager na scenie (po podanym zasobie).</summary>
        public static void AddToResourceManager(ResourceDefinition resource, string after)
        {
            var manager = Object.FindAnyObjectByType<ResourceManager>();
            if (manager == null || resource == null) return;
            var so = new SerializedObject(manager);
            SerializedProperty list = so.FindProperty("resources");
            int afterIndex = list.arraySize - 1;
            for (int i = 0; i < list.arraySize; i++)
            {
                Object item = list.GetArrayElementAtIndex(i).objectReferenceValue;
                if (item == resource) return;
                if (item != null && item.name == after) afterIndex = i;
            }

            list.InsertArrayElementAtIndex(afterIndex + 1);
            list.GetArrayElementAtIndex(afterIndex + 1).objectReferenceValue = resource;
            so.ApplyModifiedProperties();
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            EditorSceneManager.SaveScene(manager.gameObject.scene);
        }

        private static void CartMaterials()
        {
            var rail = AssetDatabase.LoadAssetAtPath<LinkDefinition>("Assets/Data/Networks/Rail.asset");
            if (rail == null) return;
            var so = new SerializedObject(rail);
            so.FindProperty("cartBodyMaterial").objectReferenceValue = CartBody();
            so.FindProperty("cartFrameMaterial").objectReferenceValue = ModuleTextures.Dark;
            so.FindProperty("cartLightMaterial").objectReferenceValue = ModuleTextures.Light;
            so.FindProperty("oreLoadMaterial").objectReferenceValue = ModuleTextures.Ore;
            so.FindProperty("description").stringValue = "Ruda: kopalnia → warsztat (wagonik).";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rail);
        }

        /// <summary>Pomarańczowa, matowa blacha skrzyni wagonika (kopia metalu modułów z innym kolorem).</summary>
        private static Material CartBody()
        {
            const string path = "Assets/Materials/Modules/M_CartBody.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(ModuleTextures.Metal) { name = "M_CartBody" };
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.78f, 0.36f, 0.09f));
            EditorUtility.SetDirty(material);
            return material;
        }

        // ---------- Pomocnicze (używa ich też FoodChainSetup i ObservationDeckSetup) ----------

        public static ModuleDefinition Module(string file) => AssetDatabase.LoadAssetAtPath<ModuleDefinition>($"{ModuleFolder}/{file}.asset");

        public static void Edit(ModuleDefinition definition, System.Action<SerializedObject> change)
        {
            if (definition == null) return;
            var so = new SerializedObject(definition);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(definition);
        }

        private static void SetPartners(SerializedObject so, params string[] files)
        {
            SerializedProperty list = so.FindProperty("railPartners");
            list.arraySize = 0;
            foreach (string file in files)
            {
                ModuleDefinition partner = Module(file);
                if (partner == null) continue;
                list.arraySize++;
                list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = partner;
            }
        }

        private static void Recipe(SerializedProperty recipe, string name, (ResourceDefinition, float) input, (ResourceDefinition, float) output)
        {
            recipe.FindPropertyRelative("name").stringValue = name;
            SetAmounts(recipe.FindPropertyRelative("consumption"), input);
            SetAmounts(recipe.FindPropertyRelative("production"), output);
        }

        public static void SetAmounts(SerializedProperty list, params (ResourceDefinition resource, float amount)[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("resource").objectReferenceValue = items[i].resource;
                item.FindPropertyRelative("amount").floatValue = items[i].amount;
            }
        }

        public static ResourceDefinition Res(string name) =>
            AssetDatabase.LoadAssetAtPath<ResourceDefinition>($"{ResourceFolder}/{name}.asset");
    }
}
