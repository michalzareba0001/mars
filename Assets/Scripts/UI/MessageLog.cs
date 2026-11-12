using System;

namespace MarsColony.UI
{
    /// <summary>
    /// Wspólne miejsce na komunikaty dla gracza (np. „Lądowanie udane!”, „Ewa nie żyje.”).
    /// Dowolny skrypt woła MessageLog.Post(...), a interfejs pokazuje komunikat.
    /// Ważny komunikat (important) nie zostanie zasłonięty – kolejne czekają, aż minie jego czas.
    /// </summary>
    public static class MessageLog
    {
        /// <summary>Tekst, czas wyświetlania w sekundach (0 = do następnego komunikatu) i czy jest ważny.</summary>
        public static event Action<string, float, bool> Posted;

        public static string Last { get; private set; } = "";

        /// <summary>Wyciszenie na czas wczytywania zapisu (odtwarzanie budynków nie zasypuje gracza komunikatami).</summary>
        public static bool Muted { get; set; }

        public static void Post(string message, float seconds = 6f, bool important = false)
        {
            if (Muted) return;
            Last = message;
            Posted?.Invoke(message, seconds, important);
        }
    }
}
