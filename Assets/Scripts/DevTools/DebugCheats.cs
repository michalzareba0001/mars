using MarsColony.Events;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.InputSystem;

// Namespace "DevTools", a nie "Debug": przy "MarsColony.Debug" słowo Debug
// oznaczałoby namespace zamiast klasy Unity do logów.
namespace MarsColony.DevTools
{
    /// <summary>
    /// Skróty do testowania (tylko w edytorze i w buildach deweloperskich – w zwykłym buildzie nic nie robią):
    ///  F1 – burza piaskowa za pół sola,
    ///  F2 – awaria losowego modułu,
    ///  F3 – dostawa za 1 sol,
    ///  F4 – +10 t materiałów i +200 kg jedzenia,
    ///  F6 – cyklon piaskowy za pół sola,
    ///  F7 – narodziny dziecka,
    ///  F8 – dzieci starsze o 90 soli,
    ///  F9 – zaznaczony astronauta (albo losowy) choruje / ma wypadek (na zmianę),
    ///  F10 – zaznaczony astronauta umiera (test pochówku).
    /// </summary>
    public class DebugCheats : MonoBehaviour
    {
        [SerializeField] private EventManager events;
        [SerializeField] private MissionController mission;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ResourceDefinition materials;
        [SerializeField] private ResourceDefinition food;
        [SerializeField] private MarsColony.Crew.CrewManager crew;
        private bool injuryNext;

        private void Update()
        {
            // Tylko w edytorze i w buildzie deweloperskim (Debug.isDebugBuild jest true w obu).
            if (!Debug.isDebugBuild) return;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (keyboard.f1Key.wasPressedThisFrame)
            {
                events.ForceStormIn(0.5f);
                MessageLog.Post("(test) Burza piaskowa za pół sola.", 4f);
            }

            if (keyboard.f2Key.wasPressedThisFrame) events.ForceRandomBreakdown();
            if (keyboard.f6Key.wasPressedThisFrame)
            {
                events.ForceCycloneIn(0.5f);
                MessageLog.Post("(test) Cyklon piaskowy za pół sola.", 4f);
            }
            if (keyboard.f3Key.wasPressedThisFrame) mission.Deliveries.ForceDeliveryIn(1);
            if (keyboard.f7Key.wasPressedThisFrame && crew != null && crew.Members.Count > 0) crew.SpawnChild();
            if (keyboard.f8Key.wasPressedThisFrame && crew != null)
            {
                crew.AgeChildren(90f);
                MessageLog.Post("(test) Dzieci starsze o 90 soli.", 4f);
            }

            if (keyboard.f9Key.wasPressedThisFrame && crew != null && crew.Medical != null)
            {
                MarsColony.Crew.Astronaut target = crew.Selected;
                if (target == null)
                {
                    foreach (MarsColony.Crew.Astronaut a in crew.Members) if (!a.IsDead && !a.IsPatient) target = a;
                }

                injuryNext = !injuryNext;
                if (target != null) crew.Afflict(target, crew.Medical.Pick(injuryNext));
            }

            if (keyboard.f10Key.wasPressedThisFrame && crew != null && crew.Selected != null) crew.Selected.DebugKill();

            if (keyboard.f4Key.wasPressedThisFrame)
            {
                resources.Add(materials, 10f);
                resources.Add(food, 200f);
                MessageLog.Post("(test) +10 t materiałów, +200 kg jedzenia.", 4f);
            }
        }
    }
}
