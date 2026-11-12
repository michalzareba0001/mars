using UnityEngine;

namespace MarsColony.UI
{
    /// <summary>
    /// Esc robi jedną rzecz na raz: kto pierwszy go użył w tej klatce (anulowanie budowy, zamknięcie panelu),
    /// ten go „zjada”, a menu pauzy otwiera się tylko wtedy, gdy nic innego nie zareagowało.
    /// </summary>
    public static class EscapeKey
    {
        private static int consumedFrame = -1;

        public static void Consume() => consumedFrame = Time.frameCount;

        public static bool WasConsumedThisFrame => consumedFrame == Time.frameCount;
    }
}
