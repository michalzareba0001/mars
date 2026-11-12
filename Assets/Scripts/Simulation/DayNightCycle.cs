using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Dzień i noc na scenie: przygasza i zabarwia światło słońca według zegara soli.
    /// Noc nie jest całkiem czarna, żeby dało się grać. Zmienia też mgłę (pył w powietrzu): w nocy ciemniejsza,
    /// w burzy piaskowej gęsta i ruda. Skrypt umieść na Directional Light.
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

        [Header("Światło otoczenia (od nieba, horyzontu i gruntu)")]
        [Tooltip("Światło z góry (niebo) w pogodny dzień")]
        [SerializeField] private Color ambientSky = new Color(0.73f, 0.74f, 0.77f);
        [Tooltip("Światło z boków (horyzont)")]
        [SerializeField] private Color ambientEquator = new Color(0.63f, 0.61f, 0.585f);
        [Tooltip("Światło odbite od gruntu (od dołu)")]
        [SerializeField] private Color ambientGround = new Color(0.34f, 0.21f, 0.12f);
        [SerializeField] private float dayAmbient = 1f;
        [SerializeField] private float nightAmbient = 0.45f;

        [Header("Burza piaskowa")]
        [SerializeField] private Color stormColor = new Color(0.95f, 0.55f, 0.3f);
        [Tooltip("Ile światła zostaje w pełni burzy (0–1)")]
        [SerializeField, Range(0f, 1f)] private float stormLight = 0.4f;

        /// <summary>Siła burzy piaskowej 0–1 (ustawia system zdarzeń): przyciemnia i barwi światło.</summary>
        public float Storm01 { get; set; }

        /// <summary>Jasność dnia 0–1 (noc = 0, pełny dzień = 1, burza przyciemnia) – np. do zapalania okien.</summary>
        public float Light01 { get; private set; } = 1f;

        [Header("Mgła (pył w powietrzu)")]
        [Tooltip("Mgła w czasie burzy: od tej odległości (m) zaczyna się i na tej kończy")]
        [SerializeField] private Vector2 stormFogDistance = new Vector2(10f, 110f);
        [SerializeField] private Color stormFogColor = new Color(0.62f, 0.38f, 0.22f);

        private Light sun;
        private Color baseFogColor;
        private float baseFogStart, baseFogEnd;

        private void Awake()
        {
            sun = GetComponent<Light>();
            // Światło otoczenia ustawiamy sami (trzy kolory), a nie z nieba w tle – wygląd jest wtedy
            // taki sam w edytorze, w buildzie i w przeglądarce.
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            // Mgła ustawiona w scenie (Lighting) to wygląd w pogodny dzień.
            baseFogColor = RenderSettings.fogColor;
            baseFogStart = RenderSettings.fogStartDistance;
            baseFogEnd = RenderSettings.fogEndDistance;
        }

        /// <summary>Trzy kolory światła otoczenia przemnożone przez siłę (liczone w przestrzeni liniowej).</summary>
        private void ApplyAmbient(float strength)
        {
            RenderSettings.ambientSkyColor = (ambientSky.linear * strength).gamma;
            RenderSettings.ambientEquatorColor = (ambientEquator.linear * strength).gamma;
            RenderSettings.ambientGroundColor = (ambientGround.linear * strength).gamma;
        }

        private void OnDisable()
        {
            ApplyAmbient(dayAmbient);
            // Przywracamy ustawienia sceny (w edytorze nie zostaje „burzowa” mgła po wyjściu z Play).
            RenderSettings.fogColor = baseFogColor;
            RenderSettings.fogStartDistance = baseFogStart;
            RenderSettings.fogEndDistance = baseFogEnd;
        }

        private void Update()
        {
            // Łagodniejsze przejście: już przy niskim słońcu jest prawie pełna jasność.
            float t = Mathf.Clamp01(clock.Daylight * 2.5f);
            float storm = Mathf.Lerp(1f, stormLight, Storm01);
            Light01 = t * storm;
            sun.intensity = Mathf.Lerp(nightIntensity, dayIntensity, t) * storm;
            sun.color = Color.Lerp(Color.Lerp(nightColor, dayColor, t), stormColor, Storm01 * 0.7f);
            float ambient = Mathf.Lerp(nightAmbient, dayAmbient, t) * storm;
            ApplyAmbient(ambient);

            // Mgła: w nocy ciemna, w burzy gęsta i ruda.
            Color fog = Color.Lerp(baseFogColor * 0.25f, baseFogColor, t);
            RenderSettings.fogColor = Color.Lerp(fog, stormFogColor * Mathf.Lerp(0.35f, 1f, t), Storm01);
            RenderSettings.fogStartDistance = Mathf.Lerp(baseFogStart, stormFogDistance.x, Storm01);
            RenderSettings.fogEndDistance = Mathf.Lerp(baseFogEnd, stormFogDistance.y, Storm01);
        }
    }
}
