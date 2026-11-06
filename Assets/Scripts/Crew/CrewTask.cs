using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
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

        /// <summary>
        /// Czy ten konkretny astronauta skończył swoją część (np. wziął już paczkę z kapsuły),
        /// nawet jeśli całe zadanie trwa dalej dla innych.
        /// </summary>
        public virtual bool IsDoneFor(Astronaut astronaut) => IsComplete;
        /// <summary>Ważność przy samodzielnym wyborze zadań (więcej = ważniejsze).</summary>
        public virtual float BasePriority => 50f;
        /// <summary>Czy praca jest na zewnątrz (w czasie burzy piaskowej zakazana).</summary>
        public virtual bool IsOutdoor => true;
        /// <summary>Np. „45%” – postęp do pokazania przy zadaniu.</summary>
        public virtual string Progress => "";

        public abstract Vector3 GetWorkPosition(Vector3 from);

        /// <summary>Pomocnik dla zadań przy obiekcie na siatce: środek jego obszaru.</summary>
        protected static bool Target(bool exists, RectInt area, BuildGrid grid, out Vector3 point)
        {
            point = exists ? grid.AreaCenter(area) : default;
            return exists;
        }

        /// <summary>
        /// Środek obiektu, przy którym astronauta pracuje (żeby się do niego odwrócić i majsterkować).
        /// False = nie ma takiego (np. zwykłe przejście).
        /// </summary>
        public virtual bool TryGetWorkTarget(out Vector3 point)
        {
            point = default;
            return false;
        }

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
        public override bool TryGetWorkTarget(out Vector3 point) => Target(site != null, site != null ? site.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => site.AddWork(workHours);
    }

    /// <summary>Ulepszenie modułu do następnego poziomu (praca jak przy budowie).</summary>
    public class UpgradeTask : CrewTask
    {
        private readonly ModuleRuntime module;
        private readonly BuildGrid grid;

        public UpgradeTask(ModuleRuntime module, BuildGrid grid)
        {
            this.module = module;
            this.grid = grid;
        }

        public ModuleRuntime Module => module;
        public override TaskType Type => TaskType.Build;
        public override string Title => $"Ulepszanie: {module.Definition.DisplayName} → poz. {module.Level + 1}";
        public override bool IsValid => module != null;
        public override bool IsComplete => module == null || !module.IsUpgrading;
        public override float BasePriority => 45f;
        public override int MaxWorkers => 3;
        public override bool IsOutdoor => module != null && module.Definition.Placement == ModulePlacement.Freestanding;
        public override string Progress => module != null ? $"{Mathf.FloorToInt(module.UpgradeProgress01 * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(module.Area, from);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(module != null, module != null ? module.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => module.AddUpgradeWork(workHours);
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
        public override bool IsOutdoor => module != null && module.Definition.Placement == ModulePlacement.Freestanding;
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(module.Area, from);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(module != null, module != null ? module.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => module.AddCare(workHours);
    }

    /// <summary>
    /// Czynność w bazie: sen, posiłek, prysznic, telewizja... Astronauta idzie do segmentu,
    /// wchodzi do środka i zaspokaja potrzebę. Kończy się, gdy potrzeba jest zaspokojona
    /// (ale nie wcześniej niż po minimalnym czasie, żeby nie skakał między pomieszczeniami).
    /// </summary>
    public class ActivityTask : CrewTask
    {
        private readonly ModuleRuntime place;
        private readonly ActivityOffer offer;
        private readonly BuildGrid grid;
        private readonly Astronaut owner;
        private readonly CrewManager crew;
        private float elapsedHours;

        public ActivityTask(ModuleRuntime place, ActivityOffer offer, BuildGrid grid, Astronaut owner, CrewManager crew)
        {
            this.place = place;
            this.offer = offer;
            this.grid = grid;
            this.owner = owner;
            this.crew = crew;
        }

        public ModuleRuntime Place => place;
        public NeedType Need => offer.activity.Need;
        /// <summary>Np. „je posiłek”.</summary>
        public string ActivityLabel => offer.Label;
        public override TaskType Type => TaskType.Rest;
        public override string Title => $"{Capitalize(offer.Label)} · {place.Definition.DisplayName}";
        public override bool IsValid => place != null;
        public override bool IsComplete => elapsedHours >= crew.Settings.MinActivityHours && owner.GetNeed(Need) >= 98f;
        public override bool IsOutdoor => false;
        /// <summary>
        /// Segmenty bazy są połączone – wystarczy dojść do najbliższego wejścia, dalej astronauta
        /// przechodzi w środku, bez skafandra.
        /// </summary>
        public override Vector3 GetWorkPosition(Vector3 from) => crew.GetBaseEntrance(from, place);

        /// <summary>Punkt przy samym segmencie – stąd astronauta wyjdzie, gdy skończy.</summary>
        public Vector3 GetPlacePosition(Vector3 from) => grid.GetApproachPoint(place.Area, from);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            elapsedHours += workHours;

            // Bez jedzenia nie ma posiłku, bez wody – prysznica.
            ResourceDefinition required = offer.activity.RequiredResource;
            if (required != null && crew.IsShortage(required)) return;

            // Ulepszony segment (np. kuchnia poziomu 2) – czynność idzie szybciej.
            float quality = offer.Quality * place.ActivityMultiplier;
            astronaut.RestoreNeed(Need, offer.activity.RestorePerHour * quality * workHours);
            astronaut.ChangeMorale(offer.activity.MoralePerHour * quality * workHours);
        }

        private static string Capitalize(string text) =>
            string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text.Substring(1);
    }
}

namespace MarsColony.Crew
{
    /// <summary>
    /// Rozładunek kapsuły: podejdź, wyjmij paczkę (PickupHours), a potem zanieś ją do rakiety (DeliverTask).
    /// Kilka osób może nosić naraz. Dla jednego astronauty zadanie kończy się, gdy ma paczkę w rękach.
    /// </summary>
    public class UnloadTask : CrewTask
    {
        private readonly SupplyCapsule capsule;
        private readonly BuildGrid grid;
        private readonly Dictionary<Astronaut, float> pickupProgress = new Dictionary<Astronaut, float>();

        public UnloadTask(SupplyCapsule capsule, BuildGrid grid)
        {
            this.capsule = capsule;
            this.grid = grid;
        }

        public SupplyCapsule Capsule => capsule;
        public override TaskType Type => TaskType.Unload;
        public override string Title => $"Rozładunek: {capsule.Definition.DisplayName}";
        public override bool IsValid => capsule != null;
        public override bool IsComplete => capsule == null || capsule.PackagesLeft <= 0;
        // Zapasy z kapsuł są potrzebne od razu – ważniejsze niż budowa.
        public override float BasePriority => 70f;
        public override int MaxWorkers => 3;
        public override string Progress => capsule != null ? $"zostało {capsule.PackagesLeft}" : "";

        public override bool IsDoneFor(Astronaut astronaut) => IsComplete || astronaut.CarriedPackage != null;

        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(capsule.Area, from, 0.5f);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(capsule != null, capsule != null ? capsule.Area : default, grid, out point);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            pickupProgress.TryGetValue(astronaut, out float progress);
            progress += workHours;
            if (progress < capsule.Definition.PickupHours)
            {
                pickupProgress[astronaut] = progress;
                return;
            }

            pickupProgress.Remove(astronaut);
            CargoPackage package = capsule.TakePackage();
            if (package != null) astronaut.Carry(package);
        }
    }

    /// <summary>Zanieś niesioną paczkę do rakiety – dopiero wtedy zasoby trafiają do magazynu.</summary>
    public class DeliverTask : CrewTask
    {
        private readonly CrewManager crew;
        private readonly Astronaut owner;
        private float progress;

        public DeliverTask(CrewManager crew, Astronaut owner)
        {
            this.crew = crew;
            this.owner = owner;
        }

        public override TaskType Type => TaskType.Unload;
        public override string Title => "Niesie paczkę do rakiety";
        public override bool IsComplete => owner.CarriedPackage == null;
        public override float BasePriority => 90f;
        public override bool IsOutdoor => false; // zanosi do rakiety, czyli do środka
        public override Vector3 GetWorkPosition(Vector3 from) => crew.GetStoragePoint(from);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            progress += workHours;
            if (progress >= crew.DeliverHours) crew.Deliver(astronaut.DropPackage());
        }
    }
}

namespace MarsColony.Crew
{
    /// <summary>
    /// Naprawa zepsutego modułu albo czyszczenie zapylonych paneli (oba to praca techniczna:
    /// inżynier ma bonus). Moduł wolnostojący = praca na zewnątrz, dokowany = w środku.
    /// </summary>
    public class RepairTask : CrewTask
    {
        private readonly ModuleRuntime module;
        private readonly BuildGrid grid;
        private readonly bool cleaning;
        private readonly CrewManager crew;

        public RepairTask(ModuleRuntime module, BuildGrid grid, bool cleaning, CrewManager crew)
        {
            this.module = module;
            this.grid = grid;
            this.cleaning = cleaning;
            this.crew = crew;
        }

        public ModuleRuntime Module => module;
        public bool IsCleaning => cleaning;
        public override TaskType Type => TaskType.Repair;
        public override string Title => $"{(cleaning ? "Czyszczenie" : "Naprawa")}: {module.Definition.DisplayName}";
        public override bool IsValid => module != null;
        public override bool IsComplete => module == null || (cleaning ? module.Dust <= 0f : !module.IsBroken);
        // Awaria to pilna sprawa, kurz może poczekać.
        public override float BasePriority => cleaning ? 45f : 85f;
        public override int MaxWorkers => 2;
        public override bool IsOutdoor => module != null && module.Definition.Placement == ModulePlacement.Freestanding;
        public override string Progress => module == null ? "" : cleaning
            ? $"zostało {module.CleanHoursLeft:0.#} h"
            : $"{Mathf.FloorToInt(module.RepairProgress01 * 100f)}%{(crew.HasSpareParts ? "" : ", bez części – wolniej")}";

        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(module.Area, from);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(module != null, module != null ? module.Area : default, grid, out point);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            if (cleaning)
            {
                module.AddCleaning(workHours);
                return;
            }

            // Naprawa zużywa części zamienne; bez nich idzie prowizorycznie i dużo wolniej.
            if (!module.IsBroken) return;
            module.AddRepair(workHours * crew.RepairSpeedMultiplier);
            if (!module.IsBroken) crew.UseSpareParts(); // tylko ten, kto skończył naprawę
        }
    }
}
