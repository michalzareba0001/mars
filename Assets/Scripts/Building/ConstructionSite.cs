using MarsColony.Audio;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>
    /// Plac budowy: moduł jest już postawiony na siatce (pola zajęte, materiały zapłacone),
    /// ale działa dopiero, gdy astronauci przepracują przy nim BuildHours godzin.
    /// Do tego czasu wygląda jak półprzezroczysty, pomarańczowy szkielet.
    /// </summary>
    public class ConstructionSite : MonoBehaviour, IGridStatus
    {
        private static readonly List<ConstructionSite> ActiveSites = new List<ConstructionSite>();

        /// <summary>Wszystkie niedokończone place budowy (z nich załoga bierze zadania „zbuduj”).</summary>
        public static IReadOnlyList<ConstructionSite> Active => ActiveSites;

        public ModuleDefinition Definition { get; private set; }
        public RectInt Area { get; private set; }
        public float WorkDone { get; private set; }
        public float WorkRequired => Definition.BuildHours;
        public bool IsComplete => WorkDone >= WorkRequired;
        public float Progress01 => WorkRequired <= 0f ? 1f : Mathf.Clamp01(WorkDone / WorkRequired);

        private ModuleSimulation modules;
        private Renderer[] renderers;
        private Material[][] originalMaterials;

        public void Init(ModuleDefinition definition, RectInt area, ModuleSimulation moduleSimulation,
            Material siteMaterial, Color siteColor)
        {
            Definition = definition;
            Area = area;
            modules = moduleSimulation;

            // Zapamiętujemy prawdziwe materiały i zamieniamy na półprzezroczysty „szkielet”.
            renderers = GetComponentsInChildren<Renderer>();
            originalMaterials = new Material[renderers.Length][];
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", siteColor);
            for (int i = 0; i < renderers.Length; i++)
            {
                originalMaterials[i] = renderers[i].sharedMaterials;
                var site = new Material[originalMaterials[i].Length];
                for (int m = 0; m < site.Length; m++) site[m] = siteMaterial;
                renderers[i].sharedMaterials = site;
                renderers[i].SetPropertyBlock(block);
            }

            ActiveSites.Add(this);
            if (IsComplete) Complete();
        }

        /// <summary>Praca astronauty (godziny już z bonusami specjalizacji i zmęczenia).</summary>
        public void AddWork(float hours)
        {
            if (IsComplete) return;
            WorkDone += hours;
            if (IsComplete) Complete();
        }

        /// <summary>Wczytanie zapisu: ile pracy już zrobiono (pełna praca od razu kończy budowę).</summary>
        public void RestoreWork(float hours)
        {
            if (IsComplete) return;
            WorkDone = Mathf.Max(0f, hours);
            if (IsComplete) Complete();
        }

        public string StatusTitle => Definition.DisplayName;

        public string GetStatusText()
        {
            return $"budowa {Mathf.FloorToInt(Progress01 * 100f)}% ({WorkDone:0.#}/{WorkRequired:0.#} h pracy)";
        }

        private void Complete()
        {
            ActiveSites.Remove(this);
            for (int i = 0; i < renderers.Length; i++)
            {
                renderers[i].sharedMaterials = originalMaterials[i];
                renderers[i].SetPropertyBlock(null);
            }

            if (modules != null) modules.AddModule(gameObject, Definition, Area);
            GameSounds.Play(GameSound.Complete);
            Destroy(this);
        }

        private void OnDestroy()
        {
            ActiveSites.Remove(this);
        }
    }
}
