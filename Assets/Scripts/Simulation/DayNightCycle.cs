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

        [Header("Burza piaskowa")]
        [SerializeField] private Color stormColor = new Color(0.95f, 0.55f, 0.3f);
        [Tooltip("Ile światła zostaje w pełni burzy (0–1)")]
        [SerializeField, Range(0f, 1f)] private float stormLight = 0.4f;

        /// <summary>Siła burzy piaskowej 0–1 (ustawia system zdarzeń): przyciemnia i barwi światło.</summary>
        public float Storm01 { get; set; }

        private Light sun;

        private void Awake()
        {
            sun = GetComponent<Light>();
        }

        private void Update()
        {
            // Łagodniejsze przejście: już przy niskim słońcu jest prawie pełna jasność.
            float t = Mathf.Clamp01(clock.Daylight * 2.5f);
            float storm = Mathf.Lerp(1f, stormLight, Storm01);
            sun.intensity = Mathf.Lerp(nightIntensity, dayIntensity, t) * storm;
            sun.color = Color.Lerp(Color.Lerp(nightColor, dayColor, t), stormColor, Storm01 * 0.7f);
            RenderSettings.ambientIntensity = Mathf.Lerp(nightAmbient, dayAmbient, t) * storm;
        }
    }
}
