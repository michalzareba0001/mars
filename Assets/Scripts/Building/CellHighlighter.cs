using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Półprzezroczysta „nakładka” na pola terenu (np. pole pod kursorem albo obrys budynku).
    /// Siatka nakładki dopasowuje się do wysokości terenu, więc leży też na zboczach.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class CellHighlighter : MonoBehaviour
    {
        private const float HeightOffset = 0.04f; // lekko nad terenem, żeby nie migotało

        private Mesh mesh;
        private MeshRenderer meshRenderer;
        private MaterialPropertyBlock block;
        private RectInt shownArea;
        private bool hasMesh;

        /// <summary>Tworzy obiekt nakładki z podanym materiałem.</summary>
        public static CellHighlighter Create(string name, Transform parent, Material material)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer), typeof(CellHighlighter));
            go.transform.SetParent(parent, false);
            var highlighter = go.GetComponent<CellHighlighter>();
            highlighter.meshRenderer = go.GetComponent<MeshRenderer>();
            highlighter.meshRenderer.sharedMaterial = material;
            highlighter.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            highlighter.meshRenderer.receiveShadows = false;
            highlighter.meshRenderer.enabled = false;
            return highlighter;
        }

        public void Show(BuildGrid grid, RectInt area, Color color)
        {
            area = grid.ClampToMap(area);
            if (area.width == 0 || area.height == 0)
            {
                Hide();
                return;
            }

            if (!hasMesh || !area.Equals(shownArea))
            {
                BuildMesh(grid, area);
            }

            block ??= new MaterialPropertyBlock();
            block.SetColor("_BaseColor", color);
            meshRenderer.SetPropertyBlock(block);
            meshRenderer.enabled = true;
        }

        public void Hide()
        {
            if (meshRenderer != null) meshRenderer.enabled = false;
        }

        private void BuildMesh(BuildGrid grid, RectInt area)
        {
            if (mesh == null)
            {
                mesh = new Mesh { name = "CellHighlight" };
                GetComponent<MeshFilter>().sharedMesh = mesh;
            }

            int vx = area.width + 1, vz = area.height + 1;
            var vertices = new Vector3[vx * vz];
            for (int z = 0; z < vz; z++)
            {
                for (int x = 0; x < vx; x++)
                {
                    vertices[z * vx + x] = grid.CornerWorld(area.x + x, area.y + z) + Vector3.up * HeightOffset;
                }
            }

            var triangles = new int[area.width * area.height * 6];
            int t = 0;
            for (int z = 0; z < area.height; z++)
            {
                for (int x = 0; x < area.width; x++)
                {
                    int a = z * vx + x, b = a + 1, c = a + vx, d = c + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }

            mesh.Clear();
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            shownArea = area;
            hasMesh = true;
        }

        private void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }
    }
}
