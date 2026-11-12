using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>Ciało niesione na cmentarz (widać skrzynię na plecach niosącego).</summary>
    public class BodyPackage : CargoPackage
    {
        public readonly Astronaut Body;

        public BodyPackage(Astronaut body) : base($"Ciało: {body.DisplayName}", new List<ResourceAmount>()) => Body = body;
    }

    /// <summary>
    /// Pochówek: astronauta podchodzi do ciała, przygotowuje je (pół godziny), niesie na cmentarz
    /// i tam przez 2 godziny kopie grób. Potem na cmentarzu pojawia się grób z nagrobkiem, a załoga
    /// dostaje trochę morale (pożegnanie). Dopóki ciało leży niepochowane, morale wszystkich spada.
    /// </summary>
    public class BurialTask : CrewTask
    {
        private readonly Astronaut body;
        private readonly BuildGrid grid;
        private readonly CrewManager crew;
        private float progress;

        public BurialTask(Astronaut body, BuildGrid grid, CrewManager crew)
        {
            this.body = body;
            this.grid = grid;
            this.crew = crew;
        }

        public Astronaut Body => body;
        /// <summary>Kto niesie ciało (null = leży na ziemi).</summary>
        public Astronaut Carrier { get; private set; }
        public bool IsCarried => Carrier != null;

        public override TaskType Type => TaskType.Unload;
        public override string Title => IsCarried ? $"Pochówek: {body.DisplayName} – niesie na cmentarz" : $"Pochówek: {body.DisplayName}";
        public override bool IsValid => body != null && !body.IsBuried && (IsCarried || Cemetery.FindFree(body.transform.position) != null);
        public override bool IsComplete => body == null || body.IsBuried;
        public override bool IsDoneFor(Astronaut astronaut) => IsComplete || (IsCarried && astronaut != Carrier);
        public override float BasePriority => 48f;
        public override GameObject PriorityTarget => body != null ? body.gameObject : null;
        public override string Progress => IsCarried ? $"{Mathf.FloorToInt(progress / BurialHours * 100f)}%" : "";

        private float BurialHours => crew.Medical != null ? crew.Medical.BurialHours : 2f;
        private float PickupHours => crew.Medical != null ? crew.Medical.PickupHours : 0.5f;

        private Cemetery TargetCemetery(Vector3 from) => Cemetery.FindFree(from);

        public override Vector3 GetWorkPosition(Vector3 from)
        {
            if (!IsCarried) return body.transform.position;
            Cemetery cemetery = TargetCemetery(from);
            return cemetery != null ? grid.GetApproachPoint(cemetery.Area, from) : from;
        }

        public override bool TryGetWorkTarget(out Vector3 point)
        {
            if (!IsCarried)
            {
                point = body.transform.position;
                return true;
            }

            Cemetery cemetery = TargetCemetery(Carrier.transform.position);
            point = cemetery != null ? cemetery.transform.position : default;
            return cemetery != null;
        }

        /// <summary>Po podniesieniu ciała astronauta idzie z nim na cmentarz.</summary>
        public override bool NeedsReposition(Vector3 from)
        {
            if (!IsCarried) return false;
            Vector3 target = GetWorkPosition(from);
            return new Vector2(target.x - from.x, target.z - from.z).magnitude > 2.5f;
        }

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            progress += workHours;
            if (!IsCarried)
            {
                if (progress < PickupHours) return;
                // Podnosi ciało – dalej niesie je na cmentarz (zadanie znika z tablicy, zostaje u niego).
                progress = 0f;
                Carrier = astronaut;
                body.SetBodyVisible(false);
                astronaut.Carry(new BodyPackage(body));
                return;
            }

            Cemetery cemetery = TargetCemetery(astronaut.transform.position);
            if (cemetery == null || progress < BurialHours) return;
            astronaut.DropPackage();
            Carrier = null;
            cemetery.Bury(body.DisplayName);
            body.MarkBuried();
            crew.OnBuried(body, cemetery);
        }

        /// <summary>Niosący zginął albo porzucił zadanie bez ciała – ciało leży tam, gdzie upadło.</summary>
        internal void DropAt(Vector3 position)
        {
            Carrier = null;
            progress = 0f;
            body.PlaceBody(position);
        }
    }
}
