using System.Collections.Generic;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// TYMCZASOWE (do kroku 5): załoga jako stałe zużycie tlenu, wody i jedzenia.
    /// Liczba osób i zużycie na osobę są w ColonySettings.
    /// W kroku 5 zastąpią to prawdziwi astronauci.
    /// </summary>
    public class TemporaryCrewConsumption : MonoBehaviour
    {
        [SerializeField] private ColonySettings settings;
        [SerializeField] private ResourceManager resources;

        private int flowId;

        private void Start()
        {
            var consumption = new List<ResourceAmount>();
            foreach (ResourceAmount perPerson in settings.ConsumptionPerPerson)
            {
                consumption.Add(new ResourceAmount(perPerson.Resource, perPerson.Amount * settings.CrewSize));
            }

            flowId = resources.AddFlow($"Załoga ({settings.CrewSize} os.)", null, consumption, null);
        }

        private void OnDestroy()
        {
            if (resources != null) resources.RemoveFlow(flowId);
        }
    }
}
