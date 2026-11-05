using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Building
{
    /// <summary>
    /// Wycina obszar budynku z NavMesh, żeby astronauci go obchodzili (NavMeshObstacle z „carve”).
    /// Przeszkoda jest na osobnym obiekcie bez obrotu, więc pasuje do pól siatki także przy obróconym budynku.
    /// </summary>
    public static class NavObstacle
    {
        private const float Height = 3f;
        /// <summary>Przeszkoda odrobinę mniejsza niż pola, żeby między sąsiednimi budynkami nie robiły się szczeliny.</summary>
        private const float Shrink = 0.1f;

        public static NavMeshObstacle AddFor(GameObject building, BuildGrid grid, RectInt area)
        {
            var go = new GameObject("NavObstacle");
            go.transform.SetParent(building.transform, false);
            Vector3 center = grid.AreaCenter(area);
            go.transform.SetPositionAndRotation(center + Vector3.up * (Height * 0.5f - 0.5f), Quaternion.identity);

            var obstacle = go.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.size = new Vector3(area.width * grid.CellSize - Shrink, Height, area.height * grid.CellSize - Shrink);
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return obstacle;
        }
    }
}
