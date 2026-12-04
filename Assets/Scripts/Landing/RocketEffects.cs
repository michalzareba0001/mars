using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.CameraControl;
using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>
    /// Efekty rakiet (statki z dostawami i pierwsza rakieta): silniki (RocketExhaust), fala uderzeniowa pyłu
    /// przy przyziemieniu, eksplozja przy katastrofie, wstrząs kamery i dźwięki.
    ///
    /// Wszystko z cząsteczek tworzonych w kodzie, liczonych w czasie niezależnym od pauzy (animacje lądowania
    /// też idą w czasie rzeczywistym). Liczby cząsteczek są umiarkowane – działa na telefonie i w przeglądarce.
    /// </summary>
    public class RocketEffects : MonoBehaviour
    {
        [Tooltip("Materiał ognia: miękka plama, mieszanie addytywne (świeci)")]
        [SerializeField] private Material fireMaterial;
        [Tooltip("Materiał pyłu i dymu: miękka plama, przezroczysta")]
        [SerializeField] private Material dustMaterial;
        [SerializeField] private BuildGrid grid;
        [SerializeField] private IsometricCameraController cameraController;

        [Header("Kolory")]
        [SerializeField] private Color dustColor = new Color(0.88f, 0.7f, 0.54f, 0.32f);
        [SerializeField] private Color smokeColor = new Color(0.16f, 0.14f, 0.13f, 0.6f);

        public Material FireMaterial => fireMaterial;
        public Material DustMaterial => dustMaterial;
        public Color DustColor => dustColor;

        /// <summary>Wysokość gruntu pod punktem (gdy nie ma siatki – 0).</summary>
        public float GroundHeight(Vector3 point) => grid != null ? grid.SurfaceHeight(point.x, point.z) : 0f;

        /// <summary>Dołącza silniki do rakiety (model z trzema dyszami pod spodem).</summary>
        public RocketExhaust AttachExhaust(GameObject rocket)
        {
            var exhaust = rocket.GetComponent<RocketExhaust>();
            if (exhaust == null) exhaust = rocket.AddComponent<RocketExhaust>();
            exhaust.Init(this);
            return exhaust;
        }

        public void Shake(float amplitude, float seconds)
        {
            if (cameraController != null) cameraController.Shake(amplitude, seconds);
        }

        // ---------- Fala uderzeniowa ----------

        /// <summary>
        /// Przyziemienie (albo start): pierścień pyłu rozchodzi się szybko na boki i wolno opada,
        /// a nad miejscem wznosi się chmura. strength 1 = zwykłe lądowanie.
        /// </summary>
        public void Shockwave(Vector3 point, float strength)
        {
            point.y = GroundHeight(point) + 0.3f;
            var root = new GameObject("Fala uderzeniowa");
            root.transform.position = point;

            // Pierścień przy ziemi – szybko na boki, hamowany (kłębi się na brzegu).
            ParticleSystem ring = CreateSystem("Ring", root.transform, dustMaterial, false, 600);
            var main = ring.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(4f * strength, 8f * strength);
            main.startSpeed = 0f;
            main.startColor = dustColor;
            main.gravityModifier = -0.01f;
            var shape = ring.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 2.5f;
            shape.radiusThickness = 0f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            var velocity = ring.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(12f * strength, 22f * strength);
            // x, y i z muszą być w tym samym trybie (dwie stałe).
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.3f, 1.2f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var limit = ring.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1.5f;
            limit.dampen = 0.12f;
            Burst(ring, Mathf.RoundToInt(180 * strength));
            SizeGrow(ring, 0.6f, 2.4f);
            FadeInOut(ring, 0.05f);

            // Chmura nad miejscem – wolno rośnie i się wznosi.
            ParticleSystem cloud = CreateSystem("Cloud", root.transform, dustMaterial, false, 160);
            main = cloud.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(4f * strength, 7f * strength);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 4f);
            main.startColor = new Color(dustColor.r, dustColor.g, dustColor.b, dustColor.a * 0.8f);
            main.gravityModifier = -0.03f;
            shape = cloud.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 3f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            Burst(cloud, Mathf.RoundToInt(30 * strength));
            SizeGrow(cloud, 0.7f, 2.2f);
            FadeInOut(cloud, 0.1f);

            // Rozbłysk ognia po gruncie w chwili przyziemienia (silniki tuż nad ziemią).
            ParticleSystem flash = CreateSystem("Fire Flash", root.transform, fireMaterial, false, 200);
            main = flash.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.9f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 5f);
            main.startSpeed = 0f;
            main.startColor = new Color(1f, 0.7f, 0.35f, 1f);
            shape = flash.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.5f;
            shape.rotation = new Vector3(90f, 0f, 0f);
            velocity = flash.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(10f * strength, 18f * strength);
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0.2f, 1f);
            velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            Burst(flash, Mathf.RoundToInt(90 * strength));
            FireColors(flash);
            SizeGrow(flash, 0.8f, 1.6f);

            Destroy(root, 9f);
        }

        // ---------- Eksplozja ----------

        /// <summary>
        /// Katastrofa: kula ognia, iskry i odłamki, błysk, potem płonący wrak i słup czarnego dymu.
        /// burning = miejsce, gdzie płonie (wrak) – ogień i dym zostają na kilkadziesiąt sekund.
        /// </summary>
        public void Explosion(Vector3 point, Vector3 burningArea)
        {
            var root = new GameObject("Eksplozja");
            root.transform.position = point;

            // Kula ognia
            ParticleSystem fireball = CreateSystem("Fireball", root.transform, fireMaterial, false, 200);
            var main = fireball.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.7f, 1.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(4f, 9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 13f);
            main.startColor = new Color(1f, 0.75f, 0.4f, 1f);
            main.gravityModifier = -0.15f;
            var shape = fireball.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 2.5f;
            var limit = fireball.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 2f;
            limit.dampen = 0.15f;
            Burst(fireball, 110);
            FireColors(fireball);
            SizeGrow(fireball, 0.6f, 1.6f);

            // Iskry i odłamki – szybkie, rozciągnięte, spadają.
            ParticleSystem sparks = CreateSystem("Sparks", root.transform, fireMaterial, false, 160);
            main = sparks.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 2.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.15f, 0.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(14f, 30f);
            main.startColor = new Color(1f, 0.7f, 0.3f, 1f);
            main.gravityModifier = 1.2f;
            shape = sparks.shape;
            shape.shapeType = ParticleSystemShapeType.Hemisphere;
            shape.radius = 1.5f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            var renderer = sparks.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.velocityScale = 0.08f;
            renderer.lengthScale = 2f;
            Burst(sparks, 120);
            FadeInOut(sparks, 0.01f);

            // Błysk
            var flash = new GameObject("Flash").AddComponent<Light>();
            flash.transform.SetParent(root.transform, false);
            flash.transform.localPosition = Vector3.up * 4f;
            flash.type = LightType.Point;
            flash.color = new Color(1f, 0.6f, 0.25f);
            flash.range = 60f;
            flash.intensity = 30f;
            flash.gameObject.AddComponent<FadingLight>().Init(30f, 2.2f);

            Shockwave(point, 1.8f);
            Burning(burningArea, 30f);
            Destroy(root, 4f);
        }

        /// <summary>Płonący wrak: płomienie i gruby, ciemny słup dymu przez podany czas (sekundy), potem gaśnie.</summary>
        public void Burning(Vector3 point, float seconds)
        {
            var root = new GameObject("Pożar");
            root.transform.position = point;

            ParticleSystem flames = CreateSystem("Flames", root.transform, fireMaterial, false, 200);
            var main = flames.main;
            main.loop = false; // płonie raz przez podany czas i gaśnie (nie od nowa)
            main.duration = seconds;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.6f, 1.3f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.2f, 3f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 3f);
            main.startColor = new Color(1f, 0.6f, 0.25f, 1f);
            main.gravityModifier = -0.4f;
            var shape = flames.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(7f, 1.5f, 3f);
            var emission = flames.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(70f, AnimationCurve.Linear(0f, 1f, 1f, 0.1f));
            FireColors(flames);
            SizeGrow(flames, 1f, 0.3f);

            ParticleSystem smoke = CreateSystem("Smoke", root.transform, dustMaterial, false, 260);
            main = smoke.main;
            main.loop = false;
            main.duration = seconds * 1.5f; // dym tli się dłużej niż ogień
            main.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f);
            main.startSize = new ParticleSystem.MinMaxCurve(2.5f, 4.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 4f);
            main.startColor = smokeColor;
            main.gravityModifier = -0.05f;
            shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 12f;
            shape.radius = 2f;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            emission = smoke.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(28f, AnimationCurve.Linear(0f, 1f, 1f, 0.15f));
            // Dym znosi wiatr w jedną stronę.
            var velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            SizeGrow(smoke, 0.8f, 3.5f);
            FadeInOut(smoke, 0.08f);

            flames.Play();
            smoke.Play();
            Destroy(root, seconds * 1.5f + 10f); // po zgaszeniu – aż ostatnie kłęby dymu znikną
        }

        /// <summary>
        /// Pożar, który płonie, dopóki ktoś go nie ugasi (pożar na kosmoporcie, pożar po trzęsieniu): płomienie, dym
        /// i migające światło. Siłę (0–1) ustawia SetFireStrength – przy gaszeniu ogień słabnie.
        /// </summary>
        public GameObject PersistentFire(Vector3 point, float size)
        {
            var root = new GameObject("Pożar (do gaszenia)");
            root.transform.position = point;

            ParticleSystem flames = CreateSystem("Flames", root.transform, fireMaterial, true, 160);
            var main = flames.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1.2f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.8f * size, 2.2f * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1f, 2.5f);
            main.startColor = new Color(1f, 0.6f, 0.25f, 1f);
            main.gravityModifier = -0.4f;
            var shape = flames.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(2f * size, 0.5f, 2f * size);
            var emission = flames.emission;
            emission.rateOverTime = 45f * size;
            FireColors(flames);
            SizeGrow(flames, 1f, 0.3f);

            ParticleSystem smoke = CreateSystem("Smoke", root.transform, dustMaterial, true, 180);
            main = smoke.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f * size, 3.2f * size);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startColor = smokeColor;
            main.gravityModifier = -0.05f;
            shape = smoke.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = size;
            shape.rotation = new Vector3(-90f, 0f, 0f);
            emission = smoke.emission;
            emission.rateOverTime = 16f * size;
            var velocity = smoke.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(0.8f, 1.6f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(0.3f, 0.8f);
            SizeGrow(smoke, 0.8f, 3f);
            FadeInOut(smoke, 0.08f);

            var glow = new GameObject("Glow").AddComponent<Light>();
            glow.transform.SetParent(root.transform, false);
            glow.transform.localPosition = Vector3.up * 1.2f;
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.2f);
            glow.range = 12f * size;
            glow.intensity = 4f;

            flames.Play();
            smoke.Play();
            return root;
        }

        /// <summary>Siła pożaru 0–1 (mniej płomieni, dymu i światła); 0 = zgaszony (dym jeszcze się rozwiewa).</summary>
        public static void SetFireStrength(GameObject fire, float strength)
        {
            if (fire == null) return;
            strength = Mathf.Clamp01(strength);
            foreach (ParticleSystem ps in fire.GetComponentsInChildren<ParticleSystem>())
            {
                var emission = ps.emission;
                emission.rateOverTimeMultiplier = strength <= 0f ? 0f : Mathf.Lerp(0.15f, 1f, strength) * (ps.name == "Smoke" ? 16f : 45f);
            }

            Light glow = fire.GetComponentInChildren<Light>();
            if (glow != null)
            {
                glow.intensity = 4f * strength;
                glow.intensity *= 0.85f + Mathf.PerlinNoise(Time.time * 6f, 0f) * 0.3f;
            }
        }

        // ---------- Osmalony wrak ----------

        private static readonly System.Collections.Generic.Dictionary<Material, Material> Scorched =
            new System.Collections.Generic.Dictionary<Material, Material>();

        /// <summary>
        /// Wrak po katastrofie: ciemne, matowe, osmalone materiały (kopie – jedna na każdy materiał, wspólne dla wraków),
        /// zgaszone światła pozycyjne.
        /// </summary>
        public static void Scorch(GameObject target)
        {
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
            {
                if (r is ParticleSystemRenderer) continue;
                Material[] materials = r.sharedMaterials;
                for (int i = 0; i < materials.Length; i++) materials[i] = ScorchedCopy(materials[i]);
                r.sharedMaterials = materials;
                r.SetPropertyBlock(null);
            }
        }

        private static Material ScorchedCopy(Material source)
        {
            if (source == null) return null;
            if (Scorched.TryGetValue(source, out Material copy) && copy != null) return copy;
            copy = new Material(source) { name = source.name + " (osmalony)" };
            if (copy.HasProperty("_BaseColor")) copy.SetColor("_BaseColor", copy.GetColor("_BaseColor") * new Color(0.2f, 0.17f, 0.15f, 1f));
            if (copy.HasProperty("_Smoothness")) copy.SetFloat("_Smoothness", copy.GetFloat("_Smoothness") * 0.3f);
            if (copy.HasProperty("_Metallic")) copy.SetFloat("_Metallic", copy.GetFloat("_Metallic") * 0.5f);
            if (copy.HasProperty("_EmissionColor"))
            {
                copy.SetColor("_EmissionColor", Color.black);
                copy.DisableKeyword("_EMISSION");
            }

            Scorched[source] = copy;
            return copy;
        }

        // ---------- Pomocnicze (też dla RocketExhaust) ----------

        /// <summary>System cząsteczek bez domyślnej emisji, w czasie niezależnym od pauzy.</summary>
        internal static ParticleSystem CreateSystem(string name, Transform parent, Material material, bool localSpace, int maxParticles)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.useUnscaledTime = true;
            main.maxParticles = maxParticles;
            main.simulationSpace = localSpace ? ParticleSystemSimulationSpace.Local : ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.maxParticleSize = 4f; // duże kłęby mogą zająć pół ekranu
            return ps;
        }

        private static void Burst(ParticleSystem ps, int count)
        {
            var main = ps.main;
            main.loop = false;
            main.duration = 0.2f;
            ps.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });
            ps.Play();
        }

        /// <summary>Kolor ognia w czasie życia: biało-żółty → pomarańczowy → czerwony → znika.</summary>
        internal static void FireColors(ParticleSystem ps)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.95f, 0.75f), 0f),
                    new GradientColorKey(new Color(1f, 0.6f, 0.15f), 0.3f),
                    new GradientColorKey(new Color(0.85f, 0.2f, 0.05f), 0.7f),
                    new GradientColorKey(new Color(0.3f, 0.08f, 0.03f), 1f)
                },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.08f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
        }

        internal static void FadeInOut(ParticleSystem ps, float fadeIn)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, fadeIn), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = gradient;
        }

        internal static void SizeGrow(ParticleSystem ps, float from, float to)
        {
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, from, 1f, to));
        }
    }
}
