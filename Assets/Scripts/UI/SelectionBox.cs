using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Prostokątna ramka zaznaczania astronautów (Shift + przeciąganie myszą albo przytrzymanie i przeciągnięcie palcem).
    /// Element UI tworzy GameHud (Attach), a rysuje go CrewCommander (Show / Hide) we współrzędnych ekranu.
    /// </summary>
    public static class SelectionBox
    {
        private static VisualElement box;

        /// <summary>Czy ramka jest teraz rysowana.</summary>
        public static bool IsVisible { get; private set; }

        public static void Attach(VisualElement root)
        {
            box = new VisualElement { name = "selection-box", pickingMode = PickingMode.Ignore };
            box.AddToClassList("selection-box");
            box.style.display = DisplayStyle.None;
            root.Add(box);
            IsVisible = false;
        }

        public static void Detach()
        {
            box?.RemoveFromHierarchy();
            box = null;
            IsVisible = false;
        }

        /// <summary>Ramka między dwoma punktami ekranu (piksele, y od dołu – jak w Input System).</summary>
        public static void Show(Vector2 screenA, Vector2 screenB)
        {
            if (box == null || box.panel == null) return;
            Vector2 a = ToPanel(screenA), b = ToPanel(screenB);
            box.style.left = Mathf.Min(a.x, b.x);
            box.style.top = Mathf.Min(a.y, b.y);
            box.style.width = Mathf.Abs(a.x - b.x);
            box.style.height = Mathf.Abs(a.y - b.y);
            box.style.display = DisplayStyle.Flex;
            IsVisible = true;
        }

        public static void Hide()
        {
            if (box != null) box.style.display = DisplayStyle.None;
            IsVisible = false;
        }

        private static Vector2 ToPanel(Vector2 screen) =>
            RuntimePanelUtils.ScreenToPanel(box.panel, new Vector2(screen.x, Screen.height - screen.y));
    }
}
