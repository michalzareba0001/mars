using MarsColony.Events;
using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Burza piaskowa na ekranie: wielkie kłęby pyłu i szybkie smugi piasku niesione wiatrem przez widok kamery.
    /// Siła rośnie i maleje razem z burzą (EventManager.StormIntensity01); cyklon jest gęstszy i szybszy.
    /// Po burzy wszystko jest bardziej zakurzone (MarsDust), a kurz powoli opada przez kilka minut.
    /// Przy spokojnej pogodzie nisko nad gruntem płyną delikatne smugi pyłu (lekki wiatr) – świat nie stoi w miejscu.
    /// </summary>
    public class StormDust : MonoBehaviour
    {
        [SerializeField] private EventManager events;
        [SerializeField] private MarsDust dust;
        [Tooltip("Materiał obłoków i smug (miękka plama, przezroczysta)")]
        [SerializeField] private Material material;
        [Tooltip("Kierunek i siła wiatru (m/s)")]
        [SerializeField] private Vector3 wind = new Vector3(9f, 0f, 4f);
        [Tooltip("Ile dodatkowego kurzu na budynkach w pełni burzy")]
        [SerializeField, Range(0f, 2f)] private float stormExtraDust = 0.6f;
        [Tooltip("Ile smug pyłu na sekundę przy spokojnej pogodzie (0 = wyłączone)")]
        [SerializeField, Range(0f, 30f)] private float calmDriftRate = 7f;

        private ParticleSystem clouds;
        private ParticleSystem streaks;
        private ParticleSystem drift;
        private Camera cam;

        private void Start()
        {
            cam = Camera.main;
            if (material == null) return;
            clouds = Create("StormClouds", 260, new Vector2(3f, 8f), new Vector2(3f, 5f), 1f,
                new Color(0.72f, 0.48f, 0.3f, 0.22f), ParticleSystemRenderMode.Billboard);
            streaks = Create("StormStreaks", 900, new Vector2(0.06f, 0.14f), new Vector2(0.8f, 1.6f), 1.8f,
                new Color(0.85f, 0.62f, 0.42f, 0.45f), ParticleSystemRenderMode.Stretch);
            var streakRenderer = streaks.GetComponent<ParticleSystemRenderer>();
            streakRenderer.lengthScale = 6f;
            streakRenderer.velocityScale = 0.08f;

            // Spokojna pogoda: duże, prawie przezroczyste smugi tuż nad gruntem, wolno niesione wiatrem.
            drift = Create("CalmDrift", 160, new Vector2(1.6f, 4.5f), new Vector2(5f, 9f), 0.22f,
                new Color(0.82f, 0.64f, 0.48f, 0.07f), ParticleSystemRenderMode.Billboard);
            var driftShape = drift.shape;
            driftShape.scale = new Vector3(60f, 0.8f, 60f);
            driftShape.position = new Vector3(0f, 0.4f, 0f);
        }

        private ParticleSystem Create(string name, int max, Vector2 size, Vector2 lifetime, float speedFactor, Color color,
            ParticleSystemRenderMode mode)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime.x, lifetime.y);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = max;

            var emission = ps.emission;
            emission.rateOverTime = 0f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(60f, 5f, 60f);
            shape.position = new Vector3(0f, 2.5f, 0f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(wind.x * speedFactor * 0.8f, wind.x * speedFactor * 1.2f);
            velocity.y = new ParticleSystem.MinMaxCurve(-0.2f, 0.4f);
            velocity.z = new ParticleSystem.MinMaxCurve(wind.z * speedFactor * 0.8f, wind.z * speedFactor * 1.2f);

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = mode;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            ps.Play();
            return ps;
        }

        private void Update()
        {
            float storm = events != null ? events.StormIntensity01 : 0f;
            bool cyclone = events != null && events.IsCyclone && events.IsStormActive;

            // Kurz na budynkach: rośnie w czasie burzy, potem powoli opada.
            if (dust != null)
            {
                float target = storm * stormExtraDust * (cyclone ? 1.5f : 1f);
                float speed = target > dust.Extra ? 0.05f : 0.004f;
                dust.Extra = Mathf.MoveTowards(dust.Extra, target, speed * Time.deltaTime);
            }

            if (clouds == null || streaks == null || drift == null || cam == null) return;

            // Emiter nad środkiem widoku kamery (punkt na gruncie pod środkiem ekranu).
            var ray = new Ray(cam.transform.position, cam.transform.forward);
            if (new Plane(Vector3.up, Vector3.zero).Raycast(ray, out float distance))
            {
                transform.position = ray.GetPoint(distance);
            }

            float strength = storm * (cyclone ? 1.6f : 1f);
            var cloudEmission = clouds.emission;
            cloudEmission.rateOverTime = 45f * strength;
            var streakEmission = streaks.emission;
            streakEmission.rateOverTime = 260f * strength;
            var driftEmission = drift.emission;
            driftEmission.rateOverTime = calmDriftRate * Mathf.Clamp01(1f - storm * 2f);
        }
    }
}
