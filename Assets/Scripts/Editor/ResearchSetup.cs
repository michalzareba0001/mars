using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Research;
using MarsColony.ResourceSystem;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Centrum badań naukowych i drzewko badań:
    ///  - budynek 6×6 na zewnątrz (kabel), obsługa 5 osób; poziom 2 i 3 dokładają piętro i miejsca (8, potem 12 osób),
    ///  - gałęzie: energia, tlen, woda, jedzenie, materiały, części – poziomy I/II/III: +3% / +5% / +10% produkcji,
    ///  - badania jednorazowe (np. +500 kg jedzenia) – po pierwszym poziomie gałęzi,
    ///  - dotychczasowe „Centrum badań” (części zamienne) nazywa się teraz „Laboratorium”.
    /// Tempo: poziom I = 150 osobo-soli (30 soli przy 5 osobach), II = 225 (45 soli), III = 300 (60 soli).
    /// Menu: Mars Colony → Dane: centrum badań naukowych. Można uruchomić ponownie – liczby zmieniasz potem w Inspektorze.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static class ResearchSetup
    {
        private const string ResearchFolder = "Assets/Data/Research";
        private static readonly float[] TierBonus = { 0.03f, 0.05f, 0.10f };
        private static readonly float[] TierWork = { 150f, 225f, 300f };

        [MenuItem("Mars Colony/Dane: centrum badań naukowych")]
        public static void Run()
        {
            ModuleModels.ScienceCenter();
            ScienceCenterModule();
            LevelVisualsSetup.RunFor("ScienceCenter");
            RenameLaboratory();

            List<ResearchDefinition> all = ResearchTree();
            SetupScene(all);
            SaveSystemSetup.RefreshRegistry(false);
            AssetDatabase.SaveAssets();
            Debug.Log($"Mars Colony: centrum badań naukowych gotowe ({all.Count} badań).");
        }

        // ---------- Budynek ----------

        private static void ScienceCenterModule()
        {
            const string path = "Assets/Data/Modules/ScienceCenter.asset";
            var definition = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(path);
            if (definition == null)
            {
                definition = ScriptableObject.CreateInstance<ModuleDefinition>();
                AssetDatabase.CreateAsset(definition, path);
            }

            ResourceDefinition materials = IndustrySetup.Res("Materials"), parts = IndustrySetup.Res("SpareParts");
            IndustrySetup.Edit(definition, so =>
            {
                so.FindProperty("displayName").stringValue = "Centrum badań naukowych";
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem. Naukowcy rozwijają drzewko badań: stałe premie do produkcji (+3%, +5%, +10%) " +
                    "i jednorazowe nagrody. Badanie wybierasz w panelu budynku. Obsługa do 5 osób, każdy poziom dokłada piętro " +
                    "i miejsca (8, potem 12 osób). Jedno na kolonię, od 8 mieszkańców.";
                so.FindProperty("footprint").vector2IntValue = new Vector2Int(6, 6);
                so.FindProperty("placement").enumValueIndex = (int)ModulePlacement.Freestanding;
                so.FindProperty("prefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Modules/ScienceCenter.prefab");
                so.FindProperty("buildHours").floatValue = 40f;
                so.FindProperty("priority").intValue = 40;
                IndustrySetup.SetAmounts(so.FindProperty("cost"), (materials, 8f), (parts, 3f));
                IndustrySetup.SetAmounts(so.FindProperty("consumption"), (IndustrySetup.Res("Energy"), 12f));
                IndustrySetup.SetAmounts(so.FindProperty("production"));
                IndustrySetup.SetAmounts(so.FindProperty("storage"));
                so.FindProperty("maxWorkers").intValue = 5;
                so.FindProperty("minWorkers").intValue = 1;
                so.FindProperty("staffTaskType").enumValueIndex = (int)TaskType.Research;
                so.FindProperty("researchCenter").boolValue = true;
                so.FindProperty("maxCount").intValue = 1;
                so.FindProperty("minPopulation").intValue = 8;
                so.FindProperty("canBreakDown").boolValue = true;
                so.FindProperty("maxHeightDifference").floatValue = 0.3f;
                so.FindProperty("overrideConnections").boolValue = true;
                SerializedProperty required = so.FindProperty("requiredConnections");
                required.arraySize = 1;
                required.GetArrayElementAtIndex(0).enumValueIndex = (int)TransportType.Cable;

                // Poziom 2: drugie piętro (8 osób), poziom 3: trzecie piętro z obserwatorium (12 osób).
                SerializedProperty upgrades = so.FindProperty("upgrades");
                upgrades.arraySize = 2;
                for (int i = 0; i < 2; i++)
                {
                    SerializedProperty item = upgrades.GetArrayElementAtIndex(i);
                    IndustrySetup.SetAmounts(item.FindPropertyRelative("cost"), (materials, i == 0 ? 6f : 10f), (parts, i == 0 ? 3f : 5f));
                    item.FindPropertyRelative("buildHours").floatValue = i == 0 ? 24f : 36f;
                    item.FindPropertyRelative("productionMultiplier").floatValue = 1f;
                    item.FindPropertyRelative("storageMultiplier").floatValue = 1f;
                    item.FindPropertyRelative("breakdownMultiplier").floatValue = i == 0 ? 0.75f : 0.5f;
                    item.FindPropertyRelative("effectMultiplier").floatValue = 1f;
                    item.FindPropertyRelative("activityMultiplier").floatValue = 0f;
                    item.FindPropertyRelative("extraBeds").intValue = 0;
                    item.FindPropertyRelative("extraVehicles").intValue = 0;
                    item.FindPropertyRelative("extraWorkers").intValue = i == 0 ? 3 : 7;
                }
            });

            // Centrum badań – dopiero gdy stoi cały przemysł: warsztat, garaż łazików, laboratorium i fabryka robotów.
            BuildMenuDataSetup.Set("ScienceCenter", BuildCategory.Production,
                ("Workshop", 1), ("RoverGarage", 1), ("ResearchCenter", 1), ("RobotFactory", 1));
        }

        /// <summary>Stare „Centrum badań” (części zamienne) – teraz „Laboratorium” (plik zostaje, więc zapisy działają).</summary>
        private static void RenameLaboratory()
        {
            IndustrySetup.Edit(IndustrySetup.Module("ResearchCenter"), so =>
            {
                so.FindProperty("displayName").stringValue = "Laboratorium";
                so.FindProperty("description").stringValue =
                    "Na zewnątrz – podłącz kablem. Laboratoria i drukarki 3D: z materiałów robią części zamienne " +
                    "(naprawy, ulepszenia, nowe budynki). Obsługa 1–2 osoby (inżynier +25%).";
            });
        }

        // ---------- Drzewko badań ----------

        private static List<ResearchDefinition> ResearchTree()
        {
            if (!AssetDatabase.IsValidFolder(ResearchFolder)) AssetDatabase.CreateFolder("Assets/Data", "Research");
            var all = new List<ResearchDefinition>();

            // Gałąź: (plik, nazwa gałęzi, zasób, nazwy poziomów I–III, opisy)
            Branch(all, "Energy", "Energia", "Energy",
                ("Ogniwa perowskitowe", "Cieńsze i wydajniejsze ogniwa paneli słonecznych."),
                ("Nadprzewodzące kable", "Mniejsze straty prądu w kablach i bateriach."),
                ("Inteligentna sieć", "Automatyka rozdziela prąd tam, gdzie jest potrzebny."));
            Branch(all, "Oxygen", "Tlen", "Oxygen",
                ("Katalizatory elektrolizy", "Lepsze elektrody generatora tlenu."),
                ("Membrany jonowe", "Czystszy tlen przy mniejszym zużyciu."),
                ("Tlen z CO₂", "Odzysk tlenu z marsjańskiej atmosfery."));
            Branch(all, "Water", "Woda", "Water",
                ("Filtry regolitu", "Ekstraktor oddziela więcej lodu z gruntu."),
                ("Podgrzewane wiertła", "Głębsze i szybsze wiercenie w zmarzlinie."),
                ("Zamknięty obieg wody", "Niemal cała woda wraca do obiegu."));
            Branch(all, "Food", "Jedzenie", "Food",
                ("Odmiany marsjańskie", "Rośliny lepiej znoszą słabe światło i zimno."),
                ("Uprawy hydroponiczne", "Więcej plonów z tej samej powierzchni."),
                ("Genetyka roślin", "Szybciej rosnące, odporne odmiany."));
            Branch(all, "Materials", "Materiały", "Materials",
                ("Spiekanie regolitu", "Warsztat odzyskuje więcej materiału z rudy."),
                ("Druk 3D z regolitu", "Mniej odpadów przy produkcji materiałów."),
                ("Nanokompozyty", "Lżejsze i mocniejsze materiały budowlane."));
            Branch(all, "Parts", "Części", "SpareParts",
                ("Precyzyjne frezowanie", "Laboratorium rzadziej psuje części przy produkcji."),
                ("Drukarki metalu", "Szybszy druk części zamiennych."),
                ("Stopy samonaprawcze", "Części, które same łatają drobne pęknięcia."));

            // Jednorazowe nagrody – po pierwszym poziomie gałęzi (nadmiar ponad magazyn przepada).
            OneTime(all, "Bonus_Food", "Konserwy z alg", "Jednorazowo: zapas konserw z hodowli alg.", "Food_1", 120f, ("Food", 500f));
            OneTime(all, "Bonus_Materials", "Recykling złomu", "Jednorazowo: odzysk materiałów ze złomu i wraków.", "Materials_1", 120f, ("Materials", 20f));
            OneTime(all, "Bonus_Parts", "Części z odzysku", "Jednorazowo: naprawione części ze zużytych maszyn.", "Parts_1", 120f, ("SpareParts", 10f));
            OneTime(all, "Bonus_Water", "Lód spod regolitu", "Jednorazowo: odkryte złoże lodu przy bazie.", "Water_1", 120f, ("Water", 300f));
            OneTime(all, "Bonus_Oxygen", "Kriogeniczne zbiorniki", "Jednorazowo: odzysk tlenu z rezerw kriogenicznych.", "Oxygen_1", 120f, ("Oxygen", 80f));
            return all;
        }

        private static void Branch(List<ResearchDefinition> all, string file, string branch, string resource,
            params (string name, string description)[] tiers)
        {
            ResearchDefinition previous = null;
            for (int i = 0; i < tiers.Length; i++)
            {
                ResearchDefinition r = Load($"{file}_{i + 1}");
                ResearchDefinition before = previous;
                int tier = i;
                Edit(r, so =>
                {
                    so.FindProperty("displayName").stringValue = $"{tiers[tier].name} ({Roman(tier + 1)})";
                    so.FindProperty("description").stringValue = tiers[tier].description;
                    so.FindProperty("branch").stringValue = branch;
                    so.FindProperty("tier").intValue = tier + 1;
                    so.FindProperty("workPersonSols").floatValue = TierWork[tier];
                    so.FindProperty("bonusResource").objectReferenceValue = IndustrySetup.Res(resource);
                    so.FindProperty("bonusPercent").floatValue = TierBonus[tier];
                    SetList(so.FindProperty("prerequisites"), before);
                    so.FindProperty("reward").arraySize = 0;
                });
                all.Add(r);
                previous = r;
            }
        }

        private static void OneTime(List<ResearchDefinition> all, string file, string name, string description, string after,
            float work, (string resource, float amount) reward)
        {
            ResearchDefinition r = Load(file);
            Edit(r, so =>
            {
                so.FindProperty("displayName").stringValue = name;
                so.FindProperty("description").stringValue = description;
                so.FindProperty("branch").stringValue = "Jednorazowe";
                so.FindProperty("tier").intValue = 1;
                so.FindProperty("workPersonSols").floatValue = work;
                so.FindProperty("bonusResource").objectReferenceValue = null;
                so.FindProperty("bonusPercent").floatValue = 0f;
                SetList(so.FindProperty("prerequisites"), Load(after));
                IndustrySetup.SetAmounts(so.FindProperty("reward"), (IndustrySetup.Res(reward.resource), reward.amount));
            });
            all.Add(r);
        }

        private static string Roman(int n) => n == 1 ? "I" : n == 2 ? "II" : "III";

        private static ResearchDefinition Load(string file)
        {
            string path = $"{ResearchFolder}/{file}.asset";
            var r = AssetDatabase.LoadAssetAtPath<ResearchDefinition>(path);
            if (r != null) return r;
            r = ScriptableObject.CreateInstance<ResearchDefinition>();
            AssetDatabase.CreateAsset(r, path);
            return r;
        }

        private static void Edit(Object target, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetList(SerializedProperty list, Object item)
        {
            list.arraySize = item != null ? 1 : 0;
            if (item != null) list.GetArrayElementAtIndex(0).objectReferenceValue = item;
        }

        // ---------- Scena ----------

        /// <summary>ResearchManager na scenie, podpięty do HUD i zapisu gry; centrum w menu budowy.</summary>
        private static void SetupScene(List<ResearchDefinition> all)
        {
            var manager = Object.FindAnyObjectByType<ResearchManager>(FindObjectsInactive.Include);
            if (manager == null)
            {
                var go = new GameObject("Research");
                manager = go.AddComponent<ResearchManager>();
                Undo.RegisterCreatedObjectUndo(go, "Research manager");
            }

            var so = new SerializedObject(manager);
            so.FindProperty("clock").objectReferenceValue = Object.FindAnyObjectByType<Simulation.SolClock>();
            so.FindProperty("resources").objectReferenceValue = Object.FindAnyObjectByType<ResourceManager>();
            so.FindProperty("modules").objectReferenceValue = Object.FindAnyObjectByType<ModuleSimulation>();
            SerializedProperty list = so.FindProperty("research");
            list.arraySize = all.Count;
            for (int i = 0; i < all.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = all[i];
            so.ApplyModifiedProperties();

            var hud = Object.FindAnyObjectByType<UI.GameHud>();
            if (hud != null)
            {
                var hudSo = new SerializedObject(hud);
                hudSo.FindProperty("research").objectReferenceValue = manager;
                SerializedProperty buildable = hudSo.FindProperty("buildableModules");
                ModuleDefinition center = IndustrySetup.Module("ScienceCenter");
                bool present = false;
                for (int i = 0; i < buildable.arraySize; i++) present |= buildable.GetArrayElementAtIndex(i).objectReferenceValue == center;
                if (!present && center != null)
                {
                    buildable.arraySize++;
                    buildable.GetArrayElementAtIndex(buildable.arraySize - 1).objectReferenceValue = center;
                }

                hudSo.ApplyModifiedProperties();
            }

            var save = Object.FindAnyObjectByType<SaveSystem.SaveManager>();
            if (save != null)
            {
                var saveSo = new SerializedObject(save);
                saveSo.FindProperty("research").objectReferenceValue = manager;
                saveSo.ApplyModifiedProperties();
            }

            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            EditorSceneManager.SaveScene(manager.gameObject.scene);
        }
    }
}
