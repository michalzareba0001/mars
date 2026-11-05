using System.Collections.Generic;
using MarsColony.Landing;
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
    public class Astronaut : MonoBehaviour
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
        public bool IsDead { get; private set; }
        /// <summary>Czy jest w środku kwatery (niewidoczny).</summary>
        public bool IsInside { get; private set; }
        public CrewTask CurrentTask { get; private set; }
        public IReadOnlyList<CrewTask> Queue => queue;
        /// <summary>Paczka z kapsuły, którą astronauta niesie do rakiety (null = ręce wolne).</summary>
        public CargoPackage CarriedPackage { get; private set; }

        /// <summary>Opis dla gracza, np. „Budowa: Habitat (45%)”.</summary>
        public string StatusText
        {
            get
            {
                if (IsDead) return "nie żyje";
                if (CurrentTask == null) return "czeka na zadanie";
                string progress = string.IsNullOrEmpty(CurrentTask.Progress) ? "" : $" ({CurrentTask.Progress})";
                string walking = phase == Phase.Moving && CurrentTask.Type != TaskType.Move ? "idzie → " : "";
                return walking + CurrentTask.Title + progress;
            }
        }

        private const float ArriveDistance = 0.35f;
        /// <summary>Z paczką astronauta idzie wolniej.</summary>
        private const float CarrySpeedFactor = 0.75f;

        private GameObject crate;
        private float nextIndoorWorkCheck;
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

            // Kolor pasa na skafandrze = kolor specjalizacji (materiał nr 2 w modelu).
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", specialization != null ? specialization.Color : Color.white);
            foreach (Renderer r in renderers)
            {
                if (r.sharedMaterials.Length > 2) r.SetPropertyBlock(block, 2);
            }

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

        // ---------- Rozkazy ----------

        /// <summary>Rozkaz gracza: przerwij obecne zadanie i zrób to teraz.</summary>
        public void OrderNow(CrewTask task)
        {
            if (IsDead || task == null) return;
            DropCurrentTask();
            StartTask(task, true);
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

            // Wyczerpany – odpoczywa niezależnie od rozkazów. Zmęczony – tylko gdy sam wybiera zadania.
            bool exhausted = Fatigue >= 100f;
            // Z paczką w rękach najpierw ją odnosi, odpoczynek później.
            bool tired = Fatigue >= crew.Settings.TiredThreshold && CarriedPackage == null;
            if ((exhausted || (tired && !orderedByPlayer)) && (CurrentTask == null || CurrentTask.Type != TaskType.Rest))
            {
                CrewTask rest = crew.CreateRestTask(this);
                if (rest != null)
                {
                    DropCurrentTask();
                    StartTask(rest, false);
                }
            }

            // Schowany przed burzą, ale wypoczęty – co jakiś czas sprawdza, czy jest praca w środku
            // (np. naprawa modułu dokowanego, uprawa w szklarni).
            if (crew.OutdoorBanned && CurrentTask != null && CurrentTask.Type == TaskType.Rest && !orderedByPlayer
                && Fatigue < crew.Settings.TiredThreshold && Time.time >= nextIndoorWorkCheck)
            {
                nextIndoorWorkCheck = Time.time + 1f;
                CrewTask indoorWork = crew.FindBoardTaskFor(this);
                if (indoorWork != null)
                {
                    DropCurrentTask();
                    StartTask(indoorWork, false);
                }
            }

            // Burza piaskowa: zakaz wyjść – przerywa pracę na zewnątrz i chowa się do kwatery.
            if (crew.OutdoorBanned && CurrentTask != null && CurrentTask.IsOutdoor)
            {
                DropCurrentTask();
                CrewTask shelter = crew.CreateRestTask(this);
                if (shelter != null) StartTask(shelter, false);
            }

            if (CurrentTask == null)
            {
                PickNextTask();
                if (CurrentTask == null) return;
            }

            switch (phase)
            {
                case Phase.Moving:
                    if (HasArrived()) BeginWork();
                    break;
                case Phase.Working:
                    float work = CurrentTask.Type == TaskType.Rest ? hours : hours * GetWorkSpeed(CurrentTask.Type);
                    CurrentTask.DoWork(this, work);
                    break;
            }
        }

        /// <summary>Szybkość pracy przy danym zadaniu (1 = normalnie).</summary>
        public float GetWorkSpeed(TaskType type)
        {
            float specialization = Specialization != null ? Specialization.GetMultiplier(type) : 1f;
            float fatigueFactor = Mathf.Lerp(1f, 0.5f, Fatigue / 100f);
            float moraleFactor = Mathf.Lerp(0.6f, 1.1f, Morale / 100f);
            return specialization * fatigueFactor * moraleFactor;
        }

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

            // Braki tlenu, wody, jedzenia odbierają zdrowie.
            Health -= crew.GetHealthLossPerHour() * hours;

            // Morale: kwatery, braki, obecność lekarza.
            Morale = Mathf.Clamp(Morale + crew.GetMoraleChangePerSol() * hours / 24f, 0f, 100f);

            if (Health <= 0f) Die();
        }

        /// <summary>Odpoczynek w kwaterach: spada zmęczenie, wraca zdrowie.</summary>
        public void Rest(float hours)
        {
            CrewSettings s = crew.Settings;
            Fatigue = Mathf.Max(0f, Fatigue - s.FatigueRecoveryPerRestHour * hours);
            if (crew.GetHealthLossPerHour() <= 0f)
            {
                Health = Mathf.Min(100f, Health + s.HealthRegenPerRestHour * crew.GetHealingMultiplier() * hours);
            }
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
            CurrentTask = task;
            orderedByPlayer = fromPlayer;
            SetInside(false);

            Vector3 target = task.GetWorkPosition(transform.position);
            if (NavMesh.SamplePosition(target, out NavMeshHit hit, 3f, NavMesh.AllAreas))
            {
                target = hit.position;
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

            // Odpoczynek odbywa się w środku kwatery.
            if (CurrentTask.Type == TaskType.Rest) SetInside(true);
        }

        private void FinishCurrentTask()
        {
            CurrentTask?.Workers.Remove(this);
            CurrentTask = null;
            orderedByPlayer = false;
            phase = Phase.Idle;
            SetInside(false);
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
