using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>Światło, które gaśnie w podanym czasie (błysk eksplozji), w czasie rzeczywistym.</summary>
    public class FadingLight : MonoBehaviour
    {
        private Light lightSource;
        private float start;
        private float seconds;
        private float intensity;

        public void Init(float startIntensity, float fadeSeconds)
        {
            lightSource = GetComponent<Light>();
            intensity = startIntensity;
            seconds = Mathf.Max(0.05f, fadeSeconds);
            start = Time.unscaledTime;
        }

        private void Update()
        {
            if (lightSource == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - start) / seconds);
            lightSource.intensity = intensity * (1f - t) * (1f - t) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.unscaledTime * 20f, 0f));
            if (t >= 1f) Destroy(gameObject);
        }
    }
}
