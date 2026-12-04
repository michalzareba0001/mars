using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Landing;
using UnityEngine;

namespace MarsColony.Hazards
{
    /// <summary>
    /// Pożar na mapie (np. po wybuchu zbiornika na kosmoporcie, po trzęsieniu): płonie, dopóki załoga go nie ugasi
    /// (zadanie „Gaszenie pożaru” na tablicy, maks. 3 osoby; rozkaz: zaznacz astronautów i wskaż ogień).
    /// Kto stoi blisko, traci zdrowie (gaszący mniej – mają skafandry). Ogień słabnie w trakcie gaszenia.
    /// </summary>
    public class FireSite : MonoBehaviour, IGridStatus, ICrewTaskTarget
    {
        private static readonly List<FireSite> AllFires = new List<FireSite>();
        public static IReadOnlyList<FireSite> All => AllFires;

        public RectInt Area { get; private set; }
        public float HoursTotal { get; private set; }
        public float HoursLeft { get; private set; }
        public bool IsOut => HoursLeft <= 0f;
        public float Strength01 => HoursTotal > 0f ? Mathf.Clamp01(HoursLeft / HoursTotal) : 0f;
        /// <summary>Grupa pożarów (np. „spaceport”) – menedżer sprawdza, czy cała grupa zgasła.</summary>
        public string Group { get; private set; }

        public string StatusTitle => "Pożar";
        public string GetStatusText() => $"płonie – do ugaszenia ({Mathf.FloorToInt((1f - Strength01) * 100f)}%) · zaznacz załogę i wskaż ogień";

        private FireTask task;
        private GameObject visual;
        private BuildGrid grid;
        private CrewManager crew;
        private float size;

        public FireTask Task => task;
        public CrewTask GetOrderTask() => task;

        public void Init(RectInt area, float hours, float visualSize, string group, BuildGrid buildGrid, CrewManager crewManager, RocketEffects effects)
        {
            Area = area;
            HoursTotal = HoursLeft = Mathf.Max(0.5f, hours);
            Group = group ?? "";
            grid = buildGrid;
            crew = crewManager;
            size = visualSize;
            task = new FireTask(this, grid);
            Vector3 center = grid.AreaCenter(area);
            transform.position = center;
            if (effects != null)
            {
                visual = effects.PersistentFire(center, visualSize);
                visual.transform.SetParent(transform, true);
            }

            AllFires.Add(this);
        }

        public void RestoreHours(float left) => HoursLeft = Mathf.Clamp(left, 0.01f, HoursTotal);

        /// <summary>Praca gaszącego (godziny z bonusami).</summary>
        public void Extinguish(float hours)
        {
            if (IsOut) return;
            HoursLeft = Mathf.Max(0f, HoursLeft - hours);
            if (!IsOut) return;
            AllFires.Remove(this);
            RocketEffects.SetFireStrength(visual, 0f);
            Destroy(gameObject, 8f); // dym jeszcze się rozwiewa
        }

        private void Update()
        {
            if (IsOut) return;
            RocketEffects.SetFireStrength(visual, Strength01);

            // Gorąco i dym: kto jest blisko ognia, traci zdrowie (gaszący – mniej, mają osłony).
            if (crew == null) return;
            float hours = Time.deltaTime > 0f ? crew.Clock.DeltaSols * 24f : 0f;
            if (hours <= 0f) return;
            Vector3 c = transform.position;
            float radius = 1.5f + size;
            foreach (Astronaut a in crew.Members)
            {
                if (a == null || a.IsDead || a.IsInside) continue;
                float d = Vector3.Distance(a.transform.position, c);
                if (d > radius) continue;
                bool fighting = task.Workers.Contains(a);
                a.Hurt((fighting ? 1f : 3f) * hours, "poparzenia w pożarze");
            }
        }

        private void OnDestroy() => AllFires.Remove(this);
    }

    /// <summary>Gaszenie pożaru: praca na zewnątrz, do 3 osób, bardzo ważna.</summary>
    public class FireTask : CrewTask
    {
        private readonly FireSite fire;
        private readonly BuildGrid grid;

        public FireTask(FireSite fire, BuildGrid grid)
        {
            this.fire = fire;
            this.grid = grid;
        }

        public override TaskType Type => TaskType.Repair;
        public override string Title => "Gaszenie pożaru";
        public override int MaxWorkers => 3;
        public override float BasePriority => 120f;
        public override bool IsValid => fire != null;
        public override bool IsComplete => fire == null || fire.IsOut;
        public override GameObject PriorityTarget => fire != null ? fire.gameObject : null;
        public override string Progress => fire != null ? $"{Mathf.FloorToInt((1f - fire.Strength01) * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(fire.Area, from, 1.2f);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(fire != null, fire != null ? fire.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => fire.Extinguish(workHours);
    }
}
