using MarsColony.Audio;
using System;
using System.Collections.Generic;
using MarsColony.CameraControl;
using MarsColony.ResourceSystem;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MarsColony.Building
{
    /// <summary>
    /// Stawianie modułów na siatce.
    ///
    /// Bez wybranego modułu: podświetla pole pod kursorem (albo ostatnio stuknięte pole).
    /// Z wybranym modułem pokazuje półprzezroczysty podgląd (zielony = można, czerwony = nie):
    ///  - mysz: podgląd idzie za kursorem, klik = postaw, prawy przycisk / Esc = anuluj;
    ///  - dotyk: stuknięcie przenosi podgląd, przeciągnięcie podglądu go przesuwa,
    ///           przycisk „Zbuduj” zatwierdza (ConfirmPlacement), „Anuluj” – CancelPlacement.
    /// Segmenty bazy same przyciągają się do najbliższego wolnego złącza (rakiety albo innego segmentu).
    ///
    /// DefaultExecutionOrder(-50): ten skrypt działa przed kamerą, żeby zdążyć zablokować
    /// przesuwanie widoku, gdy palec złapie podgląd budynku.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class BuildingPlacer : MonoBehaviour
    {
        [Header("Odwołania")]
        [SerializeField] private Camera cam;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private IsometricCameraController cameraController;
        [Tooltip("Z tego płacimy za budowę")]
        [SerializeField] private ResourceManager resources;
        [Tooltip("Tu trafia postawiony moduł, żeby produkował i zużywał zasoby")]
        [SerializeField] private ModuleSimulation modules;
        [Tooltip("Półprzezroczysty materiał podglądu i podświetlenia pól")]
        [SerializeField] private Material overlayMaterial;
        [Tooltip("Rodzic postawionych budynków (porządek w Hierarchy)")]
        [SerializeField] private Transform buildingsParent;
        [Tooltip("Kolorowa mapa wydajności terenu przy stawianiu paneli, ekstraktora, kopalni")]
        [SerializeField] private TerrainOverlay terrainOverlay;

        [Header("Kolory")]
        [SerializeField] private Color hoverColor = new Color(1f, 1f, 1f, 0.3f);
        [SerializeField] private Color hoverBlockedColor = new Color(1f, 0.3f, 0.2f, 0.25f);
        [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.45f, 0.45f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.2f, 0.45f);
        [Tooltip("Kolor placu budowy (moduł jeszcze niezbudowany przez załogę)")]
        [SerializeField] private Color constructionColor = new Color(1f, 0.6f, 0.2f, 0.4f);

        [Header("Dotyk")]
        [Tooltip("Ruch palca/myszy mniejszy niż ten (w calach) to stuknięcie/klik, większy – przeciągnięcie")]
        [SerializeField, Min(0.01f)] private float tapThresholdInches = 0.06f;

        /// <summary>Wywoływane, gdy zmienia się tryb, podgląd albo komunikat (np. dla menu budowy).</summary>
        public event Action StateChanged;

        public bool IsPlacing => current != null;
        /// <summary>Rodzic postawionych budynków – kolejność dzieci to kolejność budowy (zapis gry).</summary>
        public Transform BuildingsParent => buildingsParent;

        /// <summary>Włączone narzędzie kabli/rur/torów (LinkPlacer) – wtedy ten skrypt nie reaguje na kliknięcia.</summary>
        public bool LinkToolActive { get; set; }
        /// <summary>Gracz coś buduje albo łączy – kliknięcia w świat nie są rozkazami dla załogi.</summary>
        public bool IsBusy => IsPlacing || LinkToolActive;
        /// <summary>Wydajność terenu w miejscu podglądu (1 = 100%).</summary>
        public float TargetEfficiency { get; private set; } = 1f;

        /// <summary>Gdy true, budowa jest zablokowana (np. przed lądowaniem rakiety).</summary>
        public bool Locked { get; set; }
        public ModuleDefinition CurrentModule => current;
        /// <summary>Czy w obecnym miejscu podglądu da się postawić moduł i czy nas na niego stać.</summary>
        public bool CanConfirm => IsPlacing && hasTarget && targetValid && CanAfford(current);

        /// <summary>Czy starczy zasobów na budowę modułu.</summary>
        public bool CanAfford(ModuleDefinition module) => resources == null || resources.CanAfford(module.Cost);
        /// <summary>Podpowiedź dla gracza, co się dzieje.</summary>
        public string StatusMessage { get; private set; } = "";

        private ModuleDefinition current;
        private GameObject ghost;
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock ghostBlock;
        private CellHighlighter cellHighlight;
        private CellHighlighter footprintHighlight;

        // Obecny cel podglądu
        private bool hasTarget;
        private bool targetValid;
        private RectInt targetArea;
        private BaseSegment.Connector targetConnector;

        // Podświetlenie pola (bez wybranego modułu)
        private bool hasHighlightCell;
        private Vector2Int highlightCell;
        private bool showingModuleStatus;

        // Wejście
        private bool usingTouch;
        private bool mousePressed;
        private bool mousePressOverUI;
        private Vector2 mousePressPosition;
        private int touchId = -1;
        private bool touchIsTap;
        private Vector2 touchStartPosition;
        private bool draggingGhost;

        private float TapThresholdPixels => Screen.dpi > 0f ? Screen.dpi * tapThresholdInches : 10f;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
            ghostBlock = new MaterialPropertyBlock();
            // Nakładki mają siatkę w układzie świata, więc ten obiekt powinien stać w (0,0,0) bez obrotu.
            cellHighlight = CellHighlighter.Create("CellHighlight", transform, overlayMaterial);
            footprintHighlight = CellHighlighter.Create("FootprintHighlight", transform, overlayMaterial);
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
            EndGhostDrag();
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && IsPlacing)
            {
                CancelPlacement();
                EscapeKey.Consume();
            }

            if (LinkToolActive)
            {
                // Narzędzie połączeń ma własne podświetlenia.
                hasHighlightCell = false;
                cellHighlight.Hide();
                return;
            }

            HandleTouch();
            HandleMouse();
            UpdateStatus(); // zasoby rosną/maleją z czasem, więc „stać nas / nie stać” może się zmienić
            UpdateVisuals();
        }

        // ---------- Publiczne metody (menu budowy) ----------

        /// <summary>Wybór modułu z menu: pojawia się podgląd na środku ekranu.</summary>
        public void StartPlacing(ModuleDefinition module)
        {
            if (module == null || module.Prefab == null) return;
            if (Locked)
            {
                SetTransientStatus("Budowa możliwa dopiero po wylądowaniu rakiety");
                return;
            }

            if (modules != null && !modules.CanBuildMore(module, out string limit))
            {
                SetTransientStatus($"{module.DisplayName}: {limit}");
                GameSounds.Play(GameSound.Deny);
                return;
            }

            if (modules != null && !modules.MeetsRequirements(module, out string missing))
            {
                SetTransientStatus($"{module.DisplayName}: najpierw zbuduj – {missing}");
                GameSounds.Play(GameSound.Deny);
                return;
            }

            CancelPlacement();
            current = module;
            CreateGhost(module);
            if (terrainOverlay != null) terrainOverlay.Show(module.TerrainPreference);

            // Startowo podgląd na środku ekranu (na telefonie nie ma kursora).
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (grid.TryGetCell(cam.ScreenPointToRay(screenCenter), out Vector2Int cell))
            {
                SetTarget(cell);
            }
            else
            {
                hasTarget = false;
                SetStatus($"{module.DisplayName}: wskaż miejsce na mapie");
            }
        }

        /// <summary>Stawia moduł w miejscu podglądu (przycisk „Zbuduj” albo klik myszą).</summary>
        public void ConfirmPlacement()
        {
            if (!CanConfirm) return;

            ModuleDefinition module = current;
            if (resources != null && !resources.TrySpend(module.Cost))
            {
                SetStatus($"{module.DisplayName}: brakuje {resources.DescribeMissing(module.Cost)}");
                GameSounds.Play(GameSound.Deny);
                return;
            }
            Quaternion rotation = targetConnector != null
                ? Quaternion.LookRotation(new Vector3(targetConnector.Direction.x, 0f, targetConnector.Direction.y))
                : Quaternion.identity;
            CreateBuilding(module, targetArea, rotation, targetConnector, out ConstructionSite site);

            ClearPlacement();
            GameSounds.Play(GameSound.Place);
            SetTransientStatus(site != null && !site.IsComplete
                ? $"Plac budowy: {module.DisplayName} – czeka na załogę"
                : $"Postawiono: {module.DisplayName}");
        }

        /// <summary>
        /// Plac budowy na siatce: zajęte pola, przeszkoda dla nawigacji, a segment bazy podpięty do złącza.
        /// Moduł zacznie działać, gdy załoga skończy budowę (ConstructionSite).
        /// </summary>
        private GameObject CreateBuilding(ModuleDefinition module, RectInt area, Quaternion rotation,
            BaseSegment.Connector connector, out ConstructionSite site)
        {
            GameObject instance = Instantiate(module.Prefab, grid.AreaCenter(area), rotation, buildingsParent);
            instance.name = module.DisplayName;
            var building = instance.AddComponent<PlacedBuilding>();
            building.Init(module, area, connector);
            grid.Occupy(area, building);

            // Astronauci obchodzą budynek, a moduł działa dopiero po zbudowaniu przez załogę.
            NavObstacle.AddFor(instance, grid, area);
            site = instance.AddComponent<ConstructionSite>();
            site.Init(module, area, modules, overlayMaterial, constructionColor);

            // Segment bazy: podpięty do złącza, wnosi własne 3 wolne złącza.
            // (Po placu budowy, żeby znaczniki złączy nie dostały „budowlanego” materiału.)
            if (connector != null)
            {
                instance.AddComponent<BaseSegment>().Init(module.DisplayName, area, grid, connector, module.ConnectorsPerSide);
            }

            return instance;
        }

        /// <summary>
        /// Wczytanie zapisu: stawia budynek bez płacenia, z gotową częścią budowy (workDone godzin).
        /// Gdy praca jest pełna, od razu działa (ModuleRuntime).
        /// </summary>
        public GameObject RestoreBuilding(ModuleDefinition module, RectInt area, Quaternion rotation,
            BaseSegment.Connector connector, float workDone)
        {
            if (module == null || module.Prefab == null) return null;
            GameObject instance = CreateBuilding(module, area, rotation, connector, out ConstructionSite site);
            if (site != null) site.RestoreWork(workDone);
            return instance;
        }

        /// <summary>Wyjście z trybu budowy bez stawiania.</summary>
        public void CancelPlacement()
        {
            if (!IsPlacing) return;
            ClearPlacement();
            SetStatus("");
        }

        // ---------- Wejście: dotyk ----------

        private void HandleTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count == 0) return;

            usingTouch = true;

            // Dwa palce = przybliżanie kamerą, nie budowanie.
            if (touches.Count > 1)
            {
                touchIsTap = false;
                EndGhostDrag();
                return;
            }

            Touch touch = touches[0];
            Vector2 position = touch.screenPosition;

            if (touch.phase == TouchPhase.Began)
            {
                touchId = touch.touchId;
                touchStartPosition = position;
                touchIsTap = !UiHitTest.IsOverUI(position);

                // Palec na podglądzie budynku = przeciąganie podglądu zamiast kamery.
                if (touchIsTap && IsPlacing && hasTarget && TryGetCell(position, out Vector2Int cell)
                    && targetArea.Contains(cell))
                {
                    draggingGhost = true;
                    if (cameraController != null) cameraController.PointerPanBlocked = true;
                }

                return;
            }

            if (touch.touchId != touchId)
            {
                return; // np. został drugi palec po szczypaniu – ignorujemy
            }

            if ((position - touchStartPosition).magnitude > TapThresholdPixels)
            {
                touchIsTap = false;
            }

            if (draggingGhost && TryGetCell(position, out Vector2Int dragCell))
            {
                SetTarget(dragCell);
            }

            if (touch.phase == TouchPhase.Ended)
            {
                if (touchIsTap && TryGetCell(position, out Vector2Int tapCell))
                {
                    if (IsPlacing)
                    {
                        SetTarget(tapCell); // stuknięcie przenosi podgląd, budowa dopiero po „Zbuduj”
                    }
                    else
                    {
                        hasHighlightCell = true;
                        highlightCell = tapCell;
                    }
                }

                EndGhostDrag();
                touchId = -1;
            }
            else if (touch.phase == TouchPhase.Canceled)
            {
                EndGhostDrag();
                touchId = -1;
            }
        }

        private void EndGhostDrag()
        {
            draggingGhost = false;
            if (cameraController != null) cameraController.PointerPanBlocked = false;
        }

        // ---------- Wejście: mysz ----------

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            // Ruch myszą = gracz używa myszy (a nie dotyku).
            if (Touch.activeTouches.Count == 0 && mouse.delta.ReadValue().sqrMagnitude > 0f)
            {
                usingTouch = false;
            }

            if (usingTouch) return;

            Vector2 position = mouse.position.ReadValue();
            bool overUI = UiHitTest.IsOverUI(position);
            Vector2Int cell = default;
            bool onMap = !overUI && TryGetCell(position, out cell);

            // Najechanie kursorem
            hasHighlightCell = onMap;
            if (onMap)
            {
                highlightCell = cell;
                if (IsPlacing) SetTarget(cell);
            }

            // Prawy z wciśniętym lewym to obrót kamery, nie anulowanie.
            if (mouse.rightButton.wasPressedThisFrame && !mouse.leftButton.isPressed && IsPlacing)
            {
                CancelPlacement();
            }

            // Klik = wciśnięcie i puszczenie bez przeciągania (przeciąganie przesuwa kamerę).
            if (mouse.leftButton.wasPressedThisFrame)
            {
                mousePressed = true;
                mousePressOverUI = overUI;
                mousePressPosition = position;
            }

            if (mousePressed && mouse.leftButton.wasReleasedThisFrame)
            {
                mousePressed = false;
                bool isClick = !mousePressOverUI && (position - mousePressPosition).magnitude <= TapThresholdPixels;
                if (isClick && IsPlacing)
                {
                    ConfirmPlacement();
                }
            }
        }

        // ---------- Cel podglądu ----------

        /// <summary>
        /// Dodatkowe reguły stawiania budynków od innych systemów: (moduł, obszar) → null = można, tekst = dlaczego nie.
        /// </summary>
        public static readonly List<System.Func<ModuleDefinition, RectInt, string>> PlacementRules =
            new List<System.Func<ModuleDefinition, RectInt, string>>();

        private string ruleError;

        /// <summary>Ustawia podgląd dla pola wskazanego kursorem/palcem.</summary>
        private void SetTarget(Vector2Int pointerCell)
        {
            if (!IsPlacing) return;

            Vector2Int footprint = current.Footprint;
            if (current.Placement == ModulePlacement.Docked)
            {
                targetConnector = BaseSegment.FindBestFreeConnector(pointerCell, footprint, grid);
                if (targetConnector == null)
                {
                    hasTarget = false;
                    targetValid = false;
                    SetStatus("Brak wolnych złączy w bazie");
                    return;
                }

                targetArea = targetConnector.GetAttachedArea(footprint);
            }
            else
            {
                targetConnector = null;
                // Wolnostojący: środek budynku pod kursorem/palcem.
                Vector2Int origin = pointerCell - new Vector2Int((footprint.x - 1) / 2, (footprint.y - 1) / 2);
                targetArea = new RectInt(origin, footprint);
            }

            hasTarget = true;
            TargetEfficiency = grid.GetTerrainEfficiency(targetArea, current.TerrainPreference);
            targetValid = grid.CanPlace(targetArea, current.MaxHeightDifference)
                          && TargetEfficiency >= current.MinTerrainEfficiency;
            // Dodatkowe reguły innych systemów (np. wiertnia tylko przy odkrytym złożu, dom tylko pod kopułą).
            ruleError = null;
            if (targetValid)
            {
                foreach (System.Func<ModuleDefinition, RectInt, string> rule in PlacementRules)
                {
                    ruleError = rule(current, targetArea);
                    if (ruleError == null) continue;
                    targetValid = false;
                    break;
                }
            }

            UpdateStatus();
        }

        /// <summary>Podpowiedź dla gracza: można stawiać / teren zły / brakuje zasobów.</summary>
        private void UpdateStatus()
        {
            if (!IsPlacing)
            {
                UpdateHoverStatus();
                return;
            }

            if (!hasTarget) return;

            string where = targetConnector != null ? $" (przy: {targetConnector.Owner.DisplayName})" : "";
            if (current.TerrainPreference != TerrainPreference.None)
            {
                where += $" · wydajność {Mathf.RoundToInt(TargetEfficiency * 100f)}%";
            }

            if (!targetValid && ruleError != null)
            {
                SetStatus($"{current.DisplayName}{where}: {ruleError}");
            }
            else if (!targetValid && TargetEfficiency < current.MinTerrainEfficiency)
            {
                SetStatus($"{current.DisplayName}{where}: {TerrainEfficiency.Describe(current.TerrainPreference)}");
            }
            else if (!targetValid)
            {
                SetStatus($"{current.DisplayName}{where}: teren za stromy albo zajęty");
            }
            else if (!CanAfford(current))
            {
                SetStatus($"{current.DisplayName}: brakuje {resources.DescribeMissing(current.Cost)}");
            }
            else
            {
                SetStatus($"{current.DisplayName}{where}: {(usingTouch ? "stuknij „Zbuduj”" : "kliknij, aby postawić")}");
            }
        }

        /// <summary>Bez trybu budowy: stan modułu pod kursorem / stukniętego, np. „Generator tlenu: brak prądu”.</summary>
        private void UpdateHoverStatus()
        {
            ModuleRuntime module = null;
            IGridStatus statusSource = null;
            if (hasHighlightCell && grid.GetOccupant(highlightCell) is Component occupant)
            {
                module = occupant.GetComponent<ModuleRuntime>();
                statusSource = occupant.GetComponent<IGridStatus>();
            }

            if (statusSource != null)
            {
                SetStatus($"{statusSource.StatusTitle}: {statusSource.GetStatusText()}");
                showingModuleStatus = true;
            }
            else if (module != null && modules != null)
            {
                SetStatus($"{module.Definition.DisplayName}: {module.GetStatusText(modules.Clock)}");
                showingModuleStatus = true;
            }
            else if (showingModuleStatus)
            {
                SetStatus("");
                showingModuleStatus = false;
            }
            else if (transientStatusUntil > 0f && Time.unscaledTime > transientStatusUntil)
            {
                // Jednorazowy komunikat (np. „Plac budowy…”) znika po chwili.
                SetStatus("");
                transientStatusUntil = 0f;
            }
        }

        // ---------- Wygląd ----------

        private void UpdateVisuals()
        {
            // Wolne złącza bazy widać tylko wtedy, gdy stawiamy segment.
            BaseSegment.ShowMarkers(IsPlacing && current.Placement == ModulePlacement.Docked);

            if (IsPlacing && hasTarget)
            {
                Color color = targetValid && CanAfford(current) ? validColor : invalidColor;

                ghost.SetActive(true);
                ghost.transform.SetPositionAndRotation(
                    grid.AreaCenter(targetArea),
                    targetConnector != null
                        ? Quaternion.LookRotation(new Vector3(targetConnector.Direction.x, 0f, targetConnector.Direction.y))
                        : Quaternion.identity);
                ghostBlock.SetColor("_BaseColor", color);
                foreach (Renderer r in ghostRenderers) r.SetPropertyBlock(ghostBlock);

                footprintHighlight.Show(grid, targetArea, color);
                cellHighlight.Hide();
                return;
            }

            if (ghost != null) ghost.SetActive(false);
            footprintHighlight.Hide();

            if (!IsPlacing && hasHighlightCell && !Locked)
            {
                bool canBuildHere = grid.IsBuildable(highlightCell) && grid.IsFree(highlightCell);
                cellHighlight.Show(grid, new RectInt(highlightCell, Vector2Int.one), canBuildHere ? hoverColor : hoverBlockedColor);
            }
            else
            {
                cellHighlight.Hide();
            }
        }

        private void CreateGhost(ModuleDefinition module)
        {
            ghost = Instantiate(module.Prefab, transform);
            ghost.name = "Podgląd: " + module.DisplayName;

            // Podgląd nie koliduje i używa półprzezroczystego materiału.
            foreach (Collider c in ghost.GetComponentsInChildren<Collider>()) Destroy(c);
            ghostRenderers = ghost.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in ghostRenderers)
            {
                var materials = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = overlayMaterial;
                r.sharedMaterials = materials;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            ghost.SetActive(false);
        }

        private void ClearPlacement()
        {
            if (ghost != null) Destroy(ghost);
            ghost = null;
            ghostRenderers = null;
            current = null;
            hasTarget = false;
            targetConnector = null;
            if (terrainOverlay != null) terrainOverlay.Hide();
            EndGhostDrag();
            StateChanged?.Invoke();
        }

        /// <summary>Komunikat, który sam zniknie po kilku sekundach.</summary>
        private void SetTransientStatus(string message)
        {
            SetStatus(message);
            transientStatusUntil = Time.unscaledTime + TransientStatusSeconds;
        }

        private const float TransientStatusSeconds = 4f;
        private float transientStatusUntil;

        private void SetStatus(string message)
        {
            if (message == StatusMessage) return;
            StatusMessage = message;
            StateChanged?.Invoke();
        }

        private bool TryGetCell(Vector2 screenPosition, out Vector2Int cell)
        {
            return grid.TryGetCell(cam.ScreenPointToRay(screenPosition), out cell);
        }
    }
}
