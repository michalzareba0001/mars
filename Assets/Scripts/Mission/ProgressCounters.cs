using System;
using System.Collections.Generic;

namespace MarsColony.Mission
{
    /// <summary>
    /// Liczniki postępu dla celów misji (cel „CounterAtLeast”): systemy rejestrują pod nazwą funkcję zwracającą liczbę,
    /// np. „drones” – ile jest dronów, „sectors” – ile sektorów zeskanowano, „guests” – ilu gości w hotelu.
    /// Dzięki temu misje nie muszą znać każdego systemu z osobna.
    /// </summary>
    public static class ProgressCounters
    {
        private static readonly Dictionary<string, Func<float>> Counters = new Dictionary<string, Func<float>>();

        public static void Register(string key, Func<float> value)
        {
            if (!string.IsNullOrEmpty(key) && value != null) Counters[key] = value;
        }

        public static void Unregister(string key)
        {
            if (key != null) Counters.Remove(key);
        }

        /// <summary>Wartość licznika (0, gdy system nie istnieje).</summary>
        public static float Get(string key) =>
            key != null && Counters.TryGetValue(key, out Func<float> value) ? value() : 0f;
    }
}
