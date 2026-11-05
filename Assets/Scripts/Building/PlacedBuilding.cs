using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Dołączany do każdego postawionego budynku: co to za moduł i które pola zajmuje.
    /// W kolejnych krokach (zasoby, awarie) właśnie po nim rozpoznamy moduł.
    /// </summary>
    public class PlacedBuilding : MonoBehaviour
    {
        public ModuleDefinition Definition { get; private set; }
        public RectInt Area { get; private set; }
        /// <summary>Port rakiety, do którego moduł jest zadokowany (null dla wolnostojących).</summary>
        public Rocket.DockingPort Port { get; private set; }
        /// <summary>Numer przepływu zasobów w ResourceManager (produkcja/zużycie tego modułu).</summary>
        public int ResourceFlowId { get; private set; }

        public void Init(ModuleDefinition definition, RectInt area, Rocket.DockingPort port, int resourceFlowId)
        {
            Definition = definition;
            Area = area;
            Port = port;
            ResourceFlowId = resourceFlowId;
        }
    }
}
