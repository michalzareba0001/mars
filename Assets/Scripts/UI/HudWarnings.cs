using System.Collections.Generic;
using System.Text;
using MarsColony.Building;
using MarsColony.CameraControl;
using MarsColony.Crew;
using MarsColony.Events;
using MarsColony.Landing;
using MarsColony.Mission;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Ostrzeżenia w prawym górnym rogu: zasoby na wyczerpaniu, stojące moduły, problemy załogi.
    /// Kliknięcie w ostrzeżenie przesuwa kamerę na miejsce problemu.
    /// (Zapowiedzi zdarzeń, np. burzy piaskowej, dojdą w kroku 8.)
    /// </summary>
    public class HudWarnings
    {
        private enum Severity
        {
            Info,
            Warning,
            Danger
        }

        private struct Warning
        {
            public string Text;
            public Severity Severity;
            public Vector3? Focus;
        }

        private const int MaxShown = 6;
        private const float ResourceWarningSols = 10f;
        private const float ResourceDangerSols = 3f;

        private readonly VisualElement container;
        private readonly ResourceManager resources;
        private readonly ModuleSimulation modules;
        private readonly CrewManager crew;
        private readonly SolClock clock;
        private readonly IsometricCameraController cameraController;
        private readonly EventManager events;
        private readonly MissionController mission;
        private readonly List<Warning> warnings = new List<Warning>();
        private string lastSignature = "";

        public HudWarnings(VisualElement root, ResourceManager resources, ModuleSimulation modules,
            CrewManager crew, SolClock clock, IsometricCameraController cameraController,
            EventManager events, MissionController mission)
        {
            container = root.Q("warnings");
            this.resources = resources;
            this.modules = modules;
            this.crew = crew;
            this.clock = clock;
            this.cameraController = cameraController;
            this.events = events;
            this.mission = mission;
        }

        public void Refresh()
        {
            Collect();

            // Przebudowujemy listę tylko, gdy coś się zmieniło (żeby nie migało i nie tworzyło śmieci).
            var signature = new StringBuilder();
            foreach (Warning w in warnings) signature.Append(w.Text).Append('|');
            if (signature.ToString() == lastSignature) return;
            lastSignature = signature.ToString();

            container.Clear();
            for (int i = 0; i < warnings.Count && i < MaxShown; i++)
            {
                container.Add(CreateItem(warnings[i]));
            }
        }

        private void Collect()
        {
            warnings.Clear();

            // Burza piaskowa
            if (events != null && events.IsStormActive)
            {
                int left = Mathf.Max(1, Mathf.CeilToInt(events.StormSolsLeft));
                string name = events.IsCyclone ? "Cyklon piaskowy" : "Burza piaskowa";
                Add($"{name} – jeszcze ok. {TextFormat.Sols(left)}. Wyjścia zabronione.", Severity.Danger);
            }
            else if (events != null && events.IsStormForecast)
            {
                int until = Mathf.Max(0, Mathf.CeilToInt(events.SolsUntilStorm));
                string name = events.IsCyclone ? "Cyklon piaskowy" : "Burza piaskowa";
                Add(until > 0 ? $"{name} za {TextFormat.Sols(until)} – naładuj baterie" : $"{name} nadciąga!",
                    until <= 1 ? Severity.Danger : Severity.Warning);
            }

            // Dostawa – przypomnienie na ostatniej prostej
            if (mission != null && !mission.IsOver)
            {
                int toDelivery = mission.Deliveries.NextDeliverySol - clock.CurrentSol;
                if (toDelivery <= 10) Add($"Statek z Ziemi za {TextFormat.Sols(Mathf.Max(0, toDelivery))}", Severity.Info);
            }

            // Zasoby
            foreach (ResourceDefinition r in resources.Resources)
            {
                // Surowce pośrednie: brak widać przy budynku, który ich potrzebuje.
                if (r.Secondary) continue;
                float amount = resources.GetAmount(r);
                float balance = resources.GetBalancePerSol(r);
                if (amount <= 0.001f && balance <= 0f && resources.GetConsumptionPerSol(r) > 0f)
                {
                    Add($"Brak: {r.DisplayName}!", Severity.Danger);
                    continue;
                }

                float sols = resources.SolsUntilEmpty(r);
                if (float.IsInfinity(sols) || sols >= ResourceWarningSols) continue;
                // Energia waha się z dniem i nocą – ostrzegamy tylko, gdy jest jej naprawdę mało.
                if (r.HasCapacity && amount > resources.GetCapacity(r) * 0.25f) continue;
                int whole = Mathf.FloorToInt(sols);
                Add(whole < 1 ? $"{r.DisplayName} kończy się!" : $"{r.DisplayName} kończy się za {TextFormat.Sols(whole)}",
                    sols < ResourceDangerSols ? Severity.Danger : Severity.Warning);
            }

            // Moduły
            foreach (ModuleRuntime module in modules.Modules)
            {
                ModuleState state = module.GetState(clock);
                if (state == ModuleState.Broken)
                {
                    Add($"{module.Definition.DisplayName}: awaria – potrzebna naprawa", Severity.Danger, module.transform.position);
                }
                else if (module.Dust > 0f)
                {
                    Add($"{module.Definition.DisplayName}: zapylone (moc {Mathf.RoundToInt(module.DustEfficiency * 100f)}%)",
                        Severity.Warning, module.transform.position);
                }

                if (state == ModuleState.MissingInput)
                {
                    // Np. „brak prądu” albo „niepodłączony – poprowadź kabel do bazy”.
                    string why = module.GetStatusText(clock);
                    Add($"{module.Definition.DisplayName}: {why}", Severity.Warning, module.transform.position);
                }
                else if (state == ModuleState.NoCare)
                {
                    Add($"{module.Definition.DisplayName}: brak opieki", Severity.Warning, module.transform.position);
                }
                else if (state == ModuleState.NoStaff)
                {
                    Add($"{module.Definition.DisplayName}: {module.GetStatusText(clock)}", Severity.Warning, module.transform.position);
                }
            }

            // Załoga
            bool hasMedBay = false, hasCemetery = Cemetery.FindFree(Vector3.zero) != null;
            foreach (ModuleRuntime module in modules.Modules) if (module != null && module.PatientBeds > 0) hasMedBay = true;
            foreach (Astronaut a in crew.Members)
            {
                if (a.IsDead)
                {
                    // Niepochowane ciało, a nie ma gdzie pochować.
                    if (!a.IsBuried && !hasCemetery)
                        Add($"Ciało: {a.DisplayName} – zbuduj cmentarz (morale spada)", Severity.Warning, a.transform.position);
                    continue;
                }

                Vector3 position = a.transform.position;
                if (a.IsExposedToStorm)
                {
                    int hours = Mathf.Max(1, Mathf.CeilToInt(a.StormHoursLeft));
                    Add($"{a.DisplayName}: poza bazą w burzy – zginie za ok. {hours} h", Severity.Danger, position);
                }
                if (a.IsPatient && !a.InTreatment)
                {
                    string where = hasMedBay ? "brak wolnego łóżka w ambulatorium" : "zbuduj ambulatorium";
                    Add($"{a.DisplayName}: {a.Condition.name} – {where}", a.Condition.serious ? Severity.Danger : Severity.Warning, position);
                }
                if (a.Health < 30f) Add($"{a.DisplayName}: zdrowie krytyczne ({Mathf.RoundToInt(a.Health)})", Severity.Danger, position);
                else if (a.Health < 60f) Add($"{a.DisplayName}: słabe zdrowie ({Mathf.RoundToInt(a.Health)})", Severity.Warning, position);
                if (a.Fatigue >= 90f) Add($"{a.DisplayName}: wyczerpanie", Severity.Warning, position);
                if (a.Morale < 30f) Add($"{a.DisplayName}: niskie morale", Severity.Warning, position);
            }

            // Prysznice: brak (higiena najwyżej 50 – chusteczki w rakiecie) albo za mało miejsc na tyle osób.
            int showers = crew.ShowerCapacity;
            int people = crew.AliveCount;
            if (people > 0 && showers > 0 && people > showers)
            {
                Add($"Prysznice: {people} osób, miejsca dla {showers} – ulepsz prysznice (higiena spada szybciej)", Severity.Warning);
            }
            else if (people > 0 && showers == 0)
            {
                bool dirty = false;
                foreach (Astronaut a in crew.Members) if (!a.IsDead && a.Hygiene < 40f) dirty = true;
                if (dirty) Add("Brak pryszniców – w rakiecie higiena najwyżej do 50", Severity.Info);
            }

            // Kapsuły czekające na rozładunek
            foreach (SupplyCapsule capsule in SupplyCapsule.Active)
            {
                Add($"{capsule.Definition.DisplayName}: paczki do rozładunku – {capsule.PackagesLeft}",
                    Severity.Info, capsule.transform.position);
            }

            // Najpierw najgroźniejsze
            warnings.Sort((x, y) => y.Severity.CompareTo(x.Severity));
        }

        private void Add(string text, Severity severity, Vector3? focus = null)
        {
            warnings.Add(new Warning { Text = text, Severity = severity, Focus = focus });
        }

        private VisualElement CreateItem(Warning warning)
        {
            var item = new VisualElement();
            item.AddToClassList("warning");
            if (warning.Severity == Severity.Danger) item.AddToClassList("warning--danger");
            if (warning.Severity == Severity.Info) item.AddToClassList("warning--info");

            var text = new Label(warning.Text);
            text.AddToClassList("warning__text");
            item.Add(text);

            if (warning.Focus.HasValue && cameraController != null)
            {
                var hint = new Label("pokaż");
                hint.AddToClassList("warning__hint");
                item.Add(hint);
                Vector3 target = warning.Focus.Value;
                item.RegisterCallback<ClickEvent>(_ => cameraController.FocusOn(target));
            }
            else
            {
                item.pickingMode = PickingMode.Ignore;
                text.pickingMode = PickingMode.Ignore;
            }

            return item;
        }
    }
}
