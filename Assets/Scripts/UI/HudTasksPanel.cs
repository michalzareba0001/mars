using System.Collections.Generic;
using MarsColony.CameraControl;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel „Zadania załogi” (przycisk „Zadania” obok „Budowa”): lista prac na tablicy – budowy, naprawy,
    /// czyszczenie paneli, ulepszenia, kable i rury, rozbiórki, rozładunek kapsuł.
    /// Przy każdej pozycji przycisk „Priorytet”: załoga i roboty zajmą się tym najpierw (np. najpierw prąd).
    /// Priorytet znika sam, gdy zadanie się skończy. Klik w nazwę zadania – kamera pokazuje miejsce.
    /// Zamknięcie: ×, ponowny klik w „Zadania” albo Esc.
    /// </summary>
    public class HudTasksPanel
    {
        private class Row
        {
            public CrewTask Task;
            public VisualElement Root;
            public Button Priority;
            public Label Title;
            public Label Details;
        }

        private readonly VisualElement panel;
        private readonly ScrollView list;
        private readonly Label empty;
        private readonly Button toggle;
        private readonly CrewManager crew;
        private readonly IsometricCameraController cameraController;
        private readonly System.Action onOpen;
        private readonly List<Row> rows = new List<Row>();
        private readonly List<CrewTask> visible = new List<CrewTask>();

        public bool IsOpen => !panel.ClassListContains("hidden");

        /// <param name="onOpen">Wywoływane przy otwarciu (np. zamyka panel budynku, który zajmuje to samo miejsce).</param>
        public HudTasksPanel(VisualElement root, CrewManager crew, IsometricCameraController cameraController, System.Action onOpen)
        {
            this.crew = crew;
            this.cameraController = cameraController;
            this.onOpen = onOpen;
            panel = root.Q("tasks-panel");
            list = root.Q<ScrollView>("tasks-list");
            empty = root.Q<Label>("tasks-empty");
            toggle = root.Q<Button>("tasks-toggle");
            toggle.clicked += () =>
            {
                if (IsOpen) Close();
                else Open();
            };
            root.Q<Button>("tasks-close").clicked += Close;
            crew.PrioritiesChanged += Refresh;
            crew.BuildingPanelRequested += OnBuildingPanel;
        }

        public void Unsubscribe()
        {
            crew.PrioritiesChanged -= Refresh;
            crew.BuildingPanelRequested -= OnBuildingPanel;
        }

        private void OnBuildingPanel(Building.ModuleRuntime _) => Close();

        public void Open()
        {
            onOpen?.Invoke();
            panel.RemoveFromClassList("hidden");
            toggle.AddToClassList("tasks-toggle--open");
            Refresh();
        }

        public void Close()
        {
            panel.AddToClassList("hidden");
            toggle.RemoveFromClassList("tasks-toggle--open");
        }

        public void Refresh()
        {
            // Licznik na przycisku: ile zadań czeka (i ile z priorytetem).
            CollectTasks();
            int priorities = 0;
            foreach (CrewTask task in visible)
            {
                if (crew.IsPriority(task)) priorities++;
            }

            toggle.text = visible.Count == 0 ? "Zadania" : priorities > 0 ? $"Zadania {visible.Count} (!{priorities})" : $"Zadania {visible.Count}";
            if (!IsOpen) return;

            bool same = visible.Count == rows.Count;
            for (int i = 0; same && i < visible.Count; i++) same = rows[i].Task == visible[i];
            if (!same) RebuildRows();

            foreach (Row row in rows) RefreshRow(row);
            empty.EnableInClassList("hidden", rows.Count > 0);
        }

        /// <summary>Zadania, które da się oznaczyć (budowy, naprawy...), najpierw te z priorytetem, potem najważniejsze.</summary>
        private void CollectTasks()
        {
            visible.Clear();
            foreach (CrewTask task in crew.Board)
            {
                if (task.PriorityTarget == null || !task.IsValid || task.IsComplete) continue;
                visible.Add(task);
            }

            // Stała kolejność (sortowanie stabilne) – lista nie skacze przy każdym odświeżeniu.
            var order = new Dictionary<CrewTask, int>();
            for (int i = 0; i < visible.Count; i++) order[visible[i]] = i;
            visible.Sort((a, b) =>
            {
                int byPriority = crew.IsPriority(b).CompareTo(crew.IsPriority(a));
                if (byPriority != 0) return byPriority;
                int byImportance = b.BasePriority.CompareTo(a.BasePriority);
                return byImportance != 0 ? byImportance : order[a].CompareTo(order[b]);
            });
        }

        private void RebuildRows()
        {
            rows.Clear();
            list.Clear();
            foreach (CrewTask task in visible)
            {
                var row = new Row { Task = task, Root = new VisualElement() };
                row.Root.AddToClassList("task-row");

                row.Priority = new Button();
                row.Priority.AddToClassList("task-row__priority");
                CrewTask captured = task;
                row.Priority.clicked += () => crew.TogglePriority(captured.PriorityTarget);

                var texts = new VisualElement();
                texts.AddToClassList("task-row__texts");
                row.Title = new Label();
                row.Title.AddToClassList("task-row__title");
                row.Details = new Label();
                row.Details.AddToClassList("task-row__details");
                texts.Add(row.Title);
                texts.Add(row.Details);
                texts.RegisterCallback<ClickEvent>(_ => Focus(captured));

                row.Root.Add(row.Priority);
                row.Root.Add(texts);
                list.Add(row.Root);
                rows.Add(row);
            }
        }

        private void RefreshRow(Row row)
        {
            CrewTask task = row.Task;
            bool priority = crew.IsPriority(task);
            row.Root.EnableInClassList("task-row--priority", priority);
            row.Priority.EnableInClassList("task-row__priority--on", priority);
            row.Priority.text = priority ? "! Priorytet" : "Priorytet";
            row.Priority.tooltip = priority
                ? "Kliknij, żeby zdjąć priorytet"
                : "Kliknij: załoga i roboty zajmą się tym najpierw";
            row.Title.text = task.Title;

            var details = new List<string>();
            if (!string.IsNullOrEmpty(task.Progress)) details.Add(task.Progress);
            details.Add(task.Workers.Count == 0 ? "nikt nie pracuje" : $"pracuje: {task.Workers.Count} os.");
            if (crew.MustTakeShelter && task.IsOutdoor) details.Add("czeka na koniec burzy");
            row.Details.text = string.Join(" · ", details);
        }

        private void Focus(CrewTask task)
        {
            if (cameraController == null || task.PriorityTarget == null) return;
            // Miejsce pracy (np. koniec układanego kabla), a gdy go nie ma – sam obiekt.
            Vector3 point = task.TryGetWorkTarget(out Vector3 work) ? work : task.PriorityTarget.transform.position;
            cameraController.FocusOn(point);
        }
    }
}
