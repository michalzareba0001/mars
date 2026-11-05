using System;

namespace MarsColony.UI
{
    /// <summary>
    /// Wspólne miejsce na komunikaty dla gracza (np. „Lądowanie udane!”, „Ewa nie żyje.”).
    /// Dowolny skrypt woła MessageLog.Post(...), a interfejs pokazuje ostatni komunikat.
    /// </summary>
    public static class MessageLog
    {
        /// <summary>Tekst i czas wyświetlania w sekundach (0 = do następnego komunikatu).</summary>
        public static event Action<string, float> Posted;

        public static string Last { get; private set; } = "";

        public static void Post(string message, float seconds = 6f)
        {
            Last = message;
            Posted?.Invoke(message, seconds);
        }
    }
}
