using MarsColony.Audio;
using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>
    /// Silniki rakiety: trzy płomienie z dysz, wspólny jasny „słup” ognia, pomarańczowe światło, smuga dymu
    /// i pył zdmuchiwany z gruntu (tym więcej, im niżej jest rakieta). Ciąg (Thrust, 0–1) steruje wszystkim
    /// naraz, także rykiem silników (GameSounds.EngineLevel → AudioManager).
    /// Dodaje go RocketEffects.AttachExhaust; ShutDown wygasza silniki i usuwa komponent.
    /// </summary>
    public class RocketExhaust : MonoBehaviour
    {
        /// <summary>Dysze w układzie modelu rakiety (jak w RocketModel: 3 dysze co 120°, wylot na wysokości 0,13).</summary>
        private const float NozzleRadius = 0.72f;
        private const float NozzleHeight = 0.13f;
        /// <summary>Do tej wysokości nad gruntem silniki wzbijają pył.</summary>
        private const float DustHeight = 28f;

        /// <summary>Docelowy ciąg 0–1 (płomień dochodzi do niego płynnie).</summary>
        public float Thrust { get; set; }

        private RocketEffects effects;
        private Transform model;
        private ParticleSystem[] flames;
        private ParticleSystem plume;
        private ParticleSystem smoke;
        private ParticleSystem groundDust;
        private ParticleSystem groundFire;
        private Light glow;
        private float current;
        private float shutDownSpeed = -1f;

        public void Init(RocketEffects owner)
        {
            if (effects != null) return;
            effects = owner;
            model = FindModel(transform);

            flames = new ParticleSystem[3];
            for (int i = 0; i < 3; i++)
            {
                float a = (60f + i * 120f) * Mathf.Deg2Rad;
                var local = new Vector3(Mathf.Sin(a) * NozzleRadius, NozzleHeight, Mathf.Cos(a) * NozzleRadius);
                flames[i] = CreateFlame($"Flame {i + 1}", local);
            }

            plume = CreatePlume();
            smoke = CreateSmoke();
            groundDust = CreateGroundDust();
            groundFire = CreateGroundFire();

            glow = new GameObject("Engine Glow").AddComponent<Light>();
            glow.transform.SetParent(model, false);
            glow.transform.localPosition = new Vector3(0f, -2.5f, 0f);
            glow.type = LightType.Point;
            glow.color = new Color(1f, 0.55f, 0.2f);
            glow.range = 32f;
            glow.intensity = 0f;
            glow.shadows = LightShadows.None;
        }

        /// <summary>Wyłącza silniki w podanym czasie, a potem sprząta efekty (dym i pył dogasają same).</summary>
        public void ShutDown(float seconds)
        {
            Thrust = 0f;
            shutDownSpeed = 1f / Mathf.Max(0.05f, seconds);
        }

        private void Update()
        {
            if (effects == null) return;

            float speed = shutDownSpeed > 0f ? shutDownSpeed : 2.5f;
            current = Mathf.MoveTowards(current, Thrust, speed * Time.unscaledDeltaTime);
            float flicker = 0.85f + 0.3f * Mathf.PerlinNoise(Time.unscaledTime * 18f, 3.1f);

            foreach (ParticleSystem flame in flames)
            {
                var emission = flame.emission;
                emission.rateOverTime = 220f * current;
                var main = flame.main;
                main.startSizeMultiplier = Mathf.Lerp(0.5f, 1.3f, current);
            }

            var plumeEmission = plume.emission;
            plumeEmission.rateOverTime = 150f * current;
            var smokeEmission = smoke.emission;
            smokeEmission.rateOverTime = 26f * current;
            glow.intensity = 9f * current * flicker;

            // Pył z gruntu: im niżej i im mocniej, tym więcej (fala zdmuchiwanego regolitu).
            Vector3 nozzles = model.TransformPoint(new Vector3(0f, NozzleHeight, 0f));
            float ground = effects.GroundHeight(nozzles);
            float near = Mathf.Clamp01(1f - (nozzles.y - ground) / DustHeight);
            float dust = current * near;
            var groundPoint = new Vector3(nozzles.x, ground + 0.25f, nozzles.z);
            groundDust.transform.SetPositionAndRotation(groundPoint, Quaternion.Euler(90f, 0f, 0f));
            var dustEmission = groundDust.emission;
            dustEmission.rateOverTime = 150f * dust;
            var velocity = groundDust.velocityOverLifetime;
            velocity.radialMultiplier = Mathf.Lerp(0.6f, 1.3f, dust);

            // Ogień uderza w grunt i rozlewa się na boki – tylko tuż nad ziemią (ostatnie metry).
            float splash = current * Mathf.Clamp01(1f - (nozzles.y - ground) / 9f);
            groundFire.transform.SetPositionAndRotation(groundPoint + Vector3.up * 0.3f, Quaternion.Euler(90f, 0f, 0f));
            var fireEmission = groundFire.emission;
            fireEmission.rateOverTime = 260f * splash;

            GameSounds.EngineLevel = current;

            if (shutDownSpeed > 0f && current <= 0.001f) Release();
        }

        /// <summary>Usuwa efekty: płomienie i światło od razu, dym i pył zostają, aż opadną.</summary>
        public void Release()
        {
            if (effects == null) return;
            GameSounds.EngineLevel = 0f;
            foreach (ParticleSystem lingering in new[] { smoke, groundDust })
            {
                if (lingering == null) continue;
                lingering.transform.SetParent(null, true);
                lingering.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                Destroy(lingering.gameObject, 8f);
            }

            foreach (ParticleSystem flame in flames) if (flame != null) Destroy(flame.gameObject);
            if (groundFire != null) Destroy(groundFire.gameObject);
            if (plume != null) Destroy(plume.gameObject);
            if (glow != null) Destroy(glow.gameObject);
            effects = null;
            Destroy(this);
        }

        private void OnDestroy()
        {
            if (effects != null) GameSounds.EngineLevel = 0f;
        }

        // ---------- Tworzenie ----------

        private static Transform FindModel(Transform root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Model") return t;
            }

            return root;
        }

        /// <summary>Płomień jednej dyszy: krótki, szybki, w układzie rakiety (przechyla się razem z nią).</summary>
        private ParticleSystem CreateFlame(string name, Vector3 localPosition)
        {
            ParticleSystem ps = RocketEffects.CreateSystem(name, model, effects.FireMaterial, true, 120);
            ps.transform.localPosition = localPosition;
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f); // emisja w dół rakiety
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.42f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(18f, 26f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.1f, 1.8f);
            main.startColor = new Color(1f, 0.85f, 0.55f, 1f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 5f;
            shape.radius = 0.3f;
            RocketEffects.FireColors(ps);
            RocketEffects.SizeGrow(ps, 0.7f, 2.6f);
            ps.Play();
            return ps;
        }

        /// <summary>Wspólny słup ognia pod rakietą – większe, miększe kłęby, które dają blask.</summary>
        private ParticleSystem CreatePlume()
        {
            ParticleSystem ps = RocketEffects.CreateSystem("Plume", model, effects.FireMaterial, true, 160);
            ps.transform.localPosition = new Vector3(0f, NozzleHeight - 0.3f, 0f);
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.45f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(12f, 18f);
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 5f);
            main.startColor = new Color(1f, 0.65f, 0.3f, 0.85f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 10f;
            shape.radius = 0.8f;
            RocketEffects.FireColors(ps);
            RocketEffects.SizeGrow(ps, 0.8f, 2.4f);
            ps.Play();
            return ps;
        }

        /// <summary>Smuga dymu za silnikami (w świecie – zostaje za lecącą rakietą).</summary>
        private ParticleSystem CreateSmoke()
        {
            ParticleSystem ps = RocketEffects.CreateSystem("Smoke", model, effects.DustMaterial, false, 160);
            ps.transform.localPosition = new Vector3(0f, NozzleHeight - 2.5f, 0f);
            ps.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(2f, 3.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startSize = new ParticleSystem.MinMaxCurve(1.5f, 3f);
            main.startColor = new Color(0.62f, 0.52f, 0.45f, 0.35f);
            main.gravityModifier = -0.03f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 18f;
            shape.radius = 0.8f;
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1f;
            limit.dampen = 0.1f;
            RocketEffects.SizeGrow(ps, 0.6f, 3f);
            RocketEffects.FadeInOut(ps, 0.1f);
            ps.Play();
            return ps;
        }

        /// <summary>Ogień rozlewający się po gruncie pod dyszami (tylko tuż nad ziemią).</summary>
        private ParticleSystem CreateGroundFire()
        {
            ParticleSystem ps = RocketEffects.CreateSystem("Ground Fire", transform, effects.FireMaterial, false, 300);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.7f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(1.8f, 3.5f);
            main.startColor = new Color(1f, 0.7f, 0.35f, 1f);
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.2f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(9f, 15f);
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(-1.5f, -0.3f);
            RocketEffects.FireColors(ps);
            RocketEffects.SizeGrow(ps, 0.8f, 1.8f);
            ps.Play();
            return ps;
        }

        /// <summary>Pył zdmuchiwany z gruntu: pierścień, który rozchodzi się na boki i kłębi.</summary>
        private ParticleSystem CreateGroundDust()
        {
            ParticleSystem ps = RocketEffects.CreateSystem("Ground Dust", transform, effects.DustMaterial, false, 700);
            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 3.4f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(3f, 6f);
            main.startColor = effects.DustColor;
            main.gravityModifier = -0.02f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 1.8f;
            shape.radiusThickness = 0.3f;
            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.Local;
            velocity.radial = new ParticleSystem.MinMaxCurve(10f, 18f);
            // Oś Z systemu (obróconego o 90°) to pion w dół – ujemne Z = lekkie unoszenie.
            velocity.x = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
            velocity.z = new ParticleSystem.MinMaxCurve(-2f, -0.4f);
            var limit = ps.limitVelocityOverLifetime;
            limit.enabled = true;
            limit.limit = 1.5f;
            limit.dampen = 0.1f;
            RocketEffects.SizeGrow(ps, 0.6f, 2.6f);
            RocketEffects.FadeInOut(ps, 0.08f);
            ps.Play();
            return ps;
        }
    }
}
