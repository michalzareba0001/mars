using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Jedno połączenie (kabel, rura albo tory) między dwoma budynkami.
    /// Wygląd: linia po terenie wzdłuż trasy; tory = dwie szyny z podkładami i wagonik,
    /// który jeździ tam i z powrotem, gdy kopalnia na końcu toru pracuje.
    /// </summary>
    public class NetworkLink : MonoBehaviour
    {
        private const float RailGauge = 0.28f;
        private const float CartSpeed = 1.6f;
        private const float CartPause = 0.6f;

        public LinkDefinition Definition { get; private set; }
        public GameObject A { get; private set; }
        public GameObject B { get; private set; }
        public IReadOnlyList<Vector2Int> Cells => cells;
        /// <summary>Ile zapłaciliśmy (do zwrotu części przy rozebraniu).</summary>
        public float PaidCost { get; private set; }

        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private Vector3[] points;
        private float[] distances;
        private Transform cart;
        private float cartDistance;
        private int cartDirection = 1;
        private float cartWait;

        public void Init(LinkDefinition definition, GameObject a, GameObject b, IReadOnlyList<Vector2Int> route,
            Vector3[] polyline, float paidCost)
        {
            Definition = definition;
            A = a;
            B = b;
            PaidCost = paidCost;
            cells.Clear();
            cells.AddRange(route);
            points = polyline;
            name = $"{definition.DisplayName}: {a.name} – {b.name}";

            if (definition.Transport == TransportType.Rail) BuildRails();
            else AddLine("Line", points, definition.Width);
        }

        public bool Connects(GameObject x, GameObject y) => (A == x && B == y) || (A == y && B == x);

        public GameObject Other(GameObject end) => end == A ? B : end == B ? A : null;

        // ---------- Wygląd ----------

        private LineRenderer AddLine(string lineName, Vector3[] linePoints, float width)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(transform, false);
            var line = go.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = linePoints.Length;
            line.SetPositions(linePoints);
            line.widthMultiplier = width;
            line.numCornerVertices = 2;
            line.alignment = LineAlignment.TransformZ;
            // Linia leży płasko na ziemi (patrzy w górę), a nie obraca się do kamery.
            go.transform.rotation = Quaternion.Euler(90f, 0f, 0f);
            line.sharedMaterial = Definition.Material;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        private void BuildRails()
        {
            // Dwie szyny: punkty przesunięte w bok od osi toru.
            var left = new Vector3[points.Length];
            var right = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                Vector3 side = SideAt(i) * RailGauge;
                left[i] = points[i] + side;
                right[i] = points[i] - side;
            }

            AddLine("Rail L", left, Definition.Width);
            AddLine("Rail R", right, Definition.Width);

            // Podkłady co ok. 0,6 m.
            ComputeDistances();
            float total = distances[distances.Length - 1];
            for (float d = 0.3f; d < total; d += 0.6f)
            {
                Vector3 p = PointAt(d, out Vector3 forward);
                GameObject sleeper = GameObject.CreatePrimitive(PrimitiveType.Cube);
                sleeper.name = "Sleeper";
                Destroy(sleeper.GetComponent<Collider>());
                sleeper.transform.SetParent(transform, false);
                sleeper.transform.SetPositionAndRotation(p - Vector3.up * 0.03f, Quaternion.LookRotation(forward));
                sleeper.transform.localScale = new Vector3(RailGauge * 2.6f, 0.05f, 0.14f);
                sleeper.GetComponent<Renderer>().sharedMaterial = Definition.Material;
            }

            cart = CreateCart().transform;
            cart.gameObject.SetActive(false);
        }

        private GameObject CreateCart()
        {
            var root = new GameObject("Wagonik");
            root.transform.SetParent(transform, false);
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.32f, 0f);
            body.transform.localScale = new Vector3(0.62f, 0.38f, 0.85f);
            body.GetComponent<Renderer>().sharedMaterial = Definition.Material;

            // Ruda w wagoniku (ciemniejsza bryła na wierzchu).
            GameObject load = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(load.GetComponent<Collider>());
            load.transform.SetParent(root.transform, false);
            load.transform.localPosition = new Vector3(0f, 0.53f, 0f);
            load.transform.localScale = new Vector3(0.5f, 0.12f, 0.7f);
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new Color(0.35f, 0.3f, 0.32f));
            Renderer loadRenderer = load.GetComponent<Renderer>();
            loadRenderer.sharedMaterial = Definition.Material;
            loadRenderer.SetPropertyBlock(block);
            return root;
        }

        private Vector3 SideAt(int i)
        {
            Vector3 prev = points[Mathf.Max(0, i - 1)];
            Vector3 next = points[Mathf.Min(points.Length - 1, i + 1)];
            Vector3 forward = next - prev;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            return Vector3.Cross(Vector3.up, forward.normalized);
        }

        private void ComputeDistances()
        {
            distances = new float[points.Length];
            for (int i = 1; i < points.Length; i++) distances[i] = distances[i - 1] + Vector3.Distance(points[i - 1], points[i]);
        }

        /// <summary>Punkt na trasie w odległości d od początku i kierunek w tym miejscu.</summary>
        private Vector3 PointAt(float d, out Vector3 forward)
        {
            for (int i = 1; i < points.Length; i++)
            {
                if (d > distances[i] && i < points.Length - 1) continue;
                float segment = distances[i] - distances[i - 1];
                float t = segment > 0f ? Mathf.Clamp01((d - distances[i - 1]) / segment) : 0f;
                forward = points[i] - points[i - 1];
                forward.y = 0f;
                if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
                return Vector3.Lerp(points[i - 1], points[i], t);
            }

            forward = Vector3.forward;
            return points[0];
        }

        // ---------- Wagonik ----------

        private void Update()
        {
            if (cart == null) return;

            bool running = IsMineWorking(A) || IsMineWorking(B);
            cart.gameObject.SetActive(running);
            if (!running) return;

            if (cartWait > 0f)
            {
                cartWait -= Time.deltaTime;
                return;
            }

            float total = distances[distances.Length - 1];
            cartDistance += cartDirection * CartSpeed * Time.deltaTime;
            if (cartDistance >= total || cartDistance <= 0f)
            {
                cartDistance = Mathf.Clamp(cartDistance, 0f, total);
                cartDirection = -cartDirection;
                cartWait = CartPause; // załadunek / rozładunek
            }

            Vector3 p = PointAt(cartDistance, out Vector3 forward);
            cart.SetPositionAndRotation(p, Quaternion.LookRotation(forward));
        }

        /// <summary>Czy na tym końcu toru stoi pracująca kopalnia (moduł, który wysyła coś torami).</summary>
        private bool IsMineWorking(GameObject end)
        {
            if (end == null) return false;
            var module = end.GetComponent<ModuleRuntime>();
            if (module == null || !module.IsOperational || module.IsBaseSegment) return false;
            foreach (ResourceAmount output in module.Definition.Production)
            {
                if (output.Resource != null && output.Resource.Transport == TransportType.Rail) return true;
            }

            return false;
        }
    }
}
