using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Sieci kolonii: kable (energia), rury (woda) i tory (ruda).
    /// Kable i rury mogą też tworzyć lokalną sieć z dala od bazy (np. w górach): panele albo studnia połączone
    /// z odbiorcą wystarczą (ModuleSimulation.IsLinked). Prąd i woda dalej liczą się we wspólnym magazynie kolonii.
    ///
    /// Baza = rakieta + wszystkie segmenty dokowane (w środku wszystko jest połączone).
    /// Budynek na zewnątrz jest „podłączony” danym rodzajem sieci, jeśli łańcuch połączeń tego rodzaju
    /// prowadzi od niego do bazy – bezpośrednio albo przez inne budynki (np. panel → bateria → baza).
    /// Budynki, które stykają się ścianami, są połączone bez kabla i rury: instalacje przechodzą
    /// z budynku na budynek (np. garaż postawiony przy warsztacie korzysta z jego kabla).
    /// </summary>
    public class NetworkManager : MonoBehaviour
    {
        [SerializeField] private BuildGrid grid;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [Tooltip("Rodzic obiektów połączeń (porządek w Hierarchy)")]
        [SerializeField] private Transform linksParent;
        [Tooltip("Dodatkowy koszt trasy torów za metr różnicy wysokości (tory omijają strome zbocza)")]
        [SerializeField, Min(0f)] private float railSlopeCost = 3f;

        /// <summary>Dodano albo usunięto połączenie.</summary>
        public event Action Changed;

        public IReadOnlyList<NetworkLink> Links => links;
        public BuildGrid Grid => grid;

        private readonly List<NetworkLink> links = new List<NetworkLink>();
        private readonly Queue<GameObject> queue = new Queue<GameObject>();
        private readonly HashSet<GameObject> visited = new HashSet<GameObject>();
        private readonly List<GameObject> neighbours = new List<GameObject>();

        // ---------- Kto jest podłączony ----------

        /// <summary>Czy budynek należy do bazy (rakieta albo segment dokowany).</summary>
        public static bool IsBaseNode(GameObject building)
        {
            if (building == null) return false;
            if (building.GetComponent<Rocket>() != null) return true;
            var placed = building.GetComponent<PlacedBuilding>();
            return placed != null && placed.Definition != null && placed.Definition.Placement == ModulePlacement.Docked;
        }

        /// <summary>Czy od budynku prowadzi łańcuch połączeń danego rodzaju do bazy.</summary>
        public bool IsConnectedToBase(GameObject building, TransportType type) => IsConnectedTo(building, type, IsBaseNode);

        /// <summary>
        /// Czy łańcuch połączeń danego rodzaju (albo stykające się ściany) prowadzi od budynku do celu,
        /// np. tory z kopalni do huty.
        /// </summary>
        public bool IsConnectedTo(GameObject building, TransportType type, Func<GameObject, bool> isTarget)
        {
            if (isTarget(building)) return true;
            queue.Clear();
            visited.Clear();
            queue.Enqueue(building);
            visited.Add(building);
            while (queue.Count > 0)
            {
                GameObject current = queue.Dequeue();
                foreach (NetworkLink link in links)
                {
                    // Działa dopiero ułożone połączenie.
                    if (link.Definition.Transport != type || !link.IsWorking) continue;
                    GameObject other = link.Other(current);
                    if (other == null || visited.Contains(other)) continue;
                    if (isTarget(other)) return true;
                    visited.Add(other);
                    queue.Enqueue(other);
                }

                // Budynki stykające się ścianami: instalacje przechodzą dalej bez kabla i rury.
                CollectNeighbours(current);
                foreach (GameObject other in neighbours)
                {
                    if (visited.Contains(other)) continue;
                    if (isTarget(other)) return true;
                    visited.Add(other);
                    queue.Enqueue(other);
                }
            }

            return false;
        }

        /// <summary>
        /// Wszystkie budynki w tej samej sieci danego rodzaju co podany (razem z nim) – połączone gotowymi
        /// połączeniami albo stykającymi się ścianami. Zwraca true, jeśli sieć sięga bazy.
        /// Do lokalnych sieci z dala od bazy (np. panele i wiertnia w górach).
        /// </summary>
        public bool CollectNetwork(GameObject building, TransportType type, List<GameObject> result)
        {
            result.Clear();
            bool reachesBase = false;
            queue.Clear();
            visited.Clear();
            queue.Enqueue(building);
            visited.Add(building);
            while (queue.Count > 0)
            {
                GameObject current = queue.Dequeue();
                result.Add(current);
                if (IsBaseNode(current)) reachesBase = true;
                foreach (NetworkLink link in links)
                {
                    if (link.Definition.Transport != type || !link.IsWorking) continue;
                    GameObject other = link.Other(current);
                    if (other == null || visited.Contains(other)) continue;
                    visited.Add(other);
                    queue.Enqueue(other);
                }

                CollectNeighbours(current);
                foreach (GameObject other in neighbours)
                {
                    if (visited.Contains(other)) continue;
                    visited.Add(other);
                    queue.Enqueue(other);
                }
            }

            return reachesBase;
        }

        /// <summary>
        /// Gotowe budynki, które stykają się ścianą z podanym (wspólna krawędź pola, nie sam narożnik).
        /// Place budowy i budynki w rozbiórce nie przewodzą.
        /// </summary>
        private void CollectNeighbours(GameObject building)
        {
            neighbours.Clear();
            RectInt area = GetArea(building);
            if (area.width <= 0 || area.height <= 0) return;

            for (int x = area.xMin; x < area.xMax; x++)
            {
                AddNeighbour(building, new Vector2Int(x, area.yMin - 1));
                AddNeighbour(building, new Vector2Int(x, area.yMax));
            }

            for (int y = area.yMin; y < area.yMax; y++)
            {
                AddNeighbour(building, new Vector2Int(area.xMin - 1, y));
                AddNeighbour(building, new Vector2Int(area.xMax, y));
            }
        }

        private void AddNeighbour(GameObject building, Vector2Int cell)
        {
            GameObject other = BuildingAt(cell);
            if (other == null || other == building || neighbours.Contains(other)) return;
            if (other.GetComponent<Salvageable>() != null) return;
            bool ready = other.GetComponent<Rocket>() != null || other.GetComponent<ModuleRuntime>() != null;
            if (ready) neighbours.Add(other);
        }

        /// <summary>Czy budynek styka się ścianą z innym gotowym budynkiem (do opisu w panelu).</summary>
        public bool TouchesBuilding(GameObject building)
        {
            CollectNeighbours(building);
            return neighbours.Count > 0;
        }

        // ---------- Końce połączeń ----------

        /// <summary>Budynek (albo plac budowy) na polu, do którego można coś podłączyć – albo null.</summary>
        public GameObject BuildingAt(Vector2Int cell)
        {
            if (!(grid.GetOccupant(cell) is Component occupant)) return null;
            GameObject go = occupant.gameObject;
            return go.GetComponent<Rocket>() != null || go.GetComponent<PlacedBuilding>() != null ? go : null;
        }

        /// <summary>Obszar zajmowany przez budynek.</summary>
        public static RectInt GetArea(GameObject building)
        {
            var rocket = building.GetComponent<Rocket>();
            if (rocket != null) return rocket.Footprint;
            var placed = building.GetComponent<PlacedBuilding>();
            return placed != null ? placed.Area : new RectInt();
        }

        public static string GetName(GameObject building)
        {
            var placed = building.GetComponent<PlacedBuilding>();
            if (placed != null && placed.Definition != null) return placed.Definition.DisplayName;
            return building.GetComponent<Rocket>() != null ? "Rakieta" : building.name;
        }

        /// <summary>Czy ten budynek w ogóle korzysta z tego rodzaju połączenia (baza – zawsze).</summary>
        public static bool CanConnect(GameObject building, LinkDefinition definition)
        {
            // Budynek w rozbiórce – nic się do niego nie podłączy.
            if (building.GetComponent<Salvageable>() != null) return false;
            if (IsBaseNode(building)) return true;
            var placed = building.GetComponent<PlacedBuilding>();
            return placed != null && placed.Definition != null && placed.Definition.AcceptsTransport(definition.Transport);
        }

        public NetworkLink FindLink(GameObject a, GameObject b, TransportType type)
        {
            foreach (NetworkLink link in links)
            {
                if (link.Definition.Transport == type && link.Connects(a, b)) return link;
            }

            return null;
        }

        // ---------- Trasa ----------

        public bool TryRoute(GameObject a, GameObject b, LinkDefinition definition, List<Vector2Int> path)
        {
            float slope = definition.Transport == TransportType.Rail ? railSlopeCost : 0f;
            return GridPathfinder.TryFindPath(grid, GetArea(a), GetArea(b), slope, path);
        }

        /// <summary>Co ile metrów próbkujemy teren pod połączeniem.</summary>
        private const float SampleStep = 0.25f;

        /// <summary>
        /// Punkty linii: od brzegu budynku A, przez pola trasy, do brzegu budynku B – gęsto (co 25 cm),
        /// każdy punkt na faktycznej powierzchni terenu + lift. Połączenie leży na gruncie i nie chowa się w zboczach.
        /// </summary>
        public Vector3[] BuildPolyline(GameObject a, GameObject b, IReadOnlyList<Vector2Int> path, float lift)
        {
            var coarse = new List<Vector3>(path.Count + 2) { EdgePoint(GetArea(a), path[0], 0f) };
            foreach (Vector2Int cell in path) coarse.Add(grid.CellCenterWorld(cell));
            coarse.Add(EdgePoint(GetArea(b), path[path.Count - 1], 0f));

            var result = new List<Vector3>();
            for (int i = 1; i < coarse.Count; i++)
            {
                Vector3 from = coarse[i - 1], to = coarse[i];
                float length = Vector2.Distance(new Vector2(from.x, from.z), new Vector2(to.x, to.z));
                int steps = Mathf.Max(1, Mathf.CeilToInt(length / SampleStep));
                for (int s = i == 1 ? 0 : 1; s <= steps; s++)
                {
                    Vector3 p = Vector3.Lerp(from, to, s / (float)steps);
                    p.y = GroundUnder(p.x, p.z) + lift;
                    result.Add(p);
                }
            }

            return result.ToArray();
        }

        /// <summary>Najwyższy punkt terenu w małym promieniu – grubsza rura nie zahaczy o krawędź trójkąta.</summary>
        private float GroundUnder(float x, float z)
        {
            const float r = 0.12f;
            float h = grid.SurfaceHeight(x, z);
            h = Mathf.Max(h, grid.SurfaceHeight(x + r, z));
            h = Mathf.Max(h, grid.SurfaceHeight(x - r, z));
            h = Mathf.Max(h, grid.SurfaceHeight(x, z + r));
            h = Mathf.Max(h, grid.SurfaceHeight(x, z - r));
            return h;
        }

        /// <summary>Punkt na brzegu budynku najbliżej pierwszego/ostatniego pola trasy.</summary>
        private Vector3 EdgePoint(RectInt area, Vector2Int cell, float lift)
        {
            Vector3 from = grid.CellCenterWorld(cell);
            return grid.GetApproachPoint(area, from, -0.1f) + Vector3.up * lift;
        }

        // ---------- Budowa i rozbiórka ----------

        public float GetCost(LinkDefinition definition, int cells) => definition.GetCost(cells);

        public bool CanAfford(LinkDefinition definition, int cells) =>
            definition.CostResource == null || resources.GetAmount(definition.CostResource) >= GetCost(definition, cells);

        /// <summary>Kładzie połączenie (płaci od razu). Zwraca null, gdy nie stać.</summary>
        public NetworkLink CreateLink(LinkDefinition definition, GameObject a, GameObject b, IReadOnlyList<Vector2Int> path)
        {
            float cost = GetCost(definition, path.Count);
            if (definition.CostResource != null)
            {
                if (!resources.TrySpend(new[] { new ResourceAmount(definition.CostResource, cost) })) return null;
            }

            var go = new GameObject(definition.DisplayName);
            go.transform.SetParent(linksParent, false);
            var link = go.AddComponent<NetworkLink>();
            link.Init(definition, a, b, path, BuildPolyline(a, b, path, definition.Lift), cost, this);
            links.Add(link);
            OnChanged();
            return link;
        }

        /// <summary>Wszystkie połączenia, które dochodzą do budynku.</summary>
        /// <summary>Wczytanie zapisu: połączenie po zapisanej trasie, bez płacenia, z ułożoną częścią pracy.</summary>
        public NetworkLink RestoreLink(LinkDefinition definition, GameObject a, GameObject b, IReadOnlyList<Vector2Int> path,
            float paidCost, float workDone, bool dismantling)
        {
            if (definition == null || a == null || b == null || path == null || path.Count == 0) return null;
            var go = new GameObject(definition.DisplayName);
            go.transform.SetParent(linksParent, false);
            var link = go.AddComponent<NetworkLink>();
            link.Init(definition, a, b, path, BuildPolyline(a, b, path, definition.Lift), paidCost, this);
            link.RestoreProgress(workDone, dismantling);
            links.Add(link);
            OnChanged();
            return link;
        }

        public List<NetworkLink> LinksOf(GameObject building)
        {
            var result = new List<NetworkLink>();
            foreach (NetworkLink link in links)
            {
                if (link.A == building || link.B == building) result.Add(link);
            }

            return result;
        }

        /// <summary>
        /// Zleca rozbiórkę połączenia: od razu przestaje działać, a załoga zwija je pole po polu
        /// i odzyskuje część kosztu. Jeszcze nieukończone połączenie znika od razu (pełny zwrot).
        /// </summary>
        public void OrderDismantle(NetworkLink link)
        {
            if (link == null || !links.Contains(link) || link.IsDismantling) return;
            if (!link.IsBuilt)
            {
                RemoveLink(link);
                return;
            }

            link.BeginDismantle();
            OnChanged();
        }

        /// <summary>Załoga zwinęła całe połączenie – zwrot części kosztu i usunięcie.</summary>
        internal void OnLinkDismantled(NetworkLink link)
        {
            if (!links.Remove(link)) return;
            if (link.Definition.CostResource != null)
            {
                resources.Add(link.Definition.CostResource, link.PaidCost * link.Definition.RefundOnRemove);
            }

            UI.MessageLog.Post($"Rozebrano: {link.Definition.DisplayName} {GetName(link.A)} – {GetName(link.B)}.", 4f);
            Destroy(link.gameObject);
            OnChanged();
        }

        /// <summary>Rozbiera połączenie od razu i zwraca część kosztu (np. razem z rozbieranym budynkiem).</summary>
        public void RemoveLink(NetworkLink link)
        {
            if (link == null || !links.Remove(link)) return;
            if (link.Definition.CostResource != null)
            {
                // Jeszcze nieułożone: pełny zwrot.
                float refund = link.IsBuilt || link.IsDismantling ? link.Definition.RefundOnRemove : 1f;
                resources.Add(link.Definition.CostResource, link.PaidCost * refund);
            }

            Destroy(link.gameObject);
            OnChanged();
        }

        /// <summary>Cyklon rozerwał połączenie – przeliczamy, kto stracił zasilanie/wodę.</summary>
        internal void OnLinkDamaged(NetworkLink link) => OnChanged();

        /// <summary>Załoga skończyła układać połączenie – od teraz działa.</summary>
        internal void OnLinkBuilt(NetworkLink link)
        {
            UI.MessageLog.Post($"Gotowe: {link.Definition.DisplayName} {GetName(link.A)} – {GetName(link.B)}.", 4f);
            OnChanged();
        }

        private void OnChanged()
        {
            RefreshCrossings();
            if (modules != null) modules.Recalculate();
            Changed?.Invoke();
        }

        private readonly HashSet<Vector2Int> railCells = new HashSet<Vector2Int>();

        /// <summary>Kable i rury, które przecinają tory: rura na mostek nad torami, kabel pod podkłady.</summary>
        private void RefreshCrossings()
        {
            railCells.Clear();
            foreach (NetworkLink link in links)
            {
                if (link != null && link.Definition.Transport == TransportType.Rail) railCells.UnionWith(link.Cells);
            }

            foreach (NetworkLink link in links)
            {
                if (link != null) link.ApplyCrossings(railCells, grid);
            }
        }
    }
}
