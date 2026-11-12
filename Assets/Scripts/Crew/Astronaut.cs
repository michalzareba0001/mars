using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using MarsColony.Vehicles;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Crew
{
    /// <summary>
    /// Jeden astronauta: chodzi po NavMesh, wykonuje zadania z własnej kolejki albo sam bierze je z tablicy
    /// zadań załogi, ma zdrowie, zmęczenie i morale (0–100).
    ///
    /// Szybkość pracy = bonus specjalizacji × zmęczenie (zmęczony wolniej) × morale (przygnębiony wolniej).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class Astronaut : MonoBehaviour, IRidePassenger
    {
        private enum Phase
        {
            Idle,
            Moving,
            Working
        }

        public string DisplayName { get; private set; }
        public SpecializationDefinition Specialization { get; private set; }
        public float Health { get; private set; } = 100f;
        public float Fatigue { get; private set; }
        public float Morale { get; private set; }
        /// <summary>Potrzeby 0–100 (100 = zaspokojona). Sen = 100 − zmęczenie.</summary>
        public float Food { get; private set; } = 80f;
        public float Hygiene { get; private set; } = 80f;
        public float Fun { get; private set; } = 80f;
        /// <summary>Gdzie ostatnio spał (wpływa na morale: ciasna rakieta vs sypialnia).</summary>
        public ModuleRuntime LastSleepPlace { get; private set; }
        /// <summary>Obecna czynność w bazie (null, gdy pracuje albo idzie).</summary>
        public ActivityTask CurrentActivity => CurrentTask as ActivityTask;
        public bool IsDead { get; private set; }
        /// <summary>Czy jest w środku kwatery (niewidoczny).</summary>
        public bool IsInside { get; private set; }
        public CrewTask CurrentTask { get; private set; }
        /// <summary>
        /// Budynek, do którego gracz przydzielił astronautę (szklarnia, warsztat) albo null.
        /// Przydzielony pracuje tam zamiast budować; przerywa tylko na potrzeby i rozkazy gracza.
        /// </summary>
        public ModuleRuntime Workplace { get; private set; }
        public IReadOnlyList<CrewTask> Queue => queue;
        /// <summary>Paczka z kapsuły, którą astronauta niesie do rakiety (null = ręce wolne).</summary>
        public CargoPackage CarriedPackage { get; private set; }

        /// <summary>Pracuje rękami przy obiekcie (budowa, naprawa, ulepszanie, uprawa) – do animacji majsterkowania.</summary>
        public bool IsWorkingWithHands => phase == Phase.Working && CurrentTask != null && !IsInside
                                          && (CurrentTask.Type == TaskType.Build || CurrentTask.Type == TaskType.Repair
                                              || CurrentTask.Type == TaskType.Tend);

        /// <summary>Opis dla gracza, np. „Budowa: Habitat (45%)”.</summary>
        public string StatusText
        {
            get
            {
                if (IsDead) return "nie żyje";
                if (CurrentTask == null) return "czeka na zadanie";
                string progress = string.IsNullOrEmpty(CurrentTask.Progress) ? "" : $" ({CurrentTask.Progress})";
                string walking = phase == Phase.Moving && CurrentTask.Type != TaskType.Move ? "idzie → " : "";
                float factor = MoraleFactor;
                string morale = factor < 0.95f ? $" · niskie morale (praca −{Mathf.RoundToInt((1f - factor) * 100f)}%)" : "";
                return walking + CurrentTask.Title + progress + morale;
            }
        }

        private const float ArriveDistance = 0.35f;
        /// <summary>Z paczką astronauta idzie wolniej.</summary>
        private const float CarrySpeedFactor = 0.75f;

        private GameObject crate;
        private float nextWorkCheck;
        private float nextRebalanceCheck;
        private float nextRepositionCheck;
        /// <summary>Co ile sekund astronauta sprawdza, czy nie przejść do zadania, którym nikt się nie zajmuje.</summary>
        private const float RebalanceInterval = 1f;
        /// <summary>Od tej wartości pilną czynność można przerwać dla innej krytycznej potrzeby.</summary>
        private const float SatisfiedEnough = 70f;
        /// <summary>Ile godzin pracy na miejscu ma „starczyć” przy planowaniu wyjścia na zewnątrz.</summary>
        private const float OutdoorWorkReserveHours = 4f;
        /// <summary>Potrzeba tak wysoka, że nie ma sensu jej już „dotankowywać” przed wyjściem.</summary>
        private const float AlreadyFull = 95f;
        /// <summary>Czynność rozpoczęta z potrzeby (nie przerywamy jej dla pracy, aż się skończy).</summary>
        private bool urgentActivity;
        private float baseSpeed;

        private readonly List<CrewTask> queue = new List<CrewTask>();
        private CrewManager crew;
        private NavMeshAgent agent;
        private Renderer[] renderers;
        private Phase phase;
        private bool orderedByPlayer;
        private float idleRetryTime;
        private SelectionMarker selectionMarker;

        public void Init(CrewManager crewManager, string displayName, SpecializationDefinition specialization,
            float startMorale, Material markerMaterial)
        {
            crew = crewManager;
            DisplayName = displayName;
            Specialization = specialization;
            Morale = startMorale;
            agent = GetComponent<NavMeshAgent>();
            baseSpeed = agent.speed;
            renderers = GetComponentsInChildren<Renderer>();
            name = "Astronauta: " + displayName;

            ApplySpecializationColor();

            selectionMarker = SelectionMarker.Create(transform, markerMaterial);

            // Skrzynka na plecach – widoczna, gdy astronauta niesie paczkę.
            crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Crate";
            Destroy(crate.GetComponent<Collider>());
            crate.transform.SetParent(transform, false);
            crate.transform.localPosition = new Vector3(0f, 1.15f, -0.5f);
            crate.transform.localScale = new Vector3(0.5f, 0.45f, 0.35f);
            if (renderers.Length > 0) crate.GetComponent<Renderer>().sharedMaterial = renderers[0].sharedMaterials[0];
            crate.SetActive(false);
        }

        /// <summary>Kolor specjalizacji: paski na ramionach i piersi (części modelu o nazwie „Accent…”).</summary>
        private void ApplySpecializationColor()
        {
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", Specialization != null ? Specialization.Color : Color.white);
            foreach (Renderer r in renderers)
            {
                if (r.name.StartsWith("Accent")) r.SetPropertyBlock(block);
                else if (r.sharedMaterials.Length > 2) r.SetPropertyBlock(block, 2); // stary model: materiał nr 2
            }
        }

        // ---------- Dzieci ----------

        /// <summary>Dziecko urodzone w kolonii: nie pracuje, tylko je, śpi, myje się i bawi.</summary>
        public bool IsChild { get; private set; }
        /// <summary>Ile soli „dorastania” już minęło (szkoła liczy szybciej).</summary>
        public float GrowthSols { get; private set; }

        /// <summary>Specjalizacja albo „Dziecko (dorasta 40%)” – do kart załogi.</summary>
        public string RoleText => IsChild
            ? $"Dziecko · dorasta {Mathf.FloorToInt(GrowthSols / crew.Settings.ChildGrowSols * 100f)}%"
            : Specialization != null ? Specialization.DisplayName : "";

        public Color RoleColor => !IsChild && Specialization != null ? Specialization.Color : new Color(0.75f, 0.85f, 1f);

        /// <summary>Robi z nowego astronauty dziecko (mniejszy model).</summary>
        internal void MakeChild(float scale)
        {
            IsChild = true;
            GrowthSols = 0f;
            transform.localScale = Vector3.one * scale;
            agent.speed = baseSpeed * 0.8f;
        }

        /// <summary>Dorastanie; zwraca true, gdy właśnie dorosło.</summary>
        internal bool Grow(float sols)
        {
            if (!IsChild || IsDead) return false;
            GrowthSols += sols;
            return GrowthSols >= crew.Settings.ChildGrowSols;
        }

        /// <summary>Dorosły członek kolonii z wylosowaną specjalizacją – od teraz pracuje jak inni.</summary>
        internal void GrowUp(SpecializationDefinition specialization)
        {
            IsChild = false;
            Specialization = specialization;
            transform.localScale = Vector3.one;
            agent.speed = baseSpeed * (CarriedPackage != null ? CarrySpeedFactor : 1f);
            ApplySpecializationColor();
        }

        /// <summary>Bierze paczkę z kapsuły.</summary>
        public void Carry(CargoPackage package)
        {
            CarriedPackage = package;
            crate.SetActive(package != null && !IsInside);
            agent.speed = baseSpeed * (package != null ? CarrySpeedFactor : 1f);
        }

        /// <summary>Oddaje niesioną paczkę (w rakiecie).</summary>
        public CargoPackage DropPackage()
        {
            CargoPackage package = CarriedPackage;
            Carry(null);
            return package;
        }

        public void SetSelected(bool selected) => selectionMarker.Show(selected && !IsDead);

        // ---------- Zapis gry ----------

        public SaveSystem.AstronautSave CaptureState()
        {
            var state = new SaveSystem.AstronautSave
            {
                name = DisplayName,
                specialization = Specialization != null ? Specialization.name : "",
                health = Health,
                fatigue = Fatigue,
                morale = Morale,
                food = Food,
                hygiene = Hygiene,
                fun = Fun,
                child = IsChild,
                growthSols = GrowthSols,
                position = transform.position,
                carrying = CarriedPackage != null,
                carriedFrom = CarriedPackage != null ? CarriedPackage.Source : ""
            };
            if (CarriedPackage != null)
            {
                foreach (ResourceAmount a in CarriedPackage.Items)
                {
                    if (a.Resource != null) state.carried.Add(new SaveSystem.AmountSave { resource = a.Resource.name, amount = a.Amount });
                }
            }

            return state;
        }

        /// <summary>Wczytanie zapisu: potrzeby, zdrowie i dorastanie (imię, specjalizację i „dziecko” ustawia AddMember).</summary>
        public void RestoreState(SaveSystem.AstronautSave state, CargoPackage carried)
        {
            Health = Mathf.Clamp(state.health, 1f, 100f);
            Fatigue = Mathf.Clamp(state.fatigue, 0f, 100f);
            Morale = Mathf.Clamp(state.morale, 0f, 100f);
            Food = Mathf.Clamp(state.food, 0f, 100f);
            Hygiene = Mathf.Clamp(state.hygiene, 0f, 100f);
            Fun = Mathf.Clamp(state.fun, 0f, 100f);
            if (IsChild) GrowthSols = Mathf.Max(0f, state.growthSols);
            if (carried != null) Carry(carried);
        }

        // ---------- Rozkazy ----------

        /// <summary>Rozkaz gracza: przerwij obecne zadanie i zrób to teraz.</summary>
        public void OrderNow(CrewTask task)
        {
            if (IsDead || task == null) return;
            DropCurrentTask();
            StartTask(task, true);
        }

        /// <summary>
        /// Zmiana przydziału (woła CrewManager). Bieżącą pracę z tablicy (np. budowę) astronauta porzuca
        /// od razu i idzie do nowego budynku; czynność w bazie i rozkaz gracza dokończy.
        /// </summary>
        internal void SetWorkplace(ModuleRuntime workplace)
        {
            if (Workplace == workplace) return;
            Workplace = workplace;
            if (IsDead || CurrentTask == null) return;

            if (CurrentTask is StaffTask)
            {
                DropCurrentTask();
                return;
            }

            if (workplace != null && !(CurrentTask is ActivityTask) && !orderedByPlayer && CarriedPackage == null)
            {
                DropCurrentTask();
            }
        }

        /// <summary>Dodaj zadanie na koniec własnej kolejki.</summary>
        public void Enqueue(CrewTask task)
        {
            if (!IsDead && task != null) queue.Add(task);
        }

        // ---------- Pętla ----------

        private void Update()
        {
            if (IsDead) return;

            float hours = crew.Clock.DeltaSols * 24f;
            UpdateStats(hours);
            if (IsDead) return;

            if (CurrentTask != null && (!CurrentTask.IsValid || CurrentTask.IsDoneFor(this)))
            {
                FinishCurrentTask();
            }

            HandleNeeds();

            if (CurrentTask == null)
            {
                PickNextTask();
                if (CurrentTask == null) return;
            }

            switch (phase)
            {
                case Phase.Moving:
                    if (ride != null) break; // czeka na łazik albo jedzie
                    if (HasArrived()) BeginWork();
                    break;
                case Phase.Working:
                    // Praca „w ruchu” (układanie kabla): gdy odjechała za daleko, przechodzi bliżej.
                    if (Time.time >= nextRepositionCheck && CurrentTask.NeedsReposition(transform.position))
                    {
                        nextRepositionCheck = Time.time + 2f;
                        WalkToWork();
                        break;
                    }

                    float work = CurrentTask.Type == TaskType.Rest ? hours : hours * GetWorkSpeed(CurrentTask.Type);
                    CurrentTask.DoWork(this, work);
                    break;
            }
        }

        /// <summary>
        /// Potrzeby i burza:
        ///  - wyczerpany (zmęczenie 100) – zawsze idzie spać,
        ///  - zmęczony albo potrzeba poniżej progu krytycznego – przerywa pracę, chyba że wykonuje rozkaz gracza,
        ///  - na zewnątrz (w skafandrze) próg jest niższy, a samo zmęczenie nie zawraca – inaczej do dalekich
        ///    budów nikt by nie doszedł,
        ///  - przed wyjściem do pracy na zewnątrz najpierw zaspokaja niskie potrzeby („tankuje” w bazie),
        ///  - czynność „z nudów” przerywa, gdy pojawi się praca (sprawdza co 1 s),
        ///  - w burzę porzuca pracę na zewnątrz i wraca do bazy.
        /// </summary>
        private void HandleNeeds()
        {
            CrewSettings s = crew.Settings;
            ActivityTask activity = CurrentActivity;

            // Pilna czynność (np. sen ze zmęczenia) – przerywamy ją tylko, gdy inna potrzeba spadnie
            // poniżej progu, a obecna jest już w miarę zaspokojona (wyspany, ale głodny → idzie jeść).
            // Próg 70, a nie „powyżej krytycznego” – inaczej przy kilku niskich potrzebach astronauta
            // biegałby między pomieszczeniami i niczego nie zaspokoił.
            if (activity != null && urgentActivity)
            {
                NeedType worst = GetMostUrgentNeed(out float worstValue);
                if (worst != activity.Need && worstValue < s.CriticalNeed && GetNeed(activity.Need) >= SatisfiedEnough
                    && (!orderedByPlayer || Fatigue >= 100f))
                {
                    ActivityTask next = crew.CreateActivity(this, worst);
                    if (next != null)
                    {
                        DropCurrentTask();
                        StartTask(next, false);
                        urgentActivity = true;
                        return;
                    }
                }
            }
            else
            {
                bool exhausted = Fatigue >= 100f;
                // Z paczką w rękach najpierw ją odnosi, potrzeby później.
                bool canInterrupt = exhausted || (!orderedByPlayer && CarriedPackage == null);
                NeedType urgent = GetMostUrgentNeed(out float value);
                // W hali na zewnątrz (szklarnia, warsztat) astronauta jest pod dachem – jak w bazie.
                bool outside = CurrentTask != null && CurrentTask.IsOutdoor && !IsInside;
                float critical = outside ? s.OutdoorCriticalNeed : s.CriticalNeed;
                bool tired = !outside && Fatigue >= s.TiredThreshold;
                if (canInterrupt && (exhausted || tired || value < critical))
                {
                    NeedType need = exhausted || (tired && value >= critical) ? NeedType.Sleep : urgent;
                    if (activity == null || activity.Need != need)
                    {
                        ActivityTask next = crew.CreateActivity(this, need);
                        if (next != null)
                        {
                            DropCurrentTask();
                            StartTask(next, false);
                            urgentActivity = true;
                            return;
                        }
                    }
                    else
                    {
                        urgentActivity = true;
                    }
                }
            }

            // Czynność „z nudów” – co sekundę sprawdza, czy jest jakaś praca (w burzę tylko w środku).
            activity = CurrentActivity;
            if (activity != null && !urgentActivity && !orderedByPlayer && Time.time >= nextWorkCheck)
            {
                nextWorkCheck = Time.time + 1f;
                CrewTask work = crew.FindBoardTaskFor(this);
                if (work != null && TryPrepareFor(work))
                {
                    return; // najpierw w bazie zaspokaja potrzeby, potem wyjdzie
                }

                if (work != null)
                {
                    DropCurrentTask();
                    StartTask(work, false);
                    return;
                }
            }

            // Podział pracy: pracujący sam z siebie przechodzi do zadania, którym nikt się nie zajmuje.
            if (CurrentTask != null && !orderedByPlayer && CarriedPackage == null && CurrentActivity == null
                && Time.time >= nextRebalanceCheck)
            {
                nextRebalanceCheck = Time.time + RebalanceInterval;
                CrewTask better = crew.FindBetterTaskFor(this);
                if (better != null && !TryPrepareFor(better))
                {
                    DropCurrentTask();
                    StartTask(better, false);
                    return;
                }
            }

            // Burza piaskowa: zakaz wyjść – przerywa pracę na zewnątrz i wraca do bazy.
            // (Kto już jest w środku hali – szklarni, warsztatu – zostaje i pracuje dalej.)
            if (crew.OutdoorBanned && CurrentTask != null && CurrentTask.IsOutdoor && !IsInside)
            {
                DropCurrentTask();
                CrewTask shelter = crew.CreateIdleActivity(this);
                if (shelter != null) StartTask(shelter, false);
            }
        }

        /// <summary>
        /// Przed pracą na zewnątrz: jeśli jakaś potrzeba jest niska, astronauta najpierw ją zaspokaja w bazie
        /// (czynność pilna – dokończy ją, zanim wyjdzie). Zwraca true, gdy zaczął takie przygotowanie.
        /// </summary>
        private bool TryPrepareFor(CrewTask work)
        {
            if (!work.IsOutdoor || CarriedPackage != null) return false;
            CrewSettings s = crew.Settings;

            // Wystarczy na drogę tam, kilka godzin pracy i powrót? Jeśli nie – najpierw w bazie do pełna.
            float hoursThere = Vector3.Distance(transform.position, work.GetWorkPosition(transform.position))
                               / Mathf.Max(0.1f, agent.speed) / Mathf.Max(0.01f, crew.Clock.SecondsPerGameHour);
            float tripHours = hoursThere * 2f + OutdoorWorkReserveHours;
            NeedType need = NeedType.Sleep;
            float worst = float.MaxValue;
            foreach (NeedType n in AllNeeds)
            {
                float now = GetNeed(n);
                if (now >= AlreadyFull) continue; // bardziej się nie da
                float afterTrip = now - DecayPerHour(n) * tripHours;
                bool tooLow = now < s.PrepareBeforeOutdoorNeed || afterTrip < s.OutdoorCriticalNeed;
                if (tooLow && afterTrip < worst)
                {
                    worst = afterTrip;
                    need = n;
                }
            }

            if (worst == float.MaxValue) return false;

            ActivityTask current = CurrentActivity;
            if (current != null && current.Need == need)
            {
                urgentActivity = true; // już to robi – niech dokończy
                return true;
            }

            ActivityTask prepare = crew.CreateActivity(this, need);
            if (prepare == null) return false;
            DropCurrentTask();
            StartTask(prepare, false);
            urgentActivity = true;
            return true;
        }

        public float GetNeed(NeedType need) => need switch
        {
            NeedType.Sleep => 100f - Fatigue,
            NeedType.Food => Food,
            NeedType.Hygiene => Hygiene,
            _ => Fun
        };

        /// <summary>Najniżej zaspokojona potrzeba (sen liczony jak inne).</summary>
        public NeedType GetMostUrgentNeed(out float value)
        {
            NeedType best = NeedType.Sleep;
            value = GetNeed(NeedType.Sleep);
            foreach (NeedType need in AllNeeds)
            {
                float v = GetNeed(need);
                if (v < value)
                {
                    value = v;
                    best = need;
                }
            }

            return best;
        }

        /// <summary>Jak szybko potrzeba spada poza bazą (sen – zmęczenie od pracy na zewnątrz).</summary>
        private float DecayPerHour(NeedType need)
        {
            CrewSettings s = crew.Settings;
            return need switch
            {
                NeedType.Sleep => s.FatiguePerWorkHour,
                NeedType.Food => s.FoodDecayPerHour,
                NeedType.Hygiene => s.HygieneDecayPerHour,
                _ => s.FunDecayPerHour
            };
        }

        public static readonly NeedType[] AllNeeds = { NeedType.Sleep, NeedType.Food, NeedType.Hygiene, NeedType.Fun };

        /// <summary>Czynność w bazie przywraca potrzebę. Sen dodatkowo leczy.</summary>
        public void RestoreNeed(NeedType need, float amount)
        {
            switch (need)
            {
                case NeedType.Sleep:
                    Rest(amount / Mathf.Max(0.01f, crew.Settings.FatigueRecoveryPerRestHour), amount);
                    if (CurrentActivity != null) LastSleepPlace = CurrentActivity.Place;
                    break;
                case NeedType.Food: Food = Mathf.Min(100f, Food + amount); break;
                case NeedType.Hygiene: Hygiene = Mathf.Min(100f, Hygiene + amount); break;
                default: Fun = Mathf.Min(100f, Fun + amount); break;
            }
        }

        /// <summary>Szybkość pracy przy danym zadaniu (1 = normalnie).</summary>
        public float GetWorkSpeed(TaskType type)
        {
            float specialization = Specialization != null ? Specialization.GetMultiplier(type) : 1f;
            float fatigueFactor = Mathf.Lerp(1f, 0.5f, Fatigue / 100f);
            return specialization * fatigueFactor * MoraleFactor;
        }

        /// <summary>Wpływ morale na pracę (budowa, naprawy, szklarnia, warsztat...).</summary>
        public float MoraleFactor => MoraleWorkFactor(Morale);

        /// <summary>
        /// Morale 60+ – pracuje normalnie (do +10% przy 100); poniżej 60 coraz gorzej, aż do połowy tempa przy 0.
        /// </summary>
        public static float MoraleWorkFactor(float morale) => morale >= 60f
            ? Mathf.Lerp(1f, 1.1f, (morale - 60f) / 40f)
            : Mathf.Lerp(0.5f, 1f, morale / 60f);

        // ---------- Statystyki ----------

        private void UpdateStats(float hours)
        {
            if (hours <= 0f) return;

            CrewSettings s = crew.Settings;
            float fatiguePerHour = phase switch
            {
                Phase.Working when CurrentTask?.Type == TaskType.Rest => 0f, // odpoczynek liczy Rest()
                Phase.Working => s.FatiguePerWorkHour,
                // Noszenie paczki męczy jak praca.
                Phase.Moving => CarriedPackage != null ? s.FatiguePerWorkHour : s.FatiguePerWalkHour,
                _ => s.FatiguePerIdleHour
            };
            Fatigue = Mathf.Clamp(Fatigue + fatiguePerHour * hours, 0f, 100f);

            // We śnie głód i brud narastają wolniej, a nuda wcale.
            bool sleeping = IsInside && CurrentActivity != null && CurrentActivity.Need == NeedType.Sleep;
            float decay = sleeping ? 0.5f : 1f;
            Food = Mathf.Max(0f, Food - s.FoodDecayPerHour * decay * hours);
            Hygiene = Mathf.Max(0f, Hygiene - s.HygieneDecayPerHour * decay * hours);
            if (!sleeping) Fun = Mathf.Max(0f, Fun - s.FunDecayPerHour * hours);

            // Braki tlenu, wody, jedzenia odbierają zdrowie.
            Health -= crew.GetHealthLossPerHour() * hours;

            // Morale: kwatery, braki, obecność lekarza.
            Morale = Mathf.Clamp(Morale + crew.GetMoraleChangePerSol(this) * hours / 24f, 0f, 100f);

            if (Health <= 0f) Die();
        }

        /// <summary>Sen: spada zmęczenie, wraca zdrowie (hours = czas snu, do leczenia).</summary>
        private void Rest(float hours, float fatigueRecovery)
        {
            CrewSettings s = crew.Settings;
            Fatigue = Mathf.Max(0f, Fatigue - fatigueRecovery);
            if (crew.GetHealthLossPerHour() <= 0f)
            {
                Health = Mathf.Min(100f, Health + s.HealthRegenPerRestHour * crew.GetHealingMultiplier() * hours);
            }
        }

        /// <summary>Leczenie poza snem (np. trening w siłowni). Nie działa, gdy załoga traci zdrowie przez braki.</summary>
        public void RestoreHealth(float amount)
        {
            if (amount <= 0f || crew.GetHealthLossPerHour() > 0f) return;
            Health = Mathf.Min(100f, Health + amount);
        }

        /// <summary>Jednorazowa zmiana morale (np. śmierć kolegi).</summary>
        public void ChangeMorale(float delta) => Morale = Mathf.Clamp(Morale + delta, 0f, 100f);

        private void Die()
        {
            Health = 0f;
            IsDead = true;
            DropCurrentTask();
            queue.Clear();
            Carry(null); // niesiona paczka przepada
            SetInside(false);
            agent.enabled = false;
            selectionMarker.Show(false);
            // Leży na ziemi.
            transform.rotation = Quaternion.Euler(-90f, transform.eulerAngles.y, 0f);
            transform.position += Vector3.up * 0.3f;
            crew.OnAstronautDied(this);
        }

        // ---------- Zadania ----------

        private void PickNextTask()
        {
            if (Time.time < idleRetryTime) return;

            CrewTask next = null;
            bool fromPlayer = false;
            while (queue.Count > 0 && next == null)
            {
                CrewTask candidate = queue[0];
                queue.RemoveAt(0);
                if (candidate.IsValid && !candidate.IsDoneFor(this))
                {
                    next = candidate;
                    fromPlayer = true;
                }
            }

            // Z paczką w rękach – najpierw zanieść ją do rakiety.
            if (next == null && CarriedPackage != null) next = crew.CreateDeliverTask(this);
            if (next == null) next = crew.FindTaskFor(this);
            if (next == null)
            {
                idleRetryTime = Time.time + 0.5f; // nie szukamy co klatkę
                return;
            }

            if (!fromPlayer && TryPrepareFor(next)) return;

            StartTask(next, fromPlayer);
        }

        private void StartTask(CrewTask task, bool fromPlayer)
        {
            // Rozkaz gracza do zajętego zadania: ktoś ustępuje miejsca.
            if (!task.Workers.Contains(this) && task.IsFull && task.Workers.Count > 0)
            {
                task.Workers[0].ReleaseTask(task);
            }

            if (!task.Workers.Contains(this)) task.Workers.Add(this);
            bool wasInside = IsInside;
            CurrentTask = task;
            orderedByPlayer = fromPlayer;
            urgentActivity = false;

            // Już w bazie i kolejna praca też w bazie – przechodzi korytarzem, bez wychodzenia.
            // (Z hali na zewnątrz, np. szklarni, do bazy trzeba przejść po terenie.)
            if (wasInside && insideBase && InBase(task))
            {
                EnterPlace(task);
                return;
            }

            SetInside(false);
            WalkToWork();
        }

        /// <summary>Idzie do miejsca pracy bieżącego zadania.</summary>
        private void WalkToWork()
        {
            Vector3 target = CurrentTask.GetWorkPosition(transform.position);
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                target = hit.position;
            }

            // Daleko? Jeśli jest wolny łazik transportowy – czeka na niego zamiast iść pieszo.
            if (ride == null && Time.time >= noRideUntil && crew.Transport != null && CarriedPackage == null)
            {
                RideRequest request = crew.Transport.RequestRide(this, target);
                if (request != null)
                {
                    ride = request;
                    if (agent.isOnNavMesh)
                    {
                        agent.isStopped = true;
                        agent.ResetPath();
                    }

                    phase = Phase.Moving;
                    return;
                }
            }

            if (!agent.isOnNavMesh || !agent.SetDestination(target))
            {
                // Nie da się tam dojść – oddajemy zadanie i chwilę czekamy.
                DropCurrentTask();
                idleRetryTime = Time.time + 2f;
                return;
            }

            agent.isStopped = false;
            phase = Phase.Moving;
        }

        private bool HasArrived()
        {
            if (agent.pathPending) return false;
            if (agent.pathStatus == NavMeshPathStatus.PathInvalid) return true;
            return agent.remainingDistance <= agent.stoppingDistance + ArriveDistance;
        }

        private void BeginWork()
        {
            phase = Phase.Working;
            agent.isStopped = true;
            agent.ResetPath();

            // Czynności i praca w segmentach odbywają się w środku bazy.
            if (CurrentTask.WorksInside)
            {
                EnterPlace(CurrentTask);
                return;
            }

            // Przy pracy odwraca się przodem do obiektu (budynku, kapsuły).
            if (CurrentTask.TryGetWorkTarget(out Vector3 target))
            {
                Vector3 look = target - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
            }
        }

        /// <summary>
        /// Wchodzi do bazy i przechodzi w środku do segmentu czynności. Niewidoczny przenosi się
        /// pod ten segment – stamtąd wyjdzie, gdy skończy.
        /// </summary>
        private void EnterPlace(CrewTask task)
        {
            SetInside(true);
            insideBase = InBase(task);
            Vector3 target = task.GetInsidePosition(transform.position);
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas)) agent.Warp(hit.position);
            agent.isStopped = true;
            agent.ResetPath();
            phase = Phase.Working;
        }

        /// <summary>Czy w środku jest w bazie (rakieta + segmenty), a nie w hali na zewnątrz.</summary>
        private bool insideBase;

        private static bool InBase(CrewTask task) => task is ActivityTask || (task is StaffTask staff && staff.IsInBase);

        private void FinishCurrentTask()
        {
            finishing = true;
            CancelRide();
            finishing = false;
            CurrentTask?.Workers.Remove(this);
            CurrentTask = null;
            orderedByPlayer = false;
            urgentActivity = false;
            phase = Phase.Idle;
            // Zostaje tam, gdzie jest (np. w bazie) – o wyjściu decyduje dopiero następne zadanie.
            if (agent.enabled && agent.isOnNavMesh) agent.isStopped = true;
        }

        /// <summary>Przerywa obecne zadanie (oddaje je innym, jeśli było z tablicy).</summary>
        private void DropCurrentTask()
        {
            FinishCurrentTask();
        }

        /// <summary>Ktoś inny przejmuje zadanie (np. rozkaz gracza dla innego astronauty).</summary>
        internal void ReleaseTask(CrewTask task)
        {
            queue.Remove(task);
            if (CurrentTask == task) FinishCurrentTask();
        }

        // ---------- Podwózka łazikiem transportowym ----------

        private RideRequest ride;
        private float noRideUntil;
        private bool riding;
        private bool finishing;

        /// <summary>Czy jedzie łazikiem (albo na niego czeka).</summary>
        public bool IsRiding => riding;

        Transform IRidePassenger.Transform => transform;

        void IRidePassenger.BoardRide()
        {
            riding = true;
            foreach (Renderer r in renderers) r.enabled = false;
            if (crate != null) crate.SetActive(false);
            if (selectionMarker != null) selectionMarker.Hidden = true;
            if (agent.isOnNavMesh) agent.ResetPath();
            agent.enabled = false; // łazik przesuwa astronautę
        }

        void IRidePassenger.LeaveRide(Vector3 at)
        {
            riding = false;
            ride = null;
            noRideUntil = Time.time + 3f;
            agent.enabled = true;
            agent.Warp(at);
            foreach (Renderer r in renderers) r.enabled = !IsInside;
            if (crate != null) crate.SetActive(!IsInside && CarriedPackage != null);
            if (selectionMarker != null) selectionMarker.Hidden = IsInside;
            if (!finishing && !IsDead && CurrentTask != null) WalkToWork(); // ostatni odcinek pieszo
        }

        void IRidePassenger.RideCancelled()
        {
            ride = null;
            noRideUntil = Time.time + 10f;
            if (!finishing && !IsDead && CurrentTask != null && phase == Phase.Moving) WalkToWork();
        }

        /// <summary>Rezygnuje z podwózki (inne zadanie); siedzący wysiada tam, gdzie jest łazik.</summary>
        private void CancelRide()
        {
            if (ride == null) return;
            RideRequest request = ride;
            ride = null;
            if (crew.Transport != null) crew.Transport.Cancel(request);
            if (riding) ((IRidePassenger)this).LeaveRide(transform.position);
        }

        private void SetInside(bool inside)
        {
            if (IsInside == inside) return;
            IsInside = inside;
            foreach (Renderer r in renderers) r.enabled = !inside;
            if (crate != null) crate.SetActive(!inside && CarriedPackage != null);
            if (selectionMarker != null) selectionMarker.Hidden = inside;
            // W środku nie blokuje przejścia innym.
            agent.obstacleAvoidanceType = inside ? ObstacleAvoidanceType.NoObstacleAvoidance : ObstacleAvoidanceType.HighQualityObstacleAvoidance;
        }
    }
}
