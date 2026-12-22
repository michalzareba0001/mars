using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MarsColony.Landing
{
    /// <summary>
    /// Początek gry (sol 0), krok po kroku:
    ///  1. Zrzut: kapsuły spadają na spadochronach w losowe miejsca wokół środka strefy.
    ///  2. Wybór miejsca lądowania: półprzezroczysta rakieta za kursorem (zielona = można, czerwona = nie),
    ///     PC – klik, dotyk – stuknięcie przenosi, przycisk „Wyląduj tutaj” zatwierdza.
    ///  3. Lądowanie: rakieta schodzi z płomieniem silników, potem wychodzi załoga i rusza czas.
    /// Do końca lądowania gra stoi (pauza), a animacje używają czasu niezależnego od pauzy.
    ///
    /// Rakieta na scenie musi być na starcie WYŁĄCZONA (to ona „przylatuje”).
    /// Jeśli jest włączona, sekwencja się pomija (przydatne do testów).
    /// </summary>
    public class LandingSequence : MonoBehaviour
    {
        private enum Phase
        {
            Waiting,
            DroppingCapsules,
            ChoosingSite,
            Descending,
            Done
        }

        [SerializeField] private LandingSettings settings;
        [SerializeField] private SolClock clock;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private Rocket rocket;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [SerializeField] private Camera cam;
        [Tooltip("Półprzezroczysty materiał (podgląd rakiety, strefa, płomień)")]
        [SerializeField] private Material overlayMaterial;
        [SerializeField] private Transform capsulesParent;
        [Tooltip("Ogień silników, pył i fala uderzeniowa (bez tego – prosty stożek płomienia)")]
        [SerializeField] private RocketEffects effects;

        [Header("Kolory")]
        [SerializeField] private Color zoneColor = new Color(1f, 1f, 1f, 0.1f);
        [SerializeField] private Color validColor = new Color(0.3f, 1f, 0.45f, 0.45f);
        [SerializeField] private Color invalidColor = new Color(1f, 0.25f, 0.2f, 0.45f);
        [SerializeField] private Color flameColor = new Color(1f, 0.6f, 0.15f, 0.85f);
        [Tooltip("Ruch mniejszy niż ten (w calach) to kliknięcie/stuknięcie")]
        [SerializeField, Min(0.01f)] private float tapThresholdInches = 0.06f;

        private Phase phase;
        private readonly List<SupplyCapsule> capsules = new List<SupplyCapsule>();
        private RectInt zone;

        // Wybór miejsca
        private CellHighlighter zoneHighlight;
        private CellHighlighter footprintHighlight;
        private GameObject ghost;
        private Renderer[] ghostRenderers;
        private MaterialPropertyBlock block;
        private bool hasTarget;
        private bool targetValid;
        private RectInt targetArea;
        private Vector2 pressPosition;
        private bool pressed;
        private bool pressedOverUI;
        private int touchId = -1;
        private Vector2 touchStart;
        private bool touchIsTap;

        // Lądowanie
        private Vector3 landingPosition;
        private float descentStartTime = -1f;
        private GameObject flame;
        private RocketExhaust exhaust;

        /// <summary>Czy gracz właśnie wybiera miejsce lądowania (interfejs pokazuje wtedy „Wyląduj tutaj”).</summary>
        public bool IsChoosingSite => phase == Phase.ChoosingSite;
        /// <summary>Czy w obecnie wskazanym miejscu można wylądować.</summary>
        public bool CanLandHere => IsChoosingSite && hasTarget && targetValid;
        /// <summary>Podpowiedź przy wyborze miejsca (odległości do kapsuł itp.).</summary>
        public string StatusText { get; private set; } = "";

        /// <summary>Zatwierdzenie lądowania (przycisk „Wyląduj tutaj”).</summary>
        public void ConfirmLanding() => TryLand();

        /// <summary>Ustawia cel lądowania na polu (środek rakiety) – np. dla testów albo przycisków na dotyk.</summary>
        public void AimAt(Vector2Int cell)
        {
            if (IsChoosingSite) SetTarget(cell);
        }

        /// <summary>Środek strefy lądowania.</summary>
        public Vector2Int ZoneCenter => zone.position + zone.size / 2;

        private float TapThresholdPixels => Screen.dpi > 0f ? Screen.dpi * tapThresholdInches : 10f;

        private void Awake()
        {
            // Pauza jak najwcześniej, żeby przed lądowaniem nie upłynęła ani chwila gry.
            if (!rocket.gameObject.activeSelf) clock.Pause();
        }

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        /// <summary>Czy lądowanie się skończyło (albo zostało pominięte) – od tej chwili można zapisać grę.</summary>
        public bool IsFinished => phase == Phase.Done;

        /// <summary>Lądowanie czeka na „Nowa gra” w ekranie początkowym (ustawia GameMenus przed Start).</summary>
        public bool WaitForMenu { get; set; }

        private bool started;

        private void Start()
        {
            if (rocket.gameObject.activeSelf)
            {
                phase = Phase.Done; // rakieta już stoi (test albo wczytany zapis) – pomijamy sekwencję
                enabled = false;
                return;
            }

            phase = Phase.Waiting;
            if (!WaitForMenu) Begin();
        }

        /// <summary>Start nowej gry: zrzut kapsuł i wybór miejsca lądowania.</summary>
        public void Begin()
        {
            if (started || rocket.gameObject.activeSelf) return;
            started = true;
            WaitForMenu = false;

            if (cam == null) cam = Camera.main;
            block = new MaterialPropertyBlock();
            clock.Pause();
            placer.Locked = true;

            Vector2Int size = settings.LandingZoneSize;
            zone = new RectInt(grid.Width / 2 - size.x / 2, grid.Depth / 2 - size.y / 2, size.x, size.y);
            DropCapsules();
            MessageLog.Post("Sol 0. Zrzut zaopatrzenia – kapsuły spadają…", 0f);
            phase = Phase.DroppingCapsules;
        }

        private void Update()
        {
            switch (phase)
            {
                case Phase.DroppingCapsules:
                    if (AllCapsulesLanded()) BeginChoosingSite();
                    break;
                case Phase.ChoosingSite:
                    HandleChoosingInput();
                    UpdateGhost();
                    break;
                case Phase.Descending:
                    UpdateDescent();
                    break;
            }
        }

        // ---------- 1. Zrzut kapsuł ----------

        private void DropCapsules()
        {
            Vector2Int center = zone.position + zone.size / 2;
            int capsuleSize = settings.CapsuleSize;
            float delay = 0.5f;

            foreach (CapsuleDefinition definition in settings.Capsules)
            {
                for (int attempt = 0; attempt < 100; attempt++)
                {
                    float angle = Random.Range(0f, Mathf.PI * 2f);
                    float radius = Random.Range(settings.ScatterRadius.x, settings.ScatterRadius.y) / grid.CellSize;
                    var cell = new Vector2Int(
                        center.x + Mathf.RoundToInt(Mathf.Cos(angle) * radius),
                        center.y + Mathf.RoundToInt(Mathf.Sin(angle) * radius));
                    var area = new RectInt(cell.x - capsuleSize / 2, cell.y - capsuleSize / 2, capsuleSize, capsuleSize);
                    if (!AreaFreeAndOnMap(area) || TooCloseToOtherCapsules(area)) continue;

                    Vector3 position = grid.AreaCenter(area);
                    GameObject go = Instantiate(definition.Prefab, position, Quaternion.identity, capsulesParent);
                    var capsule = go.GetComponent<SupplyCapsule>();
                    if (capsule == null) capsule = go.AddComponent<SupplyCapsule>();
                    capsule.BeginFall(definition, area, position, delay, settings.CapsuleFallSeconds, settings.StartHeight);
                    // Pola zajmujemy od razu – rakieta nie wyląduje na kapsule.
                    grid.Occupy(area, capsule);
                    capsules.Add(capsule);
                    delay += settings.CapsuleDelaySeconds;
                    break;
                }
            }
        }

        private bool AreaFreeAndOnMap(RectInt area)
        {
            foreach (Vector2Int cell in area.allPositionsWithin)
            {
                if (!grid.InBounds(cell) || !grid.IsFree(cell)) return false;
            }

            return true;
        }

        private bool TooCloseToOtherCapsules(RectInt area)
        {
            foreach (SupplyCapsule other in capsules)
            {
                if (Vector2.Distance(area.center, other.Area.center) * grid.CellSize < settings.MinDistanceBetweenCapsules) return true;
            }

            return false;
        }

        private bool AllCapsulesLanded()
        {
            foreach (SupplyCapsule capsule in capsules)
            {
                if (!capsule.HasLanded) return false;
            }

            return true;
        }

        // ---------- 2. Wybór miejsca lądowania ----------

        private void BeginChoosingSite()
        {
            // Astronauci będą kapsuły obchodzić.
            foreach (SupplyCapsule capsule in capsules) NavObstacle.AddFor(capsule.gameObject, grid, capsule.Area);

            zoneHighlight = CellHighlighter.Create("LandingZone", transform, overlayMaterial);
            footprintHighlight = CellHighlighter.Create("LandingFootprint", transform, overlayMaterial);
            zoneHighlight.Show(grid, zone, zoneColor);

            // Podgląd: kopia wyglądu rakiety (bez skryptów) z półprzezroczystym materiałem.
            ghost = Instantiate(rocket.transform.Find("Visual").gameObject);
            ghost.name = "Podgląd lądowania";
            ghostRenderers = ghost.GetComponentsInChildren<Renderer>();
            foreach (Renderer r in ghostRenderers)
            {
                var materials = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < materials.Length; i++) materials[i] = overlayMaterial;
                r.sharedMaterials = materials;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            MessageLog.Post("Wybierz miejsce lądowania rakiety w zaznaczonej strefie.", 8f);
            var screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (grid.TryGetCell(cam.ScreenPointToRay(screenCenter), out Vector2Int cell)) SetTarget(cell);
            phase = Phase.ChoosingSite;
        }

        private void HandleChoosingInput()
        {
            // Dotyk: stuknięcie przenosi rakietę, zatwierdza przycisk.
            var touches = Touch.activeTouches;
            if (touches.Count == 1)
            {
                Touch touch = touches[0];
                if (touch.phase == TouchPhase.Began)
                {
                    touchId = touch.touchId;
                    touchStart = touch.screenPosition;
                    touchIsTap = !UiHitTest.IsOverUI(touchStart);
                }
                else if (touch.touchId == touchId)
                {
                    if ((touch.screenPosition - touchStart).magnitude > TapThresholdPixels) touchIsTap = false;
                    if (touch.phase == TouchPhase.Ended && touchIsTap && TryGetCell(touch.screenPosition, out Vector2Int cell))
                    {
                        SetTarget(cell);
                    }
                }

                return;
            }

            if (touches.Count > 1) return;

            // Mysz: rakieta za kursorem, klik = lądowanie.
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 position = mouse.position.ReadValue();
            bool overUI = UiHitTest.IsOverUI(position);
            if (!overUI && mouse.delta.ReadValue().sqrMagnitude > 0f && TryGetCell(position, out Vector2Int hover))
            {
                SetTarget(hover);
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressed = true;
                pressedOverUI = overUI;
                pressPosition = position;
            }

            if (pressed && mouse.leftButton.wasReleasedThisFrame)
            {
                pressed = false;
                if (!pressedOverUI && (position - pressPosition).magnitude <= TapThresholdPixels) TryLand();
            }
        }

        private void SetTarget(Vector2Int pointerCell)
        {
            int size = rocket.Size;
            var area = new RectInt(pointerCell.x - (size - 1) / 2, pointerCell.y - (size - 1) / 2, size, size);
            if (hasTarget && area.Equals(targetArea)) return;

            targetArea = area;
            hasTarget = true;
            targetValid = IsInsideZone(area) && grid.CanPlace(area);

            var text = new StringBuilder("Odległość do kapsuł:");
            Vector3 center = grid.AreaCenter(area);
            foreach (SupplyCapsule capsule in capsules)
            {
                float distance = Vector3.Distance(center, grid.AreaCenter(capsule.Area));
                text.Append($"  {capsule.Definition.DisplayName}: {Mathf.RoundToInt(distance)} m");
            }

            if (!targetValid) text.Append("  – tu nie można lądować");
            StatusText = text.ToString();
        }

        private bool IsInsideZone(RectInt area)
        {
            return area.xMin >= zone.xMin && area.yMin >= zone.yMin && area.xMax <= zone.xMax && area.yMax <= zone.yMax;
        }

        private void UpdateGhost()
        {
            if (!hasTarget) return;
            Color color = targetValid ? validColor : invalidColor;
            ghost.transform.SetPositionAndRotation(grid.AreaCenter(targetArea), rocket.transform.Find("Visual").localRotation);
            block.SetColor("_BaseColor", color);
            foreach (Renderer r in ghostRenderers) r.SetPropertyBlock(block);
            footprintHighlight.Show(grid, targetArea, color);
        }

        private void TryLand()
        {
            if (phase != Phase.ChoosingSite || !hasTarget || !targetValid) return;

            Destroy(ghost);
            zoneHighlight.Hide();
            footprintHighlight.Hide();

            // Rakieta „pojawia się” wysoko nad miejscem lądowania; Start rakiety zajmie pola na siatce.
            landingPosition = grid.AreaCenter(targetArea);
            rocket.transform.position = landingPosition + Vector3.up * settings.StartHeight;
            rocket.gameObject.SetActive(true);
            if (effects != null)
            {
                exhaust = effects.AttachExhaust(rocket.gameObject);
                exhaust.Thrust = 0.5f;
            }
            else
            {
                CreateFlame();
            }

            MessageLog.Post("Rakieta schodzi do lądowania…", 0f);
            phase = Phase.Descending;
        }

        // ---------- 3. Lądowanie ----------

        private void UpdateDescent()
        {
            // Start rakiety (zajęcie pól, porty) ustawia ją na ziemi – czekamy na niego,
            // a potem animujemy zejście z góry.
            if (!rocket.IsReady) return;
            if (descentStartTime < 0f) descentStartTime = Time.unscaledTime;

            float t = Mathf.Clamp01((Time.unscaledTime - descentStartTime) / settings.RocketDescentSeconds);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t); // mocno hamuje przy ziemi
            rocket.transform.position = landingPosition + Vector3.up * (settings.StartHeight * (1f - eased));

            if (exhaust != null)
            {
                // Spadek na słabym ciągu, potem pełne hamowanie nad ziemią.
                exhaust.Thrust = Mathf.Lerp(0.45f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 0.45f, t)));
            }
            else if (flame != null)
            {
                // Migotanie płomienia
                float flicker = 1f + Mathf.Sin(Time.unscaledTime * 40f) * 0.1f;
                flame.transform.localScale = new Vector3(1f, flicker * Mathf.Lerp(1f, 0.4f, t), 1f);
            }

            if (t >= 1f) FinishLanding();
        }

        private void FinishLanding()
        {
            rocket.transform.position = landingPosition;
            if (flame != null) Destroy(flame);
            if (exhaust != null)
            {
                exhaust.ShutDown(1.4f);
                exhaust = null;
            }

            if (effects != null)
            {
                effects.Shockwave(landingPosition, 1f);
                effects.Shake(0.3f, 1f);
                MarsColony.Audio.GameSounds.Play(MarsColony.Audio.GameSound.Touchdown);
            }
            crew.SpawnCrew();
            var robotManager = FindAnyObjectByType<MarsColony.Vehicles.RobotManager>();
            if (robotManager != null) robotManager.SpawnStarting(landingPosition);
            placer.Locked = false;
            clock.SetNormalSpeed();
            phase = Phase.Done;
            MessageLog.Post("Lądowanie udane! Rozładujcie kapsuły: zaznacz astronautę i wskaż kapsułę (prawy klik / stuknięcie).", 14f);
            enabled = false;
        }

        private void CreateFlame()
        {
            flame = new GameObject("Flame", typeof(MeshFilter), typeof(MeshRenderer));
            flame.transform.SetParent(rocket.transform, false);
            flame.transform.localPosition = new Vector3(0f, 0.3f, 0f);
            flame.GetComponent<MeshFilter>().sharedMesh = CreateConeDown(1.1f, 3.5f, 8);
            var meshRenderer = flame.GetComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = overlayMaterial;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var flameBlock = new MaterialPropertyBlock();
            flameBlock.SetColor("_BaseColor", flameColor);
            meshRenderer.SetPropertyBlock(flameBlock);
        }

        /// <summary>Stożek z podstawą u góry i czubkiem w dół (płomień).</summary>
        private static Mesh CreateConeDown(float radius, float length, int sides)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 tip = Vector3.down * length;
            for (int i = 0; i < sides; i++)
            {
                float a0 = 2f * Mathf.PI * i / sides, a1 = 2f * Mathf.PI * (i + 1) / sides;
                Vector3 p0 = new Vector3(Mathf.Cos(a0) * radius, 0f, Mathf.Sin(a0) * radius);
                Vector3 p1 = new Vector3(Mathf.Cos(a1) * radius, 0f, Mathf.Sin(a1) * radius);
                int v = vertices.Count;
                vertices.Add(p0); vertices.Add(p1); vertices.Add(tip);
                triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
            }

            var mesh = new Mesh { name = "Flame" };
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            return mesh;
        }

        private bool TryGetCell(Vector2 screenPosition, out Vector2Int cell)
        {
            return grid.TryGetCell(cam.ScreenPointToRay(screenPosition), out cell);
        }
    }
}
