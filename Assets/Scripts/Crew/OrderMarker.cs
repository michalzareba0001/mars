using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Znacznik celu rozkazu (jak w strategiach): na ziemi w miejscu celu miga pierścień, który kurczy się
    /// i znika w ok. 0,7 s. Zielony – idź / pracuj, żółty – naprawa / czyszczenie, niebieski – przydział do budynku.
    /// Działa też na pauzie (czas niezależny od gry), bo rozkazy często wydaje się na pauzie.
    /// </summary>
    public class OrderMarker : MonoBehaviour
    {
        public static readonly Color MoveColor = new Color(0.4f, 1f, 0.5f);
        public static readonly Color RepairColor = new Color(1f, 0.85f, 0.25f);
        public static readonly Color AssignColor = new Color(0.45f, 0.75f, 1f);

        private const float Duration = 0.7f;
        private const int Segments = 40;
        private static Mesh ring;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private Color color;
        private float radius;
        private float age;

        /// <summary>Pokazuje znacznik w punkcie (na ziemi). radius – promień w metrach (np. pół budynku).</summary>
        public static void Spawn(Vector3 position, float radius, Color color, Material material)
        {
            if (material == null) return;
            var go = new GameObject("OrderMarker", typeof(MeshFilter), typeof(MeshRenderer), typeof(OrderMarker));
            go.transform.position = position + Vector3.up * 0.08f;
            go.GetComponent<MeshFilter>().sharedMesh = GetRing();
            var marker = go.GetComponent<OrderMarker>();
            marker.meshRenderer = go.GetComponent<MeshRenderer>();
            marker.meshRenderer.sharedMaterial = material;
            marker.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marker.meshRenderer.receiveShadows = false;
            marker.block = new MaterialPropertyBlock();
            marker.color = color;
            marker.radius = Mathf.Max(0.5f, radius);
            marker.Apply();
        }

        private void Update()
        {
            age += Time.unscaledDeltaTime;
            if (age >= Duration)
            {
                Destroy(gameObject);
                return;
            }

            Apply();
        }

        private void Apply()
        {
            float t = age / Duration;
            // Kurczy się od 1,5× do 1× i blednie; dwa szybkie „mrugnięcia” jasności.
            float scale = radius * Mathf.Lerp(1.5f, 1f, Mathf.Sqrt(t));
            transform.localScale = new Vector3(scale, 1f, scale);
            float blink = 0.75f + 0.25f * Mathf.Cos(t * Mathf.PI * 4f);
            Color c = color;
            c.a = (1f - t) * 0.9f * blink;
            block.SetColor("_BaseColor", c);
            meshRenderer.SetPropertyBlock(block);
        }

        /// <summary>Płaski pierścień o promieniu 1 (szerokość ok. 0,18).</summary>
        private static Mesh GetRing()
        {
            if (ring != null) return ring;
            const float inner = 0.82f;
            var vertices = new Vector3[Segments * 2];
            var triangles = new int[Segments * 6];
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                vertices[i * 2] = dir * inner;
                vertices[i * 2 + 1] = dir;
                int next = (i + 1) % Segments;
                int t = i * 6;
                // Ścianki widoczne z góry (kamera patrzy w dół).
                triangles[t] = i * 2; triangles[t + 1] = next * 2 + 1; triangles[t + 2] = i * 2 + 1;
                triangles[t + 3] = i * 2; triangles[t + 4] = next * 2; triangles[t + 5] = next * 2 + 1;
            }

            ring = new Mesh { name = "OrderMarkerRing", vertices = vertices, triangles = triangles };
            ring.RecalculateNormals();
            ring.RecalculateBounds();
            return ring;
        }
    }
}
