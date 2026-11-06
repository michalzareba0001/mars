using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Events;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Główny interfejs gry (UI Toolkit). Układ jest w Assets/UI/GameHud.uxml, wygląd w GameHud.uss,
    /// a ten skrypt łączy elementy z grą: górny pasek, ostrzeżenia, karty załogi, menu budowy,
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
        private HudCrewPanel crewPanel;
        private HudBuildMenu buildMenu;
        private HudMission missionView;
        private HudBasePanel basePanel;
        private HudBuildingPanel buildingPanel;
        private Label toast;
        private float toastHideTime;
        private float nextRefreshTime;

        private void OnEnable()
        {
            document = GetComponent<UIDocument>();
            VisualElement root = document.rootVisualElement;
            // Puste miejsca interfejsu przepuszczają kliknięcia do świata gry.
            root.pickingMode = PickingMode.Ignore;

            topBar = new HudTopBar(root, clock, resources, colony, () => mission != null ? mission.Deliveries.NextDeliverySol : colony.DeliverySol);
            warnings = new HudWarnings(root, resources, modules, crew, clock, cameraController, events, mission);
            crewPanel = new HudCrewPanel(root, crew, cameraController);
            buildMenu = new HudBuildMenu(root, placer, linkPlacer, landing, linkTypes, buildableModules);
            missionView = new HudMission(root, mission, events);
            basePanel = new HudBasePanel(root, crew, modules);
            buildingPanel = new HudBuildingPanel(root, crew, resources, clock, mission != null ? mission.Deliveries : null);

            root.Q<Button>("rotate-left").clicked += cameraController.RotateLeft;
            root.Q<Button>("rotate-right").clicked += cameraController.RotateRight;

            toast = root.Q<Label>("toast");
            MessageLog.Posted += ShowToast;
            if (!string.IsNullOrEmpty(MessageLog.Last)) ShowToast(MessageLog.Last, 6f, false);

            panel = root.panel;
            UiHitTest.RegisterPanel(panel);
        }

        private void OnDisable()
        {
            MessageLog.Posted -= ShowToast;
            missionView?.Unsubscribe();
            basePanel?.Unsubscribe();
            buildingPanel?.Unsubscribe();
            // Panel zapamiętany przy włączeniu – przy zamykaniu gry dokument UI może już nie istnieć.
            if (panel != null) UiHitTest.UnregisterPanel(panel);
            panel = null;
        }

        private void Update()
        {
            // Pasek akcji reaguje od razu (kursor przy budowie), reszta – kilka razy na sekundę.
            buildMenu.Refresh();
            missionView.UpdateStormOverlay();
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                if (buildingPanel.IsOpen) buildingPanel.Close();
                else if (basePanel.IsOpen) basePanel.Close();
            }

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
            warnings.Refresh();
            crewPanel.Refresh();
            missionView.Refresh();
            basePanel.Refresh();
            buildingPanel.Refresh();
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
