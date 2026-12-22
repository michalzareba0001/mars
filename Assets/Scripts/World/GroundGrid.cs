using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Teren Marsa generowany w kodzie: gładka powierzchnia, tekstura całej mapy liczona z rzeźby terenu
    /// i drobna tekstura ziarna (kamyki, zmarszczki wiatru) na wierzchu.
    /// Wysokość terenu to suma kilku warstw:
    ///  - szum (drobne nierówności),
    ///  - wzniesienia (łagodne pagórki),
    ///  - kratery (miska z podniesionym wałem),
    ///  - dolina (kręte obniżenie przecinające mapę),
    /// a w środku jest wyrównana do zera strefa lądowania (miejsce na rakietę i moduły).
    /// Te same liczby z tego samego ziarna (seed) dają zawsze tę samą mapę. W grze ziarno jest losowane
    /// dla każdej nowej gry (WorldSeed), a każda mapa ma zawsze: płaskie miejsce na rakietę w środku,
    /// dolinę z wodą blisko bazy (25–40 m), co najmniej 2 wzgórza i 2 kratery w zasięgu (pod panele i kopalnię).
    ///
    /// [ExecuteAlways] = skrypt działa też w edytorze, więc teren widać bez trybu Play.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class GroundGrid : MonoBehaviour
    {
        [Header("Rozmiar mapy")]
        [Tooltip("Liczba pól w osi X")]
        [SerializeField, Range(8, 512)] private int cellsX = 384;
        [Tooltip("Liczba pól w osi Z")]
        [SerializeField, Range(8, 512)] private int cellsZ = 384;
        [Tooltip("Rozmiar jednego pola w metrach (jednostkach Unity)")]
        [SerializeField, Min(0.1f)] private float cellSize = 1f;

        [Header("Losowanie")]
        [Tooltip("Ziarno losowania – inna liczba = inne położenie kraterów, wzgórz i doliny")]
        [SerializeField] private int seed = 1;

        [Header("Strefa lądowania (płaska)")]
        [SerializeField] private Vector2 landingZoneCenter = Vector2.zero;
        [Tooltip("Promień idealnie płaskiego terenu (m)")]
        [SerializeField, Min(0f)] private float landingZoneRadius = 14f;
        [Tooltip("Szerokość łagodnego przejścia od płaskiej strefy do rzeźby terenu (m)")]
        [SerializeField, Min(0.1f)] private float landingZoneBlend = 8f;

        [Header("Nierówności (szum)")]
        [SerializeField, Min(0f)] private float noiseAmplitude = 0.7f;
        [SerializeField, Min(0.001f)] private float noiseFrequency = 0.06f;

        [Header("Wzniesienia")]
        [SerializeField, Range(0, 20)] private int hillCount = 6;
        [SerializeField] private Vector2 hillRadius = new Vector2(5f, 12f);
        [SerializeField] private Vector2 hillHeight = new Vector2(2f, 5f);

        [Header("Kratery")]
        [SerializeField, Range(0, 30)] private int craterCount = 8;
        [SerializeField] private Vector2 craterRadius = new Vector2(3f, 10f);
        [Tooltip("Głębokość krateru jako ułamek promienia")]
        [SerializeField, Range(0.05f, 1f)] private float craterDepthRatio = 0.35f;
        [Tooltip("Wysokość wału krateru jako ułamek promienia")]
        [SerializeField, Range(0f, 0.5f)] private float craterRimRatio = 0.12f;

        [Header("Dolina")]
        [SerializeField] private bool valley = true;
        [SerializeField, Min(0f)] private float valleyDepth = 3f;
        [Tooltip("Połowa szerokości doliny (m)")]
        [SerializeField, Min(0.5f)] private float valleyHalfWidth = 6f;
        [Tooltip("Jak mocno dolina się wije (m)")]
        [SerializeField, Min(0f)] private float valleyMeander = 6f;

        [Header("Góry (tylko na dużej mapie)")]
        [Tooltip("Góry pojawiają się, gdy bok mapy ma co najmniej tyle pól (stare mapy 192 m zostają bez gór)")]
        [SerializeField, Min(8)] private int mountainsFromCells = 320;
        [Tooltip("Od tej odległości od lądowania (m) zaczynają się podnóża")]
        [SerializeField, Min(20f)] private float mountainStart = 128f;
        [Tooltip("Od tej odległości (m) góry mają pełną wysokość")]
        [SerializeField, Min(20f)] private float mountainFull = 158f;
        [Tooltip("Wysokość szczytów nad podnóżem (m)")]
        [SerializeField, Min(0f)] private float mountainHeight = 24f;
        [Tooltip("Ile płaskowyżów w górach (miejsca na posterunek i wiertnię)")]
        [SerializeField, Range(0, 6)] private int plateauCount = 3;
        [Tooltip("Promień płaskiego miejsca na płaskowyżu (m)")]
        [SerializeField, Min(3f)] private float plateauRadius = 8f;
        [Tooltip("Nachylenie podjazdu na płaskowyż (0,18 = 18 cm na metr – da się po nim budować tory i jeździć)")]
        [SerializeField, Range(0.05f, 0.3f)] private float rampSlope = 0.17f;

        [Header("Wygląd: kolory gruntu Marsa")]
        [Tooltip("Jasny pył (wzniesienia, płaskie tereny)")]
        [SerializeField] private Color dustColor = new Color(0.8f, 0.6f, 0.45f);
        [Tooltip("Zwykły regolit (rdzawy grunt)")]
        [SerializeField] private Color regolithColor = new Color(0.7f, 0.48f, 0.34f);
        [Tooltip("Ciemny, bazaltowy piasek (dno doliny, kratery, plamy nawiane wiatrem)")]
        [SerializeField] private Color darkSandColor = new Color(0.36f, 0.27f, 0.22f);
        [Tooltip("Skała macierzysta na stromych zboczach (warstwy)")]
        [SerializeField] private Color rockColor = new Color(0.54f, 0.42f, 0.34f);
        [Tooltip("Mocno utleniony, czerwony grunt (plamy)")]
        [SerializeField] private Color oxideColor = new Color(0.64f, 0.38f, 0.24f);

        [Header("Wygląd: tekstura detalu (zdjęciowa, PBR)")]
        [Tooltip("Szara tekstura detalu (średnio 0,5 = bez zmiany koloru), np. T_PBR_Ground_Detail. Puste = generowana w kodzie")]
        [SerializeField] private Texture2D detailAlbedoTexture;
        [Tooltip("Normal mapa detalu (zaimportowana jako Normal map), np. T_PBR_Ground_N")]
        [SerializeField] private Texture2D detailNormalTexture;
        [Tooltip("Siła wypukłości detalu")]
        [SerializeField, Range(0f, 2f)] private float detailNormalStrength = 0.9f;

        [Header("Wygląd: tekstury")]
        [Tooltip("Rozdzielczość tekstury całej mapy (1024 = ok. 19 cm na piksel; 512 dla przeglądarki/telefonu)")]
        [SerializeField] private int macroTextureSize = 1024;
        [Tooltip("Rozmiar drobnej tekstury ziarna i kamyków (powtarza się)")]
        [SerializeField] private int detailTextureSize = 512;
        [Tooltip("Co ile metrów powtarza się drobna tekstura")]
        [SerializeField, Min(0.5f)] private float detailTileMeters = 3f;
        [Tooltip("Ile kamyków na drobnej teksturze")]
        [SerializeField, Range(0, 600)] private int pebbleCount = 90;
        [Tooltip("Siła wypukłości drobnej tekstury (normal map)")]
        [SerializeField, Range(0f, 3f)] private float bumpStrength = 1.2f;
        [Tooltip("Siła przyciemnienia w zagłębieniach (okluzja wypalona w teksturze)")]
        [SerializeField, Range(0f, 2f)] private float cavityStrength = 1f;

        /// <summary>
        /// Ziarno, z którego powstała mapa: w grze – ziarno bieżącej gry (WorldSeed), w edytorze – ustawione na scenie.
        /// </summary>
        public int Seed => Application.isPlaying && WorldSeed.Current != 0 ? WorldSeed.Current : seed;

        /// <summary>Rozmiar mapy w metrach (X, Z).</summary>
        public Vector2 SizeWorld => new Vector2(CellsX * cellSize, CellsZ * cellSize);
        public float CellSize => cellSize;
        /// <summary>Liczba pól w osi X: w grze – rozmiar mapy bieżącej gry (stare zapisy: 192), w edytorze – ze sceny.</summary>
        public int CellsX => Application.isPlaying && WorldSeed.MapCells > 0 ? WorldSeed.MapCells : cellsX;
        public int CellsZ => Application.isPlaying && WorldSeed.MapCells > 0 ? WorldSeed.MapCells : cellsZ;

        // Elementy terenu wylosowane z ziarna
        private struct Hill { public Vector2 Center; public float Radius; public float Height; }
        private struct Crater { public Vector2 Center; public float Radius; public float Depth; public float Rim; }

        /// <summary>Płaskowyż w górach z podjazdem w stronę bazy (Ramp – koniec podjazdu na dole).</summary>
        private struct Plateau { public Vector2 Center; public float Height; public Vector2 RampEnd; }

        private readonly List<Hill> hills = new List<Hill>();
        private readonly List<Plateau> plateaus = new List<Plateau>();
        private Vector2 mountainDirection;
        private float mountainEdgePhase;
        private readonly List<Crater> craters = new List<Crater>();
        private bool featuresReady;
        /// <summary>Z jakiego ziarna policzono wzgórza/kratery/dolinę (gdy ziarno się zmieni – liczymy od nowa).</summary>
        private int featuresSeed;
        /// <summary>Z jakiego ziarna zbudowano siatkę i tekstury terenu.</summary>
        private int builtSeed;
        private Vector2 noiseOffset;
        private float valleyAngle, valleyOffset, valleyPhase;

        private Mesh mesh;
        private Texture2D cellTexture;
        private Texture2D normalTexture;
        private Texture2D macroTexture;
        private Texture2D macroNormalTexture;
        private MaterialPropertyBlock propertyBlock;
        private bool needsRebuild = true;

        private void OnEnable()
        {
            needsRebuild = true;
            Rebuild();
        }

        private void OnDisable()
        {
            DestroySafe(mesh);
            DestroySafe(cellTexture);
            DestroySafe(normalTexture);
            DestroySafe(macroTexture);
            DestroySafe(macroNormalTexture);
            mesh = null;
            cellTexture = null;
            normalTexture = null;
            macroTexture = null;
            macroNormalTexture = null;
        }

        private void OnValidate()
        {
            // Zmiana w Inspectorze: przebudujemy teren w najbliższym Update
            // (w OnValidate Unity nie pozwala bezpiecznie podmieniać siatki).
            featuresReady = false;
            needsRebuild = true;
        }

        private void Update()
        {
            // Ziarno gry ustawione (albo zmienione) po zbudowaniu terenu – np. teren zbudował się jeszcze
            // z ziarnem ze sceny. Bez tego każda gra miała tę samą mapę.
            if (builtSeed != Seed) needsRebuild = true;

            if (needsRebuild)
            {
                Rebuild();
            }
        }

        /// <summary>Co jest w danym miejscu terenu (do wydajności budynków).</summary>
        public struct TerrainSample
        {
            /// <summary>Wysokość względem strefy lądowania (m): wzniesienia &gt; 0, doliny i kratery &lt; 0.</summary>
            public float Height;
            /// <summary>0 = poza doliną, 1 = środek dna doliny.</summary>
            public float Valley;
            /// <summary>0 = poza kraterem, 1 = środek krateru.</summary>
            public float Crater;
        }

        // ---------- Publiczne API ----------

        /// <summary>Opis terenu w punkcie świata: wysokość, dolina, krater.</summary>
        public TerrainSample Sample(float worldX, float worldZ)
        {
            EnsureFeatures();
            Vector3 origin = transform.position;
            float x = worldX - origin.x, z = worldZ - origin.z;
            var sample = new TerrainSample { Height = LocalHeight(x, z) };

            if (valley) sample.Valley = ValleyFactor(x, z);
            foreach (Crater crater in craters)
            {
                float sq = (new Vector2(x, z) - crater.Center).sqrMagnitude;
                if (sq >= crater.Radius * crater.Radius) continue;
                float d = Mathf.Sqrt(sq) / crater.Radius;
                sample.Crater = Mathf.Max(sample.Crater, 1f - d);
            }

            // W strefie lądowania teren jest wyrównany – nie ma tam ani doliny, ani krateru.
            float blend = SmoothStep01((Vector2.Distance(new Vector2(x, z), landingZoneCenter) - landingZoneRadius) / landingZoneBlend);
            sample.Valley *= blend;
            sample.Crater *= blend;
            return sample;
        }

        /// <summary>Czy ta mapa ma góry (duża mapa).</summary>
        public bool HasMountains => CellsX >= mountainsFromCells && CellsZ >= mountainsFromCells;

        /// <summary>Kierunek (w poziomie, od lądowania) w stronę gór; zero, gdy mapa nie ma gór.</summary>
        public Vector3 MountainDirection
        {
            get
            {
                EnsureFeatures();
                return HasMountains ? new Vector3(mountainDirection.x, 0f, mountainDirection.y) : Vector3.zero;
            }
        }

        /// <summary>Środki płaskowyżów w górach (świat) – płaskie miejsca na posterunek i wiertnię.</summary>
        public List<Vector3> PlateauCenters()
        {
            EnsureFeatures();
            var list = new List<Vector3>();
            foreach (Plateau plateau in plateaus)
                list.Add(transform.position + new Vector3(plateau.Center.x, plateau.Height, plateau.Center.y));
            return list;
        }

        /// <summary>0 = poza górami, 1 = w pełni w górach (do wyglądu i rozmieszczania).</summary>
        public float MountainFactor(float worldX, float worldZ)
        {
            EnsureFeatures();
            Vector3 origin = transform.position;
            return MountainMask(worldX - origin.x, worldZ - origin.z);
        }

        /// <summary>Wysokość terenu (świat Y) w punkcie świata (x, z).</summary>
        public float GetHeight(float worldX, float worldZ)
        {
            EnsureFeatures();
            Vector3 origin = transform.position;
            return origin.y + LocalHeight(worldX - origin.x, worldZ - origin.z);
        }

        // ---------- Wysokość terenu ----------

        private float LocalHeight(float x, float z)
        {
            float h = 0f;

            // 1. Szum: duże fale + drobniejsze nierówności
            float nx = (x + noiseOffset.x) * noiseFrequency;
            float nz = (z + noiseOffset.y) * noiseFrequency;
            h += (Mathf.PerlinNoise(nx, nz) - 0.5f) * 2f * noiseAmplitude;
            h += (Mathf.PerlinNoise(nx * 3.1f + 17.3f, nz * 3.1f + 5.7f) - 0.5f) * 0.6f * noiseAmplitude;

            // 2. Wzniesienia (krzywa dzwonowa)
            foreach (Hill hill in hills)
            {
                float d2 = (new Vector2(x, z) - hill.Center).sqrMagnitude / (hill.Radius * hill.Radius);
                if (d2 > 6f) continue; // dalej wzgórze nic nie dodaje (exp(−12)) – szybciej na dużej mapie
                h += hill.Height * Mathf.Exp(-d2 * 2f);
            }

            // 3. Dolina: kręta linia, wzdłuż niej obniżenie o łagodnych zboczach
            if (valley) h -= valleyDepth * ValleyFactor(x, z);

            // 4. Kratery: miska w środku, wał na krawędzi, łagodny zanik na zewnątrz
            foreach (Crater crater in craters)
            {
                float sq = (new Vector2(x, z) - crater.Center).sqrMagnitude;
                if (sq > crater.Radius * crater.Radius * 6.25f) continue; // poza 2,5 promienia wał już zanikł
                float d = Mathf.Sqrt(sq) / crater.Radius;
                if (d < 1f)
                {
                    float d2 = d * d;
                    h += -crater.Depth * (1f - d2) + crater.Rim * d2 * d2 * d2;
                }
                else
                {
                    float o = (d - 1f) / 0.35f;
                    h += crater.Rim * Mathf.Exp(-o * o);
                }
            }

            // 5. Góry z płaskowyżami i podjazdami (tylko duża mapa)
            if (HasMountains) h = MountainHeight(x, z, h, true);

            // 6. Strefa lądowania: w środku idealnie płasko, dalej płynne przejście
            float distanceToLanding = Vector2.Distance(new Vector2(x, z), landingZoneCenter);
            float blend = SmoothStep01((distanceToLanding - landingZoneRadius) / landingZoneBlend);
            return h * blend;
        }

        // ---------- Góry ----------

        /// <summary>Jak bardzo punkt jest w górach (0–1): pas daleko od lądowania, z falującą granicą podnóża.</summary>
        private float MountainMask(float x, float z)
        {
            if (!HasMountains) return 0f;
            Vector2 p = new Vector2(x, z) - landingZoneCenter;
            float along = Vector2.Dot(p, mountainDirection);
            float across = p.x * -mountainDirection.y + p.y * mountainDirection.x;
            // Granica podnóża nie jest prostą linią: wcina się i wybrzusza.
            along += (Mathf.PerlinNoise(across * 0.018f + mountainEdgePhase, 3.7f) - 0.5f) * 30f;
            return SmoothStep01((along - mountainStart) / Mathf.Max(1f, mountainFull - mountainStart));
        }

        /// <summary>
        /// Góry: grzbiety z szumu „ridged” (ostre granie, łagodniejsze doliny między nimi) rosnące od podnóża,
        /// a w nich płaskowyże z podjazdami w stronę bazy (nachylenie rampSlope – da się po nich budować).
        /// </summary>
        private float MountainHeight(float x, float z, float baseHeight, bool withPlateaus)
        {
            float mask = MountainMask(x, z);
            float h = baseHeight;
            if (mask > 0f)
            {
                float nx = x + noiseOffset.x * 0.37f, nz = z + noiseOffset.y * 0.37f;
                float r1 = 1f - Mathf.Abs(Mathf.PerlinNoise(nx * 0.017f, nz * 0.017f) * 2f - 1f);
                float r2 = 1f - Mathf.Abs(Mathf.PerlinNoise(nx * 0.055f + 31.7f, nz * 0.055f + 12.9f) * 2f - 1f);
                float ridge = r1 * r1 * 0.8f + r2 * r2 * 0.2f;
                // Podnóże: najpierw łagodny wał, dalej pełne granie.
                h += mask * mountainHeight * (0.32f + 0.68f * ridge * mask);
            }

            if (!withPlateaus) return h;

            foreach (Plateau plateau in plateaus)
            {
                Vector2 p = new Vector2(x, z);
                // Podjazd: odcinek od płaskowyżu do jego dolnego końca, wysokość maleje liniowo.
                Vector2 ramp = plateau.RampEnd - plateau.Center;
                float length = ramp.magnitude;
                Vector2 dir = ramp / Mathf.Max(0.01f, length);
                float s = Mathf.Clamp(Vector2.Dot(p - plateau.Center, dir), 0f, length);
                float side = Vector2.Distance(p, plateau.Center + dir * s);
                float target = plateau.Height * (1f - s / length);
                // Droga 7 m szerokości, a zbocza wykopu/nasypu tym szersze, im większa różnica wysokości
                // (ok. 1:1,6 – jak skarpa, bez pionowych ścian).
                float rampWeight = 1f - SmoothStep01((side - 3.5f) / (3f + Mathf.Abs(h - target) * 1.6f));
                if (rampWeight > 0f)
                {
                    // Na dole podjazd zlewa się z terenem (bez progu).
                    float fade = 1f - SmoothStep01((s - length * 0.85f) / (length * 0.15f));
                    h = Mathf.Lerp(h, target, rampWeight * fade);
                }

                float d = Vector2.Distance(p, plateau.Center);
                float flat = 1f - SmoothStep01((d - plateauRadius) / (plateauRadius * 0.6f + Mathf.Abs(h - plateau.Height) * 1.6f));
                if (flat > 0f) h = Mathf.Lerp(h, plateau.Height, flat);
            }

            return h;
        }

        /// <summary>Losuje kierunek gór i płaskowyże (wołane z EnsureFeatures, gdy mapa ma góry).</summary>
        private void PlaceMountains(System.Random rng, Vector2 half)
        {
            float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            plateaus.Clear();
            // Pasmo wzdłuż jednego boku mapy (lekko skośnie) – w narożniku byłoby małe.
            float angle = rng.Next(0, 4) * Mathf.PI * 0.5f + Range(-0.25f, 0.25f);
            mountainDirection = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mountainEdgePhase = Range(0f, 100f);
            if (!HasMountains) return;

            Vector2 side = new Vector2(-mountainDirection.y, mountainDirection.x);
            float spread = 1f / Mathf.Max(1, plateauCount);
            for (int i = 0; i < plateauCount; i++)
            {
                for (int attempt = 0; attempt < 40; attempt++)
                {
                    // Płaskowyże rozłożone wzdłuż pasma, na pierwszych grzbietach (nie na samym końcu mapy).
                    float lateral = Mathf.Lerp(-70f, 70f, (i + 0.5f) * spread) + Range(-12f, 12f);
                    // Na pierwszych grzbietach, tuż za podnóżem – podjazd krótki, a dalej w górę są już tylko granie.
                    Vector2 center = landingZoneCenter + mountainDirection * Range(mountainFull - 8f, mountainFull + 4f) + side * lateral;
                    float margin = plateauRadius * 2f + 4f;
                    if (Mathf.Abs(center.x) > half.x - margin || Mathf.Abs(center.y) > half.y - margin) continue;
                    bool tooClose = false;
                    foreach (Plateau other in plateaus) tooClose |= Vector2.Distance(other.Center, center) < plateauRadius * 5f;
                    if (tooClose || MountainMask(center.x, center.y) < 0.4f) continue;

                    // Wysokość płaskowyżu: część wysokości gór w tym miejscu, 5–9 m (podjazd ok. 30–55 m).
                    float height = Mathf.Clamp(MountainHeight(center.x, center.y, 0f, false) * 0.75f, 5f, 9f);
                    Vector2 toBase = (landingZoneCenter - center).normalized;
                    Vector2 rampEnd = center + toBase * (plateauRadius + height / rampSlope);
                    plateaus.Add(new Plateau { Center = center, Height = height, RampEnd = rampEnd });
                    break;
                }
            }
        }

        /// <summary>Jak głęboko w dolinie jest punkt (0 = poza, 1 = środek dna).</summary>
        private float ValleyFactor(float x, float z)
        {
            float cos = Mathf.Cos(valleyAngle), sin = Mathf.Sin(valleyAngle);
            float along = x * cos + z * sin;
            float across = -x * sin + z * cos;
            float centerLine = valleyOffset + valleyMeander * Mathf.Sin(along * 0.08f + valleyPhase);
            float t = 1f - Mathf.Clamp01(Mathf.Abs(across - centerLine) / valleyHalfWidth);
            return SmoothStep01(t);
        }

        private static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        /// <summary>
        /// Losuje położenie wzgórz, kraterów i doliny z ziarna (zawsze tak samo dla tego samego ziarna).
        /// Gwarancje każdej mapy (żeby dało się przeżyć start):
        ///  - płaska strefa lądowania w środku (rakieta, pierwsze moduły),
        ///  - dolina (woda – ekstraktor) blisko bazy: oś doliny 25–40 m od środka,
        ///  - co najmniej 2 wzgórza w odległości ok. 25–45 m (panele słoneczne, wiatraki),
        ///  - co najmniej 2 kratery w odległości ok. 30–60 m, promień od 5 m (kopalnia),
        /// a reszta wzgórz i kraterów (ich liczba też trochę się zmienia) – gdziekolwiek na mapie.
        /// </summary>
        private void EnsureFeatures()
        {
            if (featuresReady && featuresSeed == Seed) return;
            featuresReady = true;
            featuresSeed = Seed;

            // System.Random z ziarnem – nie rusza globalnego UnityEngine.Random.
            var rng = new System.Random(Seed);
            float Range(float min, float max) => min + (float)rng.NextDouble() * (max - min);
            Vector2 OnRing(float min, float max, float angle) => landingZoneCenter + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Range(min, max);

            Vector2 half = SizeWorld * 0.5f;
            float keepOut = landingZoneRadius + landingZoneBlend * 0.5f;
            noiseOffset = new Vector2(Range(0f, 1000f), Range(0f, 1000f));
            // Większa mapa = więcej wzgórz i kraterów (gęstość jak na mapie 192 m).
            float areaFactor = SizeWorld.x * SizeWorld.y / (192f * 192f);
            // Góry z osobnego generatora liczb – mapy 192 m (stare zapisy) wyglądają dokładnie jak dawniej.
            PlaceMountains(new System.Random(Seed * 31 + 7), half);

            // 1. Dolina z wodą: losowy kierunek i strona, ale zawsze blisko bazy (omija strefę lądowania).
            valleyAngle = Range(0f, Mathf.PI);
            float side = rng.NextDouble() < 0.5 ? -1f : 1f;
            float minOffset = keepOut + valleyHalfWidth * 0.5f + valleyMeander * 0.5f;
            valleyOffset = side * Range(minOffset, minOffset + 10f);
            valleyPhase = Range(0f, Mathf.PI * 2f);
            bool InValley(Vector2 p, float margin) => valley && (ValleyFactor(p.x, p.y) > 0.05f || ValleyFactorAround(p, margin));

            // 2. Wzgórza: dwa blisko bazy (w różnych kierunkach, poza doliną), reszta gdziekolwiek.
            hills.Clear();
            int totalHills = Mathf.Max(2, Mathf.RoundToInt(hillCount * areaFactor) + rng.Next(-1, 3));
            float firstAngle = Range(0f, Mathf.PI * 2f);
            for (int i = 0; i < 2; i++)
            {
                for (int attempt = 0; attempt < 60; attempt++)
                {
                    float radius = Range(hillRadius.x, Mathf.Lerp(hillRadius.x, hillRadius.y, 0.7f));
                    float angle = firstAngle + i * Mathf.PI * Range(0.6f, 1.4f) + Range(-0.4f, 0.4f) + attempt * 0.37f;
                    Vector2 center = OnRing(keepOut + radius * 0.6f + 4f, keepOut + radius * 0.6f + 22f, angle);
                    if (InValley(center, radius * 0.6f) || IsFarOutside(center, half, radius)) continue;
                    hills.Add(new Hill { Center = center, Radius = radius, Height = Range(Mathf.Lerp(hillHeight.x, hillHeight.y, 0.3f), hillHeight.y) });
                    break;
                }
            }

            for (int attempt = 0; attempt < 200 && hills.Count < totalHills; attempt++)
            {
                var hill = new Hill
                {
                    Center = new Vector2(Range(-half.x, half.x), Range(-half.y, half.y)),
                    Radius = Range(hillRadius.x, hillRadius.y),
                    Height = Range(hillHeight.x, hillHeight.y)
                };
                if (Vector2.Distance(hill.Center, landingZoneCenter) > keepOut + hill.Radius * 0.5f) hills.Add(hill);
            }

            // 3. Kratery: dwa w zasięgu (pod kopalnię – nie za małe, poza doliną i wzgórzami), reszta gdziekolwiek.
            craters.Clear();
            int totalCraters = Mathf.Max(2, Mathf.RoundToInt(craterCount * areaFactor) + rng.Next(-2, 3));
            for (int i = 0; i < 2; i++)
            {
                for (int attempt = 0; attempt < 120; attempt++)
                {
                    float radius = Range(Mathf.Max(5f, craterRadius.x), Mathf.Max(5.5f, craterRadius.y * 0.8f));
                    Vector2 center = OnRing(keepOut + radius * 1.4f + 2f, keepOut + radius * 1.4f + 26f, Range(0f, Mathf.PI * 2f));
                    if (!CraterFits(center, radius, half) || InValley(center, radius)) continue;
                    craters.Add(NewCrater(center, radius));
                    break;
                }
            }

            for (int attempt = 0; attempt < 400 && craters.Count < totalCraters; attempt++)
            {
                float radius = Range(craterRadius.x, craterRadius.y);
                Vector2 center = new Vector2(Range(-half.x, half.x), Range(-half.y, half.y));
                if (CraterFits(center, radius, half)) craters.Add(NewCrater(center, radius));
            }

            bool CraterFits(Vector2 center, float radius, Vector2 mapHalf)
            {
                // Krater nie może zahaczać o strefę lądowania ani mocno nachodzić na inny krater czy bliskie wzgórze.
                if (Vector2.Distance(center, landingZoneCenter) <= keepOut + radius * 1.4f) return false;
                if (IsFarOutside(center, mapHalf, radius)) return false;
                // W górach kraterów nie ma (granie i płaskowyże zostają czytelne).
                if (MountainMask(center.x, center.y) > 0.1f) return false;
                // Krater nie przecina doliny (woda zostaje dostępna na całej długości).
                if (InValley(center, radius * 0.9f)) return false;
                foreach (Crater other in craters)
                {
                    if (Vector2.Distance(center, other.Center) < (radius + other.Radius) * 0.8f) return false;
                }

                for (int h = 0; h < Mathf.Min(2, hills.Count); h++)
                {
                    if (Vector2.Distance(center, hills[h].Center) < (radius + hills[h].Radius) * 0.7f) return false;
                }

                return true;
            }
        }

        private Crater NewCrater(Vector2 center, float radius) => new Crater
        {
            Center = center, Radius = radius, Depth = radius * craterDepthRatio, Rim = radius * craterRimRatio
        };

        /// <summary>Czy w promieniu wokół punktu jest dno doliny (żeby wzgórze/krater nie zasypał wody).</summary>
        private bool ValleyFactorAround(Vector2 p, float radius)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.PI * 2f * i / 8f;
                Vector2 q = p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius;
                if (ValleyFactor(q.x, q.y) > 0.05f) return true;
            }

            return false;
        }

        /// <summary>Czy obiekt wychodzi poza mapę (z zapasem).</summary>
        private static bool IsFarOutside(Vector2 center, Vector2 half, float radius) =>
            Mathf.Abs(center.x) > half.x - radius * 0.5f || Mathf.Abs(center.y) > half.y - radius * 0.5f;

        // ---------- Budowa siatki (mesh) ----------

        private void Rebuild()
        {
            needsRebuild = false;
            EnsureFeatures();
            builtSeed = Seed;

            // Siatka jest w metrach, więc obiekt nie może być skalowany.
            transform.localScale = Vector3.one;

            if (mesh == null)
            {
                // HideAndDontSave: siatka żyje tylko w pamięci, nie zapisuje się w scenie.
                mesh = new Mesh { name = "MarsTerrain", hideFlags = HideFlags.HideAndDontSave };
            }

            BuildMesh(mesh);
            GetComponent<MeshFilter>().sharedMesh = mesh;

            // Collider do klikania w teren (kamera, a w kroku 2 – stawianie budynków).
            var meshCollider = GetComponent<MeshCollider>();
            if (meshCollider != null)
            {
                meshCollider.sharedMesh = null; // wymusza odświeżenie kolizji
                meshCollider.sharedMesh = mesh;
            }

            ApplyGridTexture();
        }

        /// <summary>Wysokości w narożnikach pól (do siatki i do tekstury całej mapy).</summary>
        private float[] vertexHeights;

        private void BuildMesh(Mesh target)
        {
            int vertsX = CellsX + 1;
            int vertsZ = CellsZ + 1;
            Vector2 half = SizeWorld * 0.5f;

            vertexHeights = new float[vertsX * vertsZ];
            for (int j = 0; j < vertsZ; j++)
            {
                for (int i = 0; i < vertsX; i++)
                {
                    vertexHeights[j * vertsX + i] = LocalHeight(i * cellSize - half.x, j * cellSize - half.y);
                }
            }

            // Gładka powierzchnia: wierzchołki wspólne dla sąsiednich pól, normalne z różnic wysokości
            // (łagodne wzgórza zamiast kanciastych ścianek). UV = cała mapa 0..1 (tekstura całej mapy),
            // drobna tekstura ziarna powtarza się przez tiling materiału.
            int vertexCount = vertsX * vertsZ;
            var vertices = new Vector3[vertexCount];
            var normals = new Vector3[vertexCount];
            var uvs = new Vector2[vertexCount];
            for (int j = 0; j < vertsZ; j++)
            {
                for (int i = 0; i < vertsX; i++)
                {
                    int k = j * vertsX + i;
                    vertices[k] = new Vector3(i * cellSize - half.x, vertexHeights[k], j * cellSize - half.y);
                    uvs[k] = new Vector2((float)i / CellsX, (float)j / CellsZ);
                    float hl = vertexHeights[j * vertsX + Mathf.Max(0, i - 1)];
                    float hr = vertexHeights[j * vertsX + Mathf.Min(CellsX, i + 1)];
                    float hd = vertexHeights[Mathf.Max(0, j - 1) * vertsX + i];
                    float hu = vertexHeights[Mathf.Min(CellsZ, j + 1) * vertsX + i];
                    normals[k] = new Vector3(hl - hr, 2f * cellSize, hd - hu).normalized;
                }
            }

            var triangles = new int[CellsX * CellsZ * 6];
            int t = 0;
            for (int j = 0; j < CellsZ; j++)
            {
                for (int i = 0; i < CellsX; i++)
                {
                    int a = j * vertsX + i, b = a + 1, c = a + vertsX, d = c + 1;
                    triangles[t++] = a; triangles[t++] = c; triangles[t++] = b;
                    triangles[t++] = b; triangles[t++] = c; triangles[t++] = d;
                }
            }

            target.Clear();
            target.indexFormat = vertexCount > 65535
                ? UnityEngine.Rendering.IndexFormat.UInt32
                : UnityEngine.Rendering.IndexFormat.UInt16;
            target.vertices = vertices;
            target.normals = normals;
            target.uv = uvs;
            target.triangles = triangles;
            target.RecalculateTangents(); // potrzebne do normal map
            target.RecalculateBounds();
        }

        /// <summary>Wysokość z siatki narożników (interpolacja dwuliniowa) – szybka, do tekstury całej mapy.</summary>
        private float GridHeight(float x, float z)
        {
            Vector2 half = SizeWorld * 0.5f;
            float fx = Mathf.Clamp((x + half.x) / cellSize, 0f, CellsX - 0.001f);
            float fz = Mathf.Clamp((z + half.y) / cellSize, 0f, CellsZ - 0.001f);
            int i = (int)fx, j = (int)fz;
            float tx = fx - i, tz = fz - j;
            int vertsX = CellsX + 1;
            float h00 = vertexHeights[j * vertsX + i], h10 = vertexHeights[j * vertsX + i + 1];
            float h01 = vertexHeights[(j + 1) * vertsX + i], h11 = vertexHeights[(j + 1) * vertsX + i + 1];
            return Mathf.Lerp(Mathf.Lerp(h00, h10, tx), Mathf.Lerp(h01, h11, tx), tz);
        }

        private void ApplyGridTexture()
        {
            // Tworzymy od nowa, bo w Inspectorze mogły się zmienić kolory albo ustawienia.
            DestroySafe(cellTexture);
            DestroySafe(normalTexture);
            DestroySafe(macroTexture);
            DestroySafe(macroNormalTexture);
            // Zdjęciowy detal (PBR) ma pierwszeństwo; generowany zostaje jako zapas, gdy pola są puste.
            bool photoDetail = detailAlbedoTexture != null && detailNormalTexture != null;
            if (!photoDetail) CreateDetailTextures(out cellTexture, out normalTexture);
            CreateMacroTextures(out macroTexture, out macroNormalTexture);

            // MaterialPropertyBlock zmienia wygląd tylko tego obiektu, bez kopiowania materiału.
            // Materiał terenu musi mieć włączone „Detail inputs” (słowo kluczowe _DETAIL_MULX2) –
            // ustawia to menu Mars Colony → Grafika: realistyczny wygląd.
            propertyBlock ??= new MaterialPropertyBlock();
            var meshRenderer = GetComponent<MeshRenderer>();
            meshRenderer.GetPropertyBlock(propertyBlock);
            propertyBlock.SetTexture("_BaseMap", macroTexture);
            propertyBlock.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, 0f));
            propertyBlock.SetTexture("_BumpMap", macroNormalTexture);
            propertyBlock.SetFloat("_BumpScale", 1f);
            propertyBlock.SetColor("_BaseColor", Color.white); // kolor gruntu jest już w teksturze
            Vector2 size = SizeWorld;
            propertyBlock.SetTexture("_DetailAlbedoMap", photoDetail ? detailAlbedoTexture : cellTexture);
            propertyBlock.SetTexture("_DetailNormalMap", photoDetail ? detailNormalTexture : normalTexture);
            propertyBlock.SetVector("_DetailAlbedoMap_ST", new Vector4(size.x / detailTileMeters, size.y / detailTileMeters, 0f, 0f));
            propertyBlock.SetFloat("_DetailNormalMapScale", photoDetail ? detailNormalStrength : 1f);
            propertyBlock.SetFloat("_DetailAlbedoMapScale", 1f);
            meshRenderer.SetPropertyBlock(propertyBlock);
        }

        // ---------- Tekstura całej mapy ----------

        /// <summary>
        /// Tekstura całej mapy liczona z rzeźby terenu (jak zdjęcie z orbity):
        ///  - jasny pył i rdzawy regolit w dużych plamach, miejscami mocno utleniony grunt,
        ///  - ciemny bazaltowy piasek na dnie doliny, w kraterach i w smugach nawianych wiatrem,
        ///  - skała z warstwami na stromych zboczach,
        ///  - jasne promienie wyrzutów wokół kraterów,
        ///  - przyciemnienie w zagłębieniach i jaśniejsze grzbiety (okluzja wypalona w kolorze).
        /// Normal map dokłada drobną rzeźbę (głazy, spękania), mocniejszą na skałach niż na pyle.
        /// </summary>
        private void CreateMacroTextures(out Texture2D albedo, out Texture2D normal)
        {
            // Telefon i przeglądarka: mniejsza tekstura (4× mniej pamięci i szybsze generowanie przy starcie).
            bool light = Application.isMobilePlatform || Application.platform == RuntimePlatform.WebGLPlayer;
            // Rozmiar jak na małej mapie także na mapie 384 m (większa tekstura = kilka sekund dłuższy start);
            // drobną fakturę i tak daje nakładana tekstura detalu.
            int requested = light ? Mathf.Min(macroTextureSize, 512) : macroTextureSize;
            int size = Mathf.Clamp(Mathf.ClosestPowerOfTwo(requested), 128, 2048);
            Vector2 world = SizeWorld;
            Vector2 half = world * 0.5f;
            float sx = world.x / size, sz = world.y / size;
            var colors = new Color32[size * size];
            var relief = new float[size * size];
            var rng = new System.Random(Seed * 13 + 3);
            float o1 = (float)rng.NextDouble() * 500f, o2 = (float)rng.NextDouble() * 500f, o3 = (float)rng.NextDouble() * 500f;
            float o4 = (float)rng.NextDouble() * 500f;
            int crackSeed = Seed * 7 + 11;
            Color bedrock = new Color(0.78f, 0.62f, 0.47f).linear;
            float windAngle = (float)rng.NextDouble() * Mathf.PI;
            float wc = Mathf.Cos(windAngle), ws = Mathf.Sin(windAngle);

            Color dust = dustColor.linear, regolith = regolithColor.linear, dark = darkSandColor.linear;
            Color rock = rockColor.linear, oxide = oxideColor.linear;

            // 1. Cechy zmieniające się łagodnie liczymy raz na narożnik pola (193×193), potem interpolujemy –
            //    dużo szybciej niż dla każdego piksela (ważne w przeglądarce i na telefonie).
            int vx = CellsX + 1, vz = CellsZ + 1;
            var vSlope = new float[vx * vz];
            var vCavity = new float[vx * vz];
            var vDark = new float[vx * vz];
            var vEjecta = new float[vx * vz];
            float H(int i, int j) => vertexHeights[Mathf.Clamp(j, 0, CellsZ) * vx + Mathf.Clamp(i, 0, CellsX)];
            for (int j = 0; j < vz; j++)
            {
                for (int i = 0; i < vx; i++)
                {
                    int k = j * vx + i;
                    float h = vertexHeights[k];
                    float hx1 = H(i + 1, j), hx0 = H(i - 1, j), hz1 = H(i, j + 1), hz0 = H(i, j - 1);
                    vSlope[k] = new Vector2(hx1 - hx0, hz1 - hz0).magnitude / (2f * cellSize);
                    float near = (hx1 + hx0 + hz1 + hz0) * 0.25f - h;
                    float far = (H(i + 4, j) + H(i - 4, j) + H(i, j + 4) + H(i, j - 4)) * 0.25f - h;
                    vCavity[k] = Mathf.Clamp(near * 3f + far * 0.6f, -1f, 1f);

                    float px = i * cellSize - half.x, z = j * cellSize - half.y;
                    TerrainSample features = Sample(px + transform.position.x, z + transform.position.z);
                    vDark[k] = Mathf.Max(features.Valley * 0.8f, Smooth(0.45f, 0.9f, features.Crater) * 0.55f);

                    // Wyrzuty krateru: jasne promienie tuż za wałem.
                    float ejecta = 0f;
                    for (int c = 0; c < craters.Count; c++)
                    {
                        Crater crater = craters[c];
                        Vector2 delta = new Vector2(px, z) - crater.Center;
                        float sq = delta.sqrMagnitude, r2 = crater.Radius * crater.Radius;
                        if (sq > r2 * 5.3f || sq < r2 * 0.72f) continue; // szybki test przed pierwiastkiem
                        float d = Mathf.Sqrt(sq) / crater.Radius;
                        if (d < 0.85f || d > 2.3f) continue;
                        Vector2 dir = delta / Mathf.Max(0.001f, delta.magnitude);
                        float rays = Mathf.PerlinNoise(dir.x * 3f + c * 7.3f, dir.y * 3f + c * 3.1f);
                        rays = Mathf.Pow(Mathf.Clamp01(rays * 1.4f - 0.2f), 2f);
                        ejecta = Mathf.Max(ejecta, rays * (1f - Smooth(1f, 2.3f, d)) * 0.55f);
                    }

                    vEjecta[k] = ejecta;
                }
            }

            // 2. Każdy piksel: interpolacja cech + szumy (plamy, smugi wiatru, drobna zmienność).
            Color dustBright = dust * 1.12f;
            for (int y = 0; y < size; y++)
            {
                float z = (y + 0.5f) * sz - half.y;
                float fz = Mathf.Clamp((z + half.y) / cellSize, 0f, CellsZ - 0.001f);
                int j0 = (int)fz;
                float tz = fz - j0;
                for (int x = 0; x < size; x++)
                {
                    float px = (x + 0.5f) * sx - half.x;
                    float fx = Mathf.Clamp((px + half.x) / cellSize, 0f, CellsX - 0.001f);
                    int i0 = (int)fx;
                    float tx = fx - i0;
                    int k00 = j0 * vx + i0, k10 = k00 + 1, k01 = k00 + vx, k11 = k01 + 1;
                    float Bi(float[] a) => (a[k00] * (1f - tx) + a[k10] * tx) * (1f - tz) + (a[k01] * (1f - tx) + a[k11] * tx) * tz;

                    float h = Bi(vertexHeights);
                    float slope = Bi(vSlope);
                    float cavity = Bi(vCavity);

                    float n1 = Fbm(px * 0.012f + o1, z * 0.012f + o1, 2);
                    float n2 = Fbm(px * 0.05f + o2, z * 0.05f + o2, 2);
                    float n3 = Fbm(px * 0.35f + o3, z * 0.35f + o3, 2);
                    float wu = px * wc + z * ws, wv = -px * ws + z * wc;
                    float streak = Mathf.PerlinNoise(wu * 0.015f + o2, wv * 0.12f + o1);

                    Color c = Color.Lerp(regolith, dust, Smooth(0.4f, 0.62f, n1));
                    c = Color.Lerp(c, oxide, Smooth(0.6f, 0.8f, n2) * 0.45f);

                    // Ciemny piasek: dolina, dno kraterów, smugi wiatru.
                    float darkAmount = Mathf.Max(Bi(vDark), Smooth(0.62f, 0.85f, streak) * Smooth(0.55f, 0.3f, n1) * 0.7f);
                    c = Color.Lerp(c, dark, darkAmount);

                    // Zmarszczki wiatru (fale co ok. 1,6 m w poprzek wiatru) – wyraźne na ciemnym piasku.
                    float ripple = 0.5f + 0.5f * Mathf.Sin(wu * 3.9f + n2 * 9f);
                    c *= 1f - ripple * (0.03f + darkAmount * 0.09f);
                    c = Color.Lerp(c, dustBright, Bi(vEjecta));

                    // Skała macierzysta: jasne płyty z pęknięciami w płatach na płaskim terenie.
                    float flat = 1f - Smooth(0.08f, 0.25f, slope);
                    float bedrockAmount = Smooth(0.54f, 0.6f, Fbm(px * 0.03f + o4, z * 0.03f + o4, 2)) * flat * (1f - darkAmount);
                    float crack = 0f;
                    if (bedrockAmount > 0.001f)
                    {
                        float edge = CellEdge(px / 2.2f, z / 2.2f, crackSeed, out float cellTone);
                        crack = 1f - Smooth(0.02f, 0.08f, edge);
                        Color slab = bedrock * (0.94f + cellTone * 0.1f) * (0.94f + 0.12f * n3);
                        // Płyty skalne delikatnie (zdjęciowy detal i tak daje fakturę) – wyraźne, ale cienkie pęknięcia.
                        c = Color.Lerp(c, slab, bedrockAmount * 0.5f);
                        c *= 1f - crack * 0.3f * bedrockAmount;
                    }

                    // Skała na stromych zboczach – z warstwami osadów.
                    float rockAmount = Smooth(0.28f, 0.7f, slope);
                    float strata = 0.9f + 0.1f * Mathf.Sin(h * 6f + n2 * 4f);
                    c = Color.Lerp(c, rock * strata, rockAmount);

                    // Drobna zmienność i okluzja (zagłębienia ciemniej, grzbiety jaśniej).
                    c *= 0.96f + 0.08f * n3;
                    c *= 1f - Mathf.Clamp01(cavity) * 0.45f * cavityStrength + Mathf.Clamp01(-cavity) * 0.12f * cavityStrength;

                    int idx = y * size + x;
                    colors[idx] = new Color32(
                        (byte)Mathf.Clamp(Mathf.LinearToGammaSpace(c.r) * 255f, 0f, 255f),
                        (byte)Mathf.Clamp(Mathf.LinearToGammaSpace(c.g) * 255f, 0f, 255f),
                        (byte)Mathf.Clamp(Mathf.LinearToGammaSpace(c.b) * 255f, 0f, 255f), 255);
                    // Drobna rzeźba: głazy i spękania na skałach, łagodne fałdki na pyle.
                    relief[idx] = n3 * (0.06f + rockAmount * 0.3f) + Mathf.PerlinNoise(px * 1.1f + o1, z * 1.1f + o2) * (0.04f + rockAmount * 0.18f)
                                  + ripple * (0.025f + darkAmount * 0.05f) * (1f - rockAmount)
                                  + bedrockAmount * (0.08f - crack * 0.12f);
                }
            }

            var normals = new Color32[size * size];
            float strength = 4f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float hl = relief[y * size + Mathf.Max(0, x - 1)], hr = relief[y * size + Mathf.Min(size - 1, x + 1)];
                    float hd = relief[Mathf.Max(0, y - 1) * size + x], hu = relief[Mathf.Min(size - 1, y + 1) * size + x];
                    var n = new Vector3((hl - hr) * strength, (hd - hu) * strength, 1f).normalized;
                    normals[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            albedo = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "MarsMacro",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            albedo.SetPixels32(colors);
            albedo.Apply(true, true);

            normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "MarsMacroNormal",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            normal.SetPixels32(normals);
            normal.Apply(true, true);
        }

        /// <summary>
        /// Komórki Woronoja (płyty skalne): zwraca odległość od krawędzi płyty (0 = na pęknięciu)
        /// i jasność płyty (0..1, inna dla każdej komórki).
        /// </summary>
        private static float CellEdge(float x, float z, int cellSeed, out float tone)
        {
            int ix = Mathf.FloorToInt(x), iz = Mathf.FloorToInt(z);
            float f1 = float.MaxValue, f2 = float.MaxValue;
            int bestX = 0, bestZ = 0;
            for (int dz = -1; dz <= 1; dz++)
            {
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = ix + dx, cz = iz + dz;
                    float jx = cx + TileableNoise.Hash(cx, cz, cellSeed), jz = cz + TileableNoise.Hash(cx, cz, cellSeed + 1);
                    float d = (jx - x) * (jx - x) + (jz - z) * (jz - z);
                    if (d < f1)
                    {
                        f2 = f1;
                        f1 = d;
                        bestX = cx;
                        bestZ = cz;
                    }
                    else if (d < f2)
                    {
                        f2 = d;
                    }
                }
            }

            tone = TileableNoise.Hash(bestX, bestZ, cellSeed + 2);
            return Mathf.Sqrt(f2) - Mathf.Sqrt(f1);
        }

        private static float Fbm(float x, float z, int octaves)
        {
            float sum = 0f, amplitude = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                sum += Mathf.PerlinNoise(x, z) * amplitude;
                norm += amplitude;
                x = x * 2.03f + 17.1f;
                z = z * 2.03f + 9.7f;
                amplitude *= 0.5f;
            }

            return sum / norm;
        }

        private static float Smooth(float from, float to, float value) => SmoothStep01((value - from) / (to - from));

        // ---------- Drobna tekstura (ziarno, kamyki, zmarszczki wiatru) ----------

        /// <summary>
        /// Drobna tekstura nakładana na całą mapę (powtarza się bez szwów co detailTileMeters): neutralnie szara
        /// (mnoży kolor tekstury mapy – 0,5 = bez zmiany), z ziarnem, zmarszczkami wiatru i kamykami,
        /// plus normal map z tej samej „wysokości”.
        /// </summary>
        private void CreateDetailTextures(out Texture2D albedo, out Texture2D normal)
        {
            int size = Mathf.Clamp(Mathf.ClosestPowerOfTwo(detailTextureSize), 64, 1024);
            var height = new float[size * size];
            var tone = new float[size * size];
            var pebble = new float[size * size];
            float inv = 1f / size;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x * inv, v = y * inv;
                    float patches = TileableNoise.Fbm(u * 4f, v * 4f, 4, 4, seed);
                    float ripples = TileableNoise.Value(u * 6f, v * 48f, 48, seed + 101) * 0.5f
                                    + TileableNoise.Value(u * 3f, v * 24f, 24, seed + 103) * 0.5f;
                    float grain = TileableNoise.Value(x * 0.5f, y * 0.5f, size / 2, seed + 107);
                    int i = y * size + x;
                    height[i] = patches * 0.12f + ripples * 0.4f + grain * 0.3f;
                    tone[i] = (patches - 0.5f) * 0.5f + (grain - 0.5f) * 0.6f;
                }
            }

            var rng = new System.Random(Seed * 31 + 7);
            for (int p = 0; p < pebbleCount; p++)
            {
                float cx = (float)rng.NextDouble() * size, cy = (float)rng.NextDouble() * size;
                float radius = Mathf.Lerp(1.5f, 7f, Mathf.Pow((float)rng.NextDouble(), 2.5f)) * size / 512f;
                float shade = (float)rng.NextDouble();
                int r = Mathf.CeilToInt(radius) + 1;
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        float d = Mathf.Sqrt(dx * dx + dy * dy) / radius;
                        if (d >= 1f) continue;
                        int px = TileableNoise.Mod(Mathf.FloorToInt(cx) + dx, size);
                        int py = TileableNoise.Mod(Mathf.FloorToInt(cy) + dy, size);
                        int i = py * size + px;
                        float dome = Mathf.Sqrt(1f - d * d);
                        height[i] = Mathf.Max(height[i], 0.7f + dome * 0.6f);
                        pebble[i] = Mathf.Max(pebble[i], Mathf.Clamp01(1.3f - d) * (0.5f + shade * 0.5f));
                    }
                }
            }

            var colors = new Color32[size * size];
            var normals = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int i = y * size + x;
                    // 0,5 = neutralnie; kamyki ciemniejsze (bazalt), z jaśniejszym szczytem.
                    float value = 0.5f + tone[i] * 0.07f;
                    value = Mathf.Lerp(value, 0.36f + 0.2f * TileableNoise.Hash(Mathf.FloorToInt(x / 6f), Mathf.FloorToInt(y / 6f), seed), pebble[i] * 0.8f);
                    byte b = (byte)Mathf.Clamp(Mathf.RoundToInt(value * 255f), 0, 255);
                    colors[i] = new Color32(b, b, b, 255);

                    float hl = height[y * size + TileableNoise.Mod(x - 1, size)];
                    float hr = height[y * size + TileableNoise.Mod(x + 1, size)];
                    float hd = height[TileableNoise.Mod(y - 1, size) * size + x];
                    float hu = height[TileableNoise.Mod(y + 1, size) * size + x];
                    var n = new Vector3((hl - hr) * bumpStrength * size / 128f, (hd - hu) * bumpStrength * size / 128f, 1f).normalized;
                    normals[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            }

            albedo = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "MarsGroundDetail",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            albedo.SetPixels32(colors);
            albedo.Apply(true, true);

            normal = new Texture2D(size, size, TextureFormat.RGBA32, true, true)
            {
                name = "MarsGroundDetailNormal",
                hideFlags = HideFlags.HideAndDontSave,
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };
            normal.SetPixels32(normals);
            normal.Apply(true, true);
        }

        private static void DestroySafe(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying) Destroy(obj);
            else DestroyImmediate(obj);
        }
    }
}
