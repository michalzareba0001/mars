using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Simulation
{
    /// <summary>
    /// Światła bazy po zmroku: okna budynków zaczynają świecić ciepłym światłem, lampy jaśnieją, szklarnia lekko się żarzy.
    /// Zmienia kolor świecenia (emisję) wspólnych materiałów – płynnie według jasności dnia z DayNightCycle
    /// (w burzy piaskowej też, bo jest ciemniej). Po wyjściu z gry przywraca materiały do stanu z projektu.
    /// Skrypt umieść obok DayNightCycle (na Directional Light). Materiały i kolory ustawia
    /// Mars Colony → Grafika: światła nocą.
    /// </summary>
    public class NightLights : MonoBehaviour
    {
        [Serializable]
        public class Glow
        {
            [Tooltip("Wspólny materiał (np. okna budynków)")]
            public Material material;
            [Tooltip("Świecenie w dzień (czarny = nie świeci)")]
            [ColorUsage(false, true)] public Color dayEmission = Color.black;
            [Tooltip("Świecenie w pełni nocy")]
            [ColorUsage(false, true)] public Color nightEmission = new Color(1f, 0.75f, 0.42f);
        }

        [SerializeField] private DayNightCycle cycle;
        [SerializeField] private List<Glow> glows = new List<Glow>();
        [Tooltip("Poniżej tej jasności dnia światła świecą już w pełni")]
        [SerializeField, Range(0f, 1f)] private float fullAt = 0.25f;
        [Tooltip("Powyżej tej jasności dnia świecenie jak w dzień")]
        [SerializeField, Range(0f, 1f)] private float offAt = 0.8f;

        private readonly List<(Material material, Color emission, bool keyword)> originals = new List<(Material, Color, bool)>();
        private float lastNight = -1f;

        private void OnEnable()
        {
            if (cycle == null) cycle = GetComponent<DayNightCycle>();
            originals.Clear();
            foreach (Glow glow in glows)
            {
                if (glow.material == null) continue;
                originals.Add((glow.material, glow.material.GetColor("_EmissionColor"), glow.material.IsKeywordEnabled("_EMISSION")));
                glow.material.EnableKeyword("_EMISSION");
                glow.material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }

            lastNight = -1f;
        }

        private void OnDisable()
        {
            // Materiały są wspólne (pliki projektu) – przywracamy je, żeby gra nie zmieniała ich na stałe.
            foreach ((Material material, Color emission, bool keyword) in originals)
            {
                if (material == null) continue;
                material.SetColor("_EmissionColor", emission);
                if (!keyword) material.DisableKeyword("_EMISSION");
            }

            originals.Clear();
        }

        private void Update()
        {
            float light = cycle != null ? cycle.Light01 : 1f;
            float night = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(fullAt, offAt, light));
            if (Mathf.Abs(night - lastNight) < 0.01f) return; // nie zmieniamy materiałów co klatkę bez potrzeby
            lastNight = night;
            foreach (Glow glow in glows)
            {
                if (glow.material != null) glow.material.SetColor("_EmissionColor", Color.Lerp(glow.dayEmission, glow.nightEmission, night));
            }
        }
    }
}
