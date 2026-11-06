using System;
using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Dostawy z Ziemi co ok. 180 soli:
    ///  - ok. 40 soli przed terminem okazuje się, czy start się opóźni,
    ///  - statek ląduje na lądowisku, a gdy go nie ma (albo jest uszkodzone) – na wolnym miejscu obok bazy,
    ///  - przebieg: pierwsze dostawy według scenariusza (twarde, normalne, katastrofa), dalej losowanie
    ///    z tabeli szans zależnej od poziomu lądowiska,
    ///  - ładunek trafia do kontenera obok statku (załoga go rozładowuje), od 2. dostawy przylatują ludzie,
    ///  - twarde lądowanie niszczy część ładunku, katastrofa – większość, zabija część przybyszów
    ///    i uszkadza lądowisko; wrak stoi kilka soli.
    /// </summary>
    public class DeliveryManager : MonoBehaviour
    {
        private enum ShipPhase
        {
            None,
            Descending,
            Landed,
            Departing
        }

        private const float ShipStartHeight = 70f;
        private const int ShipSize = 5;
        private const int ContainerSize = 2;

        [SerializeField] private DeliverySettings settings;
        [SerializeField] private ColonySettings colony;
        [SerializeField] private SolClock clock;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private CrewManager crew;
        [Tooltip("Rakieta – jej wygląd posłuży jako statek z dostawą")]
        [SerializeField] private Rocket rocket;
        [Tooltip("Moduł lądowiska (tam ląduje dostawa)")]
        [SerializeField] private ModuleDefinition landingPadModule;
        [Tooltip("Rodzic kontenerów z ładunkiem (porządek w Hierarchy)")]
        [SerializeField] private Transform containersParent;

        /// <summary>Statek z dostawą wylądował (numer dostawy: 1, 2, 3...).</summary>
        public event Action<int> Arrived;

        /// <summary>Sol przylotu najbliższej dostawy (może się przesunąć przez opóźnienie).</summary>
        public int NextDeliverySol { get; private set; }
        /// <summary>Numer najbliższej dostawy (1 = pierwsza).</summary>
        public int NextDeliveryNumber => DeliveriesArrived + 1;
        public int DeliveriesArrived { get; private set; }
        public bool IsDelayed { get; private set; }
        public bool ShipInProgress => phase == ShipPhase.Descending;
        public LandingOutcome LastOutcome { get; private set; }
        public ModuleDefinition LandingPadModule => landingPadModule;

        private bool delayDecided;
        private ShipPhase phase;
        private GameObject ship;
        private Vector3 shipTarget;
        private RectInt shipArea;
        private bool shipOccupiesGrid;
        private ModuleRuntime landingPad;
        private float phaseStartTime;
        private double landedAtSol;
        private int nextNewcomer;

        private void Awake()
        {
            NextDeliverySol = colony.DeliverySol;
        }

        private void Update()
        {
            UpdateShip();
            if (phase != ShipPhase.None && phase != ShipPhase.Departing) return;

            DecideDelay();
            if (clock.TotalSols >= NextDeliverySol) StartLanding();
        }

        /// <summary>Do testów: najbliższa dostawa przyleci za podaną liczbę soli (bez losowania opóźnienia).</summary>
        public void ForceDeliveryIn(int sols)
        {
            NextDeliverySol = clock.CurrentSol + Mathf.Max(1, sols);
            delayDecided = true;
            MessageLog.Post($"(test) Dostawa przyleci w solu {NextDeliverySol}.", 5f);
        }

        /// <summary>Np. „twarde lądowanie 20%, katastrofa 5%” – dla danego poziomu lądowiska (0 = bez lądowiska).</summary>
        public string DescribeChances(int padLevel)
        {
            DeliverySettings.LandingChances c = settings.GetChances(padLevel);
            return $"twarde lądowanie {Percent(c.hard)}, katastrofa {Percent(c.catastrophe)}";
        }

        private static string Percent(float value) =>
            (value * 100f).ToString(value < 0.01f ? "0.#" : "0", System.Globalization.CultureInfo.InvariantCulture).Replace('.', ',') + "%";

        /// <summary>Poziom działającego lądowiska (0 = brak albo uszkodzone).</summary>
        public int GetPadLevel()
        {
            ModuleRuntime pad = FindLandingPad(true);
            return pad != null ? pad.Level : 0;
        }

        private void DecideDelay()
        {
            if (delayDecided || clock.CurrentSol < NextDeliverySol - settings.DelayDecisionSolsBefore) return;
            delayDecided = true;

            if (UnityEngine.Random.value < settings.DelayChance)
            {
                int delay = UnityEngine.Random.Range(settings.DelaySols.x, settings.DelaySols.y + 1);
                NextDeliverySol += delay;
                IsDelayed = true;
                MessageLog.Post($"Start dostawy nr {NextDeliveryNumber} przesunięty o {TextFormat.Sols(delay)} (problem z rakietą). " +
                                $"Nowy termin: sol {NextDeliverySol}. Racjonujcie zapasy.", 14f);
            }
            else
            {
                MessageLog.Post($"Dostawa nr {NextDeliveryNumber} wystartowała z Ziemi. Przylot: sol {NextDeliverySol}.", 10f);
            }
        }

        // ---------- Lądowanie ----------

        private void StartLanding()
        {
            RemoveShip();

            // Na sprawnym lądowisku, a bez niego – na wolnym, płaskim miejscu obok bazy.
            landingPad = FindLandingPad(true);
            if (landingPad != null)
            {
                shipArea = landingPad.Area;
                shipTarget = landingPad.transform.position;
            }
            else
            {
                shipArea = FindFreeArea(rocket.Footprint, ShipSize, 8, 30);
                shipTarget = grid.AreaCenter(shipArea);
                grid.Occupy(shipArea, this);
                shipOccupiesGrid = true;
            }

            ship = Instantiate(rocket.transform.Find("Visual").gameObject, shipTarget + Vector3.up * ShipStartHeight, Quaternion.identity);
            ship.name = $"Statek z dostawą nr {NextDeliveryNumber}";
            phase = ShipPhase.Descending;
            phaseStartTime = Time.unscaledTime;
            MessageLog.Post($"Statek z dostawą nr {NextDeliveryNumber} podchodzi do lądowania" +
                            (landingPad != null ? " na lądowisku!" : " – nie ma lądowiska, siada obok bazy!"), 6f);
        }

        private void UpdateShip()
        {
            if (ship == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - phaseStartTime) / settings.DescentSeconds);

            switch (phase)
            {
                case ShipPhase.Descending:
                    float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                    ship.transform.position = shipTarget + Vector3.up * (ShipStartHeight * (1f - eased));
                    if (t >= 1f) OnLanded();
                    break;
                case ShipPhase.Landed:
                    float stay = LastOutcome == LandingOutcome.Catastrophe ? settings.WreckSols : settings.StayOnGroundSols;
                    if (clock.TotalSols - landedAtSol < stay) break;
                    if (LastOutcome == LandingOutcome.Catastrophe)
                    {
                        // Wrak rozebrany – po prostu znika.
                        RemoveShip();
                        break;
                    }

                    phase = ShipPhase.Departing;
                    phaseStartTime = Time.unscaledTime;
                    ship.transform.rotation = Quaternion.identity;
                    break;
                case ShipPhase.Departing:
                    ship.transform.position = shipTarget + Vector3.up * (ShipStartHeight * t * t);
                    if (t >= 1f) RemoveShip();
                    break;
            }
        }

        private void OnLanded()
        {
            phase = ShipPhase.Landed;
            landedAtSol = clock.TotalSols;
            DeliveriesArrived++;
            int number = DeliveriesArrived;

            LastOutcome = DecideOutcome(number);
            ShowOutcome(LastOutcome);

            var report = new StringBuilder();
            report.Append(OutcomeHeadline(number, LastOutcome));

            // Ładunek: część może przepaść.
            float loss = LastOutcome switch
            {
                LandingOutcome.Hard => UnityEngine.Random.Range(settings.HardCargoLoss.x, settings.HardCargoLoss.y),
                LandingOutcome.Catastrophe => UnityEngine.Random.Range(settings.CatastropheCargoLoss.x, settings.CatastropheCargoLoss.y),
                _ => 0f
            };
            SpawnContainer(number, 1f - loss);
            if (loss > 0f) report.Append($" Zniszczone {Mathf.RoundToInt(loss * 100f)}% ładunku.");

            // Ludzie: od drugiej dostawy; w katastrofie część ginie.
            ArriveNewcomers(number, report);

            if (LastOutcome == LandingOutcome.Catastrophe)
            {
                crew.MoraleShock(settings.CatastropheMoraleLoss);
                if (landingPad != null && !landingPad.IsBroken)
                {
                    landingPad.BreakDown(settings.PadRepairHours);
                    report.Append(" Lądowisko uszkodzone – trzeba je naprawić.");
                }
            }

            report.Append(" Rozładujcie kontener.");

            // Następna dostawa za kolejne pół roku.
            NextDeliverySol += settings.IntervalSols;
            delayDecided = false;
            IsDelayed = false;

            MessageLog.Post(report.ToString(), 14f, true);
            Arrived?.Invoke(number);
        }

        private LandingOutcome DecideOutcome(int number)
        {
            if (number - 1 < settings.ScriptedOutcomes.Count) return settings.ScriptedOutcomes[number - 1];

            DeliverySettings.LandingChances chances = settings.GetChances(landingPad != null ? landingPad.Level : 0);
            float roll = UnityEngine.Random.value;
            if (roll < chances.catastrophe) return LandingOutcome.Catastrophe;
            if (roll < chances.catastrophe + chances.hard) return LandingOutcome.Hard;
            return LandingOutcome.Normal;
        }

        private static string OutcomeHeadline(int number, LandingOutcome outcome) => outcome switch
        {
            LandingOutcome.Hard => $"Dostawa nr {number}: twarde lądowanie!",
            LandingOutcome.Catastrophe => $"Dostawa nr {number}: KATASTROFA przy lądowaniu!",
            _ => $"Dostawa nr {number} wylądowała bezpiecznie."
        };

        /// <summary>
        /// Wygląd statku po lądowaniu: przechył przy twardym, leżący, ciemny wrak po katastrofie.
        /// Statek przechyla się / przewraca zawsze w stronę od bazy, żeby nie przecinał budynków.
        /// </summary>
        private void ShowOutcome(LandingOutcome outcome)
        {
            Vector3 away = shipTarget - rocket.transform.position;
            away.y = 0f;
            if (away.sqrMagnitude < 0.01f) away = Vector3.forward;
            // Obrót wokół osi X o kąt dodatni przechyla czubek statku do przodu, czyli w stronę „away”.
            Quaternion facingAway = Quaternion.LookRotation(away.normalized);
            if (outcome == LandingOutcome.Hard)
            {
                ship.transform.rotation = facingAway * Quaternion.Euler(12f, 0f, 0f);
            }
            else if (outcome == LandingOutcome.Catastrophe)
            {
                ship.transform.SetPositionAndRotation(shipTarget + Vector3.up * 1.2f, facingAway * Quaternion.Euler(78f, 0f, 0f));
                var block = new MaterialPropertyBlock();
                block.SetColor("_BaseColor", new Color(0.18f, 0.16f, 0.15f));
                foreach (Renderer r in ship.GetComponentsInChildren<Renderer>()) r.SetPropertyBlock(block);
            }
        }

        // ---------- Ładunek i ludzie ----------

        private void SpawnContainer(int number, float keep)
        {
            if (settings.ContainerLook == null || keep <= 0f) return;

            var cargo = new List<ResourceAmount>();
            foreach (ResourceAmount a in settings.Cargo)
            {
                if (a.Resource != null && a.Amount * keep > 0.01f) cargo.Add(new ResourceAmount(a.Resource, a.Amount * keep));
            }

            if (cargo.Count == 0) return;
            int packages = Mathf.Max(1, Mathf.RoundToInt(settings.CargoPackages * keep));
            CapsuleDefinition look = settings.ContainerLook;
            CapsuleDefinition definition = CapsuleDefinition.CreateRuntime($"Kontener z dostawy nr {number}", look.Color, look.Prefab,
                cargo, packages, look.PickupHours);

            RectInt area = FindFreeArea(shipArea, ContainerSize, 1, 12);
            Vector3 position = grid.AreaCenter(area);
            GameObject go = Instantiate(definition.Prefab, position, Quaternion.identity, containersParent);
            var container = go.GetComponent<SupplyCapsule>();
            if (container == null) container = go.AddComponent<SupplyCapsule>();
            container.BeginFall(definition, area, position, 0f, 0.01f, 0f);
            container.RemoveWhenEmpty(grid);
            grid.Occupy(area, container);
            NavObstacle.AddFor(go, grid, area);
        }

        private void ArriveNewcomers(int number, StringBuilder report)
        {
            if (number < settings.NewcomersFromDelivery || settings.NewcomersPerDelivery <= 0) return;

            var arrived = new List<string>();
            var died = new List<string>();
            for (int i = 0; i < settings.NewcomersPerDelivery; i++)
            {
                CrewSettings.CrewMember member = NextNewcomer();
                if (LastOutcome == LandingOutcome.Catastrophe && UnityEngine.Random.value < settings.CatastropheDeathChance)
                {
                    died.Add(member.name);
                    continue;
                }

                Vector3 offset = Quaternion.Euler(0f, i * 120f, 0f) * Vector3.forward * (ShipSize * 0.5f + 1f);
                crew.AddMember(member, shipTarget + offset);
                arrived.Add(member.name);
            }

            if (arrived.Count > 0) report.Append($" Przybywają: {string.Join(", ", arrived)}.");
            if (died.Count > 0)
            {
                report.Append($" Zginęli: {string.Join(", ", died)}.");
                crew.MoraleShock(crew.Settings.MoraleLossOnDeath * died.Count);
            }
        }

        private CrewSettings.CrewMember NextNewcomer()
        {
            IReadOnlyList<CrewSettings.CrewMember> pool = settings.Newcomers;
            if (pool.Count == 0) return new CrewSettings.CrewMember { name = $"Astronauta {nextNewcomer + 4}" };

            CrewSettings.CrewMember member = pool[nextNewcomer % pool.Count];
            if (nextNewcomer >= pool.Count) member.name += $" {nextNewcomer / pool.Count + 1}";
            nextNewcomer++;
            return member;
        }

        // ---------- Pomocnicze ----------

        /// <summary>Wolny, płaski kwadrat size×size w odległości minRing–maxRing pól od obszaru „around”.</summary>
        private RectInt FindFreeArea(RectInt around, int size, int minRing, int maxRing)
        {
            Vector2Int center = Vector2Int.RoundToInt(around.center);
            for (int ring = minRing; ring <= maxRing; ring++)
            {
                int reach = ring + Mathf.Max(around.width, around.height) / 2;
                for (int dx = -reach; dx <= reach; dx++)
                {
                    for (int dz = -reach; dz <= reach; dz++)
                    {
                        if (Mathf.Abs(dx) != reach && Mathf.Abs(dz) != reach) continue; // tylko obwód pierścienia
                        var area = new RectInt(center.x + dx - size / 2, center.y + dz - size / 2, size, size);
                        var padded = new RectInt(area.x - 1, area.y - 1, size + 2, size + 2);
                        if (grid.CanPlace(padded)) return area;
                    }
                }
            }

            // Awaryjnie: tuż obok rakiety (nie powinno się zdarzyć na normalnej mapie).
            return new RectInt(rocket.Footprint.xMax + 2, rocket.Footprint.yMin, size, size);
        }

        private void RemoveShip()
        {
            if (ship != null) Destroy(ship);
            ship = null;
            phase = ShipPhase.None;
            if (shipOccupiesGrid)
            {
                grid.Release(shipArea);
                shipOccupiesGrid = false;
            }
        }

        private ModuleRuntime FindLandingPad(bool working)
        {
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition == landingPadModule && (!working || !module.IsBroken)) return module;
            }

            return null;
        }
    }
}
