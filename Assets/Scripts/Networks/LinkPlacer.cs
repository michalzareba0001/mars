using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MarsColony.Networks
{
    /// <summary>
    /// Kładzenie kabli, rur i torów: „klik źródło → klik cel”, trasa wyznacza się sama.
    ///  - mysz: klik w budynek = źródło, najechanie na drugi = podgląd trasy, klik = połącz;
    ///          prawy przycisk / Esc = cofnij wybór źródła albo wyjdź z narzędzia;
    ///  - dotyk: stuknij źródło, stuknij cel (podgląd), przycisk „Połącz” zatwierdza.
    /// Wybranie dwóch budynków, które już są połączone tym rodzajem sieci, pozwala połączenie rozebrać
    /// (załoga zwija je pole po polu; nieukończone znika od razu z pełnym zwrotem).
    /// </summary>
    [DefaultExecutionOrder(-49)]
    public class LinkPlacer : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private NetworkManager networks;
        [SerializeField] private BuildingPlacer placer;
        [Tooltip("Półprzezroczysty materiał podglądu i podświetlenia pól")]
        [SerializeField] private Material overlayMaterial;
        [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.45f, 0.6f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.2f, 0.6f);
        [SerializeField] private Color removeColor = new Color(1f, 0.7f, 0.2f, 0.6f);
        [SerializeField, Min(0.01f)] private float tapThresholdInches = 0.06f;

        public event Action StateChanged;

        public bool IsActive => current != null;
        public LinkDefinition Current => current;
        public string StatusMessage { get; private set; } = "";
        public bool CanConfirm => IsActive && target != null
                                  && ((existing != null && !existing.IsDismantling) || (existing == null && routeFound && affordable && targetAllowed));
        public string ConfirmText => existing != null ? "Rozbierz" : "Połącz";
        /// <summary>
        /// Czy pokazać przyciski „Połącz”/„Anuluj”. Tylko przy dotyku – myszą klik w cel od razu łączy,
        /// a prawy przycisk / Esc cofa, więc na PC przyciski są zbędne.
        /// </summary>
        public bool ShowButtons => usingTouch || Mouse.current == null;

        private LinkDefinition current;
        private GameObject source;
        private GameObject target;
        private NetworkLink existing;
        private bool routeFound;
        private bool affordable;
        private bool targetAllowed;
        private readonly List<Vector2Int> path = new List<Vector2Int>();

        private LineRenderer preview;
        private MaterialPropertyBlock previewBlock;
        private CellHighlighter sourceHighlight;
        private CellHighlighter targetHighlight;

        private bool usingTouch;
        private bool mousePressed;
        private bool mousePressOverUI;
        private Vector2 mousePressPosition;
        private int touchId = -1;
        private bool touchIsTap;
        private Vector2 touchStartPosition;

        private float TapThresholdPixels => Screen.dpi > 0f ? Screen.dpi * tapThresholdInches : 10f;

        private void Awake()
        {
            if (cam == null) cam = Camera.main;
            sourceHighlight = CellHighlighter.Create("LinkSource", transform, overlayMaterial);
            targetHighlight = CellHighlighter.Create("LinkTarget", transform, overlayMaterial);

            var go = new GameObject("LinkPreview");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            preview = go.AddComponent<LineRenderer>();
            preview.useWorldSpace = true;
            preview.alignment = LineAlignment.TransformZ;
            preview.widthMultiplier = 0.3f;
            preview.sharedMaterial = overlayMaterial;
            preview.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            preview.enabled = false;
            previewBlock = new MaterialPropertyBlock();
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        // ---------- Publiczne (menu budowy) ----------

        public void StartTool(LinkDefinition definition)
        {
            if (definition == null) return;
            if (placer != null && placer.Locked)
            {
                MessageLog.Post("Budowa możliwa dopiero po wylądowaniu rakiety", 4f);
                return;
            }

            if (placer != null) placer.CancelPlacement();
            current = definition;
            if (placer != null) placer.LinkToolActive = true;
            ClearSelection();
            Notify();
        }

        public void Cancel()
        {
            if (!IsActive) return;
            current = null;
            if (placer != null) placer.LinkToolActive = false;
            ClearSelection();
            Notify();
        }

        /// <summary>Kładzie (albo rozbiera) połączenie między wybranymi budynkami.</summary>
        public void Confirm()
        {
            if (!CanConfirm) return;
            if (existing != null)
            {
                bool wasBuilt = existing.IsBuilt;
                networks.OrderDismantle(existing);
                string names = $"{current.DisplayName} {NetworkManager.GetName(source)} – {NetworkManager.GetName(target)}";
                MessageLog.Post(wasBuilt
                    ? $"Zlecono rozbiórkę: {names} – załoga zwinie połączenie (zwrot {Mathf.RoundToInt(current.RefundOnRemove * 100f)}%)."
                    : $"Anulowano: {names} (pełny zwrot).", 4f);
            }
            else if (networks.CreateLink(current, source, target, path) != null)
            {
                MessageLog.Post($"Zlecono: {current.DisplayName} {NetworkManager.GetName(source)} – {NetworkManager.GetName(target)} " +
                                $"({path.Count} pól) – załoga zaraz zacznie układać.", 4f);
            }

            // Zostajemy w narzędziu – od razu można łączyć dalej (np. kolejne panele).
            ClearSelection();
            Notify();
        }

        // ---------- Pętla ----------

        private void Update()
        {
            if (!IsActive) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                Back();
                EscapeKey.Consume();
            }

            HandleTouch();
            HandleMouse();
            RefreshStatus();
        }

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || Touch.activeTouches.Count > 0) return;
            // Po dotyku ignorujemy „mysz”, dopóki się naprawdę nie poruszy (telefon udaje mysz).
            if (mouse.delta.ReadValue().sqrMagnitude > 0f && usingTouch)
            {
                usingTouch = false;
                Notify(); // podpowiedź w pasku: „kliknij” zamiast „stuknij”
            }
            if (usingTouch) return;
            Vector2 position = mouse.position.ReadValue();
            bool overUI = UiHitTest.IsOverUI(position);

            // Najechanie na budynek przy wybranym źródle = podgląd trasy.
            if (source != null && !overUI) SetTarget(BuildingUnder(position));

            // Prawy z wciśniętym lewym to obrót kamery, nie cofnięcie.
            if (mouse.rightButton.wasPressedThisFrame && !mouse.leftButton.isPressed) Back();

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
                if (isClick) OnTap(position, true);
            }
        }

        private void HandleTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count != 1)
            {
                touchIsTap = false;
                return;
            }

            if (!usingTouch)
            {
                usingTouch = true;
                Notify();
            }
            Touch touch = touches[0];
            Vector2 position = touch.screenPosition;
            if (touch.phase == TouchPhase.Began)
            {
                touchId = touch.touchId;
                touchStartPosition = position;
                touchIsTap = !UiHitTest.IsOverUI(position);
                return;
            }

            if (touch.touchId != touchId) return;
            if ((position - touchStartPosition).magnitude > TapThresholdPixels) touchIsTap = false;
            if (touch.phase != TouchPhase.Ended) return;
            touchId = -1;
            if (touchIsTap) OnTap(position, false);
        }

        private void OnTap(Vector2 screenPosition, bool mouse)
        {
            GameObject building = BuildingUnder(screenPosition);
            if (building == null)
            {
                ClearSelection(); // stuknięcie w pusty teren = od nowa
                Notify();
                return;
            }

            if (source == null)
            {
                if (!NetworkManager.CanConnect(building, current))
                {
                    MessageLog.Post($"{NetworkManager.GetName(building)} nie korzysta z tego połączenia ({current.DisplayName.ToLowerInvariant()}).", 4f);
                    return;
                }

                source = building;
                sourceHighlight.Show(networks.Grid, NetworkManager.GetArea(source), validColor);
                Notify();
                return;
            }

            if (building == source) return;
            SetTarget(building);
            // Myszą klik w cel od razu łączy; na dotyku podgląd i przycisk „Połącz”.
            if (mouse) Confirm();
        }

        /// <summary>Esc / prawy przycisk: najpierw cofa wybór źródła, potem wychodzi z narzędzia.</summary>
        private void Back()
        {
            if (source != null)
            {
                ClearSelection();
                Notify();
            }
            else
            {
                Cancel();
            }
        }

        // ---------- Cel i podgląd ----------

        private void SetTarget(GameObject building)
        {
            if (building == source) building = null;
            if (building == target) return;
            target = building;
            existing = null;
            routeFound = false;
            path.Clear();

            if (target == null)
            {
                targetHighlight.Hide();
                preview.enabled = false;
                Notify();
                return;
            }

            existing = networks.FindLink(source, target, current.Transport);
            targetAllowed = NetworkManager.CanConnect(target, current)
                            && !(NetworkManager.IsBaseNode(source) && NetworkManager.IsBaseNode(target));
            if (existing != null)
            {
                path.AddRange(existing.Cells);
                routeFound = true;
            }
            else if (targetAllowed)
            {
                routeFound = networks.TryRoute(source, target, current, path);
            }

            affordable = routeFound && networks.CanAfford(current, path.Count);
            Color color = existing != null ? removeColor : CanConfirm ? validColor : invalidColor;
            targetHighlight.Show(networks.Grid, NetworkManager.GetArea(target), color);
            ShowPreview(color);
            Notify();
        }

        private void ShowPreview(Color color)
        {
            if (!routeFound || path.Count == 0)
            {
                preview.enabled = false;
                return;
            }

            Vector3[] points = networks.BuildPolyline(source, target, path, 0.25f);
            preview.positionCount = points.Length;
            preview.SetPositions(points);
            previewBlock.SetColor("_BaseColor", color);
            preview.SetPropertyBlock(previewBlock);
            preview.enabled = true;
        }

        private void RefreshStatus()
        {
            // Zasoby zmieniają się z czasem – sprawdzamy, czy nadal nas stać.
            if (target != null && existing == null && routeFound)
            {
                bool nowAffordable = networks.CanAfford(current, path.Count);
                if (nowAffordable != affordable)
                {
                    affordable = nowAffordable;
                    Notify();
                }
            }
        }

        private void Notify()
        {
            StatusMessage = BuildStatus();
            StateChanged?.Invoke();
        }

        private string BuildStatus()
        {
            if (!IsActive) return "";
            string name = current.DisplayName;
            // Na PC nie ma przycisku „Anuluj” – podpowiadamy prawy przycisk / Esc.
            string back = ShowButtons ? "" : " (prawy przycisk / Esc – wyjdź)";
            if (source == null) return $"{name}: wskaż pierwszy budynek (źródło){back}";
            string from = NetworkManager.GetName(source);
            if (target == null) return $"{name} od: {from} – wskaż budynek docelowy{(ShowButtons ? "" : " (prawy przycisk / Esc – cofnij)")}";

            string to = NetworkManager.GetName(target);
            if (existing != null && existing.IsDismantling) return $"{from} – {to}: połączenie w rozbiórce.";
            if (existing != null && !existing.IsBuilt) return $"{from} – {to}: połączenie w budowie. Anulować? (pełny zwrot)";
            if (existing != null) return $"{from} – {to}: już połączone. Rozebrać? (zwrot {Mathf.RoundToInt(current.RefundOnRemove * 100f)}%)";
            if (!NetworkManager.CanConnect(target, current)) return $"{to} nie korzysta z tego połączenia";
            if (!targetAllowed) return "Oba budynki są w bazie – w środku są już połączone";
            if (!routeFound) return $"{from} – {to}: nie da się poprowadzić trasy";

            string cost = current.CostResource != null
                ? $"{TextFormat.Number(networks.GetCost(current, path.Count))} {current.CostResource.Unit}"
                : "za darmo";
            string end = affordable ? (usingTouch ? "stuknij „Połącz”" : "kliknij, aby połączyć") : "brakuje materiałów";
            string work = TextFormat.Number(current.GetBuildHours(path.Count));
            string far = current.LongRouteCells > 0 && path.Count > current.LongRouteCells
                ? $" (długa trasa: pola ponad {current.LongRouteCells} ×{TextFormat.Number(current.LongRouteCostMultiplier)} koszt, ×{TextFormat.Number(current.LongRouteHoursMultiplier)} praca)"
                : "";
            return $"{from} – {to}: {path.Count} pól, koszt {cost}, praca {work} h{far} – {end}";
        }

        private void ClearSelection()
        {
            source = null;
            target = null;
            existing = null;
            routeFound = false;
            path.Clear();
            sourceHighlight.Hide();
            targetHighlight.Hide();
            if (preview != null) preview.enabled = false;
        }

        private GameObject BuildingUnder(Vector2 screenPosition)
        {
            if (!networks.Grid.TryGetCell(cam.ScreenPointToRay(screenPosition), out Vector2Int cell)) return null;
            return networks.BuildingAt(cell);
        }
    }
}
