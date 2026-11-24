using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Schronienie przed burzą piaskową: biegiem do najbliższego budynku z dachem – hali na zewnątrz
    /// (szklarnia, warsztat...) albo bazy – i czekanie w środku, aż burza minie.
    /// Do bazy załoga zwykle idzie na czynność (sen, posiłek), to zadanie jest wtedy tylko zapasowe.
    /// </summary>
    public class ShelterTask : CrewTask
    {
        private readonly ModuleRuntime place;
        private readonly BuildGrid grid;
        private readonly CrewManager crew;

        public ShelterTask(ModuleRuntime place, BuildGrid grid, CrewManager crew)
        {
            this.place = place;
            this.grid = grid;
            this.crew = crew;
        }

        public ModuleRuntime Place => place;
        /// <summary>Czy schronienie jest w bazie (przejście korytarzem), a nie w hali na zewnątrz.</summary>
        public bool IsInBase => place != null && place.IsBaseSegment;

        // Move – bez wypadków przy pracy i bez premii specjalizacji.
        public override TaskType Type => TaskType.Move;
        public override string Title => place != null ? $"Schronienie przed burzą · {place.Definition.DisplayName}" : "Schronienie przed burzą";
        public override bool IsValid => place != null;
        /// <summary>Koniec, gdy burza minie (i nie nadciąga następna).</summary>
        public override bool IsComplete => !crew.MustTakeShelter;
        public override int MaxWorkers => 100;
        public override bool IsOutdoor => false;
        public override bool WorksInside => true;

        public override Vector3 GetWorkPosition(Vector3 from) =>
            IsInBase ? crew.GetBaseEntrance(from, place) : grid.GetApproachPoint(place.Area, from);

        public override Vector3 GetInsidePosition(Vector3 from) => grid.GetApproachPoint(place.Area, from);

        public override void DoWork(Astronaut astronaut, float workHours) { }
    }
}
