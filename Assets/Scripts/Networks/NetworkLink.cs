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
    /// który jeździ tam i z powrotem, gdy budynek na końcu toru wysyła ładunek (kopalnia – rudę do warsztatu):
    /// pełny jedzie od nadawcy, pusty wraca.
    /// Skrzyżowania: rura nad torami wznosi się na mostek (podpory po obu stronach toru), kabel chowa się pod podkłady.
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
        private GameObject oreLoad;
        private readonly List<Transform> wheels = new List<Transform>();
        private float cartDistance;
        private int cartDirection = 1;
        private float cartWait;
        private float nextCargoCheck;
        private ResourceDefinition cargo;
        private bool cargoFromA;
        private ModuleRuntime sender;
        /// <summary>Kształt kabla/rury po uwzględnieniu skrzyżowań z torami (null = jak trasa).</summary>
        private Vector3[] shapePoints;
        private int crossingSignature;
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
            workRequired = definition.GetBuildHours(route.Count);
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
                if (HasSupports) BuildSupports();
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
        public float WorkRequired => workRequired;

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
            if (railMesh != null && (Mathf.Abs(reached - railReached) > 0.05f || (reached >= TotalLength && railReached < TotalLength)))
            {
                railReached = reached;
                RebuildRails(reached);
            }

            if (tubeMesh != null && (Mathf.Abs(reached - tubeReached) > 0.05f || (reached >= TotalLength && tubeReached < TotalLength)))
            {
                tubeReached = reached;
                RebuildTube(reached);
            }
        }

        // ---------- Szyny 3D ----------

        /// <summary>
        /// Przekrój szyny (x – w poprzek, y – w górę, względem punktu trasy): stopka leży na podkładach (−0,005),
        /// główka sięga 4 cm. Kolejne punkty obchodzą przekrój dookoła.
        /// </summary>
        private static readonly Vector2[] RailProfile =
        {
            new Vector2(-0.024f, -0.005f), new Vector2(0.024f, -0.005f), new Vector2(0.024f, 0.002f), new Vector2(0.006f, 0.008f),
            new Vector2(0.006f, 0.027f), new Vector2(0.014f, 0.03f), new Vector2(0.014f, 0.04f), new Vector2(-0.014f, 0.04f),
            new Vector2(-0.014f, 0.03f), new Vector2(-0.006f, 0.027f), new Vector2(-0.006f, 0.008f), new Vector2(-0.024f, 0.002f),
        };

        /// <summary>O tyle wagonik z modelu jedzie wyżej – koła toczą się po główkach szyn.</summary>
        private const float RailHeadHeight = 0.04f;

        private Mesh railMesh;
        private Vector3[] railLeft, railRight;
        private float railReached = -1f;

        /// <summary>Obie szyny do odległości „reached” (ułożona część toru); ostre krawędzie – każda ścianka ma własne wierzchołki.</summary>
        private void RebuildRails(float reached)
        {
            railMesh.Clear();
            if (reached <= 0.01f) return;

            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            foreach (Vector3[] rail in new[] { railLeft, railRight })
            {
                // Punkty tej szyny do miejsca, gdzie doszło układanie.
                var path = new List<Vector3> { rail[0] };
                for (int i = 1; i < rail.Length; i++)
                {
                    if (distances[i] <= reached)
                    {
                        path.Add(rail[i]);
                        continue;
                    }

                    float segment = distances[i] - distances[i - 1];
                    float t = segment > 0f ? Mathf.Clamp01((reached - distances[i - 1]) / segment) : 0f;
                    path.Add(Vector3.Lerp(rail[i - 1], rail[i], t));
                    break;
                }

                if (path.Count < 2) continue;

                // Dla każdego punktu: kierunek w bok (poziomo) – szyna stoi pionowo także na zboczu.
                var sides = new Vector3[path.Count];
                for (int k = 0; k < path.Count; k++)
                {
                    Vector3 forward = path[Mathf.Min(k + 1, path.Count - 1)] - path[Mathf.Max(k - 1, 0)];
                    forward.y = 0f;
                    if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
                    sides[k] = Vector3.Cross(Vector3.up, forward.normalized);
                }

                for (int e = 0; e < RailProfile.Length; e++)
                {
                    Vector2 a = RailProfile[e], b = RailProfile[(e + 1) % RailProfile.Length];
                    Vector2 edge = b - a;
                    var normal2 = new Vector2(edge.y, -edge.x).normalized; // na zewnątrz przekroju
                    int start = vertices.Count;
                    for (int k = 0; k < path.Count; k++)
                    {
                        Vector3 side = sides[k];
                        vertices.Add(path[k] + side * a.x + Vector3.up * a.y);
                        vertices.Add(path[k] + side * b.x + Vector3.up * b.y);
                        Vector3 n = (side * normal2.x + Vector3.up * normal2.y).normalized;
                        normals.Add(n);
                        normals.Add(n);
                    }

                    for (int k = 0; k < path.Count - 1; k++)
                    {
                        int i0 = start + k * 2, i1 = i0 + 1, i2 = i0 + 2, i3 = i0 + 3;
                        triangles.Add(i0); triangles.Add(i1); triangles.Add(i2);
                        triangles.Add(i1); triangles.Add(i3); triangles.Add(i2);
                    }
                }
            }

            railMesh.indexFormat = vertices.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            railMesh.SetVertices(vertices);
            railMesh.SetNormals(normals);
            railMesh.SetTriangles(triangles, 0);
            railMesh.RecalculateBounds();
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
            Vector3[] shape = shapePoints ?? points;
            var path = new List<Vector3> { shape[0] };
            for (int i = 1; i < shape.Length; i++)
            {
                if (distances[i] <= reached)
                {
                    path.Add(shape[i]);
                    continue;
                }

                float segment = distances[i] - distances[i - 1];
                float t = segment > 0f ? Mathf.Clamp01((reached - distances[i - 1]) / segment) : 0f;
                path.Add(Vector3.Lerp(shape[i - 1], shape[i], t));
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

        /// <summary>
        /// Podpory rury co 2 m: słupek od gruntu do rury i obejma (pokazują się razem z ułożonym odcinkiem).
        /// Na torach podpór nie ma – zamiast nich wyższe słupy po obu stronach mostka.
        /// </summary>
        private void BuildSupports(bool[] onRail = null)
        {
            foreach ((GameObject support, float _) in sleepers) if (support != null) Destroy(support);
            sleepers.Clear();

            float total = TotalLength;
            float spacing = Definition.SupportSpacing;
            for (float d = spacing * 0.5f; d < total - 0.5f; d += spacing)
            {
                if (onRail != null && IsNearRail(d, onRail, 0.6f)) continue;
                AddSupport(d);
            }

            // Słupy mostka – tylko rura (kabel chowa się pod podkłady).
            if (onRail == null || Definition.Transport != TransportType.Pipe) return;
            // Słupy mostka: tuż przed i tuż za każdym odcinkiem na torach.
            for (int i = 1; i < points.Length; i++)
            {
                if (onRail[i] == onRail[i - 1]) continue;
                float edge = distances[onRail[i] ? i : i - 1];
                float d = onRail[i] ? edge - 0.45f : edge + 0.45f;
                if (d > 0.2f && d < total - 0.2f) AddSupport(d);
            }
        }

        /// <summary>Rura ma zawsze podpory; kabel – znaczniki trasy, gdy ma model z Blendera.</summary>
        private bool HasSupports => Definition.Transport == TransportType.Pipe
                                    || (Definition.Transport == TransportType.Cable && Definition.SupportModel != null);

        private bool IsNearRail(float d, bool[] onRail, float margin)
        {
            for (int i = 0; i < points.Length; i++)
            {
                if (onRail[i] && Mathf.Abs(distances[i] - d) < margin) return true;
            }

            return false;
        }

        private void AddSupport(float d)
        {
            Vector3 ground = PointAt(d, out Vector3 forward);
            Vector3 top = ShapeAt(d);
            float height = Mathf.Max(0.05f, top.y - (ground.y - Definition.Lift));
            if (Definition.SupportModel != null)
            {
                // Model z Blendera: słupek ma 1 m wysokości – rozciągamy go, stopa stoi na gruncie.
                GameObject model = Instantiate(Definition.SupportModel, transform, false);
                model.name = "Support";
                model.transform.SetPositionAndRotation(top, Quaternion.LookRotation(forward));
                Transform modelPost = model.transform.Find("Post"), modelFoot = model.transform.Find("Foot");
                float toGround = Mathf.Max(0.05f, top.y - (ground.y - Definition.Lift)); // trasa biegnie Lift nad gruntem
                if (modelPost != null) modelPost.localScale = new Vector3(1f, toGround, 1f);
                if (modelFoot != null) modelFoot.localPosition = new Vector3(0f, -toGround, 0f);
                model.SetActive(d <= Progress01 * TotalLength);
                sleepers.Add((model, d));
                return;
            }

            var support = new GameObject("Support");
            support.transform.SetParent(transform, false);
            support.transform.SetPositionAndRotation(top, Quaternion.LookRotation(forward));

            GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(post.GetComponent<Collider>());
            post.transform.SetParent(support.transform, false);
            post.transform.localPosition = new Vector3(0f, -height / 2f, 0f);
            post.transform.localScale = new Vector3(height > 0.6f ? 0.09f : 0.06f, height, height > 0.6f ? 0.09f : 0.06f);
            GameObject clamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(clamp.GetComponent<Collider>());
            clamp.transform.SetParent(support.transform, false);
            clamp.transform.localScale = new Vector3(Definition.Width + 0.06f, Definition.Width + 0.06f, 0.06f);
            foreach (Renderer r in support.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = Definition.Material;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            support.SetActive(d <= Progress01 * TotalLength);
            sleepers.Add((support, d));
        }

        /// <summary>Punkt kształtu (z mostkami) w odległości d od początku.</summary>
        private Vector3 ShapeAt(float d)
        {
            Vector3[] shape = shapePoints ?? points;
            for (int i = 1; i < shape.Length; i++)
            {
                if (d > distances[i] && i < shape.Length - 1) continue;
                float segment = distances[i] - distances[i - 1];
                float t = segment > 0f ? Mathf.Clamp01((d - distances[i - 1]) / segment) : 0f;
                return Vector3.Lerp(shape[i - 1], shape[i], t);
            }

            return shape[0];
        }

        // ---------- Skrzyżowania z torami ----------

        /// <summary>Wysokość osi rury nad torami (wagonik ma ok. 0,65 m).</summary>
        private const float BridgeHeight = 1.05f;
        private const float BridgeFlat = 0.35f;
        private const float BridgeRamp = 0.9f;
        /// <summary>Kabel pod torami: schowany pod podkładami.</summary>
        private const float CableDip = 0.07f;

        /// <summary>
        /// Woła NetworkManager po każdej zmianie sieci: kabel/rura, które przecinają tory, dostają mostek
        /// (rura) albo chowają się pod podkłady (kabel). Pola torów = pola tras wszystkich torów.
        /// </summary>
        internal void ApplyCrossings(HashSet<Vector2Int> railCells, BuildGrid grid)
        {
            if (Definition.Transport == TransportType.Rail || Definition.Transport == TransportType.None || grid == null) return;

            var onRail = new bool[points.Length];
            int signature = 17;
            for (int i = 0; i < points.Length; i++)
            {
                onRail[i] = railCells.Contains(grid.WorldToCell(points[i]));
                if (onRail[i]) signature = signature * 31 + i;
            }

            if (signature == crossingSignature) return;
            crossingSignature = signature;

            // Odległość (wzdłuż trasy) do najbliższego punktu na torach – dwa przejścia.
            var near = new float[points.Length];
            float last = float.MaxValue;
            for (int i = 0; i < points.Length; i++)
            {
                if (onRail[i]) last = distances[i];
                near[i] = last == float.MaxValue ? float.MaxValue : distances[i] - last;
            }

            last = float.MaxValue;
            for (int i = points.Length - 1; i >= 0; i--)
            {
                if (onRail[i]) last = distances[i];
                if (last != float.MaxValue) near[i] = Mathf.Min(near[i], last - distances[i]);
            }

            bool any = signature != 17;
            shapePoints = any ? new Vector3[points.Length] : null;
            if (any)
            {
                bool pipe = Definition.Transport == TransportType.Pipe;
                float rise = Mathf.Max(0f, BridgeHeight - Definition.Lift);
                for (int i = 0; i < points.Length; i++)
                {
                    float d = near[i];
                    float offset;
                    if (pipe)
                    {
                        float t = d <= BridgeFlat ? 1f : 1f - Mathf.Clamp01((d - BridgeFlat) / BridgeRamp);
                        offset = rise * Mathf.SmoothStep(0f, 1f, t);
                    }
                    else
                    {
                        float t = d <= 0.25f ? 1f : 1f - Mathf.Clamp01((d - 0.25f) / 0.3f);
                        offset = -CableDip * t;
                    }

                    shapePoints[i] = points[i] + Vector3.up * offset;
                }
            }

            if (HasSupports) BuildSupports(any ? onRail : null);
            tubeReached = -1f; // przebuduj bryłę
            ShowProgress();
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

            // Szyny jako bryły (profil: stopka, szyjka, główka), budowane w miarę układania toru.
            railLeft = left;
            railRight = right;
            var railObject = new GameObject("Rails", typeof(MeshFilter), typeof(MeshRenderer));
            railObject.transform.SetParent(transform, false);
            railObject.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); // wierzchołki w świecie
            railMesh = new Mesh { name = "Rails" };
            railMesh.MarkDynamic();
            railObject.GetComponent<MeshFilter>().sharedMesh = railMesh;
            var railRenderer = railObject.GetComponent<MeshRenderer>();
            railRenderer.sharedMaterial = Definition.Material;
            railRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            // Podkłady co ok. 0,6 m.
            float total = distances[distances.Length - 1];
            for (float d = 0.3f; d < total; d += 0.6f)
            {
                Vector3 p = PointAt(d, out Vector3 forward);
                if (Definition.SleeperModel != null)
                {
                    GameObject model = Instantiate(Definition.SleeperModel, transform, false);
                    model.name = "Sleeper";
                    model.transform.SetPositionAndRotation(p, Quaternion.LookRotation(forward));
                    sleepers.Add((model, d));
                    continue;
                }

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

        /// <summary>
        /// Wagonik: podwozie z czterema kołami, skrzynia lejowa w kolorze przemysłowym z obramowaniem,
        /// zderzaki, lampka z przodu i ładunek – bryły rudy.
        /// </summary>
        private GameObject CreateCart()
        {
            if (Definition.CartModel != null)
            {
                // Model z Blendera: koła to dzieci „Koło…”, ładunek – „Ruda”.
                GameObject model = Instantiate(Definition.CartModel, transform, false);
                model.name = "Wagonik";
                foreach (Transform child in model.transform)
                {
                    child.localPosition += Vector3.up * RailHeadHeight; // koła na główkach szyn
                    if (child.name.StartsWith("Koło")) wheels.Add(child);
                }
                Transform ore = model.transform.Find("Ruda");
                oreLoad = ore != null ? ore.gameObject : new GameObject("Ruda");
                oreLoad.SetActive(false);
                return model;
            }

            var root = new GameObject("Wagonik");
            root.transform.SetParent(transform, false);
            Material frame = Definition.CartFrameMaterial, body = Definition.CartBodyMaterial;

            Part(root.transform, PrimitiveType.Cube, frame, new Vector3(0f, 0.17f, 0f), new Vector3(0.5f, 0.07f, 0.92f));
            // Koła na osiach (walec obrócony w poprzek toru).
            foreach (float z in new[] { -0.3f, 0.3f })
            {
                Part(root.transform, PrimitiveType.Cylinder, frame, new Vector3(0f, 0.1f, z), new Vector3(0.03f, RailGauge + 0.02f, 0.03f),
                    Quaternion.Euler(0f, 0f, 90f));
                foreach (float x in new[] { -RailGauge, RailGauge })
                {
                    var hub = new GameObject("Koło").transform;
                    hub.SetParent(root.transform, false);
                    hub.localPosition = new Vector3(x, 0.1f, z);
                    Part(hub, PrimitiveType.Cylinder, frame, Vector3.zero, new Vector3(0.18f, 0.025f, 0.18f), Quaternion.Euler(0f, 0f, 90f));
                    // Szprycha – widać, że koło się kręci.
                    Part(hub, PrimitiveType.Cube, body, new Vector3(x > 0f ? 0.03f : -0.03f, 0f, 0f), new Vector3(0.01f, 0.15f, 0.03f));
                    wheels.Add(hub);
                }
            }

            // Skrzynia: węższy dół, szersza góra (lej), obramowanie i żebra.
            Part(root.transform, PrimitiveType.Cube, body, new Vector3(0f, 0.3f, 0f), new Vector3(0.44f, 0.2f, 0.72f));
            Part(root.transform, PrimitiveType.Cube, body, new Vector3(0f, 0.47f, 0f), new Vector3(0.6f, 0.16f, 0.86f));
            Part(root.transform, PrimitiveType.Cube, frame, new Vector3(0f, 0.56f, 0.43f), new Vector3(0.62f, 0.035f, 0.035f));
            Part(root.transform, PrimitiveType.Cube, frame, new Vector3(0f, 0.56f, -0.43f), new Vector3(0.62f, 0.035f, 0.035f));
            Part(root.transform, PrimitiveType.Cube, frame, new Vector3(0.3f, 0.56f, 0f), new Vector3(0.035f, 0.035f, 0.88f));
            Part(root.transform, PrimitiveType.Cube, frame, new Vector3(-0.3f, 0.56f, 0f), new Vector3(0.035f, 0.035f, 0.88f));
            foreach (float z in new[] { -0.2f, 0.2f })
            {
                Part(root.transform, PrimitiveType.Cube, frame, new Vector3(0.305f, 0.45f, z), new Vector3(0.02f, 0.16f, 0.04f));
                Part(root.transform, PrimitiveType.Cube, frame, new Vector3(-0.305f, 0.45f, z), new Vector3(0.02f, 0.16f, 0.04f));
            }

            // Zderzaki i lampka.
            foreach (float z in new[] { -0.5f, 0.5f })
            foreach (float x in new[] { -0.15f, 0.15f })
                Part(root.transform, PrimitiveType.Cylinder, frame, new Vector3(x, 0.18f, z), new Vector3(0.06f, 0.04f, 0.06f), Quaternion.Euler(90f, 0f, 0f));
            Part(root.transform, PrimitiveType.Cube, Definition.CartLightMaterial, new Vector3(0f, 0.3f, 0.47f), new Vector3(0.12f, 0.06f, 0.03f));

            // Ładunek: bryły rudy.
            oreLoad = new GameObject("Ruda");
            oreLoad.transform.SetParent(root.transform, false);
            var random = new System.Random(GetHashCode());
            for (int i = 0; i < 7; i++)
            {
                float x = (float)(random.NextDouble() - 0.5) * 0.36f, z = (float)(random.NextDouble() - 0.5) * 0.62f;
                float size = 0.12f + (float)random.NextDouble() * 0.1f;
                Part(oreLoad.transform, PrimitiveType.Cube, Definition.OreLoadMaterial, new Vector3(x, 0.56f + size * 0.2f, z),
                    Vector3.one * size, Quaternion.Euler(random.Next(0, 90), random.Next(0, 90), random.Next(0, 90)));
            }

            oreLoad.SetActive(false);
            return root;
        }

        private static GameObject Part(Transform parent, PrimitiveType type, Material material, Vector3 position, Vector3 scale,
            Quaternion? rotation = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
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

            if (Time.time >= nextCargoCheck)
            {
                nextCargoCheck = Time.time + 1f;
                FindCargo();
            }

            bool running = IsWorking && sender != null && sender.IsOperational && sender.IsStaffed;
            cart.gameObject.SetActive(running);
            if (!running) return;

            // Pełny od nadawcy, pusty z powrotem.
            oreLoad.SetActive((cartDirection > 0) == cargoFromA);

            if (cartWait > 0f)
            {
                cartWait -= Time.deltaTime;
                return;
            }

            float total = distances[distances.Length - 1];
            float step = cartDirection * CartSpeed * Time.deltaTime;
            cartDistance += step;
            if (cartDistance >= total || cartDistance <= 0f)
            {
                cartDistance = Mathf.Clamp(cartDistance, 0f, total);
                cartDirection = -cartDirection;
                cartWait = CartPause; // załadunek / rozładunek
            }

            Vector3 p = PointAt(cartDistance, out Vector3 forward);
            cart.SetPositionAndRotation(p, Quaternion.LookRotation(forward));
            // Koła: obrót o przejechaną drogę (promień 9 cm).
            float spin = step / 0.09f * Mathf.Rad2Deg * Mathf.Sign(Vector3.Dot(forward, cart.forward));
            foreach (Transform wheel in wheels) wheel.Rotate(Vector3.right, spin, Space.Self);
        }

        /// <summary>
        /// Co wiezie wagonik i skąd: zasób „torowy”, który jeden koniec produkuje, a drugi zużywa
        /// (kopalnia → warsztat: ruda). Gdy drugi koniec niczego nie zużywa – od producenta.
        /// </summary>
        private void FindCargo()
        {
            ModuleRuntime a = A != null ? A.GetComponent<ModuleRuntime>() : null;
            ModuleRuntime b = B != null ? B.GetComponent<ModuleRuntime>() : null;
            ResourceDefinition fromA = RailOutputFor(a, b, true), fromB = RailOutputFor(b, a, true);
            if (fromA == null && fromB == null)
            {
                fromA = RailOutputFor(a, b, false);
                fromB = RailOutputFor(b, a, false);
            }

            cargoFromA = fromA != null;
            cargo = fromA ?? fromB;
            sender = cargo == null ? null : cargoFromA ? a : b;
        }

        /// <summary>Zasób torowy, który „from” wysyła (gdy needsReceiver – tylko taki, który „to” zużywa).</summary>
        private static ResourceDefinition RailOutputFor(ModuleRuntime from, ModuleRuntime to, bool needsReceiver)
        {
            if (from == null || from.IsBaseSegment) return null;
            foreach (ResourceAmount output in from.Production)
            {
                if (output.Resource == null || output.Resource.Transport != TransportType.Rail) continue;
                if (!needsReceiver) return output.Resource;
                if (to == null) continue;
                foreach (ResourceAmount input in to.Consumption)
                {
                    if (input.Resource == output.Resource) return output.Resource;
                }
            }

            return null;
        }
    }
}
