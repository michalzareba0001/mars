using UnityEngine;
using UnityEngine.Rendering;

namespace MarsColony.World
{
    /// <summary>
    /// Odbicia na metalu: sonda odbić (Reflection Probe) nad bazą „fotografuje” otoczenie – rude niebo i teren –
    /// a metalowe powierzchnie (rakieta, stal, panele) je odbijają. Odświeżamy ją co kilka sekund, żeby odbicia
    /// nadążały za dniem, nocą i burzą piaskową. Każde odświeżenie rozkłada się na kilka klatek (lekkie, działa
    /// też w przeglądarce).
    /// </summary>
    [RequireComponent(typeof(ReflectionProbe))]
    public class ReflectionProbeUpdater : MonoBehaviour
    {
        [Tooltip("Co ile sekund (czasu rzeczywistego) odświeżać odbicia")]
        [SerializeField, Min(0.5f)] private float interval = 4f;

        private ReflectionProbe probe;
        private int renderId = -1;
        private float nextRender;

        private void Awake()
        {
            probe = GetComponent<ReflectionProbe>();
            probe.mode = ReflectionProbeMode.Realtime;
            probe.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
        }

        private void Start()
        {
            // Pierwsze zdjęcie od razu w całości (teren jest już zbudowany).
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.NoTimeSlicing;
            renderId = probe.RenderProbe();
            nextRender = Time.unscaledTime + interval;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRender) return;
            if (renderId >= 0 && !probe.IsFinishedRendering(renderId)) return;
            probe.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
            renderId = probe.RenderProbe();
            nextRender = Time.unscaledTime + interval;
        }
    }
}
