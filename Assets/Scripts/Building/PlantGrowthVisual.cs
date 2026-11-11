using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Rośliny w szklarni rosną na oczach gracza: każdy krzaczek (dziecko obiektu „Plants”) powoli rośnie,
    /// a gdy dorośnie – jest zbierany (wraca do sadzonki). Krzaczki są w różnych fazach, więc wygląda to
    /// jak ciągła uprawa: część dojrzała, część świeżo posadzona.
    /// Tempo zależy od produkcji szklarni: z pełną obsadą rosną szybko, z mniejszą wolniej,
    /// a bez wody, prądu albo obsady stoją w miejscu. Przed zbudowaniem – same sadzonki.
    /// Tylko wygląd – plony liczy ModuleRuntime/ResourceManager.
    /// </summary>
    public class PlantGrowthVisual : MonoBehaviour
    {
        [Tooltip("Ile soli trwa jeden cykl (sadzonka → zbiór) przy pełnej produkcji")]
        [SerializeField, Min(0.1f)] private float cycleSols = 3f;
        [Tooltip("Wielkość sadzonki (ułamek dorosłej rośliny)")]
        [SerializeField, Range(0.05f, 0.9f)] private float seedlingScale = 0.15f;

        private readonly List<Transform> plants = new List<Transform>();
        private readonly List<Vector3> fullScales = new List<Vector3>();
        private readonly List<float> phases = new List<float>();
        private ModuleRuntime module;

        private void Start()
        {
            Transform root = transform.Find("Plants");
            if (root == null)
            {
                enabled = false;
                return;
            }

            var random = new System.Random(root.childCount * 31 + 7);
            foreach (Transform plant in root)
            {
                plants.Add(plant);
                fullScales.Add(plant.localScale);
                phases.Add((float)random.NextDouble()); // różne fazy – ciągła uprawa
            }

            ApplyScales();
        }

        private void Update()
        {
            if (module == null) module = GetComponent<ModuleRuntime>(); // pojawia się po zakończeniu budowy
            if (module == null || module.Simulation == null) return;

            float rate = module.GetProductionMultiplier(module.Simulation.Clock);
            if (rate <= 0f) return; // brak wody, prądu albo obsady – rośliny stoją

            float step = module.Simulation.Clock.DeltaSols * rate / cycleSols;
            if (step <= 0f) return;
            for (int i = 0; i < phases.Count; i++)
            {
                float phase = phases[i] + step;
                phases[i] = phase >= 1f ? phase - 1f : phase; // zbiór – nowa sadzonka
            }

            ApplyScales();
        }

        private void ApplyScales()
        {
            for (int i = 0; i < plants.Count; i++)
            {
                float growth = Mathf.Lerp(seedlingScale, 1f, Mathf.SmoothStep(0f, 1f, phases[i]));
                Vector3 full = fullScales[i];
                // Rośnie głównie w górę, trochę wszerz.
                plants[i].localScale = new Vector3(full.x * Mathf.Lerp(0.5f, 1f, growth), full.y * growth, full.z * Mathf.Lerp(0.5f, 1f, growth));
            }
        }
    }
}
