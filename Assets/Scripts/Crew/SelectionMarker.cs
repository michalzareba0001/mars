using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>Płaski sześciokąt pod stopami zaznaczonego astronauty.</summary>
    public class SelectionMarker : MonoBehaviour
    {
        private const float Radius = 0.6f;
        private static readonly Color MarkerColor = new Color(0.4f, 1f, 0.6f, 0.6f);
        private static Mesh hexagon;

        private MeshRenderer meshRenderer;
        private bool shown;
        private bool hidden;

        /// <summary>Ukryty, gdy astronauta jest w środku kwatery.</summary>
        public bool Hidden
        {
            get => hidden;
            set
            {
                hidden = value;
                meshRenderer.enabled = shown && !hidden;
            }
        }

        public static SelectionMarker Create(Transform astronaut, Material material)
        {
            var go = new GameObject("SelectionMarker", typeof(MeshFilter), typeof(MeshRenderer), typeof(SelectionMarker));
            go.transform.SetParent(astronaut, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            go.GetComponent<MeshFilter>().sharedMesh = GetHexagon();

            var marker = go.GetComponent<SelectionMarker>();
            marker.meshRenderer = go.GetComponent<MeshRenderer>();
            marker.meshRenderer.sharedMaterial = material;
            marker.meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", MarkerColor);
            marker.meshRenderer.SetPropertyBlock(block);
            marker.meshRenderer.enabled = false;
            return marker;
        }

        public void Show(bool show)
        {
            shown = show;
            meshRenderer.enabled = shown && !hidden;
        }

        private static Mesh GetHexagon()
        {
            if (hexagon != null) return hexagon;
            var vertices = new Vector3[7];
            var triangles = new int[18];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < 6; i++)
            {
                float a = (30f + 60f * i) * Mathf.Deg2Rad;
                vertices[i + 1] = new Vector3(Mathf.Cos(a) * Radius, 0f, Mathf.Sin(a) * Radius);
            }

            for (int i = 0; i < 6; i++)
            {
                // Kolejność tak, żeby trójkąty były widoczne z góry
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % 6 + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            hexagon = new Mesh { name = "SelectionHexagon", vertices = vertices, triangles = triangles };
            hexagon.RecalculateNormals();
            hexagon.RecalculateBounds();
            return hexagon;
        }
    }
}
