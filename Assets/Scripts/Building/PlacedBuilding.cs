using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Dołączany do każdego postawionego budynku: co to za moduł i które pola zajmuje.
    /// Stan pracy modułu (prąd, produkcja) jest w osobnym komponencie ModuleRuntime,
    /// a złącza segmentu bazy – w BaseSegment.
    /// </summary>
    public class PlacedBuilding : MonoBehaviour
    {
        public ModuleDefinition Definition { get; private set; }
        public RectInt Area { get; private set; }
        /// <summary>Złącze innego segmentu, do którego ten jest podpięty (null dla wolnostojących).</summary>
        public BaseSegment.Connector AttachedTo { get; private set; }

        public void Init(ModuleDefinition definition, RectInt area, BaseSegment.Connector attachedTo)
        {
            Definition = definition;
            Area = area;
            AttachedTo = attachedTo;
        }
    }
}
