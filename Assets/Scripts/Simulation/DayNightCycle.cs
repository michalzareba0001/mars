using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Dzień i noc na scenie: przygasza i zabarwia światło słońca według zegara soli.
    /// Noc nie jest całkiem czarna, żeby dało się grać. Skrypt umieść na Directional Light.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class DayNightCycle : MonoBehaviour
    {
        [SerializeField] private SolClock clock;

        [Header("Słońce")]
        [SerializeField] private float dayIntensity = 1.2f;
        [SerializeField] private float nightIntensity = 0.25f;
        [SerializeField] private Color dayColor = new Color(1f, 0.93f, 0.82f);
        [SerializeField] private Color nightColor = new Color(0.45f, 0.55f, 0.85f);

        [Header("Światło otoczenia")]
        [SerializeField] private float dayAmbient = 1f;
        [SerializeField] private float nightAmbient = 0.45f;

        private Light sun;

        private void Awake()
        {
            sun = GetComponent<Light>();
        }

        private void Update()
        {
            // Łagodniejsze przejście: już przy niskim słońcu jest prawie pełna jasność.
            float t = Mathf.Clamp01(clock.Daylight * 2.5f);
            sun.intensity = Mathf.Lerp(nightIntensity, dayIntensity, t);
            sun.color = Color.Lerp(nightColor, dayColor, t);
            RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbient, dayAmbient, t);
        }
    }
}
