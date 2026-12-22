using System.Collections.Generic;
using MarsColony.Events;
using MarsColony.Mission;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Panel bieżącej misji (lewa strona: tytuł, podpowiedź, cele), pomarańczowa mgiełka w czasie burzy
    /// i ekran końca gry z przyciskiem „Zagraj ponownie”.
    /// </summary>
    public class HudMission
    {
        private const float StormOverlayOpacity = 0.28f;

        private readonly MissionController mission;
        private readonly EventManager events;
        private readonly Label objectivesAct;
        private readonly Label objectivesTitle;
        private readonly Label objectivesHint;
        private readonly Label objectivesControls;
        private readonly VisualElement objectivesList;
        /// <summary>Misje w tle (czekają na statek) – pod celami bieżącej misji.</summary>
        private readonly VisualElement backgroundList;
        private readonly VisualElement stormOverlay;
        private readonly VisualElement endScreen;
        private readonly Label endTitle;
        private readonly Label endReason;
        private readonly VisualElement endObjectives;
        private readonly Label endStats;
        private string lastObjectivesSignature = "";

        public HudMission(VisualElement root, MissionController mission, EventManager events)
        {
            this.mission = mission;
            this.events = events;
            objectivesAct = root.Q<Label>("objectives-act");
            objectivesTitle = root.Q<Label>("objectives-title");
            objectivesHint = root.Q<Label>("objectives-hint");
            objectivesControls = root.Q<Label>("objectives-controls");
            objectivesList = root.Q("objectives-list");
            backgroundList = new VisualElement { pickingMode = PickingMode.Ignore };
            backgroundList.style.marginTop = 6;
            backgroundList.AddToClassList("hidden");
            objectivesList.parent.Add(backgroundList);
            stormOverlay = root.Q("storm-overlay");
            endScreen = root.Q("end-screen");
            endTitle = root.Q<Label>("end-title");
            endReason = root.Q<Label>("end-reason");
            endObjectives = root.Q("end-objectives");
            endStats = root.Q<Label>("end-stats");
            root.Q<Button>("end-restart").clicked += mission.Restart;

            mission.Ended += ShowEndScreen;
        }

        /// <summary>Telefon / tablet (także przeglądarka na telefonie) – porady o sterowaniu w wersji dotykowej.</summary>
        private static bool IsTouchDevice =>
            UnityEngine.Application.isMobilePlatform && UnityEngine.InputSystem.Touchscreen.current != null;

        public void Unsubscribe()
        {
            mission.Ended -= ShowEndScreen;
        }

        /// <summary>Co klatkę – płynna mgiełka burzy.</summary>
        public void UpdateStormOverlay()
        {
            float intensity = events != null ? events.StormIntensity01 : 0f;
            stormOverlay.style.opacity = intensity * StormOverlayOpacity;
        }

        public void Refresh()
        {
            MissionDefinition current = mission.Current;
            if (objectivesAct != null)
            {
                ActDefinition act = current != null ? current.Act : null;
                objectivesAct.text = act != null ? act.Heading.ToUpperInvariant() : "";
                objectivesAct.EnableInClassList("hidden", act == null);
            }

            if (current == null)
            {
                objectivesTitle.text = "Wszystkie misje wykonane";
                objectivesHint.text = $"Rozbudowuj bazę. Następny statek: sol {mission.Deliveries.NextDeliverySol}.";
            }
            else
            {
                objectivesTitle.text = $"Misja {mission.CurrentNumber}/{mission.MissionCount} · {current.Title}";
                objectivesHint.text = current.Hint;
            }

            if (objectivesControls != null)
            {
                string tip = current != null ? current.ControlsTip(IsTouchDevice) : "";
                objectivesControls.text = tip;
                objectivesControls.EnableInClassList("hidden", string.IsNullOrEmpty(tip));
            }

            IReadOnlyList<MissionObjective> objectives = mission.EvaluateObjectives();
            string signature = "";
            foreach (MissionObjective o in objectives) signature += o.Label + o.Met + o.Progress + "|";
            foreach (MissionDefinition waiting in mission.Background)
            {
                signature += "#" + waiting.Title;
                foreach (MissionObjective o in mission.EvaluateObjectives(waiting)) signature += o.Label + o.Met + o.Progress + "|";
            }

            if (signature == lastObjectivesSignature) return;
            lastObjectivesSignature = signature;

            FillObjectives(objectivesList, mission.EvaluateObjectives());
            FillBackground();
        }

        /// <summary>„W tle: …” – misje, które czekają już tylko na statek, z ich celami.</summary>
        private void FillBackground()
        {
            backgroundList.Clear();
            backgroundList.EnableInClassList("hidden", mission.Background.Count == 0);
            foreach (MissionDefinition waiting in mission.Background)
            {
                var title = new Label($"W tle · {waiting.Title}") { pickingMode = PickingMode.Ignore };
                title.AddToClassList("objectives__hint");
                title.style.marginBottom = 2;
                title.style.unityFontStyleAndWeight = UnityEngine.FontStyle.Bold;
                backgroundList.Add(title);

                var list = new VisualElement { pickingMode = PickingMode.Ignore };
                FillObjectives(list, mission.EvaluateObjectives(waiting));
                backgroundList.Add(list);
            }
        }

        private static void FillObjectives(VisualElement container, IReadOnlyList<MissionObjective> objectives)
        {
            container.Clear();
            foreach (MissionObjective objective in objectives)
            {
                var row = new VisualElement { pickingMode = PickingMode.Ignore };
                row.AddToClassList("objective");
                if (objective.Met) row.AddToClassList("objective--met");

                var dot = new VisualElement { pickingMode = PickingMode.Ignore };
                dot.AddToClassList("objective__dot");
                row.Add(dot);

                if (objective.Optional) row.AddToClassList("objective--optional");
                string text = objective.Optional ? objective.Label + " (opcjonalnie)" : objective.Label;
                var label = new Label(text) { pickingMode = PickingMode.Ignore };
                label.AddToClassList("objective__label");
                row.Add(label);

                var progress = new Label(objective.Progress) { pickingMode = PickingMode.Ignore };
                progress.AddToClassList("objective__progress");
                row.Add(progress);

                container.Add(row);
            }
        }

        private void ShowEndScreen()
        {
            endTitle.text = mission.EndTitle;
            endReason.text = mission.EndReason;
            endStats.text = mission.GetStatsText();
            FillObjectives(endObjectives, mission.EvaluateObjectives());
            endScreen.EnableInClassList("end-screen--victory", mission.Outcome == MissionOutcome.Victory);
            endScreen.EnableInClassList("end-screen--defeat", mission.Outcome == MissionOutcome.Defeat);
            endScreen.RemoveFromClassList("hidden");
        }
    }
}
