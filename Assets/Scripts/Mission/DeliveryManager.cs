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
    ///    i uszkadza lądowisko; wrak zostaje na miejscu, można go rozebrać na materiały,
    ///  - w burzy piaskowej (i cyklonie) statki nie lądują ani nie startują: przylatujący krąży na orbicie
    ///    i siada zaraz po burzy, a stojący na lądowisku czeka z odlotem.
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
        [Tooltip("Kosmoport – duże lądowisko: jedyne miejsce dla dużych statków (od „Large Ship Crew” osób)")]
        [SerializeField] private ModuleDefinition spaceportModule;
        [Tooltip("Rodzic kontenerów z ładunkiem (porządek w Hierarchy)")]
        [SerializeField] private Transform containersParent;
        [Tooltip("Ogień silników, pył, fala uderzeniowa i wybuch")]
        [SerializeField] private RocketEffects effects;
        [Tooltip("Kamera – przy lądowaniu sama pokazuje miejsce")]
        [SerializeField] private MarsColony.CameraControl.IsometricCameraController cameraController;
        [Tooltip("Zdarzenia (burza piaskowa) – w burzy statki nie lądują ani nie startują")]
        [SerializeField] private MarsColony.Events.EventManager events;

        /// <summary>Statek z dostawą wylądował (numer dostawy: 1, 2, 3...).</summary>
        public event Action<int> Arrived;

        /// <summary>Sol przylotu najbliższej dostawy (może się przesunąć przez opóźnienie).</summary>
        public int NextDeliverySol { get; private set; }
        /// <summary>Numer najbliższej dostawy (1 = pierwsza).</summary>
        public int NextDeliveryNumber => DeliveriesArrived + 1;

        /// <summary>
        /// Ile soli do przylotu statku o danym numerze (0 = już wylądował albo ląduje). Dalsze statki – szacunkowo:
        /// najbliższy + kolejne odstępy (IntervalSols).
        /// </summary>
        public int SolsUntilDelivery(int number)
        {
            if (number < NextDeliveryNumber) return 0;
            int interval = settings != null ? settings.IntervalSols : 90;
            int sol = NextDeliverySol + (number - NextDeliveryNumber) * interval;
            return Mathf.Max(0, sol - clock.CurrentSol);
        }
        public int DeliveriesArrived { get; private set; }
        public bool IsDelayed { get; private set; }
        /// <summary>Statek jest już nad Marsem, ale czeka na orbicie, aż minie burza piaskowa.</summary>
        public bool WaitingForStorm { get; private set; }
        /// <summary>Czy teraz wolno lądować i startować (nie trwa burza piaskowa ani cyklon).</summary>
        public bool FlightsAllowed => events == null || !events.IsStormActive;
        public bool ShipInProgress => phase == ShipPhase.Descending;
        /// <summary>Czy na tym lądowisku siada albo stoi statek (wtedy nie można go rozebrać).</summary>
        public bool IsPadInUse(ModuleRuntime pad) => pad != null && phase != ShipPhase.None && landingPad == pad;
        public LandingOutcome LastOutcome { get; private set; }
        /// <summary>Kto przyleciał (i przeżył) ostatnią dostawą – do transmisji po katastrofie. Nie jest zapisywane.</summary>
        public IReadOnlyList<string> LastArrivedNames => lastArrivedNames;
        private readonly List<string> lastArrivedNames = new List<string>();
        public ModuleDefinition LandingPadModule => landingPadModule;
        public ModuleDefinition SpaceportModule => spaceportModule;
        public ColonySettings Colony => colony;
        /// <summary>Statek stojący na płycie (null = brak) – np. miejsce wybuchu przy rozładunku ARES-5.</summary>
        public GameObject Ship => ship;
        /// <summary>Lądowisko albo kosmoport, na którym stoi statek (null = obok bazy).</summary>
        public ModuleRuntime ShipPad => landingPad;

        /// <summary>Duży statek (np. ARES-4 z sześciorgiem) – ląduje tylko na kosmoporcie.</summary>
        public bool IsLargeShip(int number) => settings != null && NewcomersFor(number) >= settings.LargeShipCrew;

        private bool IsSpaceport(ModuleRuntime module) => module != null && spaceportModule != null && module.Definition == spaceportModule;

        /// <summary>Szanse lądowania na danym miejscu (null = obok bazy).</summary>
        private DeliverySettings.LandingChances ChancesAt(ModuleRuntime site) =>
            IsSpaceport(site) ? settings.SpaceportChances : settings.GetChances(site != null ? site.Level : 0);

        /// <summary>Opis szans na danym miejscu (null = obok bazy).</summary>
        public string DescribeChancesAt(ModuleRuntime site)
        {
            DeliverySettings.LandingChances c = ChancesAt(site);
            return $"twarde lądowanie {Percent(c.hard)}, katastrofa {Percent(c.catastrophe)}";
        }

        private bool delayDecided;
        /// <summary>Przypomnienia „za 5 soli” i „jutro ląduje” już wysłane (dla najbliższej dostawy).</summary>
        private bool reminded5;
        private bool reminded1;
        private RocketExhaust exhaust;
        /// <summary>Ile sekund silniki pracują na ziemi przed oderwaniem się przy starcie.</summary>
        private const float IgnitionSeconds = 1.8f;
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

        private bool departureHeld;

        private void Awake()
        {
            NextDeliverySol = colony.DeliverySol;
            if (events == null) events = FindAnyObjectByType<MarsColony.Events.EventManager>();
        }

        private void Update()
        {
            UpdateShip();
            if (phase != ShipPhase.None && phase != ShipPhase.Departing) return;

            DecideDelay();
            CheckReminders();
            if (clock.TotalSols < NextDeliverySol) return;

            // Burza piaskowa: nie da się bezpiecznie wylądować – statek krąży na orbicie i czeka.
            if (!FlightsAllowed)
            {
                if (!WaitingForStorm)
                {
                    WaitingForStorm = true;
                    GameSounds.Play(GameSound.Warning);
                    MessageLog.Post($"{ShipName(NextDeliveryNumber)} krąży na orbicie – w burzy piaskowej nie da się wylądować. " +
                                    "Wyląduje zaraz po burzy.", 12f, true);
                }

                return;
            }

            if (WaitingForStorm)
            {
                WaitingForStorm = false;
                MessageLog.Post("Burza minęła – statek schodzi do lądowania!", 6f);
            }

            StartLanding();
        }

        // ---------- Zapis gry ----------

        /// <summary>Statek właśnie schodzi do lądowania – wtedy nie zapisujemy (to trwa kilka sekund).</summary>
        public bool CanSaveNow => phase != ShipPhase.Descending;

        public SaveSystem.DeliverySave CaptureState(Func<ModuleRuntime, int> idOf)
        {
            var state = new SaveSystem.DeliverySave
            {
                nextDeliverySol = NextDeliverySol,
                arrived = DeliveriesArrived,
                delayed = IsDelayed,
                delayDecided = delayDecided,
                nextNewcomer = nextNewcomer,
                lastOutcome = (int)LastOutcome,
                reminded5 = reminded5,
                reminded1 = reminded1
            };

            // Statek stojący na ziemi zapisujemy; odlatujący po prostu znika.
            if (phase == ShipPhase.Landed && ship != null)
            {
                state.shipLanded = true;
                state.shipName = ship.name;
                state.shipPosition = ship.transform.position;
                state.shipRotation = ship.transform.rotation;
                state.shipTarget = shipTarget;
                state.shipArea = new SaveSystem.CellRect(shipArea);
                state.shipOccupiesGrid = shipOccupiesGrid;
                state.landingPad = landingPad != null ? idOf(landingPad) : -1;
                state.landedAtSol = landedAtSol;
                state.fallDirection = fallDirection;
                state.wreckArea = new SaveSystem.CellRect(wreckArea);
            }

            return state;
        }

        public void RestoreState(SaveSystem.DeliverySave state, Func<int, ModuleRuntime> moduleOf)
        {
            NextDeliverySol = state.nextDeliverySol;
            DeliveriesArrived = Mathf.Max(0, state.arrived);
            IsDelayed = state.delayed;
            delayDecided = state.delayDecided;
            nextNewcomer = Mathf.Max(0, state.nextNewcomer);
            LastOutcome = (LandingOutcome)state.lastOutcome;
            reminded5 = state.reminded5;
            reminded1 = state.reminded1;
            if (!state.shipLanded) return;

            ship = Instantiate(rocket.transform.Find("Visual").gameObject, state.shipPosition, state.shipRotation);
            ship.name = string.IsNullOrEmpty(state.shipName) ? ShipName(DeliveriesArrived) : state.shipName;
            shipTarget = state.shipTarget;
            shipArea = state.shipArea.ToRect();
            landingPad = moduleOf(state.landingPad);
            landedAtSol = state.landedAtSol;
            fallDirection = state.fallDirection;
            wreckArea = state.wreckArea.ToRect();
            shipOccupiesGrid = state.shipOccupiesGrid;
            if (shipOccupiesGrid) grid.Occupy(shipArea, this);
            phase = ShipPhase.Landed;
        }

        /// <summary>Wczytanie zapisu: wrak statku (ciemny, przewrócony) z rozbiórką w toku.</summary>
        public void RestoreWreck(SaveSystem.WreckSave state, ResourceAmount[] yields)
        {
            GameObject wreck = Instantiate(rocket.transform.Find("Visual").gameObject, state.position, state.rotation);
            wreck.name = string.IsNullOrEmpty(state.salvage.name) ? "Wrak statku" : state.salvage.name;
            RocketEffects.Scorch(wreck);

            var salvage = wreck.AddComponent<Salvageable>();
            var ownedCells = new List<RectInt>();
            foreach (SaveSystem.CellRect cells in state.salvage.cells)
            {
                RectInt rect = cells.ToRect();
                grid.Occupy(rect, salvage);
                ownedCells.Add(rect);
            }

            RectInt area = state.area.ToRect();
            salvage.Init(wreck.name, area, ownedCells, grid, resources, yields, state.salvage.hoursTotal, true);
            salvage.RestoreProgress(state.salvage.hoursLeft);
            NavObstacle.AddFor(wreck, grid, area);
        }

        /// <summary>Rodzic kontenerów i kapsuł odtwarzanych z zapisu.</summary>
        public Transform ContainersParent => containersParent;

        /// <summary>Do testów: najbliższa dostawa przyleci za podaną liczbę soli (bez losowania opóźnienia).</summary>
        public void ForceDeliveryIn(int sols)
        {
            NextDeliverySol = clock.CurrentSol + Mathf.Max(1, sols);
            delayDecided = true;
            reminded5 = reminded1 = false;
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
            if (IsSpaceport(pad)) return 3;
            return pad != null ? pad.Level : 0;
        }

        private void DecideDelay()
        {
            // Komunikaty dopiero po pierwszym solu (nie w trakcie lądowania naszej rakiety).
            if (delayDecided || clock.CurrentSol < 1 || clock.CurrentSol < NextDeliverySol - settings.DelayDecisionSolsBefore) return;

            // Od aktu V statek z Ziemi kosztuje Fundusze – bez nich start się przesuwa (kolejna próba za kilka soli).
            var program = MarsColony.Progress.ColonyProgram.Instance;
            if (program != null && !program.TryLaunchShip(ShipName(NextDeliveryNumber), out string fundsMessage))
            {
                NextDeliverySol = clock.CurrentSol + program.Settings.ShipRetrySols + settings.DelayDecisionSolsBefore;
                IsDelayed = true;
                reminded5 = reminded1 = false;
                GameSounds.Play(GameSound.Warning);
                MessageLog.Post(fundsMessage, 14f, true);
                return;
            }

            delayDecided = true;

            if (NextDeliveryNumber >= settings.DelaysFromDelivery && UnityEngine.Random.value < settings.DelayChance)
            {
                int delay = UnityEngine.Random.Range(settings.DelaySols.x, settings.DelaySols.y + 1);
                NextDeliverySol += delay;
                IsDelayed = true;
                reminded5 = reminded1 = false;
                MessageLog.Post($"Start: {ShipName(NextDeliveryNumber)} przesunięty o {TextFormat.Sols(delay)} (problem z rakietą). " +
                                $"Nowy termin: sol {NextDeliverySol}. Racjonujcie zapasy.", 14f);
            }
            else
            {
                MessageLog.Post($"{ShipName(NextDeliveryNumber)} wystartował z Ziemi. Przylot: sol {NextDeliverySol}.", 10f);
            }
        }

        // ---------- Przypomnienia ----------

        /// <summary>Lądowanie statku to kluczowy moment: przypomnienie 5 soli i 1 sol przed terminem.</summary>
        private void CheckReminders()
        {
            if (crew.Members.Count == 0) return; // przed wylądowaniem naszej rakiety
            double left = NextDeliverySol - clock.TotalSols;
            if (!reminded1 && left <= 1.0)
            {
                reminded1 = reminded5 = true;
                Remind(false);
            }
            else if (!reminded5 && left <= 5.0)
            {
                reminded5 = true;
                Remind(true);
            }
        }

        private void Remind(bool fiveSols)
        {
            string ship = ShipName(NextDeliveryNumber);
            int people = NewcomersFor(NextDeliveryNumber);
            if (people > 0) ship += $" ({people} os.)";
            ModuleRuntime pad = FindLandingPad(false);
            string padText;
            bool large = IsLargeShip(NextDeliveryNumber);
            if (large && pad == null)
                padText = $"To duży statek – może wylądować tylko na KOSMOPORCIE. Bez niego siądzie obok bazy ({DescribeChances(0)}). Zbuduj kosmoport!";
            else if (large && !pad.IsOperational)
                padText = $"Kosmoport NIE DZIAŁA (awaria, brak prądu albo rury) – statek siądzie obok bazy ({DescribeChances(0)}).";
            else if (IsSpaceport(pad) && pad.IsOperational)
                padText = $"Kosmoport gotowy ({DescribeChancesAt(pad)}).";
            else if (pad != null && pad.IsOperational)
                padText = $"Lądowisko poz. {pad.Level} gotowe ({DescribeChances(pad.Level)}).";
            else if (pad != null && !pad.IsBroken)
                padText = "Lądowisko NIE DZIAŁA – brak prądu albo połączenia z bazą (kabel, od poz. 2 także rura). " +
                          $"Bez tego statek siądzie obok bazy ({DescribeChances(0)}).";
            else if (pad != null)
                padText = $"Lądowisko jest USZKODZONE – napraw je, inaczej statek siądzie obok bazy ({DescribeChances(0)}).";
            else
                padText = $"Nie ma lądowiska – statek siądzie obok bazy ({DescribeChances(0)}). Zbuduj lądowisko!";

            string text = fiveSols
                ? $"Za 5 soli (sol {NextDeliverySol}) ląduje {ship}. {padText} Zrób miejsce w magazynach na ładunek."
                : $"Jutro ląduje {ship} (sol {NextDeliverySol})! {padText}";
            // Prognoza burzy na termin lądowania – statek będzie musiał poczekać na orbicie.
            double left = NextDeliverySol - clock.TotalSols;
            if (events != null && (events.IsStormActive || (events.IsStormForecast && events.SolsUntilStorm <= left + 0.5)))
                text += " Prognoza burzy piaskowej – lądowanie może się opóźnić (w burzy statki nie lądują).";
            GameSounds.Play(GameSound.Warning);
            MessageLog.Post(text, 14f, true);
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
            if (effects != null)
            {
                exhaust = effects.AttachExhaust(ship);
                exhaust.Thrust = 0.5f;
            }

            // Kluczowy moment – kamera sama pokazuje miejsce lądowania.
            if (cameraController != null) cameraController.FocusOn(shipTarget);
            MessageLog.Post($"{ShipName(NextDeliveryNumber)} podchodzi do lądowania" +
                            (IsSpaceport(landingPad) ? " na kosmoporcie!" : landingPad != null ? " na lądowisku!"
                                : IsLargeShip(NextDeliveryNumber) ? " – nie ma kosmoportu, siada obok bazy!" : " – nie ma lądowiska, siada obok bazy!"), 6f);
        }

        private void UpdateShip()
        {
            if (ship == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - phaseStartTime) / settings.DescentSeconds);

            switch (phase)
            {
                case ShipPhase.Descending:
                    UpdateDescent(t);
                    if (t >= 1f) OnLanded();
                    break;
                case ShipPhase.Landed:
                    if (clock.TotalSols - landedAtSol < settings.StayOnGroundSols) break;
                    // W burzy piaskowej nie wolno startować – statek czeka na lądowisku.
                    if (!FlightsAllowed)
                    {
                        if (!departureHeld)
                        {
                            departureHeld = true;
                            MessageLog.Post("Statek czeka z odlotem – w burzy piaskowej nie wolno startować.", 6f);
                        }

                        break;
                    }

                    departureHeld = false;
                    BeginDeparture();
                    break;
                case ShipPhase.Departing:
                    UpdateDeparture();
                    break;
            }
        }

        /// <summary>
        /// Zejście: najpierw szybki spadek na słabym ciągu, potem pełne hamowanie silnikami nad samą ziemią.
        /// Przed twardym lądowaniem statek się chwieje, przed katastrofą traci panowanie i przechyla się coraz mocniej.
        /// </summary>
        private void UpdateDescent(float t)
        {
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            Vector3 position = shipTarget + Vector3.up * (ShipStartHeight * (1f - eased));
            Quaternion rotation = Quaternion.identity;
            float burn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.45f, t));
            float thrust = Mathf.Lerp(0.45f, 1f, burn);

            Quaternion facingAway = fallDirection != Vector2Int.zero
                ? Quaternion.LookRotation(new Vector3(fallDirection.x, 0f, fallDirection.y))
                : Quaternion.identity;
            float time = Time.unscaledTime;
            if (LastOutcome == LandingOutcome.Catastrophe)
            {
                // Awaria silnika: płomień się dławi, statek przechyla się i znosi w stronę upadku.
                float k = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, 1f, t));
                float wobble = Mathf.Sin(time * 9f) * 7f * k;
                rotation = facingAway * Quaternion.Euler(32f * k + wobble, 0f, Mathf.Sin(time * 6.3f) * 6f * k);
                position += new Vector3(fallDirection.x, 0f, fallDirection.y) * (2f * k);
                thrust *= Mathf.Lerp(1f, 0.35f + 0.65f * Mathf.PerlinNoise(time * 6f, 1.7f), k);
            }
            else if (LastOutcome == LandingOutcome.Hard)
            {
                float k = Mathf.InverseLerp(0.7f, 1f, t);
                rotation = facingAway * Quaternion.Euler(Mathf.Sin(time * 8f) * 5f * k + 6f * k, 0f, Mathf.Sin(time * 5.7f) * 3f * k);
            }

            ship.transform.SetPositionAndRotation(position, rotation);
            if (exhaust != null) exhaust.Thrust = thrust;
        }

        /// <summary>Start do powrotu: silniki ruszają na ziemi (pył, huk), po chwili statek odrywa się i przyspiesza.</summary>
        private void BeginDeparture()
        {
            phase = ShipPhase.Departing;
            phaseStartTime = Time.unscaledTime;
            ship.transform.rotation = Quaternion.identity;
            ship.transform.position = shipTarget;
            if (effects == null) return;
            exhaust = effects.AttachExhaust(ship);
            exhaust.Thrust = 1f;
            effects.Shockwave(shipTarget, 0.7f);
            effects.Shake(0.2f, IgnitionSeconds + 1f);
        }

        private void UpdateDeparture()
        {
            float elapsed = Time.unscaledTime - phaseStartTime;
            if (elapsed < IgnitionSeconds)
            {
                // Rozruch: statek drży na podporach.
                float jitter = 0.04f * Mathf.InverseLerp(0f, IgnitionSeconds, elapsed);
                ship.transform.position = shipTarget + new Vector3(Mathf.PerlinNoise(elapsed * 30f, 0f) - 0.5f, 0f,
                    Mathf.PerlinNoise(0f, elapsed * 30f) - 0.5f) * jitter * 2f;
                return;
            }

            float t = Mathf.Clamp01((elapsed - IgnitionSeconds) / (settings.DescentSeconds + 2f));
            ship.transform.position = shipTarget + Vector3.up * (ShipStartHeight * 1.4f * t * t);
            if (t >= 1f) RemoveShip();
        }

        private void OnLanded()
        {
            phase = ShipPhase.Landed;
            landedAtSol = clock.TotalSols;
            DeliveriesArrived++;
            int number = DeliveriesArrived;

            ShowOutcome(LastOutcome);
            PlayTouchdown(LastOutcome);
            if (LastOutcome == LandingOutcome.Catastrophe) LeaveWreck();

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
            reminded5 = reminded1 = false;

            MessageLog.Post(report.ToString(), 14f, true);
            // Sygnał fabularny udanego przylotu (np. „delivery2_landed” – wstawka z ARES-3); po katastrofie go nie ma.
            if (LastOutcome != LandingOutcome.Catastrophe) StoryManager.Instance?.RaiseSignal($"delivery{number}_landed");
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

            DeliverySettings.LandingChances chances = ChancesAt(landingPad);
            float roll = UnityEngine.Random.value;
            if (roll < chances.catastrophe) return LandingOutcome.Catastrophe;
            if (roll < chances.catastrophe + chances.hard) return LandingOutcome.Hard;
            return LandingOutcome.Normal;
        }

        private string OutcomeHeadline(int number, LandingOutcome outcome) => outcome switch
        {
            LandingOutcome.Hard => $"{ShipName(number)}: twarde lądowanie!",
            LandingOutcome.Catastrophe => $"{ShipName(number)}: KATASTROFA przy lądowaniu!",
            _ => $"{ShipName(number)}: bezpieczne lądowanie."
        };

        /// <summary>Pierwszy statek to druga misja, kolejne to dostawy.</summary>
        /// <summary>Nazwa statku dostawy: 1 = druga misja (ARES-2), 2 = pierwsza dostawa (ARES-3)…</summary>
        public string ShipName(int number) => colony != null ? colony.ShipName(number + 1) : $"Statek nr {number}";

        /// <summary>Ile osób przyleci statkiem o danym numerze.</summary>
        public int NewcomersFor(int number) => settings != null ? settings.NewcomersFor(number) : 0;

        /// <summary>Czy po przylocie leży jeszcze nierozładowany kontener z dostawą.</summary>
        public bool HasCargoWaiting
        {
            get
            {
                foreach (SupplyCapsule capsule in SupplyCapsule.Active)
                {
                    if (capsule != null && capsule.PackagesLeft > 0 && capsule.transform.parent == containersParent) return true;
                }

                return false;
            }
        }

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
                RocketEffects.Scorch(ship);
            }
        }

        /// <summary>Przyziemienie: fala pyłu i huk; twarde – mocniej; katastrofa – wybuch i płonący wrak.</summary>
        private void PlayTouchdown(LandingOutcome outcome)
        {
            if (effects == null) return;
            if (outcome == LandingOutcome.Catastrophe)
            {
                if (exhaust != null) exhaust.Release();
                exhaust = null;
                effects.Explosion(shipTarget + Vector3.up * 2f, grid.AreaCenter(wreckArea));
                effects.Shake(1.1f, 2.6f);
                GameSounds.Play(GameSound.Explosion);
                return;
            }

            bool hard = outcome == LandingOutcome.Hard;
            effects.Shockwave(shipTarget, hard ? 1.35f : 1f);
            effects.Shake(hard ? 0.6f : 0.3f, hard ? 1.4f : 1f);
            GameSounds.Play(GameSound.Touchdown);
            if (exhaust != null) exhaust.ShutDown(hard ? 0.4f : 1.4f);
            exhaust = null;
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
            int count = settings.NewcomersFor(number);
            if (count <= 0) return;

            var arrived = new List<string>();
            var died = new List<string>();
            bool[] dies = RollCasualties(count);
            for (int i = 0; i < count; i++)
            {
                CrewSettings.CrewMember member = NextNewcomer();
                // Postać fabularna (Nora) przeżywa katastrofę – na niej opiera się dalsza fabuła.
                if (dies[i] && !crew.Settings.IsStoryCharacter(member.name))
                {
                    died.Add(member.name);
                    crew.RecordFallen(member.name); // upamiętnieni na cmentarzu (ciał nie odnaleziono)
                    continue;
                }

                // Obok statku/wraku, po stronie bazy (nie w środku przeszkody).
                Vector3 exit = grid.GetApproachPoint(wreckArea, rocket.transform.position, 1f);
                // Kolejne osoby obok siebie (po 3 w rzędzie).
                crew.AddMember(member, exit + Vector3.right * (i % 3 - 1) + Vector3.forward * (i / 3));
                arrived.Add(member.name);
            }

            lastArrivedNames.Clear();
            lastArrivedNames.AddRange(arrived);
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
            if (exhaust != null) exhaust.Release();
            exhaust = null;
            if (ship != null) Destroy(ship);
            ship = null;
            phase = ShipPhase.None;
            if (shipOccupiesGrid)
            {
                grid.Release(shipArea);
                shipOccupiesGrid = false;
            }
        }

        /// <summary>
        /// Miejsce lądowania następnego statku: duży statek – tylko kosmoport; zwykły – lądowisko, a bez niego kosmoport.
        /// working = tylko działające (sprawne, z prądem i połączeniami).
        /// </summary>
        private ModuleRuntime FindLandingPad(bool working)
        {
            ModuleRuntime pad = null, spaceport = null;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || (working && !module.IsOperational)) continue;
                if (module.Definition == landingPadModule && pad == null) pad = module;
                else if (IsSpaceport(module) && spaceport == null) spaceport = module;
            }

            if (IsLargeShip(NextDeliveryNumber)) return spaceport;
            return pad != null ? pad : spaceport;
        }
    }
}
