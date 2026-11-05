using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Sprawdza, czy punkt ekranu (kursor albo palec) jest nad elementem UI, np. przyciskiem.
    /// Dzięki temu kliknięcie w przycisk nie przesuwa kamery ani nie stawia budynku.
    /// Obsługuje UI Toolkit (zarejestrowane panele) i klasyczne uGUI (EventSystem).
    /// </summary>
    public static class UiHitTest
    {
        private static PointerEventData pointerData;
        private static EventSystem pointerDataOwner;
        private static readonly List<RaycastResult> Results = new List<RaycastResult>();
        private static readonly List<IPanel> Panels = new List<IPanel>();

        /// <summary>Panel UI Toolkit, który ma blokować kliknięcia w świat gry (woła go GameHud).</summary>
        public static void RegisterPanel(IPanel panel)
        {
            if (panel != null && !Panels.Contains(panel)) Panels.Add(panel);
        }

        public static void UnregisterPanel(IPanel panel) => Panels.Remove(panel);

        public static bool IsOverUI(Vector2 screenPosition)
        {
            // UI Toolkit: współrzędne panelu liczone są od lewego GÓRNEGO rogu, ekranu – od lewego dolnego.
            foreach (IPanel panel in Panels)
            {
                var flipped = new Vector2(screenPosition.x, Screen.height - screenPosition.y);
                Vector2 panelPosition = RuntimePanelUtils.ScreenToPanel(panel, flipped);
                if (panel.Pick(panelPosition) != null) return true;
            }

            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return false;

            if (pointerData == null || pointerDataOwner != eventSystem)
            {
                pointerData = new PointerEventData(eventSystem);
                pointerDataOwner = eventSystem;
            }

            pointerData.position = screenPosition;
            Results.Clear();
            eventSystem.RaycastAll(pointerData, Results);
            return Results.Count > 0;
        }
    }
}
