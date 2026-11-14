using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Postać, która nadaje transmisje (np. dyrektor lotu na Ziemi, dowódca statku drugiej misji).
    /// Nowa: prawy klik w Project → Create → Mars Colony → Postać (fabuła).
    /// </summary>
    [CreateAssetMenu(fileName = "Speaker", menuName = "Mars Colony/Postać (fabuła)")]
    public class StorySpeaker : ScriptableObject
    {
        [Tooltip("Imię i nazwisko")]
        [SerializeField] private string displayName = "Kontrola Misji";
        [Tooltip("Funkcja, np. „dyrektor lotu” (wstawki {us}/{them} jak w tekście transmisji)")]
        [SerializeField] private string role = "";
        [Tooltip("Skąd nadaje (nagłówek okna), np. „Kontrola Misji · Ziemia” (wstawki {us}/{them})")]
        [SerializeField] private string station = "Ziemia";
        [Tooltip("Kolor kółka z inicjałami")]
        [SerializeField] private Color color = new Color(0.47f, 0.7f, 1f);
        [Tooltip("Nadaje z Ziemi – okno pokazuje opóźnienie sygnału (4–24 min, zależnie od położenia planet)")]
        [SerializeField] private bool fromEarth = true;

        public string DisplayName => displayName;
        public string Role => role;
        public string Station => station;
        public Color Color => color;
        public bool FromEarth => fromEarth;

        /// <summary>Np. „MZ” z „Marta Zielińska”.</summary>
        public string Initials
        {
            get
            {
                string result = "";
                foreach (string part in displayName.Split(' '))
                {
                    if (part.Length > 0 && result.Length < 2) result += char.ToUpperInvariant(part[0]);
                }

                return result.Length > 0 ? result : "?";
            }
        }
    }
}
