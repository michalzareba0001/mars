using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Cmentarz: miejsca na groby (w modelu ukryte obiekty „Grave01”, „Grave02”… – na poziomie 1 groby w ziemi,
    /// na poziomie 2 nisze w ścianie kolumbarium, na poziomie 3 nisze przy pawilonie pamięci). Każdy poziom daje
    /// 12 miejsc. Pochówek odsłania kolejne miejsce i zapamiętuje imię zmarłego. Działa dopiero zbudowany
    /// (ma ModuleRuntime); cmentarza z grobami nie da się rozebrać.
    /// </summary>
    public class Cemetery : MonoBehaviour
    {
        private static readonly List<Cemetery> AllCemeteries = new List<Cemetery>();

        public static IReadOnlyList<Cemetery> All => AllCemeteries;

        /// <summary>Ile miejsc daje każdy poziom cmentarza.</summary>
        public const int GravesPerLevel = 12;

        private readonly List<string> buried = new List<string>();
        private readonly List<GameObject> graves = new List<GameObject>();

        /// <summary>Imiona pochowanych (w kolejności pochówku).</summary>
        public IReadOnlyList<string> Buried => buried;
        /// <summary>Miejsca na obecnym poziomie (12 na poziom, najwyżej tyle, ile jest w modelu).</summary>
        public int Capacity
        {
            get
            {
                var module = GetComponent<ModuleRuntime>();
                int level = module != null ? module.Level : 1;
                return Mathf.Min(graves.Count, GravesPerLevel * level);
            }
        }
        public int FreeGraves => Mathf.Max(0, Capacity - buried.Count);
        /// <summary>Zbudowany (nie plac budowy, nie w rozbiórce).</summary>
        public bool IsReady => GetComponent<ModuleRuntime>() != null;

        public RectInt Area
        {
            get
            {
                var placed = GetComponent<PlacedBuilding>();
                return placed != null ? placed.Area : new RectInt();
            }
        }

        private void Awake()
        {
            // Groby i nisze mogą leżeć głębiej (nisze są w częściach „Level2”, „Level3”) – szukamy po nazwie i numerze.
            var found = new SortedDictionary<int, GameObject>();
            foreach (Transform t in GetComponentsInChildren<Transform>(true))
            {
                if (!t.name.StartsWith("Grave") || !int.TryParse(t.name.Substring(5), out int number)) continue;
                found[number] = t.gameObject;
            }

            foreach (GameObject grave in found.Values)
            {
                grave.SetActive(false);
                graves.Add(grave);
            }

            AllCemeteries.Add(this);
        }

        private void OnDestroy() => AllCemeteries.Remove(this);

        /// <summary>Najbliższy gotowy cmentarz z wolnym miejscem (null, gdy nie ma).</summary>
        public static Cemetery FindFree(Vector3 from)
        {
            Cemetery best = null;
            float bestDistance = float.MaxValue;
            foreach (Cemetery cemetery in AllCemeteries)
            {
                if (cemetery == null || !cemetery.IsReady || cemetery.FreeGraves <= 0) continue;
                float distance = Vector3.Distance(from, cemetery.transform.position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = cemetery;
                }
            }

            return best;
        }

        public void Bury(string name)
        {
            if (FreeGraves <= 0) return;
            buried.Add(name);
            graves[buried.Count - 1].SetActive(true);
        }

        /// <summary>Wczytanie zapisu: groby od razu na miejscu.</summary>
        public void RestoreGraves(IEnumerable<string> names)
        {
            foreach (string name in names) Bury(name);
        }
    }
}
