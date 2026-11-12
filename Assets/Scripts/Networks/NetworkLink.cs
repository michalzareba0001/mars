using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Networks
{
    /// <summary>
    /// Jedno połączenie (kabel, rura albo tory) między dwoma budynkami. Po zapłaceniu załoga układa je
    /// pole po polu (cienka linia = plan, pełna = już ułożone); działa dopiero po ułożeniu całości.
    /// Wygląd: linia po terenie wzdłuż trasy; tory = dwie szyny z podkładami i wagonik,
    /// który jeździ tam i z powrotem, gdy kopalnia na końcu toru pracuje.
    /// </summary>
    public class NetworkLink : MonoBehaviour
    {
        private const float RailGauge = 0.28f;
        private const float CartSpeed = 1.6f;
        private const float CartPause = 0.6f;

        private static readonly List<NetworkLink> PendingLinks = new List<NetworkLink>();

        private static readonly List<NetworkLink> DismantlingLinks = new List<NetworkLink>();

        /// <summary>Połączenia czekające na ułożenie przez załogę.</summary>
        public static IReadOnlyList<NetworkLink> Pending => PendingLinks;
        /// <summary>Połączenia, które załoga ma rozebrać.</summary>
        public static IReadOnlyList<NetworkLink> Dismantling => DismantlingLinks;

        public LinkDefinition Definition { get; private set; }
        public GameObject A { get; private set; }
        public GameObject B { get; private set; }
        public IReadOnlyList<Vector2Int> Cells => cells;
        /// <summary>Ile zapłaciliśmy (do zwrotu części przy rozebraniu).</summary>
        public float PaidCost { get; private set; }
        public bool IsBuilt => workDone >= workRequired;
        public float Progress01 => workRequired > 0f ? Mathf.Clamp01(workDone / workRequired) : 1f;
        /// <summary>Zlecono rozbiórkę – połączenie już nie działa, załoga zwija je od końca.</summary>
        public bool IsDismantling { get; private set; }
        /// <summary>Czy przesyła zasoby (ułożone i nie w trakcie rozbiórki).</summary>
        public bool IsWorking => IsBuilt && !IsDismantling;

        private readonly List<Vector2Int> cells = new List<Vector2Int>();
        private Vector3[] points;
        private float[] distances;
        private Transform cart;
        private float cartDistance;
        private int cartDirection = 1;
        private float cartWait;
        private float workDone;
        private float workRequired;
        private NetworkManager owner;
        private GameObject planLine;
        private readonly List<(LineRenderer line, Vector3[] points)> builtLines = new List<(LineRenderer, Vector3[])>();
        private readonly List<(GameObject sleeper, float distance)> sleepers = new List<(GameObject, float)>();

        public void Init(LinkDefinition definition, GameObject a, GameObject b, IReadOnlyList<Vector2Int> route,
            Vector3[] polyline, float paidCost, NetworkManager manager)
        {
            owner = manager;
            workRequired = route.Count * definition.BuildHoursPerCell;
            Definition = definition;
            A = a;
            B = b;
            PaidCost = paidCost;
            cells.Clear();
            cells.AddRange(route);
            points = polyline;
            name = $"{definition.DisplayName}: {a.name} – {b.name}";

            ComputeDistances();
            if (definition.Transport == TransportType.Rail)
            {
                BuildRails();
            }
            else
            {
                // Kabel / rura: prawdziwa bryła (rura z pierścieni) leżąca na gruncie; rura na podporach.
                CreateTube();
                if (definition.Transport == TransportType.Pipe) BuildSupports();
            }

            // Plan trasy: cienka linia, dopóki załoga nie ułoży całości.
            planLine = AddLine("Plan", points, Mathf.Max(0.025f, definition.Width * 0.3f)).gameObject;
            PendingLinks.Add(this);
            ShowProgress();
        }

        // ---------- Układanie przez załogę ----------

        /// <summary>Miejsce, do którego doszło układanie (tu stoi astronauta).</summary>
        public Vector3 HeadPoint => PointAt(Progress01 * TotalLength, out _);

        /// <summary>Punkt nieco dalej na trasie (astronauta patrzy w tę stronę).</summary>
        public Vector3 PointAhead(float meters) => PointAt(Mathf.Min(TotalLength, Progress01 * TotalLength + meters), out _);

        /// <summary>Punkt nieco wcześniej na trasie (przy rozbiórce astronauta patrzy w stronę, którą zwija).</summary>
        public Vector3 PointBehind(float meters) => PointAt(Mathf.Max(0f, Progress01 * TotalLength - meters), out _);

        private float TotalLength => distances[distances.Length - 1];

        /// <summary>Praca astronauty (godziny już z bonusami).</summary>
        public void AddWork(float hours)
        {
            if (IsBuilt) return;
            workDone += hours;
            ShowProgress();
            if (!IsBuilt) return;

            PendingLinks.Remove(this);
            if (planLine != null) Destroy(planLine);
            if (owner != null) owner.OnLinkBuilt(this);
        }

        // ---------- Zapis gry ----------

        /// <summary>Ile godzin pracy już włożono (przy rozbiórce maleje do zera).</summary>
        public float WorkDone => workDone;

        /// <summary>Wczytanie zapisu (po Init): ułożona część trasy i ewentualna rozbiórka w toku.</summary>
        internal void RestoreProgress(float work, bool dismantling)
        {
            workDone = Mathf.Clamp(work, 0f, workRequired);
            if (IsBuilt)
            {
                PendingLinks.Remove(this);
                if (planLine != null) Destroy(planLine);
                planLine = null;
            }

            if (dismantling) BeginDismantle();
            ShowProgress();
        }

        // ---------- Zniszczenia (cyklon) ----------

        /// <summary>
        /// Rozerwanie przez cyklon: część trasy trzeba ułożyć od nowa (połączenie nie działa, dopóki
        /// załoga albo roboty go nie naprawią – wraca na listę do ułożenia). Zwraca false, gdy nie było czego niszczyć.
        /// </summary>
        public bool Damage(float fraction)
        {
            if (!IsBuilt || IsDismantling) return false;
            workDone = workRequired * (1f - Mathf.Clamp01(fraction));
            if (!PendingLinks.Contains(this)) PendingLinks.Add(this);
            if (planLine == null) planLine = AddLine("Plan", points, Mathf.Max(0.025f, Definition.Width * 0.3f)).gameObject;
            ShowProgress();
            if (owner != null) owner.OnLinkDamaged(this);
            return true;
        }

        // ---------- Rozbiórka przez załogę ----------

        /// <summary>Wołane przez NetworkManager: od teraz połączenie nie działa i czeka na zwinięcie.</summary>
        internal void BeginDismantle()
        {
            if (IsDismantling) return;
            IsDismantling = true;
            PendingLinks.Remove(this);
            DismantlingLinks.Add(this);
            if (planLine != null) Destroy(planLine);
        }

        /// <summary>Praca przy rozbiórce (godziny z bonusami). Rozbiórka idzie szybciej niż układanie.</summary>
        public void AddDismantleWork(float hours)
        {
            if (!IsDismantling || workDone <= 0f) return;
            workDone = Mathf.Max(0f, workDone - hours / Definition.DismantleHoursFactor);
            ShowProgress();
            if (workDone > 0f) return;

            DismantlingLinks.Remove(this);
            if (owner != null) owner.OnLinkDismantled(this);
        }

        /// <summary>Pokazuje ułożoną część trasy.</summary>
        private void ShowProgress()
        {
            float reached = Progress01 * TotalLength;
            foreach ((LineRenderer line, Vector3[] linePoints) in builtLines)
            {
                var visible = new List<Vector3> { linePoints[0] };
                for (int i = 1; i < linePoints.Length; i++)
                {
                    if (distances[i] <= reached)
                    {
                        visible.Add(linePoints[i]);
                        continue;
                    }

                    float segment = distances[i] - distances[i - 1];
                    float t = segment > 0f ? Mathf.Clamp01((reached - distances[i - 1]) / segment) : 0f;
                    visible.Add(Vector3.Lerp(linePoints[i - 1], linePoints[i], t));
                    break;
                }

                line.positionCount = visible.Count;
                line.SetPositions(visible.ToArray());
            }

            foreach ((GameObject sleeper, float distance) in sleepers) sleeper.SetActive(distance <= reached);

            // Bryłę kabla/rury przebudowujemy, gdy ułożony odcinek urośnie o kilka cm (nie co klatkę).
            if (tubeMesh != null && (Mathf.Abs(reached - tubeReached) > 0.05f || (reached >= TotalLength && tubeReached < TotalLength)))
            {
                tubeReached = reached;
                RebuildTube(reached);
            }
        }

        // ---------- Bryła kabla / rury ----------

        private const int TubeSides = 6;
        private Mesh tubeMesh;
        private float tubeReached = -1f;

        private void CreateTube()
        {
            var go = new GameObject("Tube", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // wierzchołki w świecie
            tubeMesh = new Mesh { name = "LinkTube" };
            tubeMesh.MarkDynamic();
            go.GetComponent<MeshFilter>().sharedMesh = tubeMesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Definition.Material;
            renderer.shadowCastingMode = Definition.Transport == TransportType.Pipe
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>Rura z pierścieni po punktach trasy, aż do odległości „reached” (ułożona część).</summary>
        private void RebuildTube(float reached)
        {
            tubeMesh.Clear();
            var path = new List<Vector3> { points[0] };
            for (int i = 1; i < points.Length; i++)
            {
                if (distances[i] <= reached)
                {
                    path.Add(points[i]);
                    continue;
                }

                float segment = distances[i] - distances[i - 1];
                float t = segment > 0f ? Mathf.Clamp01((reached - distances[i - 1]) / segment) : 0f;
                path.Add(Vector3.Lerp(points[i - 1], points[i], t));
                break;
            }

            if (reached <= 0.01f || path.Count < 2) return;

            float radius = Definition.Width * 0.5f;
            var vertices = new List<Vector3>(path.Count * TubeSides);
            var normals = new List<Vector3>(path.Count * TubeSides);
            var triangles = new List<int>((path.Count - 1) * TubeSides * 6);
            for (int k = 0; k < path.Count; k++)
            {
                Vector3 forward = path[Mathf.Min(k + 1, path.Count - 1)] - path[Mathf.Max(k - 1, 0)];
                if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
                forward.Normalize();
                Vector3 right = Vector3.Cross(Vector3.up, forward);
                if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
                right.Normalize();
                Vector3 up = Vector3.Cross(forward, right);
                for (int i = 0; i < TubeSides; i++)
                {
                    float angle = Mathf.PI * 2f * i / TubeSides;
                    Vector3 dir = right * Mathf.Cos(angle) + up * Mathf.Sin(angle);
                    vertices.Add(path[k] + dir * radius);
                    normals.Add(dir);
                }
            }

            for (int k = 0; k < path.Count - 1; k++)
            {
                for (int i = 0; i < TubeSides; i++)
                {
                    int a = k * TubeSides + i, b = k * TubeSides + (i + 1) % TubeSides;
                    int c = a + TubeSides, d = b + TubeSides;
                    triangles.Add(a); triangles.Add(b); triangles.Add(c);
                    triangles.Add(b); triangles.Add(d); triangles.Add(c);
                }
            }

            tubeMesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            tubeMesh.SetVertices(vertices);
            tubeMesh.SetNormals(normals);
            tubeMesh.SetTriangles(triangles, 0);
            tubeMesh.RecalculateBounds();
        }

        /// <summary>Podpory rury co 2 m: słupek od gruntu do rury i obejma (pokazują się razem z ułożonym odcinkiem).</summary>
        private void BuildSupports()
        {
            float total = TotalLength;
            float lift = Definition.Lift;
            for (float d = 1f; d < total - 0.5f; d += 2f)
            {
                Vector3 p = PointAt(d, out Vector3 forward);
                var support = new GameObject("Support");
                support.transform.SetParent(transform, false);
                support.transform.SetPositionAndRotation(p, Quaternion.LookRotation(forward));

                GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(post.GetComponent<Collider>());
                post.transform.SetParent(support.transform, false);
                post.transform.localPosition = new Vector3(0f, -lift / 2f, 0f);
                post.transform.localScale = new Vector3(0.06f, lift, 0.06f);
                GameObject clamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(clamp.GetComponent<Collider>());
                clamp.transform.SetParent(support.transform, false);
                clamp.transform.localScale = new Vector3(Definition.Width + 0.06f, Definition.Width + 0.06f, 0.06f);
                foreach (Renderer r in support.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterial = Definition.Material;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }

                sleepers.Add((support, d));
            }
        }

        private void OnDestroy()
        {
            PendingLinks.Remove(this);
            DismantlingLinks.Remove(this);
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

            builtLines.Add((AddLine("Rail L", left, Definition.Width), left));
            builtLines.Add((AddLine("Rail R", right, Definition.Width), right));

            // Podkłady co ok. 0,6 m.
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
                sleepers.Add((sleeper, d));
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

            bool running = IsBuilt && (IsMineWorking(A) || IsMineWorking(B));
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
