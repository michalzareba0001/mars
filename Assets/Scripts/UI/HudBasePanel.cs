using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.Crew;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel „Baza – co robi załoga” (klik w segment bazy): kafelki z awatarem, bieżącą czynnością
    /// (śpi, je posiłek, bierze prysznic...) i paskami potrzeb, plus lista segmentów z liczbą osób.
    /// Klik w kafelek = zaznacz astronautę (panel się zamyka), klik w segment = panel budynku (ulepszenie).
    /// Zamknięcie: ×, klik w tło albo Esc.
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

        public bool IsOpen => !screen.ClassListContains("hidden");

        public HudBasePanel(VisualElement root, CrewManager crew, ModuleSimulation modules)
        {
            this.crew = crew;
            this.modules = modules;
            screen = root.Q("base-screen");
            tilesContainer = root.Q("base-tiles");
            segmentsContainer = root.Q("base-segments");
            summary = root.Q<Label>("base-summary");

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

        public void Close() => screen.AddToClassList("hidden");

        private MarsColony.Building.ModuleSimulation simulation;

        /// <summary>Poziom bazy (rakiety) – wspólny dla segmentów połączonych z bazą.</summary>
        private int BaseLevel
        {
            get
            {
                if (simulation == null) simulation = Object.FindAnyObjectByType<MarsColony.Building.ModuleSimulation>();
                return simulation != null ? simulation.BaseLevel : 1;
            }
        }

        public void Refresh()
        {
            if (!IsOpen) return;

            for (int i = tiles.Count; i < crew.Members.Count; i++) tiles.Add(CreateTile(crew.Members[i]));

            int inside = 0;
            foreach (Tile tile in tiles)
            {
                RefreshTile(tile);
                if (tile.Astronaut.IsInside) inside++;
            }

            summary.text = crew.Members.Count == 0
                ? "Załoga jeszcze nie wylądowała."
                : $"Poziom bazy {BaseLevel} · w bazie: {inside} z {crew.AliveCount} osób" + (crew.ChildCount > 0 ? $" (w tym dzieci: {crew.ChildCount})" : "");
            RefreshSegments();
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
                crew.Select(astronaut);
                Close();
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
            tile.Root.EnableInClassList("base-tile--dead", a.IsDead);
            tile.Root.EnableInClassList("base-tile--inside", a.IsInside);
            tile.Activity.text = DescribeActivity(a);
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
