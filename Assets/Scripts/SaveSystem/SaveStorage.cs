using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.SaveSystem
{
    /// <summary>
    /// Sloty zapisu w PlayerPrefs (działa na PC, Androidzie i w przeglądarce – tam PlayerPrefs to IndexedDB).
    /// Każdy slot to dwa wpisy: krótki opis (do listy zapisów) i cała gra jako JSON.
    /// Gdy kiedyś zmienimy sposób przechowywania (np. chmura), wystarczy podmienić tę klasę.
    ///
    /// Uwaga na wersję WWW: przeglądarka daje na PlayerPrefs ok. 1 MB, stąd tylko 5 slotów + autozapis.
    /// </summary>
    public static class SaveStorage
    {
        public const string AutoSlot = "auto";
        public const int ManualSlotCount = 5;

        private const string DataPrefix = "MarsColony.Save.";
        private const string InfoPrefix = "MarsColony.SaveInfo.";

        /// <summary>Sloty ręczne: „1”…„5”.</summary>
        public static IEnumerable<string> ManualSlots
        {
            get
            {
                for (int i = 1; i <= ManualSlotCount; i++) yield return i.ToString();
            }
        }

        public static string SlotTitle(string slot) => slot == AutoSlot ? "Autozapis" : $"Zapis {slot}";

        public static bool Exists(string slot) => Safe(() => PlayerPrefs.HasKey(DataPrefix + slot), false);

        public static SaveInfo GetInfo(string slot)
        {
            string json = Safe(() => PlayerPrefs.GetString(InfoPrefix + slot, ""), "");
            if (string.IsNullOrEmpty(json) || !Exists(slot)) return null;
            try
            {
                return JsonUtility.FromJson<SaveInfo>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Zapis {slot}: uszkodzony opis slotu ({e.Message}).");
                return null;
            }
        }

        /// <summary>Najnowszy zapis (ręczny albo autozapis) – do „Kontynuuj”. Null, gdy nie ma żadnego.</summary>
        public static SaveInfo GetLatest()
        {
            SaveInfo latest = null;
            foreach (string slot in AllSlots())
            {
                SaveInfo info = GetInfo(slot);
                if (info != null && (latest == null || info.savedAt > latest.savedAt)) latest = info;
            }

            return latest;
        }

        public static IEnumerable<string> AllSlots()
        {
            yield return AutoSlot;
            foreach (string slot in ManualSlots) yield return slot;
        }

        /// <summary>Zapisuje grę w slocie. Zwraca false, gdy się nie udało (np. brak miejsca w przeglądarce).</summary>
        public static bool Write(string slot, SaveGame game, SaveInfo info, out string error)
        {
            error = "";
            try
            {
                string json = JsonUtility.ToJson(game);
                info.slot = slot;
                info.sizeBytes = json.Length;
                PlayerPrefs.SetString(DataPrefix + slot, json);
                PlayerPrefs.SetString(InfoPrefix + slot, JsonUtility.ToJson(info));
                PlayerPrefs.Save();
                return true;
            }
            catch (Exception e)
            {
                error = e.Message;
                Debug.LogError($"Nie udało się zapisać gry ({slot}): {e}");
                return false;
            }
        }

        public static SaveGame Read(string slot, out string error)
        {
            error = "";
            try
            {
                string json = PlayerPrefs.GetString(DataPrefix + slot, "");
                if (string.IsNullOrEmpty(json))
                {
                    error = "Ten slot jest pusty.";
                    return null;
                }

                var game = JsonUtility.FromJson<SaveGame>(json);
                if (game == null || game.version <= 0 || game.version > SaveGame.CurrentVersion)
                {
                    error = "Zapis pochodzi z innej wersji gry.";
                    return null;
                }

                return game;
            }
            catch (Exception e)
            {
                error = "Zapis jest uszkodzony.";
                Debug.LogError($"Nie udało się wczytać gry ({slot}): {e}");
                return null;
            }
        }

        public static void Delete(string slot)
        {
            Safe(() =>
            {
                PlayerPrefs.DeleteKey(DataPrefix + slot);
                PlayerPrefs.DeleteKey(InfoPrefix + slot);
                PlayerPrefs.Save();
                return true;
            }, false);
        }

        /// <summary>PlayerPrefs potrafi rzucić wyjątek (np. tryb prywatny przeglądarki) – wtedy gra działa dalej bez zapisu.</summary>
        private static T Safe<T>(Func<T> action, T fallback)
        {
            try
            {
                return action();
            }
            catch (Exception e)
            {
                Debug.LogWarning($"PlayerPrefs niedostępne: {e.Message}");
                return fallback;
            }
        }
    }
}
