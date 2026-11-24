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
                body.PickUpBody();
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

    /// <summary>
    /// Wyniesienie ciała, gdy nie ma cmentarza: astronauta podchodzi do zmarłego (w budynku albo tuż przy bazie),
    /// przygotowuje ciało (jak przy pochówku), wynosi je poza bazę i kładzie na miejscu dla zmarłych – w rzędzie
    /// z innymi. Ciało czeka tam na cmentarz (wciąż obniża morale). Gdy cmentarz powstanie, zadanie znika,
    /// a ciało od razu trafia na cmentarz (BurialTask).
    /// </summary>
    public class CarryOutBodyTask : CrewTask
    {
        private readonly Astronaut body;
        private readonly CrewManager crew;
        private float progress;
        private Vector3? spot;

        public CarryOutBodyTask(Astronaut body, CrewManager crew)
        {
            this.body = body;
            this.crew = crew;
        }

        public Astronaut Body => body;
        /// <summary>Kto niesie ciało (null = jeszcze leży).</summary>
        public Astronaut Carrier { get; private set; }
        public bool IsCarried => Carrier != null;

        public override TaskType Type => TaskType.Unload;
        public override string Title => IsCarried ? $"Wynosi ciało: {body.DisplayName} – poza bazę" : $"Wynieś ciało: {body.DisplayName}";
        // Póki nikt nie niesie: tylko gdy nie ma gdzie pochować (wtedy lepiej od razu na cmentarz).
        public override bool IsValid => body != null && body.IsDead && !body.IsBuried
                                        && (IsCarried || Cemetery.FindFree(body.transform.position) == null);
        public override bool IsComplete => body == null || body.IsBuried || body.BodyLaidOut;
        public override bool IsDoneFor(Astronaut astronaut) => IsComplete || (IsCarried && astronaut != Carrier);
        public override float BasePriority => 47f;
        public override GameObject PriorityTarget => body != null ? body.gameObject : null;

        private float PickupHours => crew.Medical != null ? crew.Medical.PickupHours : 0.5f;

        /// <summary>Miejsce dla tego ciała – wybierane po podniesieniu (kolejne wolne w rzędzie).</summary>
        private Vector3 Spot => spot ??= crew.NextMorgueSpot(this);

        /// <summary>Zajęte już miejsce w rzędzie (gdy ciało jest w drodze) – inni niosący wybiorą kolejne.</summary>
        internal Vector3? ReservedSpot => IsCarried ? spot : null;

        public override Vector3 GetWorkPosition(Vector3 from) => IsCarried ? Spot : body.transform.position;

        public override bool TryGetWorkTarget(out Vector3 point)
        {
            point = IsCarried ? Spot : body.transform.position;
            return true;
        }

        /// <summary>Po podniesieniu idzie z ciałem na miejsce dla zmarłych.</summary>
        public override bool NeedsReposition(Vector3 from)
        {
            if (!IsCarried) return false;
            Vector3 target = Spot;
            return new Vector2(target.x - from.x, target.z - from.z).magnitude > 1.5f;
        }

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            if (!IsCarried)
            {
                progress += workHours;
                if (progress < PickupHours) return;
                progress = 0f;
                spot = null; // miejsce liczymy od nowa – kolejne wolne w rzędzie
                Carrier = astronaut;
                body.PickUpBody();
                astronaut.Carry(new BodyPackage(body));
                return;
            }

            // Doniósł – kładzie ciało na miejscu dla zmarłych.
            astronaut.DropPackage();
            Carrier = null;
            Vector3 place = Spot;
            Vector3 toBase = astronaut.transform.position - place;
            float yaw = toBase.sqrMagnitude > 0.01f ? Quaternion.LookRotation(new Vector3(toBase.x, 0f, toBase.z)).eulerAngles.y : 0f;
            body.LayOutBody(place, yaw);
            crew.OnBodyLaidOut(body);
        }

        /// <summary>Niosący zginął albo zadanie przepadło – ciało leży tam, gdzie upadło.</summary>
        internal void DropAt(Vector3 position)
        {
            Carrier = null;
            progress = 0f;
            spot = null;
            body.PlaceBody(position);
        }
    }
}
