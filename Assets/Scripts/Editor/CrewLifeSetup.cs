using System.Collections.Generic;
using MarsColony.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MarsColony.EditorTools
{
    /// <summary>
    /// Akt III bez bezczynnego czekania na statki: „Pierwsza dostawa” i „Sześcioro” czekają w tle,
    /// a w międzyczasie są misje dla załogi – „Życie w bazie” (siłownia, pokój relaksu) i „Wieczory na Marsie”
    /// (taras widokowy, kino). Menu: Mars Colony → Dane: misje załogi (akt III) – dokłada tylko te zmiany
    /// do istniejących danych (bez przebudowy całej fabuły). Pełne generatory (MissionDataSetup, StorySetup) robią to samo.
    /// (Skrypt edytora – nie trafia do gry.)
    /// </summary>
    public static partial class StorySetup
    {
        /// <summary>Początek transmisji przy centrum kolonii – ARES-3 może jeszcze lecieć (pierwsza dostawa czeka w tle).</summary>
        private const string ColonyCenterOpening =
            "{us}, ARES-3 jest już w drodze – Sara, Piotr i Maria liczą dni do lądowania. Przy kilkunastu osobach rakieta " +
            "przestaje wystarczać jako serce bazy. Inżynierowie przysłali projekt centrum kolonii.";

        private const string OldColonyCenterOpening =
            "ARES-3 na miejscu – witajcie, Saro, Piotrze, Mario! {us}, przy kilkunastu osobach rakieta przestaje wystarczać " +
            "jako serce bazy. Inżynierowie przysłali projekt centrum kolonii.";

        /// <summary>Transmisje do misji załogi (akt III).</summary>
        private static List<StoryBeat> CrewLifeBeats(StorySpeaker earth)
        {
            return new List<StoryBeat>
            {
                OnMission("13a_CrewLife", "13a_CrewLife", 2f,
                    L(earth, "Lekarze programu przejrzeli wasze wyniki: mało ruchu, mało snu i coraz gorsze nastroje. Na Marsie " +
                             "mięśnie i kości słabną szybciej niż na Ziemi, a ciasna baza męczy głowę."),
                    L(earth, "Do przylotu ARES-3 macie trochę czasu – wykorzystajcie go. Siłownia i pokój relaksu to nie luksus, " +
                             "tylko część misji. Zdrowa i wypoczęta załoga pracuje lepiej.")),

                OnMission("16a_Evenings", "16a_Evenings", 1.5f,
                    L(earth, "Na Ziemi wszyscy pytają, jak wygląda zachód słońca na Marsie. Podobno niebieski – pokażcie go nam! " +
                             "Taras widokowy z teleskopem to miejsce, gdzie załoga odpocznie po zmianie, a my dostaniemy piękne zdjęcia."),
                    L(earth, "A jeśli starczy materiałów – kino. Wspólny seans to najlepszy sposób, żeby kilkanaście osób " +
                             "z różnych misji poczuło się jedną załogą.")),
            };
        }

        [MenuItem("Mars Colony/Dane: misje załogi (akt III)")]
        public static void SetupCrewLife()
        {
            MissionDefinition[] missions = MissionDataSetup.CrewLifeMissions();
            PlaceBefore(missions[0], "14_ColonyCenter");
            PlaceBefore(missions[1], "17_Spaceport");

            ReplaceStoryText("14_ColonyCenter", OldColonyCenterOpening, ColonyCenterOpening);
            ReplaceStoryText("19_ResearchCenter", "Odkąd przyleciała szóstka", "Odkąd ogłosiliśmy lot szóstki");

            var earth = AssetDatabase.LoadAssetAtPath<StorySpeaker>($"{Folder}/Speaker_MissionControl.asset");
            List<StoryBeat> beats = CrewLifeBeats(earth);

            // Dopisanie transmisji do listy na scenie (bez ruszania pozostałych).
            var manager = Object.FindAnyObjectByType<StoryManager>(FindObjectsInactive.Include);
            if (manager != null)
            {
                var so = new SerializedObject(manager);
                SerializedProperty list = so.FindProperty("beats");
                foreach (StoryBeat beat in beats)
                {
                    bool present = false;
                    for (int i = 0; i < list.arraySize; i++)
                        if (list.GetArrayElementAtIndex(i).objectReferenceValue == beat) present = true;
                    if (present) continue;

                    list.arraySize++;
                    list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = beat;
                }

                so.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
                EditorSceneManager.SaveScene(manager.gameObject.scene);
            }
            else Debug.LogWarning("Misje załogi: brak StoryManager na scenie – otwórz SampleScene");

            AssetDatabase.SaveAssets();
            Debug.Log("Mars Colony: misje załogi w akcie III gotowe (Życie w bazie, Wieczory na Marsie; dostawy czekają w tle).");
        }

        /// <summary>Podmiana fragmentu tekstu w wypowiedziach transmisji (teksty pisane i mówione).</summary>
        private static void ReplaceStoryText(string file, string from, string to)
        {
            var beat = AssetDatabase.LoadAssetAtPath<StoryBeat>($"{Folder}/{file}.asset");
            if (beat == null) return;

            var so = new SerializedObject(beat);
            SerializedProperty it = so.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType == SerializedPropertyType.String && it.stringValue.Contains(from))
                    it.stringValue = it.stringValue.Replace(from, to);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
