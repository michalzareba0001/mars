using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel „Załoga – co robi i rozkazy” (klik w rakietę): kafelki z awatarem, bieżącą czynnością
    /// (śpi, je posiłek, bierze prysznic...), paskami potrzeb i przydziałem, plus lista segmentów z liczbą osób.
    /// Klik w kafelek = wybór osoby → lista zadań z tablicy; wybrane zadanie to rozkaz (priorytet tej osoby –
    /// po wykonaniu wraca do swojej pracy). „Pokaż na mapie” zaznacza astronautę i zamyka panel.
    /// Klik w segment = panel budynku (ulepszenie). Zamknięcie: ×, klik w tło albo Esc.
    /// </summary>
    public class HudBasePanel
    {
        private class Tile
        {
            public Astronaut Astronaut;
            public VisualElement Root;
            public Label Activity;
            public Label Role;
            public Label Avatar;
            public Label Work;
            public Label Order;
            public readonly List<(VisualElement fill, Label value)> Stats = new List<(VisualElement, Label)>();
        }

        private static readonly (string label, Color color)[] StatStyles =
        {
            ("Sen", new Color(0.47f, 0.7f, 1f)),
            ("Jedzenie", new Color(0.95f, 0.62f, 0.3f)),
            ("Higiena", new Color(0.4f, 0.85f, 0.9f)),
            ("Rozrywka", new Color(0.8f, 0.55f, 1f)),
            ("Zdrowie", new Color(0.43f, 0.86f, 0.51f)),
            ("Morale", new Color(1f, 0.78f, 0.29f))
        };

        private static readonly Color BadColor = new Color(1f, 0.35f, 0.29f);

        private readonly VisualElement screen;
        private readonly VisualElement tilesContainer;
        private readonly VisualElement segmentsContainer;
        private readonly Label summary;
        private readonly CrewManager crew;
        private readonly ModuleSimulation modules;
        private readonly List<Tile> tiles = new List<Tile>();

        // Rozkaz dla wybranej osoby.
        private readonly VisualElement orderSection;
        private readonly Label orderTitle;
        private readonly Label orderHint;
        private readonly VisualElement orderTasks;
        private readonly Button orderCancel;
        private readonly List<(CrewTask task, Button button)> taskButtons = new List<(CrewTask, Button)>();
        private Astronaut chosen;

        public bool IsOpen => !screen.ClassListContains("hidden");

        public HudBasePanel(VisualElement root, CrewManager crew, ModuleSimulation modules)
        {
            this.crew = crew;
            this.modules = modules;
            screen = root.Q("base-screen");
            tilesContainer = root.Q("base-tiles");
            segmentsContainer = root.Q("base-segments");
            summary = root.Q<Label>("base-summary");
            orderSection = root.Q("base-order");
            orderTitle = root.Q<Label>("base-order-title");
            orderHint = root.Q<Label>("base-order-hint");
            orderTasks = root.Q("base-order-tasks");
            orderCancel = root.Q<Button>("base-order-cancel");
            orderCancel.clicked += () =>
            {
                if (chosen == null || chosen.PersonalOrder == null) return;
                chosen.CancelPersonalOrder();
                MessageLog.Post($"{chosen.DisplayName}: rozkaz odwołany – wraca do swojej pracy.", 4f);
                Refresh();
            };
            root.Q<Button>("base-order-show").clicked += () =>
            {
                if (chosen == null || chosen.IsDead) return;
                crew.Select(chosen);
                Close();
            };

            root.Q<Button>("base-close").clicked += Close;
            // Klik w ciemne tło (poza panelem) zamyka.
            screen.RegisterCallback<ClickEvent>(e =>
            {
                if (e.target == screen) Close();
            });
            crew.BasePanelRequested += Open;
        }

        public void Unsubscribe() => crew.BasePanelRequested -= Open;

        public void Open()
        {
            screen.RemoveFromClassList("hidden");
            Refresh();
        }

        public void Close()
        {
            screen.AddToClassList("hidden");
            chosen = null;
        }

        public void Refresh()
        {
            if (!IsOpen) return;

            for (int i = tiles.Count; i < crew.Members.Count; i++) tiles.Add(CreateTile(crew.Members[i]));

            int inside = 0;
            foreach (Tile tile in tiles)
            {
                RefreshTile(tile);
                if (tile.Astronaut != null && tile.Astronaut.IsInside) inside++;
            }

            summary.text = crew.Members.Count == 0
                ? "Załoga jeszcze nie wylądowała."
                : $"W bazie: {inside} z {crew.AliveCount} osób" + (crew.ChildCount > 0 ? $" (w tym dzieci: {crew.ChildCount})" : "") +
                  RestText(crew.GetRestMultiplier());
            RefreshSegments();
            RefreshOrder();
        }

        /// <summary>„ · odpoczynek +30% (budynki socjalne)” – albo podpowiedź, gdy brak premii.</summary>
        private static string RestText(float multiplier)
        {
            int percent = Mathf.RoundToInt((multiplier - 1f) * 100f);
            return percent > 0
                ? $" · odpoczynek +{percent}% (budynki socjalne)"
                : " · budynki socjalne (np. pokój relaksu) przyspieszą odpoczynek";
        }

        // ---------- Rozkaz dla wybranej osoby ----------

        private void Choose(Astronaut astronaut)
        {
            chosen = chosen == astronaut ? null : astronaut;
            Refresh();
        }

        private void RefreshOrder()
        {
            if (chosen != null && chosen.IsDead) chosen = null;
            orderSection.EnableInClassList("hidden", chosen == null);
            if (chosen == null) return;

            orderTitle.text = $"Rozkaz dla: {chosen.DisplayName}";
            orderCancel.EnableInClassList("hidden", !chosen.HasActiveOrder);

            List<CrewTask> tasks = chosen.CanTakeOrders ? crew.GetAssignableTasks() : new List<CrewTask>();
            string back = chosen.Workplace != null ? $"wróci do pracy: {chosen.Workplace.Definition.DisplayName}" : "wróci do zwykłej pracy";
            if (chosen.IsChild) orderHint.text = "Dzieci nie pracują.";
            else if (chosen.IsPatient) orderHint.text = $"Choruje ({chosen.Condition.name}) – nie pracuje, dopóki nie wyzdrowieje.";
            else if (tasks.Count == 0) orderHint.text = "Brak zadań na tablicy (budowa, naprawy, rozładunek...). Zleć coś w menu Budowa.";
            else if (chosen.PersonalOrder != null) orderHint.text = $"Teraz: {chosen.PersonalOrder.Title}. Wybierz inne zadanie albo odwołaj rozkaz – po wykonaniu {back}.";
            else orderHint.text = $"Wybierz zadanie – to będzie priorytet tej osoby (przerwie je tylko na sen i jedzenie). Po wykonaniu {back}.";

            // Przyciski przebudowujemy tylko, gdy zmieniła się lista (inaczej klik „ginie” przy odświeżaniu).
            bool same = tasks.Count == taskButtons.Count;
            for (int i = 0; same && i < tasks.Count; i++) same = taskButtons[i].task == tasks[i];
            if (!same)
            {
                orderTasks.Clear();
                taskButtons.Clear();
                foreach (CrewTask task in tasks)
                {
                    CrewTask target = task;
                    var button = new Button(() => GiveOrder(target));
                    button.AddToClassList("base-order__task");
                    orderTasks.Add(button);
                    taskButtons.Add((task, button));
                }
            }

            foreach ((CrewTask task, Button button) in taskButtons)
            {
                string progress = string.IsNullOrEmpty(task.Progress) ? "" : $" ({task.Progress})";
                string where = task.IsOutdoor ? " · na zewnątrz" : "";
                button.text = $"{task.Title}{progress} · {task.Workers.Count}/{task.MaxWorkers} os.{where}";
                button.EnableInClassList("base-order__task--active", chosen.PersonalOrder == task);
                button.SetEnabled(!(crew.MustTakeShelter && task.IsOutdoor));
            }
        }

        private void GiveOrder(CrewTask task)
        {
            if (chosen == null) return;
            if (!chosen.AssignPersonalOrder(task))
            {
                MessageLog.Post($"{chosen.DisplayName} nie może teraz tego zrobić.", 4f);
                return;
            }

            MessageLog.Post($"Rozkaz: {chosen.DisplayName} → {task.Title}.", 4f);
            Refresh();
        }

        // ---------- Kafelki załogi ----------

        private Tile CreateTile(Astronaut astronaut)
        {
            var tile = new Tile { Astronaut = astronaut, Root = new VisualElement() };
            tile.Root.AddToClassList("base-tile");

            var header = new VisualElement();
            header.AddToClassList("base-tile__header");

            // Awatar: kółko w kolorze specjalizacji z inicjałami.
            var avatar = new Label(Initials(astronaut.DisplayName));
            avatar.AddToClassList("base-tile__avatar");
            tile.Avatar = avatar;
            header.Add(avatar);

            var titles = new VisualElement();
            titles.AddToClassList("base-tile__titles");
            var name = new Label(astronaut.DisplayName);
            name.AddToClassList("base-tile__name");
            titles.Add(name);
            tile.Role = new Label();
            tile.Role.AddToClassList("base-tile__spec");
            titles.Add(tile.Role);

            tile.Activity = new Label();
            tile.Activity.AddToClassList("base-tile__activity");
            titles.Add(tile.Activity);
            tile.Work = new Label();
            tile.Work.AddToClassList("base-tile__work");
            titles.Add(tile.Work);
            tile.Order = new Label();
            tile.Order.AddToClassList("base-tile__order");
            titles.Add(tile.Order);
            header.Add(titles);
            tile.Root.Add(header);

            foreach ((string label, Color color) in StatStyles)
            {
                tile.Root.Add(CreateStat(label, color, out VisualElement fill, out Label value));
                tile.Stats.Add((fill, value));
            }

            tile.Root.RegisterCallback<ClickEvent>(_ =>
            {
                if (astronaut.IsDead) return;
                Choose(astronaut);
            });
            tilesContainer.Add(tile.Root);
            return tile;
        }

        private static VisualElement CreateStat(string label, Color color, out VisualElement fill, out Label value)
        {
            var row = new VisualElement();
            row.AddToClassList("stat");
            var name = new Label(label);
            name.AddToClassList("stat__label");
            row.Add(name);

            var bar = new VisualElement();
            bar.AddToClassList("stat__bar");
            fill = new VisualElement();
            fill.AddToClassList("stat__fill");
            fill.style.backgroundColor = color;
            bar.Add(fill);
            row.Add(bar);

            value = new Label();
            value.AddToClassList("stat__value");
            row.Add(value);
            return row;
        }

        private void RefreshTile(Tile tile)
        {
            Astronaut a = tile.Astronaut;
            // Pochowani na cmentarzu znikają z panelu załogi.
            bool gone = a == null || a.IsBuried;
            tile.Root.EnableInClassList("hidden", gone);
            if (gone) return;
            tile.Root.EnableInClassList("base-tile--dead", a.IsDead);
            tile.Root.EnableInClassList("base-tile--inside", a.IsInside);
            tile.Root.EnableInClassList("base-tile--chosen", a == chosen);
            tile.Activity.text = DescribeActivity(a);
            tile.Work.text = a.IsDead ? "" : a.IsChild ? "dziecko" : a.Workplace != null ? $"przydział: {a.Workplace.Definition.DisplayName}" : "przydział: budowa i prace ogólne";
            bool hasOrder = !a.IsDead && a.HasActiveOrder; // wykonany rozkaz od razu znika
            tile.Order.text = hasOrder ? $"Rozkaz: {a.PersonalOrder.Title}" : "";
            tile.Order.EnableInClassList("hidden", !hasOrder);
            tile.Role.text = a.RoleText;
            tile.Role.style.color = a.RoleColor;
            tile.Avatar.style.backgroundColor = a.RoleColor;

            float[] values =
            {
                a.GetNeed(NeedType.Sleep), a.GetNeed(NeedType.Food), a.GetNeed(NeedType.Hygiene),
                a.GetNeed(NeedType.Fun), a.Health, a.Morale
            };
            for (int i = 0; i < tile.Stats.Count; i++)
            {
                float v = Mathf.Clamp(values[i], 0f, 100f);
                tile.Stats[i].fill.style.width = Length.Percent(v);
                tile.Stats[i].fill.style.backgroundColor = v < 25f ? BadColor : StatStyles[i].color;
                tile.Stats[i].value.text = Mathf.RoundToInt(v).ToString();
            }
        }

        /// <summary>Np. „je posiłek · Kuchnia”, „idzie → Sypialnia”, „poza bazą: Budowa...”.</summary>
        private static string DescribeActivity(Astronaut a)
        {
            if (a.IsDead) return "nie żyje";
            ActivityTask activity = a.CurrentActivity;
            if (activity != null && activity.Place != null)
            {
                string place = activity.Place.Definition.DisplayName;
                return a.IsInside ? $"{activity.ActivityLabel} · {place}" : $"idzie → {place} ({activity.ActivityLabel})";
            }

            return "poza bazą: " + a.StatusText;
        }

        private static string Initials(string name)
        {
            var sb = new StringBuilder();
            foreach (string part in name.Split(' '))
            {
                if (part.Length > 0) sb.Append(char.ToUpper(part[0]));
                if (sb.Length >= 2) break;
            }

            return sb.ToString();
        }

        // ---------- Segmenty ----------

        private void RefreshSegments()
        {
            segmentsContainer.Clear();
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.Definition == null) continue;
                // Tylko miejsca, w których załoga coś robi (sypialnia, kuchnia, rakieta...).
                if (module.Definition.Activities.Count == 0) continue;
                bool isRocket = module.GetComponent<Rocket>() != null;

                int people = crew.CountUsers(module);
                string state = isRocket || module.IsOperational ? "" : module.IsBroken ? " · awaria" : " · brak prądu";
                var chip = new Label($"{module.Definition.DisplayName} · {people} os.{state}");
                chip.AddToClassList("base-segment");
                chip.EnableInClassList("base-segment--busy", people > 0);
                chip.EnableInClassList("base-segment--off", state.Length > 0);
                if (module.Level > 1) chip.text += $" · poz. {module.Level}";
                ModuleRuntime target = module;
                chip.RegisterCallback<ClickEvent>(_ =>
                {
                    Close();
                    crew.RequestBuildingPanel(target);
                });
                segmentsContainer.Add(chip);
            }
        }
    }
}
