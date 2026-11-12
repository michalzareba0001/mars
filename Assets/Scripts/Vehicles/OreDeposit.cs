using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Vehicles
{
    /// <summary>
    /// Złoże rudy na powierzchni (rumowisko skał bogatych w metale). Łaziki zabierają z niego rudę kursami;
    /// im mniej rudy, tym mniejsza kupka. Puste znika i zwalnia pola.
    /// Zajmuje pola siatki, więc nie da się na nim budować.
    /// </summary>
    public class OreDeposit : MonoBehaviour, IGridStatus
    {
        private static readonly List<OreDeposit> ActiveDeposits = new List<OreDeposit>();

        public static IReadOnlyList<OreDeposit> Active => ActiveDeposits;

        public RectInt Area { get; private set; }
        public float TonsLeft { get; private set; }
        public float TonsTotal { get; private set; }
        public bool IsEmpty => TonsLeft <= 0.001f;
        /// <summary>Ile łazików jedzie albo ładuje tutaj (żeby rozkładały się po złożach).</summary>
        public int Claims { get; set; }

        public string StatusTitle => "Złoże rudy";
        public string GetStatusText() => $"zostało {TonsLeft:0.#} t z {TonsTotal:0.#} t · zbierają łaziki z warsztatu";

        private BuildGrid grid;
        private Transform visual;

        public void Init(RectInt area, float tons, BuildGrid buildGrid)
        {
            Area = area;
            TonsLeft = TonsTotal = tons;
            grid = buildGrid;
            grid.Occupy(area, this);
            visual = transform.childCount > 0 ? transform.GetChild(0) : transform;
            ActiveDeposits.Add(this);
            RefreshVisual();
        }

        /// <summary>Zabiera do maxTons rudy; zwraca, ile faktycznie wzięto.</summary>
        /// <summary>Wczytanie zapisu: ile rudy zostało (po Init).</summary>
        public void RestoreTons(float left, float total)
        {
            TonsTotal = Mathf.Max(0.01f, total);
            TonsLeft = Mathf.Clamp(left, 0.01f, TonsTotal);
            RefreshVisual();
        }

        public float Take(float maxTons)
        {
            float taken = Mathf.Min(maxTons, TonsLeft);
            TonsLeft -= taken;
            if (IsEmpty)
            {
                ActiveDeposits.Remove(this);
                if (grid != null) grid.Release(Area);
                Destroy(gameObject);
            }
            else
            {
                RefreshVisual();
            }

            return taken;
        }

        private void RefreshVisual()
        {
            // Kupka maleje z ilością rudy (ale nie znika całkiem, póki coś zostało).
            float t = Mathf.Lerp(0.45f, 1f, TonsLeft / Mathf.Max(0.01f, TonsTotal));
            visual.localScale = new Vector3(1f, t, 1f) * Mathf.Lerp(0.8f, 1f, t);
        }

        private void OnDestroy() => ActiveDeposits.Remove(this);
    }
}
