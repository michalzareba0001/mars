using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Sieci kolonii: kable (energia), rury (woda) i tory (ruda).
    ///
    /// Baza = rakieta + wszystkie segmenty dokowane (w środku wszystko jest połączone).
    /// Budynek na zewnątrz jest „podłączony” danym rodzajem sieci, jeśli łańcuch połączeń tego rodzaju
    /// prowadzi od niego do bazy – bezpośrednio albo przez inne budynki (np. panel → bateria → baza).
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
        public bool IsConnectedToBase(GameObject building, TransportType type)
        {
            if (IsBaseNode(building)) return true;
            queue.Clear();
            visited.Clear();
            queue.Enqueue(building);
            visited.Add(building);
            while (queue.Count > 0)
            {
                GameObject current = queue.Dequeue();
                foreach (NetworkLink link in links)
                {
                    if (link.Definition.Transport != type) continue;
                    GameObject other = link.Other(current);
                    if (other == null || visited.Contains(other)) continue;
                    if (IsBaseNode(other)) return true;
                    visited.Add(other);
                    queue.Enqueue(other);
                }
            }

            return false;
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
            if (IsBaseNode(building)) return true;
            var placed = building.GetComponent<PlacedBuilding>();
            return placed != null && placed.Definition != null && placed.Definition.UsesTransport(definition.Transport);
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

        /// <summary>Punkty linii: od środka budynku A, przez pola trasy, do środka budynku B (nad terenem).</summary>
        public Vector3[] BuildPolyline(GameObject a, GameObject b, IReadOnlyList<Vector2Int> path, float lift)
        {
            var result = new List<Vector3>(path.Count + 2);
            result.Add(EdgePoint(GetArea(a), path[0], lift));
            // Punkt w każdym polu – linia idzie za rzeźbą terenu (nie chowa się w zboczach).
            foreach (Vector2Int cell in path) result.Add(grid.CellCenterWorld(cell) + Vector3.up * lift);
            result.Add(EdgePoint(GetArea(b), path[path.Count - 1], lift));
            return result.ToArray();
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
            link.Init(definition, a, b, path, BuildPolyline(a, b, path, definition.Lift), cost);
            links.Add(link);
            OnChanged();
            return link;
        }

        /// <summary>Rozbiera połączenie i zwraca część kosztu.</summary>
        public void RemoveLink(NetworkLink link)
        {
            if (link == null || !links.Remove(link)) return;
            if (link.Definition.CostResource != null)
            {
                resources.Add(link.Definition.CostResource, link.PaidCost * link.Definition.RefundOnRemove);
            }

            Destroy(link.gameObject);
            OnChanged();
        }

        private void OnChanged()
        {
            if (modules != null) modules.Recalculate();
            Changed?.Invoke();
        }
    }
}
