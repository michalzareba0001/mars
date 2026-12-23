using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Events;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.Research;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.Vehicles;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Główny interfejs gry (UI Toolkit). Układ jest w Assets/UI/GameHud.uxml, wygląd w GameHud.uss,
    /// a ten skrypt łączy elementy z grą: górny pasek, ostrzeżenia, okno załogi, menu budowy,
    /// pasek akcji, komunikaty i przyciski obrotu kamery.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameHud : MonoBehaviour
    {
        [Header("Gra")]
        [SerializeField] private SolClock clock;
        [SerializeField] private ColonySettings colony;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [SerializeField] private LinkPlacer linkPlacer;
        [SerializeField] private LandingSequence landing;
        [SerializeField] private IsometricCameraController cameraController;
        [SerializeField] private EventManager events;
        [SerializeField] private MissionController mission;
        [Tooltip("Sieci – lista połączeń w panelu budynku i ich rozbiórka")]
        [SerializeField] private NetworkManager networks;
        [Tooltip("Rozbiórka budynków (przycisk „Rozbierz” w panelu budynku)")]
        [SerializeField] private BuildingDemolisher demolisher;
        [Tooltip("Łaziki – budowa i lista w panelu warsztatu")]
        [SerializeField] private RoverManager rovers;
        [Tooltip("Roboty – budowa i lista w panelu fabryki robotów")]
        [SerializeField] private RobotManager robots;
        [Tooltip("Łaziki transportowe – budowa i lista w panelu fabryki robotów")]
        [SerializeField] private TransportManager transports;
        [Tooltip("Dźwięk – przycisk muzyki na górnym pasku")]
        [SerializeField] private AudioManager audioManager;
        [Tooltip("Menu gry (pauza, zapis, ustawienia) – przycisk „Menu” i Esc")]
        [SerializeField] private GameMenus menus;
        [Tooltip("Badania naukowe – panel centrum badań naukowych")]
        [SerializeField] private ResearchManager research;
        [Tooltip("Fabuła – okno transmisji z Ziemi")]
        [SerializeField] private StoryManager story;

        [Header("Menu budowy")]
        [Tooltip("Połączenia w menu budowy (kabel, rura, tory)")]
        [SerializeField] private List<LinkDefinition> linkTypes = new List<LinkDefinition>();
        [Tooltip("Moduły w menu budowy (kolejność kart)")]
        [SerializeField] private List<ModuleDefinition> buildableModules = new List<ModuleDefinition>();

        [Tooltip("Co ile sekund odświeżać liczby (ostrzeżenia, karty)")]
        [SerializeField, Min(0.02f)] private float refreshInterval = 0.2f;

        private UIDocument document;
        private IPanel panel;
        private HudTopBar topBar;
        private HudWarnings warnings;
        private HudBuildMenu buildMenu;
        private HudMission missionView;
        private HudBasePanel basePanel;
        private HudBuildingPanel buildingPanel;
        private HudTasksPanel tasksPanel;
        private HudTransmission transmission;
        private VisualElement programBox;
        private VisualElement finaleScreen;
        private Label finaleStats;
        private Label programSupport, programFunds;
        private Label toast;
        private Button musicButton;
        private float toastHideTime;
        private float nextRefreshTime;

        private void OnEnable()
        {
            document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            // Puste miejsca interfejsu przepuszczają kliknięcia do świata gry.
            root.pickingMode = PickingMode.Ignore;
            SelectionBox.Attach(root); // ramka zaznaczania astronautów (rysuje ją CrewCommander)

            topBar = new HudTopBar(root, clock, resources, colony, () => mission != null ? mission.Deliveries.NextDeliverySol : colony.DeliverySol,
                () => mission != null && mission.Deliveries.WaitingForStorm);
            warnings = new HudWarnings(root, resources, modules, crew, clock, cameraController, events, mission);
            buildMenu = new HudBuildMenu(root, placer, linkPlacer, landing, linkTypes, buildableModules, modules, mission);
            missionView = new HudMission(root, mission, events);
            basePanel = new HudBasePanel(root, crew, modules);
            buildingPanel = new HudBuildingPanel(root, crew, resources, clock, mission != null ? mission.Deliveries : null,
                networks, demolisher, rovers, robots, transports, research);
            // Panel zadań zajmuje to samo miejsce co panel budynku – otwarcie jednego zamyka drugi.
            tasksPanel = new HudTasksPanel(root, crew, cameraController, () =>
            {
                buildingPanel.Close();
                basePanel.Close();
            });

            transmission = new HudTransmission(root, story, menus);
            finaleScreen = root.Q("finale-screen");
            finaleStats = root.Q<Label>("finale-stats");
            Button finaleContinue = root.Q<Button>("finale-continue");
            if (finaleContinue != null)
                finaleContinue.clicked += () => MarsColony.Progress.FinaleManager.Instance?.ContinuePlaying();
            programBox = root.Q("program");
            programSupport = root.Q<Label>("program-support");
            programFunds = root.Q<Label>("program-funds");

            musicButton = root.Q<Button>("music-toggle");
            if (musicButton != null)
            {
                musicButton.EnableInClassList("hidden", audioManager == null);
                musicButton.clicked += () =>
                {
                    if (audioManager != null) audioManager.ToggleMusic();
                };
            }

            Button menuButton = root.Q<Button>("menu-open");
            if (menuButton != null)
            {
                menuButton.EnableInClassList("hidden", menus == null);
                menuButton.clicked += () =>
                {
                    if (menus != null) menus.OpenPause();
                };
            }

            toast = root.Q<Label>("toast");
            if (resources != null) resources.Overflowed += OnOverflow;
            MessageLog.Posted += ShowToast;
            if (!string.IsNullOrEmpty(MessageLog.Last)) ShowToast(MessageLog.Last, 6f, false);

            panel = root.panel;
            UiHitTest.RegisterPanel(panel);
        }

        /// <summary>Ekran zakończenia (finał aktu VII) – pokazuje go FinaleManager, „Graj dalej” go zamyka.</summary>
        private void RefreshFinale()
        {
            var finale = MarsColony.Progress.FinaleManager.Instance;
            if (finaleScreen == null) return;
            bool show = finale != null && finale.ScreenRequested;
            finaleScreen.EnableInClassList("hidden", !show);
            if (show && finaleStats != null) finaleStats.text = finale.Stats();
        }

        /// <summary>Poparcie Ziemi i Fundusze na górnym pasku (pojawiają się w aktach IV i V).</summary>
        private void RefreshProgram()
        {
            var program = MarsColony.Progress.ColonyProgram.Instance;
            if (programBox == null) return;
            bool show = program != null && program.SupportVisible;
            programBox.EnableInClassList("hidden", !show);
            if (!show) return;
            int support = Mathf.RoundToInt(program.Support);
            programSupport.text = $"Poparcie Ziemi {support}%";
            programSupport.style.color = support < 30 ? new Color(1f, 0.45f, 0.4f) : support > 70 ? new Color(0.55f, 0.9f, 0.55f) : Color.white;
            programFunds.EnableInClassList("hidden", !program.FundsVisible);
            programFunds.text = $"Fundusze {TextFormat.Number(program.Funds)} mln";
        }

        private readonly Dictionary<ResourceDefinition, float> overflowShownAt = new Dictionary<ResourceDefinition, float>();
        private readonly Dictionary<ResourceDefinition, float> overflowLost = new Dictionary<ResourceDefinition, float>();

        /// <summary>Pełny magazyn: zbieramy straty i co kilka sekund mówimy graczowi, co przepadło i co zbudować.</summary>
        private void OnOverflow(ResourceDefinition resource, float lost)
        {
            overflowLost.TryGetValue(resource, out float total);
            overflowLost[resource] = total + lost;
            if (overflowShownAt.TryGetValue(resource, out float last) && Time.unscaledTime - last < 4f) return;
            overflowShownAt[resource] = Time.unscaledTime;

            string storage = null;
            foreach (ModuleDefinition module in buildableModules)
            {
                if (module == null) continue;
                foreach (ResourceAmount a in module.Storage)
                    if (a.Resource == resource) storage = module.DisplayName;
            }

            string hint = storage != null ? $" Zbuduj: {storage}." : "";
            MessageLog.Post($"Magazyn pełny: przepadło {TextFormat.Number(overflowLost[resource])} {resource.Unit} " +
                            $"({resource.DisplayName.ToLowerInvariant()}).{hint}", 6f);
            overflowLost[resource] = 0f;
        }

        private void OnDisable()
        {
            if (resources != null) resources.Overflowed -= OnOverflow;
            MessageLog.Posted -= ShowToast;
            missionView?.Unsubscribe();
            basePanel?.Unsubscribe();
            buildingPanel?.Unsubscribe();
            tasksPanel?.Unsubscribe();
            transmission?.Unsubscribe();
            // Panel zapamiętany przy włączeniu – przy zamykaniu gry dokument UI może już nie istnieć.
            SelectionBox.Detach();
            if (panel != null) UiHitTest.UnregisterPanel(panel);
            panel = null;
        }

        private void Update()
        {
            // Pasek akcji reaguje od razu (kursor przy budowie), reszta – kilka razy na sekundę.
            buildMenu.Refresh();
            missionView.UpdateStormOverlay();
            transmission.Update();
            // Esc: najpierw okno na wierzchu (menu, panel), a gdy nic nie jest otwarte – menu pauzy.
            // Anulowanie budowy (BuildingPlacer, LinkPlacer) „zjada” Esc wcześniej w tej klatce.
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame && !EscapeKey.WasConsumedThisFrame)
            {
                if (menus != null && menus.IsOpen) menus.Back();
                else if (buildingPanel.IsOpen) buildingPanel.Close();
                else if (basePanel.IsOpen) basePanel.Close();
                else if (tasksPanel.IsOpen) tasksPanel.Close();
                else if (menus != null) menus.OpenPause();
            }

            // C: okno załogi (to samo co przycisk „Załoga” i klik w rakietę) – nie w menu i nie przy pisaniu w polu tekstowym.
            if (Keyboard.current != null && Keyboard.current.cKey.wasPressedThisFrame
                && (menus == null || !menus.IsOpen) && !(document.rootVisualElement.focusController?.focusedElement is TextField))
                basePanel.Toggle();

            // W czasie transmisji komunikat czeka (nie znika pod oknem, zanim gracz go przeczyta).
            if (story != null && story.IsShowing) toastHideTime += Time.unscaledDeltaTime;
            if (toast.ClassListContains("hidden") == false && Time.unscaledTime > toastHideTime)
            {
                toastImportant = false;
                while (toastQueue.Count > 0 && toastQueue.Peek().expires < Time.unscaledTime) toastQueue.Dequeue();
                if (toastQueue.Count > 0)
                {
                    (string message, float seconds, bool important, float expires) next = toastQueue.Dequeue();
                    ShowToast(next.message, next.seconds > 0f ? next.seconds : 6f, next.important);
                }
                else
                {
                    toast.AddToClassList("hidden");
                }
            }

            if (Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + refreshInterval;
            topBar.Refresh();
            RefreshProgram();
            RefreshFinale();
            if (musicButton != null && audioManager != null) musicButton.EnableInClassList("music-btn--muted", audioManager.MusicMuted);
            warnings.Refresh();
            missionView.Refresh();
            basePanel.Refresh();
            buildingPanel.Refresh();
            tasksPanel.Refresh();
        }

        /// <summary>Komunikaty czekające, aż zniknie ważny komunikat.</summary>
        private readonly Queue<(string message, float seconds, bool important, float expires)> toastQueue =
            new Queue<(string, float, bool, float)>();
        private bool toastImportant;
        private float toastShownTime;
        /// <summary>Gdy coś czeka w kolejce, ważny komunikat wisi najwyżej tyle sekund.</summary>
        private const float MinImportantSeconds = 5f;
        /// <summary>Ile komunikatów najwyżej czeka (starsze odpadają – są już nieaktualne).</summary>
        private const int MaxQueuedToasts = 3;

        private void ShowToast(string message, float seconds, bool important)
        {
            // Ważny komunikat jeszcze wisi – nowy czeka w kolejce.
            if (toastImportant && Time.unscaledTime < toastHideTime)
            {
                // Zwykły komunikat w kolejce traci ważność po swoim czasie (np. „statek podchodzi do lądowania”
                // nie ma sensu, gdy statek już wylądował). Ważne czekają, aż przyjdzie ich kolej.
                float expires = important ? float.MaxValue : Time.unscaledTime + (seconds > 0f ? seconds : 6f);
                toastQueue.Enqueue((message, seconds, important, expires));
                while (toastQueue.Count > MaxQueuedToasts) toastQueue.Dequeue();
                toastHideTime = Mathf.Min(toastHideTime, toastShownTime + MinImportantSeconds);
                return;
            }

            toastImportant = important;
            toastShownTime = Time.unscaledTime;
            toast.text = message;
            toast.EnableInClassList("hidden", string.IsNullOrEmpty(message));
            toastHideTime = seconds > 0f ? Time.unscaledTime + seconds : float.MaxValue;
        }
    }
}
