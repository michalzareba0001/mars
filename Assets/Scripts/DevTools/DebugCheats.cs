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
    ///  F3 – dostawa za 1 sol (sprawdzenie wygranej / porażki),
    ///  F4 – +10 t materiałów i +200 kg jedzenia.
    /// </summary>
    public class DebugCheats : MonoBehaviour
    {
        [SerializeField] private EventManager events;
        [SerializeField] private MissionController mission;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ResourceDefinition materials;
        [SerializeField] private ResourceDefinition food;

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
            if (keyboard.f3Key.wasPressedThisFrame) mission.ForceDeliveryIn(1);

            if (keyboard.f4Key.wasPressedThisFrame)
            {
                resources.Add(materials, 10f);
                resources.Add(food, 200f);
                MessageLog.Post("(test) +10 t materiałów, +200 kg jedzenia.", 4f);
            }
        }
    }
}
