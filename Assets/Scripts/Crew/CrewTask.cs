using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.Networks;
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
        /// <summary>
        /// Obiekt, którego dotyczy zadanie (budynek, plac budowy, kabel, wrak) – gracz może go oznaczyć jako priorytet
        /// (CrewManager.SetPriority) i wtedy załoga i roboty zajmują się nim najpierw. null = zadania nie da się oznaczyć.
        /// </summary>
        public virtual GameObject PriorityTarget => null;
        /// <summary>Czy praca jest na zewnątrz (w czasie burzy piaskowej zakazana).</summary>
        public virtual bool IsOutdoor => true;
        /// <summary>Np. „45%” – postęp do pokazania przy zadaniu.</summary>
        public virtual string Progress => "";

        /// <summary>
        /// Czy praca odbywa się w środku bazy: astronauta wchodzi najbliższym wejściem (GetWorkPosition),
        /// znika i przechodzi korytarzem pod segment (GetInsidePosition), np. sen albo praca w szklarni.
        /// </summary>
        public virtual bool WorksInside => false;

        /// <summary>Miejsce pod segmentem, w którym astronauta „jest” w środku (stąd wyjdzie).</summary>
        public virtual Vector3 GetInsidePosition(Vector3 from) => GetWorkPosition(from);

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

        /// <summary>
        /// Czy astronauta powinien przejść bliżej pracy (np. układając kabel, idzie wzdłuż trasy).
        /// </summary>
        public virtual bool NeedsReposition(Vector3 from) => false;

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
        public override GameObject PriorityTarget => site != null ? site.gameObject : null;
        public override string Title => site != null ? $"Budowa: {site.Definition.DisplayName}" : "Budowa";
        public override bool IsValid => site != null;
        public override bool IsComplete => site == null || site.IsComplete;
        public override float BasePriority => 50f;
        public override int MaxWorkers => 3;
        public override string Progress => site != null ? $"{Mathf.FloorToInt(site.Progress01 * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(site.Area, from);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(site != null, site != null ? site.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => site.AddWork(workHours);
    }

    /// <summary>Układanie kabla, rury albo torów: astronauta idzie wzdłuż trasy, pole po polu.</summary>
    public class LinkBuildTask : CrewTask
    {
        /// <summary>Gdy układanie odjedzie dalej niż tyle metrów, astronauta przechodzi bliżej.</summary>
        private const float RepositionDistance = 4f;

        private readonly NetworkLink link;

        public LinkBuildTask(NetworkLink link) => this.link = link;

        public NetworkLink Link => link;
        public override TaskType Type => TaskType.Build;
        public override GameObject PriorityTarget => link != null ? link.gameObject : null;
        public override string Title => $"Układanie: {link.Definition.DisplayName}";
        public override bool IsValid => link != null;
        public override bool IsComplete => link == null || link.IsBuilt || link.IsDismantling;
        public override float BasePriority => 49f;
        public override int MaxWorkers => 2;
        public override string Progress => link != null ? $"{Mathf.FloorToInt(link.Progress01 * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => link.HeadPoint;

        public override bool TryGetWorkTarget(out Vector3 point)
        {
            point = link != null ? link.PointAhead(2f) : default;
            return link != null;
        }

        public override bool NeedsReposition(Vector3 from)
        {
            Vector3 head = link.HeadPoint;
            head.y = from.y;
            return Vector3.Distance(from, head) > RepositionDistance;
        }

        public override void DoWork(Astronaut astronaut, float workHours) => link.AddWork(workHours);
    }

    /// <summary>Rozbiórka kabla, rury albo torów: astronauta zwija trasę od końca, pole po polu.</summary>
    public class LinkDismantleTask : CrewTask
    {
        private const float RepositionDistance = 4f;

        private readonly NetworkLink link;

        public LinkDismantleTask(NetworkLink link) => this.link = link;

        public NetworkLink Link => link;
        public override TaskType Type => TaskType.Build;
        public override GameObject PriorityTarget => link != null ? link.gameObject : null;
        public override string Title => link != null ? $"Rozbiórka: {link.Definition.DisplayName}" : "Rozbiórka";
        public override bool IsValid => link != null;
        public override bool IsComplete => link == null || link.Progress01 <= 0f;
        public override float BasePriority => 46f;
        public override int MaxWorkers => 2;
        public override string Progress => link != null ? $"{Mathf.FloorToInt((1f - link.Progress01) * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => link.HeadPoint;

        public override bool TryGetWorkTarget(out Vector3 point)
        {
            point = link != null ? link.PointBehind(2f) : default;
            return link != null;
        }

        public override bool NeedsReposition(Vector3 from)
        {
            Vector3 head = link.HeadPoint;
            head.y = from.y;
            return Vector3.Distance(from, head) > RepositionDistance;
        }

        public override void DoWork(Astronaut astronaut, float workHours) => link.AddDismantleWork(workHours);
    }

    /// <summary>
    /// Rozbiórka na materiały: wrak, pusta kapsuła (najniższy priorytet – gdy nie ma innej pracy)
    /// albo budynek, który gracz kazał rozebrać (wyższy priorytet).
    /// </summary>
    public class SalvageTask : CrewTask
    {
        private readonly Salvageable target;
        private readonly BuildGrid grid;

        public SalvageTask(Salvageable target, BuildGrid grid)
        {
            this.target = target;
            this.grid = grid;
        }

        public Salvageable Salvage => target;
        public override TaskType Type => TaskType.Build;
        public override GameObject PriorityTarget => target != null ? target.gameObject : null;
        public override string Title => target != null ? $"Rozbiórka: {target.DisplayName}" : "Rozbiórka";
        public override bool IsValid => target != null;
        public override bool IsComplete => target == null || target.IsDone;
        public override float BasePriority => target != null ? target.Priority : 20f;
        public override int MaxWorkers => 3;
        public override string Progress => target != null ? $"{Mathf.FloorToInt(target.Progress01 * 100f)}%" : "";
        public override Vector3 GetWorkPosition(Vector3 from) => grid.GetApproachPoint(target.Area, from);
        public override bool TryGetWorkTarget(out Vector3 point) => Target(target != null, target != null ? target.Area : default, grid, out point);
        public override void DoWork(Astronaut astronaut, float workHours) => target.AddWork(workHours);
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
        public override GameObject PriorityTarget => module != null ? module.gameObject : null;
        public override string Title => module == null ? "Ulepszanie"
            : $"Ulepszanie: {module.Definition.DisplayName} → poz. {module.Level + 1}";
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
        public override string Title => module != null ? $"Uprawa: {module.Definition.DisplayName}" : "Uprawa";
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
    /// Stała praca w budynku z obsługą (szklarnia, warsztat) – tylko dla przydzielonych osób.
    /// Nie kończy się sama: astronauta pracuje, dopóki nie zawołają go potrzeby albo gracz go nie odwoła.
    /// Co klatkę melduje się w budynku – produkcja zależy od tego, ile osób jest na miejscu.
    /// W segmencie bazy praca jest w środku (astronauta znika jak przy śnie), w budynku na zewnątrz – obok.
    /// </summary>
    public class StaffTask : CrewTask
    {
        private readonly ModuleRuntime module;
        private readonly BuildGrid grid;
        private readonly CrewManager crew;

        public StaffTask(ModuleRuntime module, BuildGrid grid, CrewManager crew)
        {
            this.module = module;
            this.grid = grid;
            this.crew = crew;
        }

        public ModuleRuntime Module => module;
        public override TaskType Type => module != null ? module.Definition.StaffTaskType : TaskType.Tend;
        public override string Title => module != null ? $"Praca: {module.Definition.DisplayName}" : "Praca";
        public override bool IsValid => module != null;
        public override bool IsComplete => module == null;
        /// <summary>Kończy się dla astronauty, którego odwołano z tego budynku.</summary>
        public override bool IsDoneFor(Astronaut astronaut) => module == null || astronaut.Workplace != module;
        public override int MaxWorkers => module != null ? Mathf.Max(1, module.MaxWorkers) : 1;
        public override bool IsOutdoor => module != null && module.Definition.Placement == ModulePlacement.Freestanding;
        /// <summary>Praca w środku budynku (segment bazy albo hala na zewnątrz – szklarnia, warsztat).</summary>
        public override bool WorksInside => module != null;
        public override string Progress => module != null ? $"obsada {module.StaffPresent}/{module.MaxWorkers}" : "";

        /// <summary>Segment bazy: najbliższe wejście do bazy (dalej korytarzem); budynek na zewnątrz: jego drzwi.</summary>
        public override Vector3 GetWorkPosition(Vector3 from) =>
            module.IsBaseSegment ? crew.GetBaseEntrance(from, module) : grid.GetApproachPoint(module.Area, from);

        /// <summary>Czy to miejsce jest w bazie (przejście korytarzem bez wychodzenia na zewnątrz).</summary>
        public bool IsInBase => module != null && module.IsBaseSegment;

        public override Vector3 GetInsidePosition(Vector3 from) => grid.GetApproachPoint(module.Area, from);

        public override bool TryGetWorkTarget(out Vector3 point) => Target(module != null, module != null ? module.Area : default, grid, out point);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            if (crew.Clock.DeltaSols <= 0f) return; // pauza – meldunek zostaje z ostatniej klatki
            // Wydajność = specjalizacja (botanik w szklarni ×1,3) × morale, bez zmęczenia –
            // produkcja ma być stabilna i przewidywalna: tyle osób przydzielonych i pracujących, tyle plonów.
            // Morale też się liczy: przygnębiony pracownik daje mniej plonów (zmienia się powoli, więc plony są stabilne).
            float efficiency = (astronaut.Specialization != null ? astronaut.Specialization.GetMultiplier(Type) : 1f) * astronaut.MoraleFactor;
            module.ReportStaffWork(astronaut, efficiency, crew.Clock.TotalSols);
        }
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
        public override string Title => place != null ? $"{Capitalize(offer.Label)} · {place.Definition.DisplayName}" : Capitalize(offer.Label);
        public override bool IsValid => place != null;
        // Bez potrzebnego zasobu (np. brak jedzenia) czynność się kończy – inaczej załoga utknęłaby przy stole.
        public override bool IsComplete => crew.IsShortage(offer.activity.RequiredResource)
                                           || (elapsedHours >= crew.Settings.MinActivityHours && owner.GetNeed(Need) >= TargetNeed);

        /// <summary>Do ilu czynność podnosi potrzebę (chusteczki w rakiecie – tylko do 50).</summary>
        private float TargetNeed => offer.needCap > 0f ? Mathf.Min(98f, offer.needCap - 1f) : 98f;
        public override bool IsOutdoor => false;
        public override bool WorksInside => true;
        /// <summary>
        /// Segmenty bazy są połączone – wystarczy dojść do najbliższego wejścia, dalej astronauta
        /// przechodzi w środku, bez skafandra.
        /// </summary>
        public override Vector3 GetWorkPosition(Vector3 from) => crew.GetBaseEntrance(from, place);

        /// <summary>Punkt przy samym segmencie – stąd astronauta wyjdzie, gdy skończy.</summary>
        public override Vector3 GetInsidePosition(Vector3 from) => grid.GetApproachPoint(place.Area, from);

        public override void DoWork(Astronaut astronaut, float workHours)
        {
            elapsedHours += workHours;

            // Bez jedzenia nie ma posiłku, bez wody – prysznica.
            ResourceDefinition required = offer.activity.RequiredResource;
            if (required != null && crew.IsShortage(required)) return;

            // Ulepszony segment (np. kuchnia poziomu 2) – czynność idzie szybciej.
            float quality = offer.Quality * place.ActivityMultiplier;
            // Za mało miejsc (np. prysznice na 4 osoby, a w bazie 8) – kolejki, czynność idzie wolniej.
            if (offer.usersPerLevel > 0) quality *= crew.GetCrowdedSpeed(Need);
            float restore = offer.activity.RestorePerHour * quality * workHours;
            // Budynki socjalne (pokój relaksu, siłownia, kino...) – cała załoga szybciej odsypia zmęczenie.
            if (Need == NeedType.Sleep) restore *= crew.GetRestMultiplier();
            if (offer.needCap > 0f) restore = Mathf.Min(restore, Mathf.Max(0f, offer.needCap - astronaut.GetNeed(Need)));
            astronaut.RestoreNeed(Need, restore);
            astronaut.ChangeMorale(offer.activity.MoralePerHour * quality * workHours);
            if (offer.activity.HealthPerHour > 0f) astronaut.RestoreHealth(offer.activity.HealthPerHour * quality * workHours);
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
        private readonly CrewManager crew;
        private readonly Dictionary<Astronaut, float> pickupProgress = new Dictionary<Astronaut, float>();

        public UnloadTask(SupplyCapsule capsule, BuildGrid grid, CrewManager crew)
        {
            this.capsule = capsule;
            this.grid = grid;
            this.crew = crew;
        }

        public SupplyCapsule Capsule => capsule;
        public override TaskType Type => TaskType.Unload;
        public override GameObject PriorityTarget => capsule != null ? capsule.gameObject : null;
        public override string Title => $"Rozładunek: {capsule.Definition.DisplayName}";
        public override bool IsValid => capsule != null;
        public override bool IsComplete => capsule == null || capsule.PackagesLeft <= 0;
        // Budowa zlecona przez gracza ma pierwszeństwo – chyba że zapasy zaraz się skończą.
        public override float BasePriority => crew.SuppliesCritical ? 70f : 46f;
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
        public override GameObject PriorityTarget => module != null ? module.gameObject : null;
        public override string Title => $"{(cleaning ? "Czyszczenie" : "Naprawa")}: {(module != null ? module.Definition.DisplayName : "moduł")}";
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
