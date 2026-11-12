using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.Networks;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.SaveSystem
{
    /// <summary>
    /// Spis wszystkich definicji (moduły, zasoby, połączenia, specjalizacje, kapsuły), żeby zapis mógł
    /// trzymać je po nazwie, a wczytanie – znaleźć z powrotem. Listy uzupełnia się same w edytorze
    /// (SaveRegistrySetup – przy starcie edytora i przed buildem), więc nowy moduł nie wymaga ręcznej roboty.
    /// </summary>
    [CreateAssetMenu(fileName = "SaveRegistry", menuName = "Mars Colony/Rejestr zapisu")]
    public class SaveRegistry : ScriptableObject
    {
        [SerializeField] private List<ModuleDefinition> modules = new List<ModuleDefinition>();
        [SerializeField] private List<ResourceDefinition> resources = new List<ResourceDefinition>();
        [SerializeField] private List<LinkDefinition> links = new List<LinkDefinition>();
        [SerializeField] private List<SpecializationDefinition> specializations = new List<SpecializationDefinition>();
        [SerializeField] private List<CapsuleDefinition> capsules = new List<CapsuleDefinition>();

        private Dictionary<string, Object> lookup;

        public ModuleDefinition Module(string name) => Find<ModuleDefinition>(name);
        public ResourceDefinition Resource(string name) => Find<ResourceDefinition>(name);
        public LinkDefinition Link(string name) => Find<LinkDefinition>(name);
        public SpecializationDefinition Specialization(string name) => Find<SpecializationDefinition>(name);
        public CapsuleDefinition Capsule(string name) => Find<CapsuleDefinition>(name);

        private T Find<T>(string name) where T : Object
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (lookup == null)
            {
                lookup = new Dictionary<string, Object>();
                AddAll(modules);
                AddAll(resources);
                AddAll(links);
                AddAll(specializations);
                AddAll(capsules);
            }

            // Ta sama nazwa może się powtórzyć w różnych typach – klucz zawiera typ.
            return lookup.TryGetValue(typeof(T).Name + "/" + name, out Object found) ? found as T : null;
        }

        private void AddAll<T>(List<T> items) where T : Object
        {
            foreach (T item in items)
            {
                if (item != null) lookup[typeof(T).Name + "/" + item.name] = item;
            }
        }

#if UNITY_EDITOR
        /// <summary>Podmienia listy (SaveRegistrySetup). Zwraca true, gdy coś się zmieniło.</summary>
        public bool SetContents(List<ModuleDefinition> newModules, List<ResourceDefinition> newResources,
            List<LinkDefinition> newLinks, List<SpecializationDefinition> newSpecializations, List<CapsuleDefinition> newCapsules)
        {
            bool changed = Replace(modules, newModules) | Replace(resources, newResources) | Replace(links, newLinks)
                           | Replace(specializations, newSpecializations) | Replace(capsules, newCapsules);
            lookup = null;
            return changed;
        }

        private static bool Replace<T>(List<T> target, List<T> source)
        {
            bool same = target.Count == source.Count;
            for (int i = 0; same && i < source.Count; i++) same = Equals(target[i], source[i]);
            if (same) return false;
            target.Clear();
            target.AddRange(source);
            return true;
        }
#endif
    }
}
