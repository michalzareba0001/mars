using System;
using System.Collections.Generic;
using MarsColony.Building;

namespace MarsColony.SaveSystem
{
    /// <summary>
    /// System, który sam zapisuje swój stan (drony, skany, Fundusze, hotel…). Rejestruje się w SaveExtensions,
    /// a SaveManager wywołuje go przy zapisie i wczytaniu – nie trzeba dopisywać pól do SaveGame dla każdego systemu.
    /// Stan to dowolny tekst (zwykle JSON z JsonUtility).
    /// </summary>
    public interface ISaveExtension
    {
        /// <summary>Stała nazwa w zapisie, np. „exploration”.</summary>
        string SaveKey { get; }

        /// <summary>Stan do zapisu. idOf – numer budynku w zapisie (-1 = brak).</summary>
        string Capture(Func<ModuleRuntime, int> idOf);

        /// <summary>Wczytanie (po budynkach, załodze i pojazdach). moduleOf – budynek o numerze z zapisu.</summary>
        void Restore(string state, Func<int, ModuleRuntime> moduleOf);
    }

    /// <summary>Rejestr systemów z własnym zapisem.</summary>
    public static class SaveExtensions
    {
        private static readonly List<ISaveExtension> Registered = new List<ISaveExtension>();

        public static IReadOnlyList<ISaveExtension> All => Registered;

        public static void Register(ISaveExtension extension)
        {
            if (extension != null && !Registered.Contains(extension)) Registered.Add(extension);
        }

        public static void Unregister(ISaveExtension extension) => Registered.Remove(extension);
    }

    /// <summary>Stan jednego systemu w zapisie.</summary>
    [Serializable]
    public class ExtensionSave
    {
        public string key;
        public string state;
    }
}
