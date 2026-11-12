using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Pył spod kół (łaziki, roboty): obłoczki zostają za pojazdem, gdy jedzie (tym więcej, im dłuższa droga),
    /// powoli rosną i znikają. Cząsteczki są lekkie (do 120 naraz) – działają też w przeglądarce i na telefonie.
    /// </summary>
    public class DustTrail : MonoBehaviour
    {
        [Tooltip("Materiał obłoczków (miękka plama, przezroczysta)")]
        [SerializeField] private Material material;
        [Tooltip("Ile obłoczków na metr drogi")]
        [SerializeField, Min(0f)] private float perMeter = 3f;
        [Tooltip("Rozmiar obłoczka (m)")]
        [SerializeField] private Vector2 size = new Vector2(0.35f, 0.8f);
        [Tooltip("Skąd lecą (względem pojazdu): za tylnymi kołami")]
        [SerializeField] private Vector3 offset = new Vector3(0f, 0.12f, -0.5f);
        [SerializeField] private Color color = new Color(0.74f, 0.54f, 0.4f, 0.35f);

        private void Awake()
        {
            if (material == null) return;
            var go = new GameObject("Dust");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = offset;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.2f, 2.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.1f, 0.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(size.x, size.y);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.rateOverDistance = perMeter;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            var colorOverLifetime = ps.colorOverLifetime;
            colorOverLifetime.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.15f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = gradient;

            var sizeOverLifetime = ps.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 0.5f, 1f, 1.8f));

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = material;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            ps.Play();
        }
    }
}
