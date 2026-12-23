using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Mission;
using MarsColony.Vehicles;
using UnityEditor;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Łatwiejszy początek i budynki według scenariusza:
    ///  - robot z pierwszej rakiety (RobotSettings.startingRobots = 1),
    ///  - osobna misja „Roboty” (10a_Robots) zaraz po „Własnym przemyśle”,
    ///  - odsłanianie budynków w menu budowy: każdy budynek dostaje misję (ModuleDefinition.revealedBy), od której
    ///    jego karta pojawia się w menu. Domyślnie – pierwsza misja, która każe go zbudować; resztę ustala tabela niżej.
    /// Menu: Mars Colony → Dane: roboty i odsłanianie budynków. Można uruchomić ponownie.
    /// </summary>
    public static class ScenarioRevealSetup
    {
        private const string MissionFolder = "Assets/Data/Mission/Missions";
        private const string SettingsPath = "Assets/Data/Mission/MissionSettings.asset";

        /// <summary>Budynki, których żadna misja nie każe budować (albo każe za późno): plik budynku → plik misji ("" = od początku).</summary>
        private static readonly Dictionary<string, string> Manual = new Dictionary<string, string>
        {
            { "SolarPanels", "" },
            { "Greenhouse", "05_SecondMission" },     // jedzenie trzeba zacząć przed katastrofą (plony po ok. 30 solach)
            { "Cemetery", "" },                      // śmierć może zdarzyć się w każdej chwili
            { "RelaxRoom", "04_Kitchen" },           // pierwsze potrzeby załogi: odpoczynek
            { "Gym", "05_SecondMission" },
            { "WaterRecycler", "07_LifeSupport" },   // trzy miesiące samotności – oszczędzanie zasobów
            { "OxygenTank", "07_LifeSupport" },
            { "WaterTower", "07_LifeSupport" },
            { "Composter", "07_LifeSupport" },
            { "MushroomFarm", "07_LifeSupport" },
            { "ChickenCoop", "07_LifeSupport" },
            { "Storage", "10_Workshop" },
            { "Mine", "10_Workshop" },
            { "ScienceCenter", "10a_Robots" },       // misja mówi: po fabryce robotów odblokuje się centrum badań
            { "FoodStorage", "13_FirstDelivery" },   // „zrób wcześniej miejsce w magazynach”
            { "Cinema", "14_ColonyCenter" },
            { "ObservationDeck", "15_RoomForSix" },
            { "School", "31_FarTransport" },         // akt VI – pierwsze dziecko na Marsie
            { "Reactor", "31_FarTransport" },
            { "MountainMine", "31_FarTransport" },   // akt VI – bogate złoże rudy w górach        // akt VI – opcjonalny reaktor
            { "House", "40_Homes" }
        };

        [MenuItem("Mars Colony/Dane: roboty i odsłanianie budynków")]
        public static void Run()
        {
            SetupRobotsMission();
            SetupStartingRobot();
            AssignReveals();
            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: robot startowy, misja „Roboty” i odsłanianie budynków gotowe.");
        }

        private static void SetupRobotsMission()
        {
            MissionDefinition workshop = MissionDataSetup.WorkshopMission();
            MissionDefinition robots = MissionDataSetup.RobotsMission();
            var act2 = AssetDatabase.LoadAssetAtPath<ActDefinition>("Assets/Data/Mission/Acts/Act2.asset");
            Edit(robots, so => so.FindProperty("act").objectReferenceValue = act2);

            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>(SettingsPath);
            Edit(settings, so =>
            {
                SerializedProperty list = so.FindProperty("missions");
                var chain = new List<Object>();
                for (int i = 0; i < list.arraySize; i++)
                {
                    Object item = list.GetArrayElementAtIndex(i).objectReferenceValue;
                    if (item != robots) chain.Add(item);
                }

                int at = chain.IndexOf(workshop);
                chain.Insert(at >= 0 ? at + 1 : chain.Count, robots);
                list.arraySize = chain.Count;
                for (int i = 0; i < chain.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = chain[i];
            });
        }

        private static void Edit(Object target, System.Action<SerializedObject> change)
        {
            var so = new SerializedObject(target);
            change(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(target);
        }

        private static void SetupStartingRobot()
        {
            var robots = AssetDatabase.LoadAssetAtPath<RobotSettings>("Assets/Data/Vehicles/RobotSettings.asset");
            Edit(robots, so => so.FindProperty("startingRobots").intValue = 1);
        }

        private static void AssignReveals()
        {
            var settings = AssetDatabase.LoadAssetAtPath<MissionSettings>(SettingsPath);

            // Pierwsza misja, która każe zbudować dany budynek.
            var firstObjective = new Dictionary<ModuleDefinition, MissionDefinition>();
            foreach (MissionDefinition mission in settings.Missions)
            {
                if (mission == null) continue;
                foreach (ObjectiveSpec objective in mission.Objectives)
                {
                    if (objective.type == ObjectiveType.BuildModule && objective.module != null && !firstObjective.ContainsKey(objective.module))
                        firstObjective[objective.module] = mission;
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ModuleDefinition", new[] { "Assets/Data/Modules" }))
            {
                var module = AssetDatabase.LoadAssetAtPath<ModuleDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                MissionDefinition reveal = null;
                if (Manual.TryGetValue(module.name, out string file))
                {
                    if (!string.IsNullOrEmpty(file))
                    {
                        reveal = AssetDatabase.LoadAssetAtPath<MissionDefinition>($"{MissionFolder}/{file}.asset");
                        if (reveal == null) Debug.LogWarning($"Odsłanianie: brak misji {file} dla {module.name}.");
                    }
                }
                else
                {
                    // Bez misji z tym budynkiem (np. rakieta – nie ma jej w menu budowy) zostaje widoczny od początku.
                    firstObjective.TryGetValue(module, out reveal);
                }

                Edit(module, so => so.FindProperty("revealedBy").objectReferenceValue = reveal);
            }
        }
    }
}
