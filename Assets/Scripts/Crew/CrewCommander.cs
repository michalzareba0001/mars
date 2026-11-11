using MarsColony.Building;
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
    /// Zaznaczanie astronautów i wydawanie rozkazów.
    ///  - PC: lewy klik w astronautę = zaznacz, lewy klik w pusty teren = odznacz,
    ///        prawy klik w cel = rozkaz dla zaznaczonego.
    ///  - Dotyk: stuknięcie w astronautę = zaznacz (ponownie = odznacz), stuknięcie w cel = rozkaz.
    ///  - Klik/stuknięcie w bazę bez zaznaczonego astronauty = panel „Co robi załoga”.
    /// Rozkaz zależy od celu: kapsuła → rozładuj, plac budowy → buduj, zepsuty moduł → napraw,
    /// zapylone panele → wyczyść, wrak / pusta kapsuła → rozbierz, szklarnia → upraw, segment z czynnościami → zrób tam coś dla siebie,
    /// inny moduł albo teren → idź tam.
    /// Nie działa w trybie budowy (wtedy kliknięcia obsługuje BuildingPlacer).
    /// </summary>
    public class CrewCommander : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [Tooltip("Ruch mniejszy niż ten (w calach) to kliknięcie/stuknięcie, większy – przeciąganie kamery")]
        [SerializeField, Min(0.01f)] private float tapThresholdInches = 0.06f;

        private Vector2 leftPressPosition, rightPressPosition, touchStartPosition;
        private bool leftPressed, rightPressed, touchIsTap;
        private int touchId = -1;

        private float TapThresholdPixels => Screen.dpi > 0f ? Screen.dpi * tapThresholdInches : 10f;

        private void OnEnable() => EnhancedTouchSupport.Enable();
        private void OnDisable() => EnhancedTouchSupport.Disable();

        private void Update()
        {
            if (cam == null) cam = Camera.main;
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
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                leftPressed = !UiHitTest.IsOverUI(position);
                leftPressPosition = position;
            }

            if (leftPressed && mouse.leftButton.wasReleasedThisFrame)
            {
                leftPressed = false;
                if (IsClick(leftPressPosition, position) && !placer.IsBusy)
                {
                    Astronaut hit = AstronautAt(position);
                    // Bez zaznaczonego astronauty: klik w bazę = panel „Co robi załoga”, w budynek = panel budynku.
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
                if (IsClick(rightPressPosition, position) && !placer.IsBusy && crew.Selected != null)
                {
                    Command(crew.Selected, position);
                }
            }
        }

        // ---------- Dotyk ----------

        private void HandleTouch()
        {
            var touches = Touch.activeTouches;
            if (touches.Count != 1)
            {
                touchIsTap = false;
                return;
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
            if (!IsClick(touchStartPosition, position)) touchIsTap = false;

            if (touch.phase != TouchPhase.Ended) return;
            touchId = -1;
            if (!touchIsTap || placer.IsBusy) return;

            Astronaut hit = AstronautAt(position);
            if (hit != null)
            {
                crew.Select(hit == crew.Selected ? null : hit);
            }
            else if (crew.Selected != null)
            {
                Command(crew.Selected, position);
            }
            else
            {
                OpenPanelAt(position);
            }
        }

        // ---------- Rozkazy ----------

        private void Command(Astronaut astronaut, Vector2 screenPosition)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (!crew.Grid.TryGetCell(ray, out Vector2Int cell)) return;

            CrewTask task = null;
            if (crew.Grid.GetOccupant(cell) is Component occupant)
            {
                // Budynek z obsługą (szklarnia, warsztat) – rozkaz = przydział do pracy w nim.
                var staffed = occupant.GetComponent<ModuleRuntime>();
                if (staffed != null && staffed.Definition.NeedsStaff && !staffed.IsBroken
                    && occupant.GetComponent<ConstructionSite>() == null)
                {
                    AssignTo(astronaut, staffed);
                    return;
                }

                var site = occupant.GetComponent<ConstructionSite>();
                var module = occupant.GetComponent<ModuleRuntime>();
                var capsule = occupant.GetComponent<SupplyCapsule>();
                var salvage = occupant.GetComponent<Salvageable>();
                if (capsule != null && capsule.PackagesLeft > 0) task = crew.GetUnloadTask(capsule);
                else if (salvage != null) task = crew.GetSalvageTask(salvage);
                else if (site != null) task = crew.GetBuildTask(site);
                else if (module != null && module.IsBroken) task = crew.GetRepairTask(module, false);
                else if (module != null && module.IsUpgrading) task = crew.GetUpgradeTask(module);
                else if (module != null && module.Dust > 0f) task = crew.GetRepairTask(module, true);
                else if (module != null && module.Definition.Activities.Count > 0) task = OrderActivity(astronaut, module);
                else if (module != null && module.NeedsCareAtAll) task = crew.GetTendTask(module);
                else if (module != null) task = crew.CreateMoveTask(crew.Grid.GetApproachPoint(module.Area, astronaut.transform.position));
            }

            if (task == null && Physics.Raycast(ray, out RaycastHit hit, 1000f))
            {
                task = crew.CreateMoveTask(hit.point);
            }

            if (task != null && task.IsOutdoor && crew.OutdoorBanned)
            {
                MessageLog.Post("Burza piaskowa – wyjścia na zewnątrz są zabronione.", 4f);
                return;
            }

            // Dzieci nie pracują – można je tylko przeprowadzić albo wysłać do jedzenia, spania, zabawy.
            if (task != null && astronaut.IsChild && !(task is ActivityTask) && !(task is MoveTask))
            {
                MessageLog.Post($"{astronaut.DisplayName} jest dzieckiem – jeszcze nie pracuje.", 4f);
                return;
            }

            astronaut.OrderNow(task);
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
                MessageLog.Post($"{astronaut.DisplayName} przydzielony do pracy: {name} " +
                                $"({crew.CountAssigned(module)}/{module.Definition.MaxWorkers}).", 4f);
            }
            else
            {
                MessageLog.Post($"{name}: brak miejsc (maks. {module.Definition.MaxWorkers} os.). Zwolnij kogoś w panelu budynku.", 4f);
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

            if (best == null) MessageLog.Post($"{module.Definition.DisplayName}: teraz nie da się tu nic zrobić (brak prądu albo miejsc).", 4f);
            return best;
        }

        /// <summary>
        /// Klik w budynek bez zaznaczonego astronauty: segment bazy → panel „Co robi załoga”,
        /// budynek na zewnątrz albo segment z obsługą → panel budynku (poziom, ulepszenie, przydział). Zwraca true, gdy coś otworzył.
        /// </summary>
        private bool OpenPanelAt(Vector2 screenPosition)
        {
            Ray ray = cam.ScreenPointToRay(screenPosition);
            if (!crew.Grid.TryGetCell(ray, out Vector2Int cell)) return false;
            if (!(crew.Grid.GetOccupant(cell) is Component occupant)) return false;
            var module = occupant.GetComponent<ModuleRuntime>();
            if (module == null) return false;

            // Segment z obsługą (szklarnia, warsztat) – od razu panel budynku z przydziałem załogi.
            if (module.IsBaseSegment && !module.Definition.NeedsStaff) crew.RequestBasePanel();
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
