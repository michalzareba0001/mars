using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Ikonka „brak obsady” nad budynkiem: pomarańczowe kółko z białą sylwetką astronauty, przekreśloną na czerwono.
    /// Zawsze zwrócona do kamery i lekko pulsuje. Widać ją, gdy budynek wymaga pracowników, a nikt w nim nie pracuje.
    /// Tekstura rysowana w kodzie (bez plików), materiał – ten sam półprzezroczysty co znacznik braku.
    /// </summary>
    public class StaffIndicator : MonoBehaviour
    {
        private const float Size = 1.5f;
        private const int TextureSize = 96;

        private static Texture2D icon;
        private static Mesh quad;

        private MeshRenderer meshRenderer;
        private Transform cameraTransform;

        public static StaffIndicator Create(Transform module, Material material, float height)
        {
            var go = new GameObject("StaffIndicator", typeof(MeshFilter), typeof(MeshRenderer), typeof(StaffIndicator));
            go.transform.SetParent(module, false);
            go.transform.localPosition = new Vector3(0f, height, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = GetQuad();

            var indicator = go.GetComponent<StaffIndicator>();
            indicator.meshRenderer = go.GetComponent<MeshRenderer>();
            indicator.meshRenderer.sharedMaterial = material;
            indicator.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            indicator.meshRenderer.receiveShadows = false;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", GetIcon());
            block.SetColor("_BaseColor", Color.white);
            indicator.meshRenderer.SetPropertyBlock(block);
            indicator.meshRenderer.enabled = false;
            return indicator;
        }

        public void Show(bool visible)
        {
            if (meshRenderer.enabled != visible) meshRenderer.enabled = visible;
        }

        private void LateUpdate()
        {
            if (!meshRenderer.enabled) return;
            if (cameraTransform == null)
            {
                Camera main = Camera.main;
                if (main == null) return;
                cameraTransform = main.transform;
            }

            // Billboard: płaszczyzna równoległa do ekranu (jak ikonka w UI).
            transform.rotation = cameraTransform.rotation;
            // Pulsowanie (czas niezależny od pauzy – ikonka „żyje” także na pauzie).
            float pulse = 1f + Mathf.Sin(Time.unscaledTime * 4f) * 0.08f;
            Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
            transform.localScale = new Vector3(Size * pulse / Mathf.Max(0.01f, parentScale.x),
                Size * pulse / Mathf.Max(0.01f, parentScale.y), 1f / Mathf.Max(0.01f, parentScale.z));
        }

        private static Mesh GetQuad()
        {
            if (quad != null) return quad;
            quad = new Mesh
            {
                name = "StaffIndicatorQuad",
                vertices = new[]
                {
                    new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                    new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
                },
                uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) },
                // Przód patrzy w -Z, czyli w stronę kamery, gdy obrót = obrót kamery.
                triangles = new[] { 0, 2, 1, 1, 2, 3 }
            };
            quad.RecalculateNormals();
            quad.RecalculateBounds();
            return quad;
        }

        /// <summary>Rysuje ikonkę: kółko, ramka, sylwetka (głowa + tułów) i czerwony ukośnik. Krawędzie wygładzone.</summary>
        private static Texture2D GetIcon()
        {
            if (icon != null) return icon;
            const int n = TextureSize;
            var pixels = new Color32[n * n];
            var orange = new Color(1f, 0.6f, 0.1f);
            var rim = new Color(0.15f, 0.1f, 0.08f);
            var red = new Color(0.9f, 0.1f, 0.1f);
            float px = 2f / n; // szerokość piksela we współrzędnych -1..1 (do wygładzania)

            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2((x + 0.5f) / n * 2f - 1f, (y + 0.5f) / n * 2f - 1f);
                float r = p.magnitude;

                // Tło: ciemna ramka i pomarańczowe wnętrze.
                Color c = rim;
                float a = Coverage(0.98f - r, px);
                c = Color.Lerp(c, orange, Coverage(0.86f - r, px));

                // Sylwetka: głowa (koło) i tułów (górna połowa elipsy).
                float head = 0.2f - (p - new Vector2(0f, 0.3f)).magnitude;
                Vector2 b = (p - new Vector2(0f, -0.48f)) / new Vector2(0.45f, 0.55f);
                float body = Mathf.Min((1f - b.magnitude) * 0.45f, p.y + 0.48f);
                float person = Mathf.Max(head, Mathf.Min(body, 0.86f - r));
                c = Color.Lerp(c, Color.white, Coverage(person, px));

                // Czerwony ukośnik (od lewej góry do prawej dołu), tylko w kole.
                float slash = 0.1f - Mathf.Abs(p.x + p.y) / Mathf.Sqrt(2f);
                c = Color.Lerp(c, red, Coverage(Mathf.Min(slash, 0.86f - r), px));

                c.a = a;
                pixels[y * n + x] = c;
            }

            icon = new Texture2D(n, n, TextureFormat.RGBA32, false)
            {
                name = "StaffIndicatorIcon",
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Bilinear
            };
            icon.SetPixels32(pixels);
            icon.Apply(false, true);
            return icon;
        }

        /// <summary>Odległość ze znakiem (dodatnia = w środku) → pokrycie 0..1 z wygładzeniem na szerokość piksela.</summary>
        private static float Coverage(float distance, float pixel) => Mathf.Clamp01(distance / pixel + 0.5f);
    }
}
