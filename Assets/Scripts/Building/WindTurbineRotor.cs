using MarsColony.Simulation;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Wirnik turbiny wiatrowej: obraca dziecko „Rotor” wokół jego osi Z. Prędkość zależy od produkcji budynku –
    /// w burzy piaskowej (mocny wiatr) kręci się kilka razy szybciej, a zepsuty albo niezbudowany stoi.
    /// Płynnie przyspiesza i zwalnia. W menu budowy (podgląd) i na placu budowy wirnik się nie kręci.
    /// </summary>
    public class WindTurbineRotor : MonoBehaviour
    {
        [Tooltip("Obroty na sekundę przy zwykłym wietrze (produkcja ×1)")]
        [SerializeField, Min(0f)] private float turnsPerSecond = 0.35f;
        [Tooltip("Jak szybko wirnik dochodzi do docelowej prędkości (1/s)")]
        [SerializeField, Min(0.01f)] private float acceleration = 0.6f;

        private static SolClock clock;
        private Transform rotor;
        private ModuleRuntime module;
        private float speed;

        private void Awake()
        {
            rotor = transform.Find("Rotor");
            // Każdy wiatrak zaczyna w innej pozycji – nie kręcą się „w rytm”.
            if (rotor != null) rotor.Rotate(0f, 0f, Random.Range(0f, 120f), Space.Self);
        }

        private void Update()
        {
            if (rotor == null) return;
            if (module == null) module = GetComponent<ModuleRuntime>(); // pojawia się po zakończeniu budowy
            if (clock == null) clock = FindAnyObjectByType<SolClock>();

            float target = module != null && module.Definition != null && clock != null
                ? turnsPerSecond * module.GetProductionMultiplier(clock)
                : 0f;
            // Czas gry (pauza = stoi, ×3 = szybciej).
            speed = Mathf.MoveTowards(speed, target, acceleration * Time.deltaTime);
            rotor.Rotate(0f, 0f, speed * 360f * Time.deltaTime, Space.Self);
        }
    }
}
