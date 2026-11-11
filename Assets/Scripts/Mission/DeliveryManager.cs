using MarsColony.Audio;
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
    /// Statki z Ziemi: najpierw druga misja (ok. sola 30), potem dostawy co ok. 90 soli:
    ///  - ok. 40 soli przed terminem okazuje się, czy start się opóźni (nie dotyczy drugiej misji),
    ///  - statek ląduje na lądowisku, a gdy go nie ma (albo jest uszkodzone) – na wolnym miejscu obok bazy,
    ///  - przebieg: pierwsze statki według scenariusza (druga misja: katastrofa), dalej losowanie
    ///    z tabeli szans zależnej od poziomu lądowiska; scenariuszowe „normalnie” wymaga lądowiska,
    ///  - ładunek trafia do kontenera obok statku (załoga go rozładowuje), przylatują też ludzie,
    ///  - twarde lądowanie niszczy część ładunku, katastrofa – większość, zabija część przybyszów
    ///    i uszkadza lądowisko; wrak zostaje na miejscu, można go rozebrać na materiały.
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
        /// <summary>Długość leżącego wraku liczona od podstawy statku (pola).</summary>
        private const int WreckLength = 15;

        [SerializeField] private DeliverySettings settings;
        [SerializeField] private ColonySettings colony;
        [SerializeField] private SolClock clock;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private CrewManager crew;
        [SerializeField] private ResourceManager resources;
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
        /// <summary>Czy na tym lądowisku siada albo stoi statek (wtedy nie można go rozebrać).</summary>
        public bool IsPadInUse(ModuleRuntime pad) => pad != null && phase != ShipPhase.None && landingPad == pad;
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
        private Vector2Int fallDirection;
        private RectInt wreckArea;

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
            // Komunikaty dopiero po pierwszym solu (nie w trakcie lądowania naszej rakiety).
            if (delayDecided || clock.CurrentSol < 1 || clock.CurrentSol < NextDeliverySol - settings.DelayDecisionSolsBefore) return;
            delayDecided = true;

            if (NextDeliveryNumber >= settings.DelaysFromDelivery && UnityEngine.Random.value < settings.DelayChance)
            {
                int delay = UnityEngine.Random.Range(settings.DelaySols.x, settings.DelaySols.y + 1);
                NextDeliverySol += delay;
                IsDelayed = true;
                MessageLog.Post($"Start: {ShipName(NextDeliveryNumber)} przesunięty o {TextFormat.Sols(delay)} (problem z rakietą). " +
                                $"Nowy termin: sol {NextDeliverySol}. Racjonujcie zapasy.", 14f);
            }
            else
            {
                MessageLog.Post($"{ShipName(NextDeliveryNumber)} wystartował z Ziemi. Przylot: sol {NextDeliverySol}.", 10f);
            }
        }

        // ---------- Lądowanie ----------

        private void StartLanding()
        {
            RemoveShip();

            // Na sprawnym lądowisku, a bez niego – na wolnym, płaskim miejscu obok bazy.
            landingPad = FindLandingPad(true);
            LastOutcome = DecideOutcome(NextDeliveryNumber);
            if (landingPad != null)
            {
                // Statek (5×5) siada na środku płyty lądowiska (płyta może być większa).
                RectInt pad = landingPad.Area;
                shipArea = new RectInt(pad.x + (pad.width - ShipSize) / 2, pad.y + (pad.height - ShipSize) / 2,
                    Mathf.Min(ShipSize, pad.width), Mathf.Min(ShipSize, pad.height));
                shipTarget = landingPad.transform.position;
                fallDirection = AwayFromBase(shipArea);
            }
            else
            {
                shipArea = LastOutcome == LandingOutcome.Catastrophe
                    ? FindCrashSite()
                    : FindFreeArea(rocket.Footprint, ShipSize, ShipSize, 8, 30);
                if (LastOutcome != LandingOutcome.Catastrophe) fallDirection = AwayFromBase(shipArea);
                shipTarget = grid.AreaCenter(shipArea);
                grid.Occupy(shipArea, this);
                shipOccupiesGrid = true;
            }

            wreckArea = WreckRect(shipArea, fallDirection);

            ship = Instantiate(rocket.transform.Find("Visual").gameObject, shipTarget + Vector3.up * ShipStartHeight, Quaternion.identity);
            ship.name = ShipName(NextDeliveryNumber);
            phase = ShipPhase.Descending;
            phaseStartTime = Time.unscaledTime;
            MessageLog.Post($"{ShipName(NextDeliveryNumber)} podchodzi do lądowania" +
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
                    if (clock.TotalSols - landedAtSol < settings.StayOnGroundSols) break;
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

            ShowOutcome(LastOutcome);
            if (LastOutcome == LandingOutcome.Catastrophe)
            {
                LeaveWreck();
                GameSounds.Play(GameSound.Alarm);
            }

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
            if (LastOutcome == LandingOutcome.Catastrophe) report.Append(" Wrak i puste kapsuły można rozebrać na materiały.");

            // Następna dostawa za kolejne ok. 3 miesiące (IntervalSols).
            NextDeliverySol += settings.IntervalSols;
            delayDecided = false;
            IsDelayed = false;

            MessageLog.Post(report.ToString(), 14f, true);
            Arrived?.Invoke(number);
        }

        private LandingOutcome DecideOutcome(int number)
        {
            // Scenariusz; „normalnie” tylko na lądowisku – bez niego zwykłe losowanie (duże ryzyko).
            if (number - 1 < settings.ScriptedOutcomes.Count)
            {
                LandingOutcome scripted = settings.ScriptedOutcomes[number - 1];
                if (scripted != LandingOutcome.Normal || landingPad != null) return scripted;
            }

            DeliverySettings.LandingChances chances = settings.GetChances(landingPad != null ? landingPad.Level : 0);
            float roll = UnityEngine.Random.value;
            if (roll < chances.catastrophe) return LandingOutcome.Catastrophe;
            if (roll < chances.catastrophe + chances.hard) return LandingOutcome.Hard;
            return LandingOutcome.Normal;
        }

        private static string OutcomeHeadline(int number, LandingOutcome outcome) => outcome switch
        {
            LandingOutcome.Hard => $"{ShipName(number)}: twarde lądowanie!",
            LandingOutcome.Catastrophe => $"{ShipName(number)}: KATASTROFA przy lądowaniu!",
            _ => $"{ShipName(number)}: bezpieczne lądowanie."
        };

        /// <summary>Pierwszy statek to druga misja, kolejne to dostawy.</summary>
        private static string ShipName(int number) => number <= 1 ? "Statek drugiej misji" : $"Dostawa nr {number - 1}";

        /// <summary>
        /// Wygląd statku po lądowaniu: przechył przy twardym, leżący, ciemny wrak po katastrofie.
        /// Statek przechyla się / przewraca zawsze w stronę od bazy, żeby nie przecinał budynków.
        /// </summary>
        private void ShowOutcome(LandingOutcome outcome)
        {
            // Obrót wokół osi X o kąt dodatni przechyla czubek statku do przodu, czyli w stronę upadku.
            Quaternion facingAway = Quaternion.LookRotation(new Vector3(fallDirection.x, 0f, fallDirection.y));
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

        /// <summary>Statek staje się wrakiem: zajmuje pola, blokuje przejście i czeka na rozbiórkę.</summary>
        private void LeaveWreck()
        {
            if (shipOccupiesGrid)
            {
                grid.Release(shipArea);
                shipOccupiesGrid = false;
            }

            var salvage = ship.AddComponent<Salvageable>();
            var ownedCells = new List<RectInt>();
            foreach (Vector2Int cell in wreckArea.allPositionsWithin)
            {
                // Tylko wolne pola (np. lądowisko pod wrakiem zostaje lądowiskiem).
                if (!grid.IsFree(cell)) continue;
                var one = new RectInt(cell, Vector2Int.one);
                grid.Occupy(one, salvage);
                ownedCells.Add(one);
            }

            salvage.Init("Wrak statku", wreckArea, ownedCells, grid, resources, settings.WreckYield, settings.WreckSalvageHours, true);
            NavObstacle.AddFor(ship, grid, wreckArea);

            // Od teraz wrakiem zajmuje się załoga – następny statek go nie usunie.
            ship = null;
            phase = ShipPhase.None;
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
            CapsuleDefinition definition = CapsuleDefinition.CreateRuntime($"Kontener: {ShipName(number)}", settings.ContainerLook, cargo, packages);

            RectInt area = FindFreeArea(shipArea, ContainerSize, ContainerSize, 1, 25);
            Vector3 position = grid.AreaCenter(area);
            GameObject go = Instantiate(definition.Prefab, position, Quaternion.identity, containersParent);
            var container = go.GetComponent<SupplyCapsule>();
            if (container == null) container = go.AddComponent<SupplyCapsule>();
            container.BeginFall(definition, area, position, 0f, 0.01f, 0f);
            grid.Occupy(area, container);
            NavObstacle.AddFor(go, grid, area);
        }

        private void ArriveNewcomers(int number, StringBuilder report)
        {
            if (number < settings.NewcomersFromDelivery || settings.NewcomersPerDelivery <= 0) return;

            var arrived = new List<string>();
            var died = new List<string>();
            bool[] dies = RollCasualties(settings.NewcomersPerDelivery);
            for (int i = 0; i < settings.NewcomersPerDelivery; i++)
            {
                CrewSettings.CrewMember member = NextNewcomer();
                if (dies[i])
                {
                    died.Add(member.name);
                    continue;
                }

                // Obok statku/wraku, po stronie bazy (nie w środku przeszkody).
                Vector3 exit = grid.GetApproachPoint(wreckArea, rocket.transform.position, 1f);
                crew.AddMember(member, exit + Vector3.right * (i - 1));
                arrived.Add(member.name);
            }

            if (arrived.Count > 0) report.Append($" Przybywają: {string.Join(", ", arrived)}.");
            if (died.Count > 0)
            {
                report.Append($" Zginęli: {string.Join(", ", died)}.");
                crew.MoraleShock(crew.Settings.MoraleLossOnDeath * died.Count);
            }
        }

        /// <summary>
        /// Kto ginie: w katastrofie każdy z szansą CatastropheDeathChance, ale zawsze ginie co najmniej
        /// CatastropheMinDeaths i przeżywa co najmniej CatastropheMinSurvivors (scenariusz: „część załogi ginie”).
        /// </summary>
        private bool[] RollCasualties(int count)
        {
            var dies = new bool[count];
            if (LastOutcome != LandingOutcome.Catastrophe || count == 0) return dies;

            int deaths = 0;
            for (int i = 0; i < count; i++)
            {
                dies[i] = UnityEngine.Random.value < settings.CatastropheDeathChance;
                if (dies[i]) deaths++;
            }

            int minDeaths = Mathf.Min(settings.CatastropheMinDeaths, count);
            int maxDeaths = Mathf.Max(minDeaths, count - settings.CatastropheMinSurvivors);
            while (deaths < minDeaths) deaths += Flip(dies, false);
            while (deaths > maxDeaths) deaths -= Flip(dies, true);
            return dies;
        }

        /// <summary>Zmienia losową osobę o stanie „from” na przeciwny; zwraca 1 (albo 0, gdy nie ma kogo).</summary>
        private static int Flip(bool[] dies, bool from)
        {
            var candidates = new List<int>();
            for (int i = 0; i < dies.Length; i++)
                if (dies[i] == from) candidates.Add(i);
            if (candidates.Count == 0) return 0;
            int pick = candidates[UnityEngine.Random.Range(0, candidates.Count)];
            dies[pick] = !from;
            return 1;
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

        /// <summary>Kierunek (wzdłuż osi siatki) od bazy do obszaru – w tę stronę przewraca się statek.</summary>
        private Vector2Int AwayFromBase(RectInt area)
        {
            Vector2 away = area.center - rocket.Footprint.center;
            if (Mathf.Abs(away.x) >= Mathf.Abs(away.y)) return new Vector2Int(away.x >= 0f ? 1 : -1, 0);
            return new Vector2Int(0, away.y >= 0f ? 1 : -1);
        }

        /// <summary>Obszar leżącego wraku: pod statkiem i dalej w kierunku upadku.</summary>
        private static RectInt WreckRect(RectInt area, Vector2Int direction)
        {
            int extra = WreckLength - Mathf.Max(area.width, area.height);
            int xMin = direction.x < 0 ? area.xMin - extra : area.xMin;
            int yMin = direction.y < 0 ? area.yMin - extra : area.yMin;
            int width = area.width + Mathf.Abs(direction.x) * extra;
            int height = area.height + Mathf.Abs(direction.y) * extra;
            return new RectInt(xMin, yMin, width, height);
        }

        /// <summary>Miejsce katastrofy: tak, żeby leżący wrak nie przygniótł budynków.</summary>
        private RectInt FindCrashSite()
        {
            Vector2Int center = Vector2Int.RoundToInt(rocket.Footprint.center);
            for (int ring = 10; ring <= 34; ring++)
            {
                for (int dx = -ring; dx <= ring; dx++)
                {
                    for (int dz = -ring; dz <= ring; dz++)
                    {
                        if (Mathf.Abs(dx) != ring && Mathf.Abs(dz) != ring) continue;
                        var area = new RectInt(center.x + dx - ShipSize / 2, center.y + dz - ShipSize / 2, ShipSize, ShipSize);
                        Vector2Int direction = AwayFromBase(area);
                        RectInt wreck = WreckRect(area, direction);
                        if (!grid.CanPlace(new RectInt(wreck.x - 1, wreck.y - 1, wreck.width + 2, wreck.height + 2), 1f)) continue;
                        fallDirection = direction;
                        return area;
                    }
                }
            }

            // Awaryjnie: pierwsze wolne miejsce (wrak może zahaczyć o coś wizualnie).
            RectInt fallback = FindFreeArea(rocket.Footprint, ShipSize, ShipSize, 8, 40);
            fallDirection = AwayFromBase(fallback);
            return fallback;
        }

        /// <summary>Wolny, płaski obszar width×height w odległości minRing–maxRing pól od obszaru „around”.</summary>
        private RectInt FindFreeArea(RectInt around, int width, int height, int minRing, int maxRing)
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
                        var area = new RectInt(center.x + dx - width / 2, center.y + dz - height / 2, width, height);
                        var padded = new RectInt(area.x - 1, area.y - 1, width + 2, height + 2);
                        if (grid.CanPlace(padded)) return area;
                    }
                }
            }

            // Awaryjnie: tuż obok rakiety (nie powinno się zdarzyć na normalnej mapie).
            return new RectInt(rocket.Footprint.xMax + 2, rocket.Footprint.yMin, width, height);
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
