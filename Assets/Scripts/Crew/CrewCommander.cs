using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Landing;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace MarsColony.Crew
{
    /// <summary>
    /// Zaznaczanie astronautów i wydawanie rozkazów (jak w strategiach czasu rzeczywistego).
    ///  - PC: lewy klik w astronautę = zaznacz, lewy klik w pusty teren = odznacz,
    ///        Shift + klik = dodaj / usuń z zaznaczonych, Shift + przeciąganie = ramka (zaznacza wszystkich w środku),
    ///        prawy klik w cel = rozkaz dla wszystkich zaznaczonych.
    ///  - Dotyk: stuknięcie w astronautę = zaznacz (ponownie = odznacz), przytrzymanie palca i przeciągnięcie = ramka,
    ///        stuknięcie w cel = rozkaz dla zaznaczonych.
    ///  - Klik/stuknięcie w budynek bez zaznaczonych = panel budynku (rakieta – panel „Co robi załoga”).
    /// Rozkaz zależy od celu: kapsuła → rozładuj, plac budowy → buduj, zepsuty moduł → napraw,
    /// zapylone panele → wyczyść, wrak / pusta kapsuła → rozbierz, szklarnia → praca w niej (przydział),
    /// segment z czynnościami → zrób tam coś dla siebie, inny moduł albo teren → idź tam (grupa staje obok siebie).
    /// Przy pracy z limitem osób (np. budowa – 3) idą najbliżsi, reszta zostaje przy swoim.
    /// Po rozkazie w miejscu celu miga znacznik (OrderMarker). Nie działa w trybie budowy (kliknięcia ma BuildingPlacer).
    /// </summary>
    public class CrewCommander : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [Tooltip("Kamera – na czas rysowania ramki wstrzymujemy jej przesuwanie (puste = znajdzie sama)")]
        [SerializeField] private IsometricCameraController cameraController;
        [Tooltip("Ruch mniejszy niż ten (w calach) to kliknięcie/stuknięcie, większy – przeciąganie kamery")]
        [SerializeField, Min(0.01f)] private float tapThresholdInches = 0.06f;
        [Tooltip("Ile sekund przytrzymać palec w miejscu, żeby zacząć rysować ramkę zaznaczania")]
        [SerializeField, Min(0.1f)] private float touchHoldSeconds = 0.4f;

        private const float FormationSpacing = 1.2f;

        private Vector2 leftPressPosition, rightPressPosition, touchStartPosition;
        private bool leftPressed, rightPressed, touchIsTap;
        private int touchId = -1;
        private float touchStartTime;
        private bool boxArmed, boxDrawing, touchBoxing, panBlockedByUs;

        private float TapThresholdPixels => Screen.dpi > 0f ? Screen.dpi * tapThresholdInches : 10f;

        private void OnEnable() => EnhancedTouchSupport.Enable();

        private void OnDisable()
        {
            EndBox();
            EnhancedTouchSupport.Disable();
        }

        private void Update()
        {
            if (cam == null) cam = Camera.main;
            if (cameraController == null) cameraController = FindAnyObjectByType<IsometricCameraController>();
            HandleTouch();
            HandleMouse();
        }

        // ---------- Mysz ----------

        private void HandleMouse()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || Touch.activeTouches.Count > 0) return;
            Vector2 position = mouse.position.ReadValue();

            // Lewy i prawy naraz to obrót kamery – żaden z nich nie jest wtedy kliknięciem.
            if (mouse.leftButton.isPressed && mouse.rightButton.isPressed)
            {
                leftPressed = false;
                rightPressed = false;
                EndBox();
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                leftPressed = !UiHitTest.IsOverUI(position);
                leftPressPosition = position;
                // Shift + lewy: ramka zaznaczania albo dodanie / usunięcie osoby – kamera wtedy stoi.
                if (leftPressed && ShiftHeld && !placer.IsBusy)
                {
                    boxArmed = true;
                    BlockPan(true);
                }
            }

            if (boxArmed && leftPressed && mouse.leftButton.isPressed)
            {
                if (!boxDrawing && !IsClick(leftPressPosition, position)) boxDrawing = true;
                if (boxDrawing) SelectionBox.Show(leftPressPosition, position);
            }

            if (leftPressed && mouse.leftButton.wasReleasedThisFrame)
            {
                leftPressed = false;
                if (boxArmed)
                {
                    bool drew = boxDrawing;
                    EndBox();
                    if (drew) SelectInBox(leftPressPosition, position);
                    else crew.ToggleSelected(AstronautAt(position)); // Shift + klik
                    return;
                }

                if (IsClick(leftPressPosition, position) && !placer.IsBusy)
                {
                    Astronaut hit = AstronautAt(position);
                    // Bez zaznaczonych: klik w budynek = jego panel (rakieta – panel załogi).
                    if (hit == null && crew.Selected == null && OpenPanelAt(position)) return;
                    crew.Select(hit); // klik w pusty teren odznacza
                }
            }

            if (mouse.rightButton.wasPressedThisFrame)
            {
                rightPressed = !UiHitTest.IsOverUI(position);
                rightPressPosition = position;
            }

            if (rightPressed && mouse.rightButton.wasReleasedThisFrame)
            {
                rightPressed = false;
                if (IsClick(rightPressPosition, position) && !placer.IsBusy && crew.SelectedAll.Count > 0)
                {
                    CommandGroup(crew.SelectedAll, position);
                }
            }
        }

        private static bool ShiftHeld => Keyboard.current != null && Keyboard.current.shiftKey.isPressed;

        // ---------- Dotyk ----------

        private void HandleTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count != 1)
            {
                touchIsTap = false;
                if (touchBoxing) EndBox(); // drugi palec (zoom) przerywa ramkę
                return;
            }

            Touch touch = touches[0];
            Vector2 position = touch.screenPosition;

            if (touch.phase == TouchPhase.Began)
            {
                touchId = touch.touchId;
                touchStartPosition = position;
                touchStartTime = Time.unscaledTime;
                touchIsTap = !UiHitTest.IsOverUI(position);
                return;
            }

            if (touch.touchId != touchId) return;

            // Przytrzymanie palca w miejscu = początek ramki zaznaczania (kamera wtedy stoi).
            if (!touchBoxing && touchIsTap && !placer.IsBusy && IsClick(touchStartPosition, position)
                && Time.unscaledTime - touchStartTime >= touchHoldSeconds)
            {
                touchBoxing = true;
                BlockPan(true);
                GameSounds.Play(GameSound.Click);
            }

            if (touchBoxing)
            {
                SelectionBox.Show(touchStartPosition, position);
                if (touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled) return;
                touchId = -1;
                EndBox();
                SelectInBox(touchStartPosition, position);
                return;
            }

            if (!IsClick(touchStartPosition, position)) touchIsTap = false;

            if (touch.phase != TouchPhase.Ended) return;
            touchId = -1;
            if (!touchIsTap || placer.IsBusy) return;

            Astronaut hit = AstronautAt(position);
            if (hit != null)
            {
                bool onlyHim = crew.SelectedAll.Count == 1 && crew.Selected == hit;
                crew.Select(onlyHim ? null : hit);
            }
            else if (crew.SelectedAll.Count > 0)
            {
                CommandGroup(crew.SelectedAll, position);
            }
            else
            {
                OpenPanelAt(position);
            }
        }

        // ---------- Ramka zaznaczania ----------

        private void BlockPan(bool block)
        {
            if (cameraController == null) return;
            if (block)
            {
                cameraController.PointerPanBlocked = true;
                panBlockedByUs = true;
            }
            else if (panBlockedByUs)
            {
                cameraController.PointerPanBlocked = false;
                panBlockedByUs = false;
            }
        }

        private void EndBox()
        {
            boxArmed = false;
            boxDrawing = false;
            touchBoxing = false;
            SelectionBox.Hide();
            BlockPan(false);
        }

        /// <summary>Zaznacza wszystkich widocznych astronautów w prostokącie ekranu (pusta ramka – odznacza).</summary>
        private void SelectInBox(Vector2 a, Vector2 b)
        {
            Rect rect = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            if (rect.width < TapThresholdPixels && rect.height < TapThresholdPixels) return; // za mała – nic nie zmieniamy

            var inside = new List<Astronaut>();
            foreach (Astronaut astronaut in crew.Members)
            {
                if (astronaut == null || astronaut.IsDead || astronaut.IsInside || astronaut.IsRiding) continue;
                Vector3 screen = cam.WorldToScreenPoint(astronaut.transform.position + Vector3.up * 0.9f);
                if (screen.z > 0f && rect.Contains(new Vector2(screen.x, screen.y))) inside.Add(astronaut);
            }

            crew.SetSelection(inside);
            if (inside.Count > 1) MessageLog.Post($"Zaznaczono {inside.Count} os. – prawy klik / stuknięcie w cel = rozkaz dla wszystkich.", 3f);
        }

        // ---------- Rozkazy ----------

        /// <summary>Rozkaz dla zaznaczonych (jednej osoby albo grupy) – cel pod kursorem.</summary>
        private void CommandGroup(IReadOnlyList<Astronaut> selected, Vector2 screenPosition)
        {
            var group = new List<Astronaut>();
            foreach (Astronaut a in selected) if (a != null && !a.IsDead) group.Add(a);
            if (group.Count == 0) return;

            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (!crew.Grid.TryGetCell(ray, out Vector2Int cell)) return;
            Vector3 point = Physics.Raycast(ray, out RaycastHit groundHit, 1000f) ? groundHit.point : crew.Grid.CellCenterWorld(cell);
            Component occupant = crew.Grid.GetOccupant(cell) as Component;

            // Budynek z obsługą (szklarnia, warsztat) – rozkaz = przydział do pracy w nim.
            if (occupant != null)
            {
                var staffed = occupant.GetComponent<ModuleRuntime>();
                if (staffed != null && staffed.Definition.NeedsStaff && !staffed.Definition.RobotOperated && !staffed.IsBroken
                    && occupant.GetComponent<ConstructionSite>() == null)
                {
                    AssignGroup(group, staffed);
                    return;
                }
            }

            // Najbliżsi celu najpierw – to oni dostaną miejsca przy pracy z limitem osób.
            group.Sort((x, y) => (x.transform.position - point).sqrMagnitude.CompareTo((y.transform.position - point).sqrMagnitude));

            var perTask = new Dictionary<CrewTask, int>();
            CrewTask first = null;
            int ordered = 0, full = 0, children = 0, moves = 0;
            bool noActivity = false;
            foreach (Astronaut astronaut in group)
            {
                CrewTask task = ResolveTask(astronaut, occupant, point, ref moves, ref noActivity);
                if (task == null) continue;

                if (task.IsOutdoor && crew.MustTakeShelter)
                {
                    MessageLog.Post(crew.OutdoorBanned
                        ? "Burza piaskowa – wyjścia na zewnątrz są zabronione."
                        : "Nadciąga burza – załoga chowa się, wyjścia na zewnątrz wstrzymane.", 4f);
                    GameSounds.Play(GameSound.Deny);
                    return;
                }

                // Dzieci nie pracują – można je tylko przeprowadzić albo wysłać do jedzenia, spania, zabawy.
                if (astronaut.IsChild && !(task is ActivityTask) && !(task is MoveTask))
                {
                    children++;
                    continue;
                }

                // Praca z limitem osób (budowa – 3, naprawa – 1): reszta grupy zostaje przy swoim.
                if (!(task is MoveTask) && !(task is ActivityTask))
                {
                    perTask.TryGetValue(task, out int count);
                    if (count >= task.MaxWorkers)
                    {
                        full++;
                        continue;
                    }

                    perTask[task] = count + 1;
                }

                astronaut.OrderNow(task);
                first ??= task;
                ordered++;
            }

            if (ordered == 0)
            {
                if (children > 0) MessageLog.Post(group.Count == 1
                    ? $"{group[0].DisplayName} jest dzieckiem – jeszcze nie pracuje."
                    : "Dzieci jeszcze nie pracują.", 4f);
                else if (noActivity && occupant != null && occupant.GetComponent<ModuleRuntime>() is ModuleRuntime place)
                    MessageLog.Post($"{place.Definition.DisplayName}: teraz nie da się tu nic zrobić (brak prądu albo miejsc).", 4f);
                GameSounds.Play(GameSound.Deny);
                return;
            }

            // Potwierdzenie: dźwięk, znacznik w miejscu celu i krótki komunikat.
            GameSounds.Play(GameSound.Click);
            ShowMarker(first, occupant, point, moves);
            string who = ordered == 1 ? group.Find(a => a.CurrentTask == first)?.DisplayName ?? group[0].DisplayName : $"{ordered} os.";
            string note = full > 0 ? $" (maks. {first.MaxWorkers} os. przy tej pracy – reszta zostaje przy swoim)" : "";
            if (children > 0) note += " · dzieci jeszcze nie pracują";
            MessageLog.Post($"Rozkaz – {who}: {first.Title}{note}", 3f);
        }

        /// <summary>Jakie zadanie oznacza cel dla tej osoby (null = nic do zrobienia).</summary>
        private CrewTask ResolveTask(Astronaut astronaut, Component occupant, Vector3 point, ref int moves, ref bool noActivity)
        {
            if (occupant != null)
            {
                var site = occupant.GetComponent<ConstructionSite>();
                var module = occupant.GetComponent<ModuleRuntime>();
                var capsule = occupant.GetComponent<SupplyCapsule>();
                var salvage = occupant.GetComponent<Salvageable>();
                var custom = occupant.GetComponent<ICrewTaskTarget>();
                CrewTask customTask = custom != null ? custom.GetOrderTask() : null;
                if (customTask != null && customTask.IsValid && !customTask.IsComplete) return customTask;
                if (capsule != null && capsule.PackagesLeft > 0) return crew.GetUnloadTask(capsule);
                if (salvage != null) return crew.GetSalvageTask(salvage);
                if (site != null) return crew.GetBuildTask(site);
                if (module != null && module.IsBroken) return crew.GetRepairTask(module, false);
                if (module != null && module.IsUpgrading) return crew.GetUpgradeTask(module);
                if (module != null && module.Dust > 0f) return crew.GetRepairTask(module, true);
                if (module != null && module.Definition.Activities.Count > 0)
                {
                    CrewTask activity = OrderActivity(astronaut, module);
                    if (activity == null) noActivity = true;
                    return activity;
                }

                if (module != null && module.NeedsCareAtAll) return crew.GetTendTask(module);
                if (module != null)
                {
                    Vector3 approach = crew.Grid.GetApproachPoint(module.Area, astronaut.transform.position);
                    return crew.CreateMoveTask(approach + Formation(moves++));
                }
            }

            // Teren: grupa staje obok siebie wokół wskazanego punktu.
            return crew.CreateMoveTask(point + Formation(moves++));
        }

        /// <summary>Miejsce w szyku: środek, potem pierścienie po 6, 12, 18... osób.</summary>
        private static Vector3 Formation(int index)
        {
            if (index <= 0) return Vector3.zero;
            int ring = 1, start = 1;
            while (index >= start + 6 * ring)
            {
                start += 6 * ring;
                ring++;
            }

            float angle = (index - start) * Mathf.PI * 2f / (6 * ring);
            return new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (FormationSpacing * ring);
        }

        /// <summary>Znacznik celu: przy budynku – pierścień wokół niego, na terenie – wokół punktu (i szyku).</summary>
        private void ShowMarker(CrewTask task, Component occupant, Vector3 point, int moves)
        {
            Color color = task is RepairTask ? OrderMarker.RepairColor : OrderMarker.MoveColor;
            if (occupant != null && !(task is MoveTask) && TryGetFootprint(occupant, out Vector3 center, out float radius))
            {
                OrderMarker.Spawn(center, radius, color, crew.MarkerMaterial);
                return;
            }

            float spread = moves > 1 ? FormationSpacing * Mathf.Ceil(Mathf.Sqrt(moves / 3f)) + 0.5f : 0.7f;
            OrderMarker.Spawn(point, spread, color, crew.MarkerMaterial);
        }

        /// <summary>Środek i promień obiektu na ziemi (z jego modelu).</summary>
        private bool TryGetFootprint(Component target, out Vector3 center, out float radius)
        {
            center = target.transform.position;
            radius = 1f;
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return false;
            Bounds bounds = renderers[0].bounds;
            foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
            center = new Vector3(bounds.center.x, crew.Grid.SurfaceHeight(bounds.center.x, bounds.center.z), bounds.center.z);
            radius = Mathf.Max(bounds.extents.x, bounds.extents.z) * 0.9f;
            return true;
        }

        /// <summary>Przydział zaznaczonych do pracy w budynku (szklarnia, warsztat...) – aż do kompletu miejsc.</summary>
        private void AssignGroup(List<Astronaut> group, ModuleRuntime module)
        {
            if (group.Count == 1)
            {
                AssignTo(group[0], module);
                return;
            }

            string name = module.Definition.DisplayName;
            int assigned = 0, already = 0, full = 0, children = 0;
            foreach (Astronaut astronaut in group)
            {
                if (astronaut.IsChild) children++;
                else if (astronaut.Workplace == module) already++;
                else if (crew.AssignWorkplace(astronaut, module)) assigned++;
                else full++;
            }

            if (assigned == 0 && already == 0)
            {
                MessageLog.Post(children > 0 && full == 0
                    ? "Dzieci jeszcze nie pracują."
                    : $"{name}: brak miejsc (maks. {module.MaxWorkers} os.). Zwolnij kogoś w panelu budynku.", 4f);
                GameSounds.Play(GameSound.Deny);
                return;
            }

            GameSounds.Play(GameSound.Click);
            if (TryGetFootprint(module, out Vector3 center, out float radius))
                OrderMarker.Spawn(center, radius, OrderMarker.AssignColor, crew.MarkerMaterial);
            string note = full > 0 ? $" · {full} os. się nie zmieściło" : "";
            MessageLog.Post($"Przydział do pracy: {name} – {assigned + already} os. ({crew.CountAssigned(module)}/{module.MaxWorkers}){note}.", 4f);
        }

        private void AssignTo(Astronaut astronaut, ModuleRuntime module)
        {
            string name = module.Definition.DisplayName;
            if (astronaut.IsChild)
            {
                MessageLog.Post($"{astronaut.DisplayName} jest dzieckiem – jeszcze nie pracuje.", 4f);
                return;
            }

            if (astronaut.Workplace == module)
            {
                MessageLog.Post($"{astronaut.DisplayName} już pracuje: {name}.", 3f);
                return;
            }

            if (crew.AssignWorkplace(astronaut, module))
            {
                GameSounds.Play(GameSound.Click);
                if (TryGetFootprint(module, out Vector3 center, out float radius))
                    OrderMarker.Spawn(center, radius, OrderMarker.AssignColor, crew.MarkerMaterial);
                MessageLog.Post($"{astronaut.DisplayName} przydzielony do pracy: {name} " +
                                $"({crew.CountAssigned(module)}/{module.MaxWorkers}).", 4f);
            }
            else
            {
                GameSounds.Play(GameSound.Deny);
                MessageLog.Post($"{name}: brak miejsc (maks. {module.MaxWorkers} os.). Zwolnij kogoś w panelu budynku.", 4f);
            }
        }

        /// <summary>
        /// Rozkaz „idź do segmentu”: najpierw ta potrzeba z oferty segmentu, która jest najniższa
        /// (np. w rakiecie głodny pójdzie jeść, zmęczony – spać).
        /// </summary>
        private CrewTask OrderActivity(Astronaut astronaut, ModuleRuntime module)
        {
            CrewTask best = null;
            float bestValue = float.MaxValue;
            foreach (ActivityOffer offer in module.Definition.Activities)
            {
                if (offer.activity == null) continue;
                float value = astronaut.GetNeed(offer.activity.Need);
                if (value >= bestValue) continue;
                CrewTask task = crew.CreateActivity(astronaut, offer.activity.Need, module);
                if (task is ActivityTask activity && activity.Place == module)
                {
                    best = task;
                    bestValue = value;
                }
            }

            return best; // null – komunikat raz dla całej grupy (CommandGroup)
        }

        /// <summary>
        /// Klik w budynek bez zaznaczonego astronauty: rakieta → panel „Co robi załoga”,
        /// każdy inny budynek (także segment bazy) → panel budynku (poziom, ulepszenie, przydział). Zwraca true, gdy coś otworzył.
        /// </summary>
        private bool OpenPanelAt(Vector2 screenPosition)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (!crew.Grid.TryGetCell(ray, out Vector2Int cell)) return false;
            if (!(crew.Grid.GetOccupant(cell) is Component occupant)) return false;
            var module = occupant.GetComponent<ModuleRuntime>();
            if (module == null) return false;

            // Rakieta – panel załogi (statystyki, rozkazy); każdy inny budynek, także segment bazy,
            // od razu swój panel (poziom, ulepszenie, przydział).
            if (module.IsRocket || module.Definition.IsColonyCenter) crew.RequestBasePanel();
            else crew.RequestBuildingPanel(module);
            return true;
        }

        private Astronaut AstronautAt(Vector2 screenPosition)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            // Wszystkie trafienia – astronauta może stać przed budynkiem albo terenem.
            foreach (RaycastHit hit in Physics.RaycastAll(ray, 1000f))
            {
                var astronaut = hit.collider.GetComponentInParent<Astronaut>();
                if (astronaut != null && !astronaut.IsDead && !astronaut.IsInside) return astronaut;
            }

            return null;
        }

        private bool IsClick(Vector2 from, Vector2 to) => (to - from).magnitude <= TapThresholdPixels;
    }
}
