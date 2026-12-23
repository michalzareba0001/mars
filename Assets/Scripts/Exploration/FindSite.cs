using System.Collections.Generic;
using MarsColony.Building;
using UnityEngine;

namespace MarsColony.Exploration
{
    /// <summary>
    /// Znalezisko na mapie (dziwna skała, meteoryt, złoże diamentów, złoże aresytu, jaskinia). Ukryte, dopóki dron
    /// nie zeskanuje jego sektora (jaskinię odsłania dopiero trzęsienie). Po odkryciu zajmuje pola siatki
    /// i świeci znacznikiem, jeśli czeka na wyprawę. Model jest dzieckiem „Model”, znacznik – „Beacon”.
    /// </summary>
    public class FindSite : MonoBehaviour, IGridStatus
    {
        private static readonly List<FindSite> AllSites = new List<FindSite>();
        public static IReadOnlyList<FindSite> All => AllSites;

        public int Id { get; private set; }
        public FindKind Kind { get; private set; }
        public RectInt Area { get; private set; }
        public bool Revealed { get; private set; }
        /// <summary>Wyprawa już tu była (próbka zabrana) – dla złóż: zbadane.</summary>
        public bool Visited { get; private set; }
        /// <summary>Wyprawa jedzie albo pracuje tutaj.</summary>
        public bool Claimed { get; set; }

        public string DisplayName => NameOf(Kind);

        public static string NameOf(FindKind kind) => kind switch
        {
            FindKind.StrangeRock => "Dziwna skała",
            FindKind.Meteorite => "Meteoryt",
            FindKind.DiamondDeposit => "Złoże diamentów",
            FindKind.ElementDeposit => "Złoże nieznanego pierwiastka",
            FindKind.Cave => "Jaskinia lawowa",
            FindKind.MountainDiamonds => "Bogate złoże diamentów (góry)",
            FindKind.MountainOre => "Bogate złoże rudy (góry)",
            _ => "Znalezisko"
        };

        /// <summary>Czy to znalezisko wymaga wyprawy łazika (próbka).</summary>
        public bool NeedsExpedition => Kind == FindKind.StrangeRock || Kind == FindKind.Meteorite || Kind == FindKind.Cave;

        /// <summary>Złoże diamentów (pod bazą albo w górach) – przy obu można postawić wiertnię głębinową.</summary>
        public bool IsDiamondDeposit => Kind == FindKind.DiamondDeposit || Kind == FindKind.MountainDiamonds;

        /// <summary>Znaleziska, których nie odkrywa skan drona (jaskinię odsłania trzęsienie, złoże w górach – misja).</summary>
        public bool HiddenFromDrones => Kind == FindKind.Cave || IsMountainDeposit;

        /// <summary>Bogate złoże w górach (diamenty albo ruda): wydobycie ×3, ale wszystko trzeba wywieźć.</summary>
        public bool IsMountainDeposit => Kind == FindKind.MountainDiamonds || Kind == FindKind.MountainOre;

        public string StatusTitle => DisplayName;

        public string GetStatusText()
        {
            if (!NeedsExpedition) return Kind switch
            {
                FindKind.DiamondDeposit => "małe złoże diamentów – postaw obok wiertnię głębinową (akt V)",
                FindKind.MountainDiamonds => "bogate złoże w górach – wiertnia obok daje kilka razy więcej, ale urobek trzeba stąd wywieźć",
                FindKind.MountainOre => "bogate złoże rudy w górach – kopalnia górska obok wydobywa dużo, ale rudę trzeba stąd wywieźć (kolej, drony)",
                _ => "nieznany pierwiastek – kiedyś przyda się rafineria"
            };
            if (Visited) return "zbadane – próbka w laboratorium";
            if (Claimed) return "wyprawa w drodze";
            return "czeka na wyprawę łazika ekspedycyjnego (panel garażu łazików)";
        }

        private BuildGrid grid;
        private GameObject model;
        private Transform beacon;
        private bool occupying;

        public void Init(int id, FindKind kind, RectInt area, BuildGrid buildGrid)
        {
            Id = id;
            Kind = kind;
            Area = area;
            grid = buildGrid;
            Transform m = transform.Find("Model");
            model = m != null ? m.gameObject : null;
            beacon = transform.Find("Beacon");
            AllSites.Add(this);
            Apply();
        }

        /// <summary>Odkrycie (skan drona albo trzęsienie). Gdy pola zajęte – przesuwa się obok.</summary>
        public void Reveal()
        {
            if (Revealed) return;
            if (!grid.CanPlace(Area, 99f)) MoveToFreeArea();
            Revealed = true;
            Apply();
        }

        public void MarkVisited()
        {
            Visited = true;
            Claimed = false;
            Apply();
        }

        /// <summary>Wczytanie zapisu.</summary>
        public void RestoreState(bool revealed, bool visited, RectInt area)
        {
            if (occupying) grid.Release(Area);
            occupying = false;
            Area = area;
            transform.position = grid.AreaCenter(area);
            Revealed = revealed;
            Visited = visited;
            Apply();
        }

        private void MoveToFreeArea()
        {
            for (int r = 1; r < 20; r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dz = -r; dz <= r; dz++)
                    {
                        if (Mathf.Abs(dx) != r && Mathf.Abs(dz) != r) continue;
                        var area = new RectInt(Area.x + dx, Area.y + dz, Area.width, Area.height);
                        if (!grid.CanPlace(area, 99f)) continue;
                        Area = area;
                        transform.position = grid.AreaCenter(area);
                        return;
                    }
                }
            }
        }

        private void Apply()
        {
            if (model != null) model.SetActive(Revealed);
            bool occupy = Revealed;
            if (occupy && !occupying)
            {
                grid.Occupy(Area, this);
                NavObstacle.AddFor(gameObject, grid, Area);
                occupying = true;
            }

            if (beacon != null) beacon.gameObject.SetActive(Revealed && NeedsExpedition && !Visited);
        }

        private void Update()
        {
            if (beacon == null || !beacon.gameObject.activeSelf) return;
            // Znacznik pulsuje i obraca się – widać go z daleka.
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 3f) * 0.15f;
            beacon.localScale = Vector3.one * pulse;
            beacon.Rotate(0f, 60f * Time.unscaledDeltaTime, 0f, Space.World);
        }

        /// <summary>Usuwa znalezisko od razu (zwalnia pola) – np. przy wczytaniu zapisu.</summary>
        public void Dispose()
        {
            if (occupying && grid != null) grid.Release(Area);
            occupying = false;
            AllSites.Remove(this);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            AllSites.Remove(this);
            if (occupying && grid != null) grid.Release(Area);
            occupying = false;
        }
    }
}
