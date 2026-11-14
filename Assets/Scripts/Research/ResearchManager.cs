using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Research
{
    /// <summary>
    /// Drzewko badań: gracz wybiera w panelu centrum badań naukowych jedno badanie naraz, a obsługa centrum
    /// je prowadzi. Postęp = osobo-sole pracy (5 osób przez 30 soli = 150). Po skończeniu badanie daje stałą
    /// premię do produkcji zasobu (ResourceManager.SetProductionBonus) i/lub jednorazową nagrodę.
    /// Postęp rozpoczętych badań nie przepada przy zmianie wyboru.
    /// </summary>
    public class ResearchManager : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private ModuleSimulation modules;
        [Tooltip("Wszystkie badania w grze (kolejność = kolejność w panelu)")]
        [SerializeField] private List<ResearchDefinition> research = new List<ResearchDefinition>();

        private readonly HashSet<ResearchDefinition> completed = new HashSet<ResearchDefinition>();
        private readonly Dictionary<ResearchDefinition, float> progress = new Dictionary<ResearchDefinition, float>();

        /// <summary>Badanie prowadzone teraz (null = nic nie wybrano – centrum czeka).</summary>
        public ResearchDefinition Current { get; private set; }

        /// <summary>Ile osób (z wydajnością) bada teraz we wszystkich centrach.</summary>
        public float Workforce { get; private set; }

        /// <summary>Coś się zmieniło (wybór, koniec badania) – panel się odświeża.</summary>
        public event Action Changed;

        public IReadOnlyList<ResearchDefinition> All => research;
        public int CompletedCount => completed.Count;

        public bool IsCompleted(ResearchDefinition r) => r != null && completed.Contains(r);

        /// <summary>Można je zacząć: nieukończone, a wszystkie wymagane już skończone.</summary>
        public bool IsAvailable(ResearchDefinition r)
        {
            if (r == null || completed.Contains(r)) return false;
            foreach (ResearchDefinition need in r.Prerequisites)
            {
                if (need != null && !completed.Contains(need)) return false;
            }

            return true;
        }

        public float GetProgress01(ResearchDefinition r) =>
            r != null && progress.TryGetValue(r, out float done) ? Mathf.Clamp01(done / r.WorkPersonSols) : 0f;

        /// <summary>Ile soli zostało przy obecnej obsadzie (∞, gdy nikt nie bada).</summary>
        public float SolsLeft(ResearchDefinition r)
        {
            if (r == null || Workforce <= 0.01f) return float.PositiveInfinity;
            progress.TryGetValue(r, out float done);
            return Mathf.Max(0f, r.WorkPersonSols - done) / Workforce;
        }

        /// <summary>Wybór badania w panelu centrum.</summary>
        public void Select(ResearchDefinition r)
        {
            if (!IsAvailable(r) || r == Current) return;
            Current = r;
            MessageLog.Post($"Centrum badań: rozpoczęto badanie „{r.DisplayName}” ({r.DescribeEffect()}).", 4f);
            Changed?.Invoke();
        }

        /// <summary>Suma premii z ukończonych badań dla zasobu (0.08 = +8%).</summary>
        public float GetBonus(ResourceDefinition resource)
        {
            float sum = 0f;
            foreach (ResearchDefinition r in completed)
            {
                if (r.BonusResource == resource) sum += r.BonusPercent;
            }

            return sum;
        }

        /// <summary>Np. „energia +8%, jedzenie +3%” – premie z ukończonych badań.</summary>
        public string DescribeBonuses()
        {
            var parts = new List<string>();
            foreach (ResourceDefinition resource in resources.Resources)
            {
                float bonus = GetBonus(resource);
                if (bonus > 0f) parts.Add($"{resource.DisplayName.ToLowerInvariant()} +{Mathf.RoundToInt(bonus * 100f)}%");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "brak";
        }

        private void Update()
        {
            float sols = clock.DeltaSols;
            Workforce = CountWorkforce();
            if (sols <= 0f || Current == null || Workforce <= 0f) return;

            progress.TryGetValue(Current, out float done);
            done += Workforce * sols;
            progress[Current] = done;
            if (done >= Current.WorkPersonSols) Complete(Current);
        }

        /// <summary>Obsada wszystkich działających centrów badań (suma wydajności pracujących osób).</summary>
        private float CountWorkforce()
        {
            float total = 0f;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (!module.Definition.IsResearchCenter || !module.IsOperational || !module.IsStaffed) continue;
                total += module.StaffEfficiency * module.MaxWorkers;
            }

            return total;
        }

        private void Complete(ResearchDefinition r)
        {
            completed.Add(r);
            progress.Remove(r);
            Current = null;
            ApplyBonuses();

            var received = new List<string>();
            foreach (ResourceAmount a in r.Reward)
            {
                if (a.Resource == null) continue;
                float got = resources.Add(a.Resource, a.Amount);
                received.Add($"+{ResourceManager.FormatNumber(got)} {a.Resource.Unit} {a.Resource.DisplayName.ToLowerInvariant()}");
            }

            string effect = r.BonusResource != null
                ? $"{r.BonusResource.DisplayName.ToLowerInvariant()} +{Mathf.RoundToInt(r.BonusPercent * 100f)}% produkcji"
                : "";
            if (received.Count > 0) effect += (effect.Length > 0 ? ", " : "") + string.Join(", ", received);
            GameSounds.Play(GameSound.Complete);
            MessageLog.Post($"Badanie ukończone: {r.DisplayName} – {effect}. Wybierz kolejne w centrum badań.", 10f, true);
            Changed?.Invoke();
        }

        /// <summary>Przelicza premie do produkcji wszystkich zasobów.</summary>
        private void ApplyBonuses()
        {
            foreach (ResourceDefinition resource in resources.Resources)
            {
                resources.SetProductionBonus(resource, 1f + GetBonus(resource));
            }
        }

        // ---------- Zapis gry ----------

        public SaveSystem.ResearchSave CaptureState()
        {
            var state = new SaveSystem.ResearchSave { current = Current != null ? Current.name : "" };
            foreach (ResearchDefinition r in completed) state.completed.Add(r.name);
            foreach (KeyValuePair<ResearchDefinition, float> pair in progress)
            {
                state.progress.Add(new SaveSystem.ResearchProgressSave { research = pair.Key.name, personSols = pair.Value });
            }

            return state;
        }

        /// <summary>Wczytanie zapisu: ukończone badania i postęp (bez ponownych nagród jednorazowych).</summary>
        public void RestoreState(SaveSystem.ResearchSave state)
        {
            completed.Clear();
            progress.Clear();
            Current = null;
            if (state != null)
            {
                foreach (string name in state.completed)
                {
                    ResearchDefinition r = Find(name);
                    if (r != null) completed.Add(r);
                }

                foreach (SaveSystem.ResearchProgressSave saved in state.progress)
                {
                    ResearchDefinition r = Find(saved.research);
                    if (r != null && !completed.Contains(r)) progress[r] = Mathf.Max(0f, saved.personSols);
                }

                ResearchDefinition current = Find(state.current);
                if (IsAvailable(current)) Current = current;
            }

            ApplyBonuses();
            Changed?.Invoke();
        }

        private ResearchDefinition Find(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            foreach (ResearchDefinition r in research)
            {
                if (r != null && r.name == name) return r;
            }

            return null;
        }
    }
}
