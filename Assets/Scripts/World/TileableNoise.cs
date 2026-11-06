using UnityEngine;

namespace MarsColony.World
{
    /// <summary>
    /// Szum do tekstur, które powtarzają się bez widocznych szwów (lewa krawędź pasuje do prawej,
    /// górna do dolnej). Używany przez teren (piasek, kamyki) i generator tekstur stali.
    /// Bez wątków i bez plików – działa też w przeglądarce.
    /// </summary>
    public static class TileableNoise
    {
        /// <summary>Pseudolosowa liczba 0..1 dla punktu siatki (zawsze ta sama dla tych samych danych).</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        /// <summary>Gładki szum wartości 0..1; powtarza się co „period” jednostek w obu osiach.</summary>
        public static float Value(float x, float y, int period, int seed)
        {
            period = Mathf.Max(1, period);
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);

            float a = Hash(Mod(x0, period), Mod(y0, period), seed);
            float b = Hash(Mod(x0 + 1, period), Mod(y0, period), seed);
            float c = Hash(Mod(x0, period), Mod(y0 + 1, period), seed);
            float d = Hash(Mod(x0 + 1, period), Mod(y0 + 1, period), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, sx), Mathf.Lerp(c, d, sx), sy);
        }

        /// <summary>Kilka warstw szumu (duże plamy + drobne szczegóły), wynik 0..1.</summary>
        public static float Fbm(float x, float y, int period, int octaves, int seed)
        {
            float sum = 0f, amplitude = 0.5f, total = 0f;
            int frequency = 1;
            for (int i = 0; i < octaves; i++)
            {
                sum += amplitude * Value(x * frequency, y * frequency, period * frequency, seed + i * 17);
                total += amplitude;
                amplitude *= 0.5f;
                frequency *= 2;
            }

            return sum / total;
        }

        public static int Mod(int value, int period)
        {
            int r = value % period;
            return r < 0 ? r + period : r;
        }
    }
}
