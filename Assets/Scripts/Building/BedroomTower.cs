using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Marsjański wieżowiec: sypialnia rośnie z każdym swoim poziomem – każdy poziom to kolejne piętro
    /// (na piętrze mieszkają 3 osoby, najwyżej 10 pięter). Parter z korytarzem to „Model”, piętra to kopie
    /// siatki piętra ułożone jedna na drugiej, a dach („Roof”) i wyposażenie poziomów („Level2”, „Level3”)
    /// przesuwają się na szczyt. Siatki robi menu Mars Colony → Modele.
    /// </summary>
    public class BedroomTower : MonoBehaviour
    {
        [Tooltip("Siatka jednego piętra")]
        [SerializeField] private Mesh floorMesh;
        [SerializeField] private Material[] floorMaterials;
        [Tooltip("Wysokość parteru (gdzie zaczyna się pierwsze piętro), m")]
        [SerializeField] private float groundHeight = 2.02f;
        [Tooltip("Wysokość jednego piętra, m")]
        [SerializeField] private float floorHeight = 1.3f;

        private readonly List<GameObject> floors = new List<GameObject>();
        private readonly Dictionary<Transform, float> baseHeights = new Dictionary<Transform, float>();
        private int current = 1;

        public int Floors => current;
        /// <summary>Wysokość budynku (do szczytu dachu bez anten).</summary>
        public float TopHeight => groundHeight + (current - 1) * floorHeight;

        /// <summary>Ustawia liczbę pięter (1 = sam parter z dachem).</summary>
        public void SetFloors(int count)
        {
            count = Mathf.Max(1, count);
            foreach (GameObject floor in floors)
            {
                if (floor == null) continue;
                if (Application.isPlaying) Destroy(floor);
                else DestroyImmediate(floor);
            }

            floors.Clear();
            current = count;

            for (int i = 1; i < count && floorMesh != null; i++)
            {
                var floor = new GameObject($"Floor{i + 1}", typeof(MeshFilter), typeof(MeshRenderer));
                floor.transform.SetParent(transform, false);
                floor.transform.localPosition = new Vector3(0f, groundHeight + (i - 1) * floorHeight, 0f);
                floor.GetComponent<MeshFilter>().sharedMesh = floorMesh;
                floor.GetComponent<MeshRenderer>().sharedMaterials = floorMaterials;
                floors.Add(floor);
            }

            // Dach i wyposażenie poziomów na szczyt.
            float lift = (count - 1) * floorHeight;
            foreach (Transform child in transform)
            {
                if (child.name != "Roof" && !child.name.StartsWith("Level")) continue;
                if (!baseHeights.TryGetValue(child, out float baseY))
                {
                    baseY = child.localPosition.y;
                    baseHeights[child] = baseY;
                }

                Vector3 p = child.localPosition;
                child.localPosition = new Vector3(p.x, baseY + lift, p.z);
            }
        }
    }
}
