using System.Collections.Generic;
using MarsColony.World;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Kolorowa mapa wydajności terenu, widoczna przy stawianiu budynku, który zależy od miejsca
    /// (panele, ekstraktor, kopalnia): czerwony = słabo / nie da się, żółty = średnio, zielony = świetnie.
    /// Rysowana jako kopia siatki terenu tuż nad nim, z teksturą „jeden piksel = jedno pole”.
    /// </summary>
    public class TerrainOverlay : MonoBehaviour
    {
        [SerializeField] private GroundGrid ground;
        [SerializeField] private BuildGrid grid;
        [Tooltip("Półprzezroczysty materiał (ten sam co podgląd budynku)")]
        [SerializeField] private Material overlayMaterial;
        [SerializeField, Range(0f, 1f)] private float opacity = 0.55f;

        private static readonly Color Bad = new Color(0.9f, 0.15f, 0.1f);
        private static readonly Color Medium = new Color(1f, 0.85f, 0.2f);
        private static readonly Color Good = new Color(0.2f, 0.95f, 0.35f);

        private readonly Dictionary<TerrainPreference, Texture2D> cache = new Dictionary<TerrainPreference, Texture2D>();
        private MeshRenderer overlayRenderer;
        private MeshFilter overlayFilter;
        private MaterialPropertyBlock block;

        private void Awake()
        {
            var go = new GameObject("TerrainOverlay");
            go.transform.SetParent(ground.transform, false);
            go.transform.localPosition = Vector3.up * 0.04f;
            overlayFilter = go.AddComponent<MeshFilter>();
            overlayRenderer = go.AddComponent<MeshRenderer>();
            overlayRenderer.sharedMaterial = overlayMaterial;
            overlayRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            overlayRenderer.receiveShadows = false;
            overlayRenderer.enabled = false;
            block = new MaterialPropertyBlock();
        }

        private void OnDestroy()
        {
            foreach (Texture2D texture in cache.Values) Destroy(texture);
        }

        public void Show(TerrainPreference preference)
        {
            if (preference == TerrainPreference.None)
            {
                Hide();
                return;
            }

            if (!cache.TryGetValue(preference, out Texture2D texture))
            {
                texture = CreateTexture(preference);
                cache[preference] = texture;
            }

            // Siatkę terenu bierzemy dopiero teraz – teren buduje ją przy starcie gry.
            overlayFilter.sharedMesh = ground.GetComponent<MeshFilter>().sharedMesh;

            // UV siatki terenu obejmują całą mapę (0..1), a tekstura ma jeden piksel na pole – pasują bez skalowania.
            block.SetTexture("_BaseMap", texture);
            block.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
            block.SetColor("_BaseColor", new Color(1f, 1f, 1f, opacity));
            overlayRenderer.SetPropertyBlock(block);
            overlayRenderer.enabled = true;
        }

        public void Hide()
        {
            if (overlayRenderer != null) overlayRenderer.enabled = false;
        }

        private Texture2D CreateTexture(TerrainPreference preference)
        {
            var texture = new Texture2D(grid.Width, grid.Depth, TextureFormat.RGBA32, false)
            {
                name = "TerrainOverlay_" + preference,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            var pixels = new Color32[grid.Width * grid.Depth];
            for (int z = 0; z < grid.Depth; z++)
            {
                for (int x = 0; x < grid.Width; x++)
                {
                    float efficiency = TerrainEfficiency.Evaluate(preference, grid.SampleCell(new Vector2Int(x, z)));
                    pixels[z * grid.Width + x] = EfficiencyColor(efficiency);
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return texture;
        }

        /// <summary>Kolor wydajności: ≤50% czerwony, 100% żółty, ≥150% zielony.</summary>
        public static Color EfficiencyColor(float efficiency)
        {
            if (efficiency <= 0.05f) return new Color(Bad.r, Bad.g, Bad.b, 0.25f); // nie da się – słabo widoczne
            if (efficiency < 1f) return Color.Lerp(Bad, Medium, Mathf.InverseLerp(0.5f, 1f, efficiency));
            return Color.Lerp(Medium, Good, Mathf.InverseLerp(1f, 1.5f, efficiency));
        }
    }
}
