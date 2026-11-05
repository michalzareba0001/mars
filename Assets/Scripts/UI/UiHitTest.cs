using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace MarsColony.UI
{
    /// <summary>
    /// Sprawdza, czy punkt ekranu (kursor albo palec) jest nad elementem UI, np. przyciskiem.
    /// Dzięki temu kliknięcie w przycisk nie przesuwa kamery ani nie stawia budynku.
    /// </summary>
    public static class UiHitTest
    {
        private static PointerEventData pointerData;
        private static EventSystem pointerDataOwner;
        private static readonly List<RaycastResult> Results = new List<RaycastResult>();

        public static bool IsOverUI(Vector2 screenPosition)
        {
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
