using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Dołączany do każdego postawionego budynku: co to za moduł i które pola zajmuje.
    /// Stan pracy modułu (prąd, produkcja) jest w osobnym komponencie ModuleRuntime.
    /// </summary>
    public class PlacedBuilding : MonoBehaviour
    {
        public ModuleDefinition Definition { get; private set; }
        public RectInt Area { get; private set; }
        /// <summary>Port rakiety, do którego moduł jest zadokowany (null dla wolnostojących).</summary>
        public Rocket.DockingPort Port { get; private set; }

        public void Init(ModuleDefinition definition, RectInt area, Rocket.DockingPort port)
        {
            Definition = definition;
            Area = area;
            Port = port;
        }
    }
}
