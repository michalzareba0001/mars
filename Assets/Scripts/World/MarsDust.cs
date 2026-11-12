using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Ustawienia marsjańskiego pyłu dla shadera „MarsColony/Dusty Lit” (budynki, pojazdy, skafandry, skały):
    /// kurz przy ziemi, pył na dachach i ciemne zacieki. Wartości są globalne – jedna zmiana działa na całą bazę.
    /// [ExecuteAlways] – pył widać też w edytorze, bez trybu Play.
    /// </summary>
    [ExecuteAlways]
    public class MarsDust : MonoBehaviour
    {
        [Tooltip("Tekstura szumu (R = plamy pyłu, G = zacieki)")]
        [SerializeField] private Texture2D noise;
        [Tooltip("Kolor pyłu (jak jasny grunt)")]
        [SerializeField] private Color dustColor = new Color(0.74f, 0.53f, 0.39f);
        [Tooltip("Do jakiej wysokości (m) sięga kurz przy ziemi")]
        [SerializeField, Min(0.05f)] private float bottomHeight = 0.9f;
        [Tooltip("Siła kurzu przy ziemi")]
        [SerializeField, Range(0f, 2f)] private float bottomStrength = 0.7f;
        [Tooltip("Siła pyłu na górnych powierzchniach (dachy, półki)")]
        [SerializeField, Range(0f, 2f)] private float topStrength = 0.28f;
        [Tooltip("Siła ciemnych zacieków na ścianach")]
        [SerializeField, Range(0f, 2f)] private float grimeStrength = 0.7f;
        [Tooltip("Skala szumu (1/m) – większa = drobniejsze plamy")]
        [SerializeField, Min(0.01f)] private float noiseScale = 0.35f;
        [Tooltip("Ogólna siła pyłu (0 = czyste powierzchnie)")]
        [SerializeField, Range(0f, 2f)] private float strength = 1f;

        private static readonly int NoiseId = Shader.PropertyToID("_MarsDustNoise");
        private static readonly int ColorId = Shader.PropertyToID("_MarsDustColor");
        private static readonly int ParamsId = Shader.PropertyToID("_MarsDustParams");
        private static readonly int Params2Id = Shader.PropertyToID("_MarsDustParams2");

        /// <summary>Dodatkowy pył (np. po burzy piaskowej) – mnoży ogólną siłę.</summary>
        public float Extra { get; set; }

        private void OnEnable() => Apply();
        private void OnValidate() => Apply();
        private void Update() => Apply();

        private void Apply()
        {
            if (noise != null) Shader.SetGlobalTexture(NoiseId, noise);
            Shader.SetGlobalColor(ColorId, dustColor);
            Shader.SetGlobalVector(ParamsId, new Vector4(bottomHeight, bottomStrength, topStrength, grimeStrength));
            Shader.SetGlobalVector(Params2Id, new Vector4(noiseScale, noise != null ? strength * (1f + Extra) : 0f, 0f, 0f));
        }
    }
}
