using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MarsColony.Mission
{
    public enum MissionOutcome
    {
        None,
        Victory,
        Defeat
    }

    /// <summary>Jeden cel etapu, np. „Kwatery dla 6 osób” – spełniony albo nie, z opisem postępu.</summary>
    public struct MissionObjective
    {
        public string Label;
        public bool Met;
        public string Progress;
    }

    /// <summary>
    /// Koniec etapu 1 (GDD):
    ///  - odliczanie do dostawy; ok. 40 soli przed terminem okazuje się, czy start się opóźni,
    ///  - w dniu dostawy: wszystkie cele spełnione → statek ląduje na lądowisku → wygrana;
    ///    czegoś brakuje → misja przerwana → porażka,
    ///  - porażka wcześniej, jeśli zginie cała załoga.
    /// </summary>
    public class MissionController : MonoBehaviour
    {
        [SerializeField] private MissionSettings settings;
        [SerializeField] private ColonySettings colony;
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [SerializeField] private CrewManager crew;
        [SerializeField] private BuildingPlacer placer;
        [Tooltip("Rakieta – jej wygląd posłuży jako statek z dostawą")]
        [SerializeField] private Rocket rocket;
        [Tooltip("Moduł lądowiska (tam ląduje dostawa)")]
        [SerializeField] private ModuleDefinition landingPadModule;

        public event Action Ended;

        /// <summary>Sol przylotu dostawy (może się przesunąć przez opóźnienie).</summary>
        public int DeliverySol { get; private set; }
        public bool IsDelayed { get; private set; }
        public bool IsOver => Outcome != MissionOutcome.None;
        public MissionOutcome Outcome { get; private set; }
        public string EndTitle { get; private set; } = "";
        public string EndReason { get; private set; } = "";

        private bool delayDecided;
        private bool deliveryInProgress;
        private GameObject deliveryShip;
        private Vector3 deliveryTarget;
        private float deliveryStartTime;
        private readonly List<MissionObjective> objectives = new List<MissionObjective>();

        private void Awake()
        {
            DeliverySol = colony.DeliverySol;
        }

        private void Update()
        {
            if (IsOver) return;

            if (deliveryInProgress)
            {
                UpdateDeliveryLanding();
                return;
            }

            // Cała załoga zginęła
            if (crew.Members.Count > 0 && crew.AliveCount == 0)
            {
                End(MissionOutcome.Defeat, "Misja zakończona", "Cała załoga zginęła.");
                return;
            }

            DecideDelay();

            if (clock.TotalSols >= DeliverySol) ArriveDelivery();
        }

        // ---------- Cele ----------

        /// <summary>Aktualny stan celów etapu (do panelu „Cele etapu” i ekranu końca).</summary>
        public IReadOnlyList<MissionObjective> EvaluateObjectives()
        {
            objectives.Clear();

            // Kwatery liczymy bez rakiety – według GDD jest w niej za ciasno na stałe mieszkanie.
            int quarters = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.IsBroken || module.GetComponent<Rocket>() != null) continue;
                quarters += module.Definition.QuartersCapacity;
            }

            objectives.Add(new MissionObjective
            {
                Label = $"Kwatery dla {settings.RequiredQuarters} osób (poza rakietą)",
                Met = quarters >= settings.RequiredQuarters,
                Progress = $"{quarters}/{settings.RequiredQuarters}"
            });

            foreach (ModuleDefinition required in settings.RequiredModules)
            {
                if (required == null) continue;
                // Cel = moduł zbudowany i sprawny (bez awarii). Chwilowy brak prądu (np. noc w burzy)
                // nie przekreśla celu – inaczej wynik zależałby od godziny przylotu dostawy.
                string state = "brak";
                bool met = false;
                foreach (ModuleRuntime module in modules.Modules)
                {
                    if (module.Definition != required) continue;
                    if (!module.IsBroken)
                    {
                        met = true;
                        state = module.HasInputs ? "działa" : "gotowy (brak prądu)";
                        if (module.HasInputs) break;
                        continue;
                    }

                    if (!met) state = "awaria";
                }

                if (!met && state == "brak" && HasConstructionSite(required)) state = "w budowie";
                objectives.Add(new MissionObjective { Label = required.DisplayName, Met = met, Progress = state });
            }

            if (settings.FoodResource != null)
            {
                float food = resources.GetAmount(settings.FoodResource);
                objectives.Add(new MissionObjective
                {
                    Label = $"Zapas: {settings.FoodResource.DisplayName.ToLowerInvariant()}",
                    Met = food >= settings.RequiredFood,
                    Progress = $"{TextFormat.Number(food)}/{TextFormat.Number(settings.RequiredFood)} {settings.FoodResource.Unit}"
                });
            }

            return objectives;
        }

        private static bool HasConstructionSite(ModuleDefinition definition)
        {
            foreach (ConstructionSite site in ConstructionSite.Active)
            {
                if (site.Definition == definition) return true;
            }

            return false;
        }

        private bool AllObjectivesMet(out string missing)
        {
            var missingList = new List<string>();
            foreach (MissionObjective objective in EvaluateObjectives())
            {
                if (!objective.Met) missingList.Add($"{objective.Label} ({objective.Progress})");
            }

            missing = string.Join(", ", missingList);
            return missingList.Count == 0;
        }

        // ---------- Dostawa ----------

        /// <summary>Do testów: dostawa przyleci za podaną liczbę soli (bez losowania opóźnienia).</summary>
        public void ForceDeliveryIn(int sols)
        {
            DeliverySol = clock.CurrentSol + Mathf.Max(1, sols);
            delayDecided = true;
            MessageLog.Post($"(test) Dostawa przyleci w solu {DeliverySol}.", 5f);
        }

        private void DecideDelay()
        {
            if (delayDecided || clock.CurrentSol < DeliverySol - settings.DelayDecisionSolsBefore) return;
            delayDecided = true;

            if (UnityEngine.Random.value < settings.DelayChance)
            {
                int delay = UnityEngine.Random.Range(settings.DelaySols.x, settings.DelaySols.y + 1);
                DeliverySol += delay;
                IsDelayed = true;
                MessageLog.Post($"Start dostawy z Ziemi przesunięty o {TextFormat.Sols(delay)} (problem z rakietą). " +
                                $"Nowy termin: sol {DeliverySol}. Racjonujcie zapasy.", 14f);
            }
            else
            {
                MessageLog.Post($"Dostawa wystartowała z Ziemi zgodnie z planem. Przylot: sol {DeliverySol}.", 10f);
            }
        }

        private void ArriveDelivery()
        {
            if (!AllObjectivesMet(out string missing))
            {
                End(MissionOutcome.Defeat, "Misja przerwana",
                    $"W dniu dostawy stacja nie była gotowa na przyjęcie drugiej ekipy. Zabrakło: {missing}.");
                return;
            }

            // Wszystko gotowe – statek z dostawą ląduje na lądowisku.
            ModuleRuntime pad = FindLandingPad();
            deliveryTarget = pad != null ? pad.transform.position : rocket.transform.position + Vector3.right * 10f;
            deliveryShip = Instantiate(rocket.transform.Find("Visual").gameObject, deliveryTarget + Vector3.up * 70f, Quaternion.identity);
            deliveryShip.name = "Statek z dostawą";
            deliveryStartTime = Time.unscaledTime;
            deliveryInProgress = true;
            clock.Freeze();
            placer.CancelPlacement();
            placer.Locked = true;
            MessageLog.Post("Statek z drugą ekipą podchodzi do lądowania!", 0f);
        }

        private ModuleRuntime FindLandingPad()
        {
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition == landingPadModule) return module;
            }

            return null;
        }

        private void UpdateDeliveryLanding()
        {
            float t = Mathf.Clamp01((Time.unscaledTime - deliveryStartTime) / settings.DeliveryDescentSeconds);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            deliveryShip.transform.position = deliveryTarget + Vector3.up * (70f * (1f - eased));
            if (t < 1f) return;

            deliveryInProgress = false;
            int alive = crew.AliveCount;
            End(MissionOutcome.Victory, "Etap 1 zakończony sukcesem!",
                $"Dostawa wylądowała. Stacja jest gotowa na przyjęcie drugiej ekipy. Przeżyło {alive} z {crew.Members.Count} astronautów.");
        }

        // ---------- Koniec ----------

        private void End(MissionOutcome outcome, string title, string reason)
        {
            Outcome = outcome;
            EndTitle = title;
            EndReason = reason;
            clock.Freeze();
            placer.CancelPlacement();
            placer.Locked = true;
            MessageLog.Post("", 0f);
            Ended?.Invoke();
        }

        /// <summary>Statystyki do ekranu końca.</summary>
        public string GetStatsText()
        {
            int built = 0;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module.Definition != null && module.GetComponent<Rocket>() == null) built++;
            }

            return $"Sol {clock.CurrentSol} · załoga: {crew.AliveCount}/{crew.Members.Count} · zbudowane moduły: {built}";
        }

        /// <summary>Od nowa: ładuje scenę jeszcze raz.</summary>
        public void Restart()
        {
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
