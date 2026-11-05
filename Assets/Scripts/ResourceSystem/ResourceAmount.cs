using System;
using UnityEngine;

namespace MarsColony.ResourceSystem
{
    /// <summary>Para „zasób + ilość”, np. 2 t materiałów albo 18 kWh energii na sol.</summary>
    [Serializable]
    public struct ResourceAmount
    {
        [SerializeField] private ResourceDefinition resource;
        [SerializeField, Min(0f)] private float amount;

        public ResourceAmount(ResourceDefinition resource, float amount)
        {
            this.resource = resource;
            this.amount = amount;
        }

        public ResourceDefinition Resource => resource;
        public float Amount => amount;
    }
}
