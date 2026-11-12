using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Leczenie w łóżku ambulatorium: pacjent idzie do bazy, kładzie się i leży, aż wyzdrowieje.
    /// Ma opiekę (posiłki, mycie, sen), zdrowie mu nie spada. Leczenie idzie szybciej z obsługą ambulatorium
    /// (lekarz +40%), bez obsługi wolniej; bez prądu albo przy awarii – jak bez obsługi, tylko jeszcze wolniej.
    /// </summary>
    public class TreatmentTask : CrewTask
    {
        private readonly ModuleRuntime place;
        private readonly Astronaut patient;
        private readonly BuildGrid grid;
        private readonly CrewManager crew;

        public TreatmentTask(ModuleRuntime place, Astronaut patient, BuildGrid grid, CrewManager crew)
        {
            this.place = place;
            this.patient = patient;
            this.grid = grid;
            this.crew = crew;
        }

        public ModuleRuntime Place => place;
        public Astronaut Patient => patient;
        public override TaskType Type => TaskType.Rest;
        public override string Title => place != null && patient.Condition != null
            ? $"Leczenie: {patient.Condition.name} · {place.Definition.DisplayName}"
            : "Leczenie";
        public override string Progress => $"{Mathf.FloorToInt(patient.Recovery01 * 100f)}%";
        public override bool IsValid => place != null && patient != null && !patient.IsDead;
        public override bool IsComplete => !patient.IsPatient;
        public override bool IsOutdoor => false;
        public override bool WorksInside => true;

        public override Vector3 GetWorkPosition(Vector3 from) => crew.GetBaseEntrance(from, place);
        public override Vector3 GetInsidePosition(Vector3 from) => grid.GetApproachPoint(place.Area, from);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            MedicalSettings medical = crew.Medical;
            if (medical == null || workHours <= 0f) return;
            astronaut.CareInBed(workHours, medical.BedCarePerHour);
            astronaut.AddTreatment(workHours * crew.TreatmentSpeed(place));
        }
    }
}
