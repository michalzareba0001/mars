using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Akt (rozdział) fabuły – grupa misji, np. „Akt I · Pierwsi”. Gdy zaczyna się pierwsza misja nowego aktu,
    /// gra pokazuje planszę aktu (tytuł i krótki wstęp) przed transmisjami tej misji.
    /// Pliki: Assets/Data/Mission/Acts. Misja wskazuje swój akt (pole „Akt” w misji).
    /// Nowy: prawy klik w Project → Create → Mars Colony → Akt (rozdział).
    /// </summary>
    [CreateAssetMenu(fileName = "Act", menuName = "Mars Colony/Akt (rozdział)")]
    public class ActDefinition : ScriptableObject
    {
        [Tooltip("Numer aktu (1 = pierwszy) – na planszy jako cyfra rzymska")]
        [SerializeField, Min(1)] private int number = 1;
        [SerializeField] private string title = "Akt";
        [Tooltip("Krótki wstęp na planszy aktu. Wstawki jak w transmisjach: {us}, {them}, {crew}…")]
        [SerializeField, TextArea(2, 5)] private string intro;

        public int Number => number;
        public string Title => title;
        public string Intro => intro;

        /// <summary>Np. „Akt II”.</summary>
        public string Label => $"Akt {ToRoman(number)}";

        /// <summary>Np. „Akt II · Sami”.</summary>
        public string Heading => $"{Label} · {title}";

        private static string ToRoman(int value)
        {
            int[] values = { 1000, 900, 500, 400, 100, 90, 50, 40, 10, 9, 5, 4, 1 };
            string[] symbols = { "M", "CM", "D", "CD", "C", "XC", "L", "XL", "X", "IX", "V", "IV", "I" };
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < values.Length; i++)
            {
                while (value >= values[i])
                {
                    text.Append(symbols[i]);
                    value -= values[i];
                }
            }

            return text.ToString();
        }
    }
}
