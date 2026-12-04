using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Coś, co załoga może rozebrać na materiały (wrak statku, pusta kapsuła).
    /// Zasoby wpadają do magazynu stopniowo, wraz z postępem pracy; na końcu obiekt znika i zwalnia pola.
    /// </summary>
    public class Salvageable : MonoBehaviour, IGridStatus
    {
        private static readonly List<Salvageable> ActiveItems = new List<Salvageable>();

        /// <summary>Wszystko, co czeka na rozbiórkę.</summary>
        public static IReadOnlyList<Salvageable> Active => ActiveItems;

        public string DisplayName { get; private set; }
        public RectInt Area { get; private set; }
        public bool IsWreck { get; private set; }
        public bool IsDone => hoursLeft <= 0f;
        public float Progress01 => hoursTotal > 0f ? 1f - hoursLeft / hoursTotal : 1f;
        public string StatusTitle => DisplayName;
        /// <summary>Ważność zadania rozbiórki (wrak i kapsuły – niska, rozbiórka zlecona przez gracza – wyższa).</summary>
        public float Priority { get; private set; } = 20f;
        /// <summary>Opis na pasku pod kursorem.</summary>
        private string statusLabel = "do rozbiórki na materiały";

        private BuildGrid grid;
        private ResourceManager resources;
        private List<ResourceAmount> yields;
        private List<RectInt> ownedCells;
        private float hoursTotal;
        private float hoursLeft;

        /// <param name="ownedCells">Pola, które obiekt zwolni po rozbiórce.</param>
        public void Init(string displayName, RectInt area, IEnumerable<RectInt> ownedCells, BuildGrid buildGrid,
            ResourceManager resourceManager, IEnumerable<ResourceAmount> yieldList, float hours, bool isWreck)
        {
            DisplayName = displayName;
            Area = area;
            grid = buildGrid;
            resources = resourceManager;
            yields = new List<ResourceAmount>(yieldList);
            this.ownedCells = new List<RectInt>(ownedCells);
            hoursTotal = hoursLeft = Mathf.Max(0.1f, hours);
            IsWreck = isWreck;
            ActiveItems.Add(this);
        }

        /// <summary>Zmienia ważność rozbiórki i opis (np. budynek rozbierany na polecenie gracza).</summary>
        public void Configure(float priority, string label)
        {
            Priority = priority;
            if (!string.IsNullOrEmpty(label)) statusLabel = label;
        }

        /// <summary>Praca astronauty (godziny już z bonusami).</summary>
        public void AddWork(float hours)
        {
            if (IsDone) return;
            float done = Mathf.Min(hours, hoursLeft);
            hoursLeft -= done;
            float share = done / hoursTotal;
            foreach (ResourceAmount a in yields) resources.Add(a.Resource, a.Amount * share);
            if (!IsDone) return;

            ActiveItems.Remove(this);
            foreach (RectInt cells in ownedCells) grid.Release(cells);
            Destroy(gameObject);
        }

        /// <summary>
        /// Zmniejsza to, co zostało do rozbiórki (materiały i czas pracy) – np. decyzja D1: rufa wraku zostaje jako pomnik.
        /// </summary>
        public void ScaleRemaining(float factor)
        {
            factor = Mathf.Clamp(factor, 0.05f, 1f);
            hoursLeft = Mathf.Max(0.01f, hoursLeft * factor);
        }

        /// <summary>Środek obiektu na mapie (np. miejsce na pomnik po rozbiórce wraku).</summary>
        public Vector3 Center => grid != null ? grid.AreaCenter(Area) : transform.position;

        public string GetStatusText() => $"{statusLabel} ({Mathf.FloorToInt(Progress01 * 100f)}%)";

        // ---------- Zapis gry ----------

        public SaveSystem.SalvageSave CaptureState()
        {
            var state = new SaveSystem.SalvageSave
            {
                name = DisplayName,
                label = statusLabel,
                priority = Priority,
                hoursTotal = hoursTotal,
                hoursLeft = hoursLeft
            };
            foreach (ResourceAmount a in yields)
            {
                if (a.Resource != null) state.yields.Add(new SaveSystem.AmountSave { resource = a.Resource.name, amount = a.Amount });
            }

            foreach (RectInt cells in ownedCells) state.cells.Add(new SaveSystem.CellRect(cells));
            return state;
        }

        /// <summary>Wczytanie zapisu: ile godzin rozbiórki jeszcze zostało (po Init).</summary>
        public void RestoreProgress(float left) => hoursLeft = Mathf.Clamp(left, 0.01f, hoursTotal);

        private void OnDestroy() => ActiveItems.Remove(this);
    }
}
