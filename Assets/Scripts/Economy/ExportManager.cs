using System;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Mission;
using MarsColony.Progress;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Economy
{
    /// <summary>
    /// Eksport (akt V): z panelu kosmoportu startuje kapsuła zwrotna ze szlifowanymi diamentami. Kosztuje paliwo i energię,
    /// a Fundusze wpływają od razu (kontrakt z Ziemią). Kolejna kapsuła po kilku solach. Licznik „exported” (kg),
    /// sygnał „first_export”.
    /// </summary>
    public class ExportManager : MonoBehaviour, IBuildingPanelExtension, ISaveExtension
    {
        [SerializeField] private EconomySettings settings;

        public float ExportedKg { get; private set; }
        public string SaveKey => "export";

        private SolClock clock;
        private ResourceManager resources;
        private DeliveryManager deliveries;
        private double readySol;

        private void Awake()
        {
            clock = FindAnyObjectByType<SolClock>();
            resources = FindAnyObjectByType<ResourceManager>();
            deliveries = FindAnyObjectByType<DeliveryManager>();
        }

        private void OnEnable()
        {
            BuildingPanelExtensions.Register(this);
            SaveExtensions.Register(this);
            ProgressCounters.Register("exported", () => ExportedKg);
        }

        private void OnDisable()
        {
            BuildingPanelExtensions.Unregister(this);
            SaveExtensions.Unregister(this);
        }

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (settings == null || deliveries == null || module == null || module.Definition != deliveries.SpaceportModule) return null;
            float stock = settings.Diamonds != null ? resources.GetAmount(settings.Diamonds) : 0f;
            float load = Mathf.Min(stock, settings.CapsuleCapacity);
            var info = new BuildingPanelInfo
            {
                Title = "Eksport na Ziemię",
                Text = $"Szlifowane diamenty: {TextFormat.Number(stock)} kg · cena {TextFormat.Number(settings.DiamondPrice)} mln/kg · " +
                       $"wysłano łącznie {TextFormat.Number(ExportedKg)} kg"
            };

            string why = null;
            if (!module.IsOperational) why = "kosmoport nie działa";
            else if (deliveries.Ship != null) why = "na płycie stoi statek";
            else if (clock.TotalSols < readySol) why = $"kolejna kapsuła za {TextFormat.Sols(Mathf.CeilToInt((float)(readySol - clock.TotalSols)))}";
            else if (load < 1f) why = "za mało diamentów (min. 1 kg)";
            else if (!resources.CanAfford(settings.LaunchCost)) why = $"brakuje: {resources.DescribeMissing(settings.LaunchCost)}";
            if (why != null) info.Text += $"\nStart niemożliwy: {why}.";

            info.Add($"Wyślij kapsułę ({TextFormat.Number(load)} kg → {TextFormat.Number(load * settings.DiamondPrice)} mln)", why == null,
                () => Launch(module, load));
            return info;
        }

        private void Launch(ModuleRuntime spaceport, float kg)
        {
            if (!resources.TrySpend(settings.LaunchCost)) return;
            resources.Add(settings.Diamonds, -kg);
            readySol = clock.TotalSols + settings.CooldownSols;
            ExportedKg += kg;
            GameSounds.Play(GameSound.Click);
            Vector3 pad = spaceport.transform.position + Vector3.up * 0.4f;
            ShuttleFlight.Launch(settings.CapsulePrefab, pad, true, 70f, 7f, null);
            var program = ColonyProgram.Instance;
            program?.AddFunds(kg * settings.DiamondPrice, $"eksport {TextFormat.Number(kg)} kg diamentów");
            program?.ChangeSupport(settings.SupportPerExport, "marsjańskie diamenty na Ziemi");
            StoryManager.Instance?.RaiseSignal("first_export");
        }

        [Serializable]
        private class State
        {
            public float exported;
            public double readySol;
        }

        public string Capture(Func<ModuleRuntime, int> idOf) => JsonUtility.ToJson(new State { exported = ExportedKg, readySol = readySol });

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            if (string.IsNullOrEmpty(state)) return;
            State s = JsonUtility.FromJson<State>(state);
            ExportedKg = s.exported;
            readySol = s.readySol;
        }
    }
}
