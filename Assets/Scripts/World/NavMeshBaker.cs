using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.World
{
    /// <summary>
    /// Buduje NavMesh (mapę, po której chodzą astronauci) z siatki terenu przy starcie gry.
    /// Używa wbudowanego modułu AI Unity (bez pakietu AI Navigation) i działa na głównym wątku,
    /// więc nadaje się także do wersji WWW. Budynki wycinają się z NavMesh same (NavMeshObstacle).
    ///
    /// DefaultExecutionOrder(-60): NavMesh musi być gotowy, zanim pojawią się astronauci.
    /// </summary>
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(MeshFilter))]
    public class NavMeshBaker : MonoBehaviour
    {
        [Tooltip("Promień astronauty (jak blisko ścian może chodzić)")]
        [SerializeField, Min(0.05f)] private float agentRadius = 0.35f;
        [SerializeField, Min(0.5f)] private float agentHeight = 1.8f;
        [Tooltip("Najbardziej stromy stok, na który da się wejść (stopnie). Zbocza doliny mają miejscami 37–45°, " +
                 "więc przy 35° dno doliny było odcięte i ludzie obchodzili ją naokoło (budowa ekstraktorów stała)")]
        [SerializeField, Range(5f, 60f)] private float maxSlope = 45f;
        [Tooltip("Najwyższy próg, na który da się wejść (m)")]
        [SerializeField, Min(0f)] private float stepHeight = 0.4f;
        [Tooltip("Dokładność NavMesh (m). Mniejsza = dokładniej, ale wolniej się buduje")]
        [SerializeField, Range(0.05f, 0.5f)] private float voxelSize = 0.15f;

        private NavMeshDataInstance navMeshInstance;

        private void Start()
        {
            Mesh mesh = GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null)
            {
                Debug.LogError("NavMeshBaker: brak siatki terenu.");
                return;
            }

            var sources = new List<NavMeshBuildSource>
            {
                new NavMeshBuildSource
                {
                    shape = NavMeshBuildSourceShape.Mesh,
                    sourceObject = mesh,
                    transform = transform.localToWorldMatrix,
                    area = 0
                }
            };

            NavMeshBuildSettings settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = agentRadius;
            settings.agentHeight = agentHeight;
            settings.agentSlope = maxSlope;
            settings.agentClimb = stepHeight;
            settings.overrideVoxelSize = true;
            Bounds bounds = GetComponent<MeshRenderer>().bounds;
            // Duża mapa (384 m): grubsze voksele, żeby budowa NavMesh przy starcie trwała podobnie jak na mapie 192 m
            // (liczy się na głównym wątku – ważne w przeglądarce). 0,2 m to nadal mniej niż połowa promienia astronauty.
            settings.voxelSize = bounds.size.x > 300f ? Mathf.Max(voxelSize, 0.2f) : voxelSize;

            bounds.Expand(new Vector3(0f, 4f, 0f));

            NavMeshData data = NavMeshBuilder.BuildNavMeshData(settings, sources, bounds, Vector3.zero, Quaternion.identity);
            navMeshInstance = NavMesh.AddNavMeshData(data);
        }

        private void OnDestroy()
        {
            navMeshInstance.Remove();
        }
    }
}
