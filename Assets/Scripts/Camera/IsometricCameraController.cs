using MarsColony.UI;
using MarsColony.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
// Unity ma dwie klasy Touch i dwa typy TouchPhase (stary i nowy Input System) – wskazujemy nowe.
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

// Namespace "CameraControl", a nie "Camera": przy "MarsColony.Camera" słowo Camera
// w naszym kodzie oznaczałoby namespace zamiast kamery Unity.
namespace MarsColony.CameraControl
{
    /// <summary>
    /// Kamera izometryczna (ortograficzna) nad płaskim terenem.
    /// Skrypt siedzi na obiekcie "CameraRig" – to punkt na ziemi, w który patrzy kamera.
    /// Rig obraca się tylko wokół osi Y, a kamera (dziecko) jest odsunięta i pochylona.
    ///
    /// Sterowanie:
    ///  - dotyk: przeciągnięcie 1 palcem = przesuwanie, 2 palce = przybliżanie, przesuwanie
    ///           i obrót (kręcenie palcami wokół siebie);
    ///  - mysz: przeciągnięcie lewym przyciskiem = przesuwanie, kółko = przybliżanie,
    ///          przeciągnięcie środkowym albo lewym i prawym naraz = obrót,
    ///          kursor przy krawędzi ekranu = przesuwanie;
    ///  - klawiatura: WASD / strzałki = przesuwanie, Q / E = obrót o 90°.
    /// </summary>
    public class IsometricCameraController : MonoBehaviour
    {
        [Header("Odwołania")]
        [Tooltip("Kamera – dziecko tego obiektu")]
        [SerializeField] private Camera cam;
        [Tooltip("Teren – z niego bierzemy granice ruchu kamery (opcjonalne)")]
        [SerializeField] private GroundGrid ground;

        [Header("Kąt widoku")]
        [Tooltip("Nachylenie kamery w dół (stopnie). Klasyczna izometria gier: 30°")]
        [SerializeField, Range(10f, 89f)] private float pitch = 30f;
        [Tooltip("Startowy obrót widoku (stopnie). 45° daje widok na róg siatki")]
        [SerializeField] private float startYaw = 45f;
        [Tooltip("Odległość kamery od punktu na ziemi. W widoku ortograficznym nie zmienia wielkości obrazu")]
        [SerializeField, Min(5f)] private float distance = 60f;

        [Header("Przybliżanie (rozmiar ortograficzny = pół wysokości ekranu w metrach)")]
        [SerializeField, Min(1f)] private float startZoom = 12f;
        [SerializeField, Min(1f)] private float minZoom = 4f;
        [SerializeField, Min(1f)] private float maxZoom = 32f;
        [Tooltip("O jaką część zmienia się zoom na jeden „ząbek” kółka myszy")]
        [SerializeField, Range(0.02f, 0.5f)] private float wheelZoomStep = 0.12f;

        [Header("Przesuwanie")]
        [Tooltip("Prędkość WASD / krawędzi ekranu: ile „wysokości ekranu” na sekundę")]
        [SerializeField, Min(0.1f)] private float keyboardPanSpeed = 1.2f;
        [SerializeField] private bool edgeScroll = true;
        [Tooltip("Szerokość pasa przy krawędzi ekranu, który przesuwa kamerę (piksele)")]
        [SerializeField, Min(1f)] private float edgeScrollBorder = 12f;
        [Tooltip("Od jakiej odległości (w calach) ruch palca/myszy jest przeciągnięciem, a nie kliknięciem")]
        [SerializeField, Min(0.01f)] private float dragThresholdInches = 0.06f;
        [Tooltip("Granice ruchu, gdy nie przypięto terenu (X/Z)")]
        [SerializeField] private Vector2 boundsMin = new Vector2(-32f, -32f);
        [SerializeField] private Vector2 boundsMax = new Vector2(32f, 32f);

        [Header("Obrót")]
        [Tooltip("Czas animacji obrotu o 90° (sekundy)")]
        [SerializeField, Min(0.01f)] private float rotationDuration = 0.25f;
        [Tooltip("Obrót myszą: ile stopni na przeciągnięcie przez całą szerokość ekranu")]
        [SerializeField, Min(1f)] private float mouseRotateDegrees = 270f;
        [Tooltip("Obrót palcami zaczyna się dopiero po skręceniu o tyle stopni (żeby nie kręcić przy przybliżaniu)")]
        [SerializeField, Range(0f, 30f)] private float twistThreshold = 8f;

        /// <summary>
        /// Czy gracz właśnie przeciąga widok. Przyda się w kroku 2: po przeciągnięciu
        /// puszczenie przycisku nie powinno liczyć się jako kliknięcie w pole siatki.
        /// </summary>
        public bool IsDragging => mouseDragging || touchDragging || mouseRotating;

        /// <summary>
        /// Gdy true, przeciąganie jednym palcem nie przesuwa kamery
        /// (np. gracz przeciąga właśnie podgląd budynku). Szczypanie i klawiatura działają dalej.
        /// </summary>
        public bool PointerPanBlocked { get; set; }

        private float zoom;
        private float currentYaw;
        private float targetYaw;
        private Collider groundCollider;

        // Mysz
        private bool mouseHasMoved;
        private bool mousePressed;
        private bool mouseDragging;
        private bool mousePressBlockedByUI;
        private Vector2 mousePressPosition;
        private Vector3 mouseDragAnchor;
        private bool mouseRotating;
        /// <summary>Po obrocie czekamy na puszczenie wszystkich przycisków (lewy nie może nagle przesuwać).</summary>
        private bool mouseWaitForRelease;
        private float mouseRotateLastX;

        // Dotyk
        private int lastTouchCount;
        private bool touchBlockedByUI;
        private bool touchDragging;
        private Vector2 touchStartPosition;
        private Vector3 touchDragAnchor;
        private float pinchStartDistance;
        private float pinchStartZoom;
        private Vector3 pinchAnchor;
        private float twistLastAngle;
        private float twistAccumulated;
        private bool twistActive;


        private float DragThresholdPixels => Screen.dpi > 0f ? Screen.dpi * dragThresholdInches : 10f;

        private void Awake()
        {
            if (cam == null)
            {
                cam = GetComponentInChildren<Camera>();
            }

            if (ground != null)
            {
                Vector3 center = ground.transform.position;
                Vector2 half = ground.SizeWorld * 0.5f;
                boundsMin = new Vector2(center.x - half.x, center.z - half.y);
                boundsMax = new Vector2(center.x + half.x, center.z + half.y);
                groundCollider = ground.GetComponent<Collider>();
            }

            zoom = Mathf.Clamp(startZoom, minZoom, maxZoom);
            currentYaw = targetYaw = startYaw;
            cam.orthographic = true;
            ApplyCameraTransform();
        }

        private void OnEnable()
        {
            // EnhancedTouch daje wygodną listę aktywnych palców (działa też w przeglądarce).
            EnhancedTouchSupport.Enable();
        }

        private void OnDisable()
        {
            EnhancedTouchSupport.Disable();
        }

        /// <summary>
        /// Menu na ekranie: kamera nie reaguje na mysz, dotyk i klawisze.
        /// Z IdleSpin &gt; 0 powoli obraca się wokół środka widoku (tło ekranu początkowego).
        /// </summary>
        public bool InputLocked { get; set; }

        /// <summary>Obrót w stopniach na sekundę, gdy wejście jest zablokowane (0 = stoi).</summary>
        public float IdleSpin { get; set; }

        private float shakeAmplitude;
        private float shakeStart;
        private float shakeSeconds;

        /// <summary>Wstrząs kamery (przyziemienie rakiety, wybuch), w czasie rzeczywistym, wygasa sam.</summary>
        public void Shake(float amplitude, float seconds)
        {
            // Silniejszy wstrząs zastępuje słabszy, który jeszcze trwa.
            float left = ShakeNow();
            if (amplitude < left) return;
            shakeAmplitude = amplitude;
            shakeStart = Time.unscaledTime;
            shakeSeconds = Mathf.Max(0.05f, seconds);
        }

        private float ShakeNow()
        {
            if (shakeAmplitude <= 0f) return 0f;
            float t = (Time.unscaledTime - shakeStart) / shakeSeconds;
            if (t >= 1f)
            {
                shakeAmplitude = 0f;
                return 0f;
            }

            return shakeAmplitude * (1f - t) * (1f - t);
        }

        /// <summary>Widok do zapisu gry: środek, przybliżenie i obrót.</summary>
        public void GetView(out Vector3 position, out float viewZoom, out float yaw)
        {
            position = transform.position;
            viewZoom = zoom;
            yaw = targetYaw;
        }

        /// <summary>Wczytanie zapisu: ustawia widok od razu, bez płynnego przejścia.</summary>
        public void SetView(Vector3 position, float viewZoom, float yaw)
        {
            transform.position = position;
            zoom = Mathf.Clamp(viewZoom, minZoom, maxZoom);
            currentYaw = targetYaw = yaw;
            hasFocusTarget = false;
            ClampPosition();
            ApplyCameraTransform();
        }

        private void Update()
        {
            if (InputLocked)
            {
                currentYaw = targetYaw = currentYaw + IdleSpin * Time.unscaledDeltaTime;
                ApplyCameraTransform();
                return;
            }

            UpdateRotation();
            ApplyCameraTransform();

            bool touchActive = HandleTouch();
            if (!touchActive)
            {
                // Gdy są palce na ekranie, ignorujemy mysz (niektóre przeglądarki udają mysz z dotyku).
                HandleMouse();
            }

            HandleKeyboardAndEdgePan();
            UpdateFocus();
            ClampPosition();
            ApplyCameraTransform();
            RecenterPivotOnTerrain();
            ApplyCameraTransform();
        }

        // ---------- Publiczne metody (podpięte pod przyciski UI) ----------

        /// <summary>Płynnie przesuwa widok tak, żeby punkt był na środku ekranu (np. klik w ostrzeżenie).</summary>
        public void FocusOn(Vector3 worldPoint)
        {
            focusTarget = worldPoint;
            focusEndTime = Time.unscaledTime + FocusMaxSeconds;
            hasFocusTarget = true;
        }

        private const float FocusMaxSeconds = 1.5f;
        private const float FocusSpeed = 6f;
        private bool hasFocusTarget;
        private Vector3 focusTarget;
        private float focusEndTime;

        private void UpdateFocus()
        {
            if (!hasFocusTarget) return;

            // Przeciąganie widoku przez gracza przerywa automatyczny ruch.
            if (IsDragging || Time.unscaledTime > focusEndTime)
            {
                hasFocusTarget = false;
                return;
            }

            float t = 1f - Mathf.Exp(-FocusSpeed * Time.unscaledDeltaTime);
            transform.position = Vector3.Lerp(transform.position, focusTarget, t);
            if ((transform.position - focusTarget).sqrMagnitude < 0.01f) hasFocusTarget = false;
        }

        /// <summary>Obrót widoku o 90° w lewo (klawisz Q).</summary>
        public void RotateLeft() => targetYaw -= 90f;

        /// <summary>Obrót widoku o 90° w prawo (klawisz E).</summary>
        public void RotateRight() => targetYaw += 90f;

        // ---------- Obrót ----------

        private void UpdateRotation()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.qKey.wasPressedThisFrame) RotateLeft();
                if (keyboard.eKey.wasPressedThisFrame) RotateRight();
            }

            float speed = 90f / rotationDuration;
            currentYaw = Mathf.MoveTowards(currentYaw, targetYaw, speed * Time.unscaledDeltaTime);
        }

        // ---------- Dotyk ----------

        /// <summary>Obsługuje gesty dotykowe. Zwraca true, jeśli jakiś palec dotyka ekranu.</summary>
        private bool HandleTouch()
        {
            var touches = Touch.activeTouches;
            int count = 0;
            Vector2 p0 = default, p1 = default;
            for (int i = 0; i < touches.Count; i++)
            {
                Touch t = touches[i];
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                if (count == 0) p0 = t.screenPosition;
                else if (count == 1) p1 = t.screenPosition;
                count++;
            }

            if (count != lastTouchCount)
            {
                StartTouchGesture(count, lastTouchCount, p0, p1);
                lastTouchCount = count;
            }

            if (count == 0 || touchBlockedByUI)
            {
                return count > 0;
            }

            if (count == 1 && PointerPanBlocked)
            {
                touchDragging = false;
                return true;
            }

            if (count == 1)
            {
                if (!touchDragging && (p0 - touchStartPosition).magnitude > DragThresholdPixels)
                {
                    touchDragging = true;
                    TryGetGroundPoint(p0, out touchDragAnchor);
                }

                if (touchDragging)
                {
                    DragTowards(touchDragAnchor, p0);
                }
            }
            else
            {
                // Szczypanie: zoom wg zmiany odległości palców, a punkt między palcami zostaje pod nimi.
                float currentDistance = Mathf.Max(Vector2.Distance(p0, p1), 1f);
                zoom = Mathf.Clamp(pinchStartZoom * pinchStartDistance / currentDistance, minZoom, maxZoom);
                ApplyTwist(p0, p1);
                ApplyCameraTransform();
                DragTowards(pinchAnchor, (p0 + p1) * 0.5f);
            }

            return true;
        }

        private void StartTouchGesture(int count, int previousCount, Vector2 p0, Vector2 p1)
        {
            if (count == 0)
            {
                touchDragging = false;
                touchBlockedByUI = false;
                return;
            }

            // Gest zaczęty na przycisku UI (np. obrót) nie rusza kamerą, dopóki palce nie zejdą z ekranu.
            if (previousCount == 0)
            {
                touchBlockedByUI = IsOverUI(p0);
            }

            if (count == 1)
            {
                touchStartPosition = p0;
                // Gdy z dwóch palców został jeden, od razu przesuwamy (bez progu), żeby obraz nie skakał.
                touchDragging = previousCount >= 2;
                if (touchDragging)
                {
                    TryGetGroundPoint(p0, out touchDragAnchor);
                }
            }
            else
            {
                touchDragging = true;
                pinchStartDistance = Mathf.Max(Vector2.Distance(p0, p1), 1f);
                pinchStartZoom = zoom;
                TryGetGroundPoint((p0 + p1) * 0.5f, out pinchAnchor);
                twistLastAngle = TwistAngle(p0, p1);
                twistAccumulated = 0f;
                twistActive = false;
            }
        }

        /// <summary>Obrót dwoma palcami: widok kręci się razem z palcami.</summary>
        private void ApplyTwist(Vector2 p0, Vector2 p1)
        {
            float angle = TwistAngle(p0, p1);
            float delta = Mathf.DeltaAngle(twistLastAngle, angle);
            twistLastAngle = angle;

            if (!twistActive)
            {
                twistAccumulated += delta;
                if (Mathf.Abs(twistAccumulated) < twistThreshold) return;
                twistActive = true;
            }

            SetYaw(currentYaw + delta);
        }

        private static float TwistAngle(Vector2 p0, Vector2 p1) => Mathf.Atan2(p1.y - p0.y, p1.x - p0.x) * Mathf.Rad2Deg;

        /// <summary>Płynny obrót gestem: od razu, bez animacji o 90°.</summary>
        private void SetYaw(float yaw)
        {
            currentYaw = yaw;
            targetYaw = yaw;
        }

        // ---------- Mysz ----------

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            Vector2 position = mouse.position.ReadValue();
            bool wantsRotate = mouse.middleButton.isPressed || (mouse.leftButton.isPressed && mouse.rightButton.isPressed);

            if (wantsRotate && !mouseRotating && !mouseWaitForRelease)
            {
                // Obrót zaczęty na przycisku interfejsu się nie liczy.
                mouseWaitForRelease = true;
                mouseRotating = !IsOverUI(position);
                mouseRotateLastX = position.x;
                mousePressed = false;
                mouseDragging = false;
            }

            if (mouseRotating)
            {
                if (wantsRotate)
                {
                    SetYaw(currentYaw + (position.x - mouseRotateLastX) / Mathf.Max(1f, Screen.width) * mouseRotateDegrees);
                    mouseRotateLastX = position.x;
                }
                else
                {
                    mouseRotating = false;
                }
            }

            if (mouseWaitForRelease && !mouse.leftButton.isPressed && !mouse.rightButton.isPressed && !mouse.middleButton.isPressed)
            {
                mouseWaitForRelease = false;
            }

            bool pressedThisFrame = mouse.leftButton.wasPressedThisFrame && !mouseWaitForRelease;
            bool isPressed = mouse.leftButton.isPressed;

            if (pressedThisFrame && !mousePressed)
            {
                mousePressed = true;
                mousePressPosition = position;
                mousePressBlockedByUI = IsOverUI(position);
                // Lewy przesuwa dopiero po przekroczeniu progu (żeby klik był klikiem).
                mouseDragging = false;
            }

            if (mousePressed && !isPressed)
            {
                mousePressed = false;
                mouseDragging = false;
            }

            // PointerPanBlocked: np. ramka zaznaczania (Shift + przeciąganie) – lewy nie przesuwa wtedy kamery.
            if (mousePressed && !mousePressBlockedByUI && !PointerPanBlocked)
            {
                if (!mouseDragging && (position - mousePressPosition).magnitude > DragThresholdPixels)
                {
                    mouseDragging = true;
                    TryGetGroundPoint(position, out mouseDragAnchor);
                }

                if (mouseDragging)
                {
                    DragTowards(mouseDragAnchor, position);
                }
            }

            // Kółko myszy: przybliżanie w stronę kursora.
            float scroll = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f && IsInsideScreen(position) && !IsOverUI(position))
            {
                // Bierzemy tylko kierunek – wartości kółka różnią się między systemami i przeglądarkami.
                ZoomAtScreenPoint(position, zoom * (1f - Mathf.Sign(scroll) * wheelZoomStep));
            }
        }

        // ---------- Klawiatura i krawędź ekranu ----------

        private void HandleKeyboardAndEdgePan()
        {
            Vector2 input = Vector2.zero;

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) input.y += 1f;
                if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) input.y -= 1f;
                if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) input.x += 1f;
                if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) input.x -= 1f;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null && !mouseHasMoved && mouse.delta.ReadValue().sqrMagnitude > 0f)
            {
                mouseHasMoved = true;
            }

            // Na starcie mysz zgłasza pozycję (0,0) = róg ekranu, więc czekamy na pierwszy ruch.
            bool canEdgeScroll = edgeScroll && mouse != null && mouseHasMoved && !Application.isMobilePlatform
                                 && Application.isFocused && !IsDragging && lastTouchCount == 0;
            if (canEdgeScroll)
            {
                Vector2 p = mouse.position.ReadValue();
                // Tylko gdy kursor jest w oknie gry (w edytorze poza oknem Game nie przesuwamy).
                if (IsStrictlyInsideScreen(p) && IsMouseOverGameWindow())
                {
                    if (p.x < edgeScrollBorder) input.x -= 1f;
                    else if (p.x > Screen.width - edgeScrollBorder) input.x += 1f;
                    if (p.y < edgeScrollBorder) input.y -= 1f;
                    else if (p.y > Screen.height - edgeScrollBorder) input.y += 1f;
                }
            }

            if (input == Vector2.zero) return;

            input = Vector2.ClampMagnitude(input, 1f);
            // Ruch względem obróconego widoku: „w górę ekranu” to kierunek, w który patrzy rig.
            Vector3 move = transform.right * input.x + transform.forward * input.y;
            // Prędkość zależna od zoomu: z daleka szybciej, z bliska wolniej.
            float speed = keyboardPanSpeed * zoom * 2f;
            transform.position += move * (speed * Time.unscaledDeltaTime);
        }

        // ---------- Pomocnicze ----------

        /// <summary>
        /// Przesuwa rig tak, żeby punkt terenu "anchor" znalazł się pod pozycją ekranu "screenPosition".
        /// Dzięki temu teren „przykleja się” do palca/kursora.
        /// </summary>
        private void DragTowards(Vector3 anchor, Vector2 screenPosition)
        {
            // Liczymy na poziomej płaszczyźnie na wysokości punktu zaczepienia, a nie na terenie –
            // inaczej przy przejeżdżaniu nad wzgórzem czy kraterem obraz by szarpał.
            var anchorPlane = new Plane(Vector3.up, anchor);
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (anchorPlane.Raycast(ray, out float enter))
            {
                Vector3 delta = anchor - ray.GetPoint(enter);
                delta.y = 0f;
                transform.position += delta;
            }
        }

        /// <summary>
        /// Przesuwa punkt obrotu (rig) wzdłuż kierunku patrzenia kamery na powierzchnię terenu.
        /// W widoku ortograficznym taki ruch nie zmienia obrazu, a dzięki niemu obrót o 90°
        /// kręci się wokół miejsca na środku ekranu, nawet gdy jest tam wzgórze albo krater.
        /// </summary>
        private void RecenterPivotOnTerrain()
        {
            if (groundCollider == null) return;

            Transform camTransform = cam.transform;
            var ray = new Ray(camTransform.position, camTransform.forward);
            if (groundCollider.Raycast(ray, out RaycastHit hit, distance * 3f))
            {
                transform.position = hit.point;
            }
        }

        private void ZoomAtScreenPoint(Vector2 screenPosition, float newZoom)
        {
            bool hadPoint = TryGetGroundPoint(screenPosition, out Vector3 before);
            zoom = Mathf.Clamp(newZoom, minZoom, maxZoom);
            ApplyCameraTransform();
            if (hadPoint)
            {
                DragTowards(before, screenPosition);
            }
        }

        private bool TryGetGroundPoint(Vector2 screenPosition, out Vector3 point)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);

            // Najpierw prawdziwy teren (z wysokościami)...
            if (groundCollider != null && groundCollider.Raycast(ray, out RaycastHit hit, distance * 3f))
            {
                point = hit.point;
                return true;
            }

            // ...a poza mapą pozioma płaszczyzna na wysokości punktu obrotu.
            var fallbackPlane = new Plane(Vector3.up, transform.position);
            if (fallbackPlane.Raycast(ray, out float enter))
            {
                point = ray.GetPoint(enter);
                return true;
            }

            point = Vector3.zero;
            return false;
        }

        private void ClampPosition()
        {
            Vector3 p = transform.position;
            p.x = Mathf.Clamp(p.x, boundsMin.x, boundsMax.x);
            p.z = Mathf.Clamp(p.z, boundsMin.y, boundsMax.y);
            transform.position = p;
        }

        private void ApplyCameraTransform()
        {
            transform.rotation = Quaternion.Euler(0f, currentYaw, 0f);
            Quaternion localRotation = Quaternion.Euler(pitch, 0f, 0f);
            cam.transform.localRotation = localRotation;
            cam.transform.localPosition = localRotation * new Vector3(0f, 0f, -distance);
            float shake = ShakeNow();
            if (shake > 0f)
            {
                // Drgania w płaszczyźnie ekranu, skalowane przybliżeniem (z daleka widać je tak samo).
                float time = Time.unscaledTime * 28f;
                var offset = new Vector3(Mathf.PerlinNoise(time, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, time) - 0.5f, 0f);
                cam.transform.localPosition += localRotation * offset * (shake * zoom * 0.25f);
            }
            cam.orthographicSize = zoom;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = distance * 3f;
        }

        private static bool IsInsideScreen(Vector2 p)
        {
            return p.x >= 0f && p.y >= 0f && p.x <= Screen.width && p.y <= Screen.height;
        }

        private static bool IsStrictlyInsideScreen(Vector2 p)
        {
            return p.x > 0f && p.y > 0f && p.x < Screen.width - 1f && p.y < Screen.height - 1f;
        }

        /// <summary>
        /// W edytorze: czy kursor jest nad oknem Game (a nie np. nad Hierarchy).
        /// W zbudowanej grze zawsze true. Kod edytora jest w #if, więc nie trafi do buildu.
        /// </summary>
        private static bool IsMouseOverGameWindow()
        {
#if UNITY_EDITOR
            UnityEditor.EditorWindow window = UnityEditor.EditorWindow.mouseOverWindow;
            return window != null && window.GetType().Name == "GameView";
#else
            return true;
#endif
        }

        private static bool IsOverUI(Vector2 screenPosition) => UiHitTest.IsOverUI(screenPosition);

        private void OnValidate()
        {
            if (maxZoom < minZoom) maxZoom = minZoom;
        }
    }
}
