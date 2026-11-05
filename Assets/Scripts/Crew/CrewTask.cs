using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Zadanie dla astronauty: dokąd iść i co tam robić.
    /// Astronauta idzie do GetWorkPosition, a potem co klatkę wywołuje DoWork, aż IsComplete.
    /// </summary>
    public abstract class CrewTask
    {
        public abstract TaskType Type { get; }
        /// <summary>Opis dla gracza, np. „Budowa: Habitat”.</summary>
        public abstract string Title { get; }
        /// <summary>Kto przy tym pracuje.</summary>
        public List<Astronaut> Workers { get; } = new List<Astronaut>();
        /// <summary>Ile osób naraz może przy tym pracować (budowa – kilka, reszta – jedna).</summary>
        public virtual int MaxWorkers => 1;
        public bool IsFull => Workers.Count >= MaxWorkers;
        /// <summary>Czy cel zadania nadal istnieje.</summary>
        public virtual bool IsValid => true;
        public abstract bool IsComplete { get; }
        /// <summary>Ważność przy samodzielnym wyborze zadań (więcej = ważniejsze).</summary>
        public virtual float BasePriority => 50f;
        /// <summary>Np. „45%” – postęp do pokazania przy zadaniu.</summary>
        public virtual string Progress => "";

        public abstract Vector3 GetWorkPosition(Vector3 from);

        /// <summary>Praca na miejscu. workHours = godziny pracy już z bonusami.</summary>
        public abstract void DoWork(Astronaut astronaut, float workHours);
    }

    /// <summary>Idź w wskazane miejsce.</summary>
    public class MoveTask : CrewTask
    {
        private readonly Vector3 destination;
        private bool arrived;

        public MoveTask(Vector3 destination) => this.destination = destination;

        public override TaskType Type => TaskType.Move;
        public override string Title => "Idzie";
        public override bool IsComplete => arrived;
        public override Vector3 GetWorkPosition(Vector3 from) => destination;
        public override void DoWork(Astronaut astronaut, float workHours) => arrived = true;
    }

    /// <summary>Zbuduj moduł na placu budowy.</summary>
    public class BuildTask : CrewTask
    {
        private readonly ConstructionSite site;
        private readonly BuildGrid grid;

        public BuildTask(ConstructionSite site, BuildGrid grid)
        {
            this.site = site;
            this.grid = grid;
        }

        public ConstructionSite Site => site;
        public override TaskType Type => TaskType.Build;
        public override string Title => $"Budowa: {site.Definition.DisplayName}";
        public override bool IsValid => site != null;
        public override bool IsComplete => site == null || site.IsComplete;
        public override float BasePriority => 50f;
        public override int MaxWorkers => 3;
        public override string Progress => site != null ? $"{Mathf.FloorToInt(site.Progress01 * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(site.Area, from);
        public override void DoWork(Astronaut astronaut, float workHours) => site.AddWork(workHours);
    }

    /// <summary>Upraw: opieka nad modułem, który jej potrzebuje (szklarnia).</summary>
    public class TendTask : CrewTask
    {
        private readonly ModuleRuntime module;
        private readonly BuildGrid grid;

        public TendTask(ModuleRuntime module, BuildGrid grid)
        {
            this.module = module;
            this.grid = grid;
        }

        public ModuleRuntime Module => module;
        public override TaskType Type => TaskType.Tend;
        public override string Title => $"Uprawa: {module.Definition.DisplayName}";
        public override bool IsValid => module != null;
        public override bool IsComplete => module == null || module.IsCareFull;
        // Szklarnia bez opieki przestaje rosnąć – to pilniejsze niż budowa.
        public override float BasePriority => module != null && !module.HasCare ? 80f : 60f;
        public override string Progress => module != null ? $"{Mathf.RoundToInt(module.CareHours / module.CareCapacity * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(module.Area, from);
        public override void DoWork(Astronaut astronaut, float workHours) => module.AddCare(workHours);
    }

    /// <summary>Odpocznij w kwaterach (rakieta albo habitat). Kończy się, gdy astronauta jest wypoczęty.</summary>
    public class RestTask : CrewTask
    {
        private readonly ModuleRuntime quarters;
        private readonly BuildGrid grid;
        private readonly Astronaut owner;

        public RestTask(ModuleRuntime quarters, BuildGrid grid, Astronaut owner)
        {
            this.quarters = quarters;
            this.grid = grid;
            this.owner = owner;
        }

        public ModuleRuntime Quarters => quarters;
        public override TaskType Type => TaskType.Rest;
        public override string Title => $"Odpoczynek: {quarters.Definition.DisplayName}";
        public override bool IsValid => quarters != null;
        public override bool IsComplete => owner.Fatigue <= 0.5f;
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(quarters.Area, from);
        public override void DoWork(Astronaut astronaut, float workHours) => astronaut.Rest(workHours);
    }
}
