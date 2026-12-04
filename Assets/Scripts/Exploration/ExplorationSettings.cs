using System;
using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Exploration
{
    /// <summary>Rodzaj znaleziska na mapie.</summary>
    public enum FindKind
    {
        /// <summary>Dziwna skała – próbka dla laboratorium astrobiologicznego (ślad życia #1).</summary>
        StrangeRock,
        /// <summary>Meteoryt – próbka naukowa (poparcie Ziemi).</summary>
        Meteorite,
        /// <summary>Złoże diamentów (akt V – wiertnia głębinowa).</summary>
        DiamondDeposit,
        /// <summary>Złoże nowego pierwiastka – aresytu (akt VII – rafineria).</summary>
        ElementDeposit,
        /// <summary>Jaskinia lawowa – ukryta, odsłania ją trzęsienie (akt VI): skamieniałości i schron.</summary>
        Cave
    }

    /// <summary>Ile znalezisk danego rodzaju losować na mapie.</summary>
    [Serializable]
    public struct FindSpawn
    {
        public FindKind kind;
        [Min(0)] public int count;
        [Tooltip("Odległość od rakiety w polach (od–do)")]
        public Vector2 distance;
        [Tooltip("Rozmiar w polach (kwadrat)")]
        [Min(1)] public int size;
        [Tooltip("Model znaleziska")]
        public GameObject prefab;
    }

    /// <summary>
    /// Liczby eksploracji (akt IV): sektory mapy, drony, wyprawy, badanie próbek, znaleziska.
    /// Plik: Assets/Data/Exploration/ExplorationSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "ExplorationSettings", menuName = "Mars Colony/Eksploracja (ustawienia)")]
    public class ExplorationSettings : ScriptableObject
    {
        [Header("Mapa")]
        [Tooltip("Bok sektora w polach (mapa 192×192 → 8×8 sektorów po 24 pola)")]
        [SerializeField, Min(4)] private int sectorSize = 24;
        [Tooltip("Sektory wokół rakiety znane od początku (promień w sektorach)")]
        [SerializeField, Min(0)] private int knownRadius = 0;
        [SerializeField] private int seed = 4242;
        [SerializeField] private List<FindSpawn> finds = new List<FindSpawn>();

        [Header("Drony")]
        [SerializeField] private GameObject dronePrefab;
        [Tooltip("Prędkość lotu (jednostek na sekundę przy prędkości gry ×1)")]
        [SerializeField, Min(0.1f)] private float droneSpeed = 6f;
        [SerializeField, Min(1f)] private float droneAltitude = 9f;
        [Tooltip("Ile godzin gry trwa skan jednego sektora")]
        [SerializeField, Min(0.1f)] private float scanHours = 6f;
        [Tooltip("Ładowanie baterii na stacji po każdym locie (godziny gry)")]
        [SerializeField, Min(0f)] private float rechargeHours = 3f;
        [SerializeField] private ResourceAmount droneEnergyPerSol;
        [SerializeField] private List<ResourceAmount> droneCost = new List<ResourceAmount>();
        [SerializeField, Min(1f)] private float droneBuildHours = 16f;

        [Header("Wyprawy")]
        [SerializeField] private GameObject expeditionPrefab;
        [SerializeField, Min(0.1f)] private float expeditionSpeed = 4f;
        [Tooltip("Ile godzin gry łazik pracuje przy znalezisku (wiercenie, próbki)")]
        [SerializeField, Min(0.1f)] private float expeditionWorkHours = 10f;
        [SerializeField] private ResourceAmount expeditionEnergyPerSol;
        [SerializeField] private List<ResourceAmount> expeditionCost = new List<ResourceAmount>();
        [SerializeField, Min(1f)] private float expeditionBuildHours = 24f;

        [Header("Laboratorium")]
        [Tooltip("Godziny pracy pełnej obsady na zbadanie próbki")]
        [SerializeField, Min(1f)] private float sampleHours = 40f;

        public int SectorSize => sectorSize;
        public int KnownRadius => knownRadius;
        public int Seed => seed;
        public IReadOnlyList<FindSpawn> Finds => finds;
        public GameObject DronePrefab => dronePrefab;
        public float DroneSpeed => droneSpeed;
        public float DroneAltitude => droneAltitude;
        public float ScanHours => scanHours;
        public float RechargeHours => rechargeHours;
        public ResourceAmount DroneEnergyPerSol => droneEnergyPerSol;
        public IReadOnlyList<ResourceAmount> DroneCost => droneCost;
        public float DroneBuildHours => droneBuildHours;
        public GameObject ExpeditionPrefab => expeditionPrefab;
        public float ExpeditionSpeed => expeditionSpeed;
        public float ExpeditionWorkHours => expeditionWorkHours;
        public ResourceAmount ExpeditionEnergyPerSol => expeditionEnergyPerSol;
        public IReadOnlyList<ResourceAmount> ExpeditionCost => expeditionCost;
        public float ExpeditionBuildHours => expeditionBuildHours;
        public float SampleHours => sampleHours;

        public GameObject PrefabFor(FindKind kind)
        {
            foreach (FindSpawn spawn in finds)
                if (spawn.kind == kind && spawn.prefab != null) return spawn.prefab;
            return null;
        }
    }
}
