using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Unoszący się nad modułem ośmiościan (romb), widoczny, gdy modułowi czegoś brakuje.
    /// Kolor = kolor brakującego zasobu (np. żółty = prąd, niebieski = woda).
    /// </summary>
    public class ShortageIndicator : MonoBehaviour
    {
        private const float Size = 0.7f;
        private const float BobHeight = 0.25f;
        private const float BobSpeed = 2.5f;
        private const float SpinSpeed = 90f;

        private static Mesh octahedron;

        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private float baseHeight;

        /// <summary>Wysokość znacznika nad modułem (nad najwyższym punktem modelu) – tam stoi też ikonka obsady.</summary>
        public float BaseHeight => baseHeight;

        public static ShortageIndicator Create(Transform module, Material material)
        {
            var go = new GameObject("ShortageIndicator", typeof(MeshFilter), typeof(MeshRenderer), typeof(ShortageIndicator));
            go.transform.SetParent(module, false);

            // Nad najwyższym punktem modelu modułu
            float top = 2f;
            Renderer[] renderers = module.GetComponentsInChildren<Renderer>();
            if (renderers.Length > 0)
            {
                Bounds bounds = renderers[0].bounds;
                foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);
                top = bounds.max.y - module.position.y;
            }

            var indicator = go.GetComponent<ShortageIndicator>();
            indicator.baseHeight = top + 0.9f;
            go.transform.localPosition = new Vector3(0f, indicator.baseHeight, 0f);
            go.transform.localScale = Vector3.one * Size;
            go.GetComponent<MeshFilter>().sharedMesh = GetOctahedron();
            indicator.meshRenderer = go.GetComponent<MeshRenderer>();
            indicator.meshRenderer.sharedMaterial = material;
            indicator.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            indicator.meshRenderer.enabled = false;
            return indicator;
        }

        public void Show(bool visible, Color color)
        {
            meshRenderer.enabled = visible;
            if (!visible) return;
            block ??= new MaterialPropertyBlock();
            color.a = 1f;
            block.SetColor("_BaseColor", color);
            meshRenderer.SetPropertyBlock(block);
        }

        private void Update()
        {
            if (!meshRenderer.enabled) return;
            // Czas niezależny od pauzy – znacznik „żyje” także na pauzie.
            float t = Time.unscaledTime;
            transform.localPosition = new Vector3(0f, baseHeight + Mathf.Sin(t * BobSpeed) * BobHeight, 0f);
            transform.localRotation = Quaternion.Euler(0f, t * SpinSpeed, 0f);
        }

        /// <summary>Ośmiościan z płaskimi ściankami (pasuje do stylu modułów).</summary>
        private static Mesh GetOctahedron()
        {
            if (octahedron != null) return octahedron;

            Vector3 top = Vector3.up, bottom = Vector3.down * 1.3f;
            Vector3[] ring = { new Vector3(0.6f, 0f, 0f), new Vector3(0f, 0f, 0.6f), new Vector3(-0.6f, 0f, 0f), new Vector3(0f, 0f, -0.6f) };
            var vertices = new Vector3[24];
            var triangles = new int[24];
            int v = 0;
            for (int i = 0; i < 4; i++)
            {
                Vector3 a = ring[i], b = ring[(i + 1) % 4];
                // Kolejność wierzchołków tak, żeby ścianki były widoczne z zewnątrz
                vertices[v] = a; vertices[v + 1] = top; vertices[v + 2] = b; v += 3;
                vertices[v] = a; vertices[v + 1] = b; vertices[v + 2] = bottom; v += 3;
            }

            for (int i = 0; i < triangles.Length; i++) triangles[i] = i;
            octahedron = new Mesh { name = "ShortageOctahedron", vertices = vertices, triangles = triangles };
            octahedron.RecalculateNormals();
            octahedron.RecalculateBounds();
            return octahedron;
        }
    }
}
