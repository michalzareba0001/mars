using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Dane etapów C–E: sieci (kabel, rura, tory), teren (panele na wzniesieniach, woda w dolinie),
    /// kopalnia w kraterze, warsztat, ruda i części zamienne – razem z modelami kopalni i warsztatu.
    /// Menu: Mars Colony → Utwórz dane: sieci, teren, kopalnia. Można uruchomić ponownie – nadpisze wartości.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class NetworkDataSetup
    {
        private const string Resources = "Assets/Data/ResourceTypes";
        private const string Modules = "Assets/Data/Modules";
        private const string Networks = "Assets/Data/Networks";
        private const string Materials = "Assets/Materials/Modules";
        private const string Prefabs = "Assets/Prefabs/Modules";

        [MenuItem("Mars Colony/Utwórz dane: sieci, teren, kopalnia")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(Networks)) AssetDatabase.CreateFolder("Assets/Data", "Networks");

            // ---------- Zasoby ----------
            var energy = Load<ResourceDefinition>($"{Resources}/Energy.asset");
            var water = Load<ResourceDefinition>($"{Resources}/Water.asset");
            var materials = Load<ResourceDefinition>($"{Resources}/Materials.asset");
            Set(energy, so => so.FindProperty("transport").enumValueIndex = (int)TransportType.Cable);
            Set(water, so => so.FindProperty("transport").enumValueIndex = (int)TransportType.Pipe);

            ResourceDefinition ore = LoadOrCreate<ResourceDefinition>($"{Resources}/Ore.asset");
            Set(ore, so =>
            {
                so.FindProperty("displayName").stringValue = "Ruda";
                so.FindProperty("unit").stringValue = "t";
                so.FindProperty("startingAmount").floatValue = 0f;
                so.FindProperty("hasCapacity").boolValue = true;
                so.FindProperty("baseCapacity").floatValue = 4f;
                so.FindProperty("color").colorValue = new Color(0.62f, 0.66f, 0.82f);
                so.FindProperty("shortageLabel").stringValue = "brak rudy";
                so.FindProperty("transport").enumValueIndex = (int)TransportType.Rail;
            });

            ResourceDefinition parts = LoadOrCreate<ResourceDefinition>($"{Resources}/SpareParts.asset");
            Set(parts, so =>
            {
                so.FindProperty("displayName").stringValue = "Części";
                so.FindProperty("unit").stringValue = "szt.";
                so.FindProperty("startingAmount").floatValue = 3f;
                so.FindProperty("hasCapacity").boolValue = false;
                so.FindProperty("color").colorValue = new Color(0.86f, 0.76f, 0.56f);
                so.FindProperty("shortageLabel").stringValue = "brak części";
                so.FindProperty("transport").enumValueIndex = (int)TransportType.None;
            });

            // ---------- Połączenia ----------
            CreateLink("Cable", "Kabel", TransportType.Cable, materials, 0.02f, 0.15f, "M_DarkMetal", 0.06f, 0.035f,
                "Prąd: panele → bateria → baza i do budynków na zewnątrz (ekstraktor, kopalnia).");
            CreateLink("Pipe", "Rura", TransportType.Pipe, materials, 0.03f, 0.25f, "M_Metal", 0.18f, 0.28f,
                "Woda i tlen: ekstraktor wody, zbiornik tlenu ↔ baza.");
            CreateLink("Rail", "Tory", TransportType.Rail, materials, 0.06f, 0.4f, "M_Steel", 0.06f, 0.08f,
                "Ruda z kopalni do bazy (warsztat). Jeździ nimi wagonik.");
            RailLongRoute();

            // ---------- Teren ----------
            SetModule("SolarPanels", so =>
            {
                so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.HighGround;
                so.FindProperty("maxHeightDifference").floatValue = 1f;
            });
            SetModule("WaterExtractor", so =>
            {
                so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.Valley;
                so.FindProperty("maxHeightDifference").floatValue = 1f;
            });
            SetModule("Battery", so =>
            {
                // Bateria stoi na zewnątrz – węzeł sieci: panele → bateria → baza.
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("maxHeightDifference").floatValue = 0.8f;
            });

            // ---------- Kopalnia i warsztat ----------
            GameObject minePrefab = CreateMinePrefab();
            GameObject workshopPrefab = CreateWorkshopPrefab();

            ModuleDefinition mine = LoadOrCreate<ModuleDefinition>($"{Modules}/Mine.asset");
            Set(mine, so =>
            {
                so.FindProperty("displayName").stringValue = "Kopalnia";
                so.FindProperty("description").stringValue =
                    "Wydobywa rudę metali ziem rzadkich. Tylko w kraterze. Potrzebuje kabla (prąd) i torów do bazy.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(3, 3);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = minePrefab;
                SetAmounts(so.FindProperty("cost"), (materials, 3f));
                SetAmounts(so.FindProperty("production"), (ore, 1.2f));
                SetAmounts(so.FindProperty("consumption"), (energy, 12f));
                SetAmounts(so.FindProperty("storage"));
                so.FindProperty("priority").intValue = 60;
                so.FindProperty("buildHours").floatValue = 16f;
                so.FindProperty("canBreakDown").boolValue = true;
                so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.Crater;
                so.FindProperty("minTerrainEfficiency").floatValue = 0.3f;
                so.FindProperty("maxHeightDifference").floatValue = 1.2f;
            });

            ModuleDefinition workshop = LoadOrCreate<ModuleDefinition>($"{Modules}/Workshop.asset");
            Set(workshop, so =>
            {
                so.FindProperty("displayName").stringValue = "Warsztat";
                so.FindProperty("description").stringValue =
                    "Segment bazy. Przerabia rudę z kopalni na materiały budowlane i części zamienne.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(4, 4);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Docked;
                so.FindProperty("prefab").objectReferenceValue = workshopPrefab;
                SetAmounts(so.FindProperty("cost"), (materials, 2.5f));
                SetAmounts(so.FindProperty("production"), (materials, 0.8f), (parts, 2f));
                SetAmounts(so.FindProperty("consumption"), (ore, 1.2f), (energy, 10f));
                SetAmounts(so.FindProperty("storage"));
                so.FindProperty("priority").intValue = 55;
                so.FindProperty("buildHours").floatValue = 14f;
                so.FindProperty("canBreakDown").boolValue = true;
                so.FindProperty("terrainPreference").enumValueIndex = (int)TerrainPreference.None;
            });

            // ---------- Naprawy ----------
            var crew = Load<CrewSettings>("Assets/Data/Crew/CrewSettings.asset");
            Set(crew, so => so.FindProperty("spareParts").objectReferenceValue = parts);

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: dane sieci, terenu i kopalni gotowe.");
        }

        // ---------- Połączenia ----------

        private static void CreateLink(string file, string displayName, TransportType transport, ResourceDefinition costResource,
            float costPerCell, float hoursPerCell, string material, float width, float lift, string description)
        {
            LinkDefinition link = LoadOrCreate<LinkDefinition>($"{Networks}/{file}.asset");
            Set(link, so =>
            {
                so.FindProperty("displayName").stringValue = displayName;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("transport").enumValueIndex = (int)transport;
                so.FindProperty("costResource").objectReferenceValue = costResource;
                so.FindProperty("costPerCell").floatValue = costPerCell;
                so.FindProperty("buildHoursPerCell").floatValue = hoursPerCell;
                so.FindProperty("refundOnRemove").floatValue = 0.5f;
                so.FindProperty("material").objectReferenceValue = Load<Material>($"{Materials}/{material}.mat");
                so.FindProperty("width").floatValue = width;
                so.FindProperty("lift").floatValue = lift;
            });
        }

        // ---------- Modele ----------

        /// <summary>Kopalnia: płyta, wieża wyciągowa z kołem, budka szybu i hałda rudy.</summary>
        private static GameObject CreateMinePrefab()
        {
            Material dark = Load<Material>($"{Materials}/M_DarkMetal.mat");
            Material steel = Load<Material>($"{Materials}/M_Steel.mat");
            Material metal = Load<Material>($"{Materials}/M_Metal.mat");
            Material accent = Load<Material>($"{Materials}/M_Accent.mat");

            var root = new GameObject("Mine");
            Part(root, PrimitiveType.Cube, "Base", new Vector3(0f, 0.15f, 0f), new Vector3(2.8f, 0.3f, 2.8f), Vector3.zero, dark);
            Part(root, PrimitiveType.Cube, "Shaft", new Vector3(0f, 0.8f, 0f), new Vector3(1.1f, 1.0f, 1.1f), Vector3.zero, metal);
            for (int i = 0; i < 4; i++)
            {
                float x = i % 2 == 0 ? -0.75f : 0.75f;
                float z = i < 2 ? -0.75f : 0.75f;
                Part(root, PrimitiveType.Cube, "Leg", new Vector3(x, 1.5f, z), new Vector3(0.16f, 2.4f, 0.16f), Vector3.zero, steel);
            }

            Part(root, PrimitiveType.Cube, "Top", new Vector3(0f, 2.75f, 0f), new Vector3(1.8f, 0.18f, 1.8f), Vector3.zero, steel);
            Part(root, PrimitiveType.Cylinder, "Wheel", new Vector3(0f, 3.2f, 0f), new Vector3(0.9f, 0.06f, 0.9f), new Vector3(0f, 0f, 90f), accent);
            Part(root, PrimitiveType.Sphere, "OrePile", new Vector3(0.85f, 0.35f, -0.85f), new Vector3(1.0f, 0.45f, 0.8f), Vector3.zero, dark);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Prefabs}/Mine.prefab");
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Part(GameObject root, PrimitiveType type, string name, Vector3 position, Vector3 scale, Vector3 euler, Material material)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            Object.DestroyImmediate(part.GetComponent<Collider>());
            part.transform.SetParent(root.transform, false);
            part.transform.localPosition = position;
            part.transform.localRotation = Quaternion.Euler(euler);
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
        }

        /// <summary>Warsztat: model kuchni (segment z oknami) z własnym, stalowoniebieskim pasem.</summary>
        private static GameObject CreateWorkshopPrefab()
        {
            string accentPath = $"{Materials}/M_AccentWorkshop.mat";
            var accent = Load<Material>(accentPath);
            if (accent == null)
            {
                AssetDatabase.CopyAsset($"{Materials}/M_AccentKitchen.mat", accentPath);
                accent = Load<Material>(accentPath);
            }

            accent.SetColor("_BaseColor", new Color(0.33f, 0.52f, 0.72f));
            EditorUtility.SetDirty(accent);

            var kitchenAccent = Load<Material>($"{Materials}/M_AccentKitchen.mat");
            GameObject contents = PrefabUtility.LoadPrefabContents($"{Prefabs}/Kitchen.prefab");
            contents.name = "Workshop";
            foreach (Renderer r in contents.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    if (mats[i] == kitchenAccent) mats[i] = accent;
                }

                r.sharedMaterials = mats;
            }

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(contents, $"{Prefabs}/Workshop.prefab");
            PrefabUtility.UnloadPrefabContents(contents);
            return prefab;
        }

        // ---------- Pomocnicze ----------

        /// <summary>
        /// Droga kolej na długich trasach (posterunek w górach): pierwsze 40 pól w normalnej cenie, każde dalsze
        /// ×6 materiałów i ×5 pracy. Krótkie tory (kopalnia → warsztat) bez zmian. Publiczne – do poprawki danych bez całego skryptu.
        /// </summary>
        public static void RailLongRoute()
        {
            var rail = AssetDatabase.LoadAssetAtPath<LinkDefinition>("Assets/Data/Networks/Rail.asset");
            if (rail == null) return;
            var so = new SerializedObject(rail);
            so.FindProperty("longRouteCells").intValue = 40;
            so.FindProperty("longRouteCostMultiplier").floatValue = 6f;
            so.FindProperty("longRouteHoursMultiplier").floatValue = 5f;
            so.FindProperty("description").stringValue =
                "Ruda z kopalni do warsztatu i urobek z dalekich wiertni do bazy (wagonik wozi wszystko). " +
                "Długa trasa jest droga i długo się buduje: każde pole ponad 40 kosztuje ×6 i wymaga ×5 pracy.";
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rail);
        }

        private static void SetModule(string file, System.Action<SerializedObject> change)
        {
            var module = Load<ModuleDefinition>($"{Modules}/{file}.asset");
            if (module == null)
            {
                Debug.LogWarning($"Mars Colony: brak modułu {file}.asset – pomijam.");
                return;
            }

            Set(module, change);
        }

        private static void SetAmounts(SerializedProperty list, params (ResourceDefinition resource, float amount)[] items)
        {
            list.arraySize = items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                SerializedProperty item = list.GetArrayElementAtIndex(i);
                item.FindPropertyRelative("resource").objectReferenceValue = items[i].resource;
                item.FindPropertyRelative("amount").floatValue = items[i].amount;
            }
        }

        private static void Set(Object asset, System.Action<SerializedObject> change)
        {
            if (asset == null) return;
            var so = new SerializedObject(asset);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
        }

        private static T Load<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = Load<T>(path);
            if (asset != null) return asset;
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
