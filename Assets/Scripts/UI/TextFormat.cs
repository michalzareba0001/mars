using MarsColony.ResourceSystem;

namespace MarsColony.UI
{
    /// <summary>Wspólne formatowanie tekstów interfejsu po polsku.</summary>
    public static class TextFormat
    {
        /// <summary>Odmiana: 1 sol, 2–4 sole, 5+ soli (ale 12–14 soli).</summary>
        public static string Sols(int n)
        {
            if (n == 1) return "1 sol";
            int lastDigit = n % 10, lastTwo = n % 100;
            bool few = lastDigit >= 2 && lastDigit <= 4 && (lastTwo < 12 || lastTwo > 14);
            return $"{n} {(few ? "sole" : "soli")}";
        }

        /// <summary>Np. „+18 kWh” albo „-4,5 L” (bez jednostki: „+18”).</summary>
        public static string Signed(float value, string unit = "")
        {
            string sign = value >= 0f ? "+" : "-";
            string number = ResourceManager.FormatNumber(System.Math.Abs(value));
            return string.IsNullOrEmpty(unit) ? sign + number : $"{sign}{number} {unit}";
        }

        public static string Number(float value) => ResourceManager.FormatNumber(value);
    }
}
