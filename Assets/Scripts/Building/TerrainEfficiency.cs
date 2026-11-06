using MarsColony.World;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>Gdzie budynek działa najlepiej.</summary>
    public enum TerrainPreference
    {
        /// <summary>Teren nie ma znaczenia (wydajność 100%).</summary>
        None,
        /// <summary>Wysoko – więcej słońca (panele słoneczne).</summary>
        HighGround,
        /// <summary>Dno doliny – lód blisko powierzchni (ekstraktor wody).</summary>
        Valley,
        /// <summary>Krater – odsłonięte złoża metali ziem rzadkich (kopalnia).</summary>
        Crater
    }

    /// <summary>
    /// Wydajność budynku w danym miejscu (1 = 100%). Liczby są tu, w jednym miejscu, żeby łatwo je stroić.
    /// </summary>
    public static class TerrainEfficiency
    {
        public static float Evaluate(TerrainPreference preference, GroundGrid.TerrainSample sample)
        {
            switch (preference)
            {
                case TerrainPreference.HighGround:
                    // Równina 100%, szczyt wzgórza (ok. +4 m) ~150%, dno doliny (−3 m) ~65%.
                    return Mathf.Clamp(1f + sample.Height * 0.12f, 0.6f, 1.5f);
                case TerrainPreference.Valley:
                    // Równina 40%, środek doliny 150%; w kraterze też jest trochę lodu.
                    return Mathf.Clamp(0.4f + 1.1f * sample.Valley + 0.5f * sample.Crater, 0.4f, 1.5f);
                case TerrainPreference.Crater:
                    // Poza kraterem 0 (nie ma złóż), środek krateru 150%.
                    return Mathf.Clamp(sample.Crater * 1.8f, 0f, 1.5f);
                default:
                    return 1f;
            }
        }

        /// <summary>Np. „najlepiej na wzniesieniach” – do menu budowy.</summary>
        public static string Describe(TerrainPreference preference)
        {
            switch (preference)
            {
                case TerrainPreference.HighGround: return "najlepiej na wzniesieniach";
                case TerrainPreference.Valley: return "najlepiej w dolinie";
                case TerrainPreference.Crater: return "tylko w kraterze";
                default: return "";
            }
        }
    }
}
