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
        Cave,
        /// <summary>Bogate złoże diamentów na płaskowyżu w górach – ukryte, odsłania je misja „Daleki transport” (akt VI).</summary>
        MountainDiamonds,
        /// <summary>Bogate złoże rudy na innym płaskowyżu w górach – odsłania je ta sama misja (akt VI), kopalnia górska.</summary>
        MountainOre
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

        [Header("Wyprawy piesze (akt I – zanim są drony)")]
        [Tooltip("Do jakiej odległości od rakiety (środek sektora, metry) da się dojść pieszo")]
        [SerializeField, Min(10f)] private float footRange = 75f;
        [Tooltip("Ile osobogodzin trwa przeszukanie sektora (2 osoby – o połowę krócej)")]
        [SerializeField, Min(0.5f)] private float footWorkHours = 8f;
        [SerializeField, Min(1)] private int footWorkers = 2;
        [Tooltip("Materiały z jednej wyprawy (fragmenty żelaznych meteorytów, płyty bazaltu): od–do, w tonach")]
        [SerializeField] private Vector2 footMaterials = new Vector2(1f, 2.2f);
        [Tooltip("Szansa, że w sektorze nie ma nic przydatnego (0–1)")]
        [SerializeField, Range(0f, 1f)] private float footEmptyChance = 0.25f;
        [Tooltip("Szansa na części zamienne (szczątki osłony z lądowania, stary sprzęt) zamiast materiałów (0–1)")]
        [SerializeField, Range(0f, 1f)] private float footPartsChance = 0.12f;
        [SerializeField] private Vector2Int footParts = new Vector2Int(1, 2);
        [Tooltip("Morale dla każdego uczestnika wyprawy (przygoda!)")]
        [SerializeField] private float footMorale = 3f;
        [SerializeField] private ResourceDefinition materialsResource;
        [SerializeField] private ResourceDefinition partsResource;

        [Header("Laboratorium")]
        [Tooltip("Godziny pracy pełnej obsady na zbadanie próbki")]
        [SerializeField, Min(1f)] private float sampleHours = 40f;

        [Header("Diamenty w górach (akt VI)")]
        [Tooltip("Misja, od której złoże w górach jest na mapie (Daleki transport)")]
        [SerializeField] private MarsColony.Mission.MissionDefinition mountainMission;
        [Tooltip("Ile razy więcej daje wiertnia przy złożu w górach niż przy złożu pod bazą")]
        [SerializeField, Min(1f)] private float mountainYield = 3f;
        [Tooltip("Jaką część urobku z gór dowozi sama winda wiertni (0 = wszystko trzeba przywieźć transportem)")]
        [SerializeField, Range(0f, 1f)] private float mountainDirectShare = 0f;
        [Tooltip("Model złoża w górach (puste = model zwykłego złoża diamentów)")]
        [SerializeField] private GameObject mountainPrefab;
        [Tooltip("Wygląd bogatego złoża rudy w górach (puste – jak złoże diamentów)")]
        [SerializeField] private GameObject mountainOrePrefab;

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
        public float FootRange => footRange;
        public float FootWorkHours => footWorkHours;
        public int FootWorkers => footWorkers;
        public Vector2 FootMaterials => footMaterials;
        public float FootEmptyChance => footEmptyChance;
        public float FootPartsChance => footPartsChance;
        public Vector2Int FootParts => footParts;
        public float FootMorale => footMorale;
        public ResourceDefinition MaterialsResource => materialsResource;
        public ResourceDefinition PartsResource => partsResource;
        public MarsColony.Mission.MissionDefinition MountainMission => mountainMission;
        public float MountainYield => mountainYield;
        public float MountainDirectShare => mountainDirectShare;

        public GameObject PrefabFor(FindKind kind)
        {
            if (kind == FindKind.MountainOre)
            {
                if (mountainOrePrefab != null) return mountainOrePrefab;
                kind = FindKind.MountainDiamonds;
            }

            if (kind == FindKind.MountainDiamonds)
            {
                if (mountainPrefab != null) return mountainPrefab;
                kind = FindKind.DiamondDeposit;
            }

            foreach (FindSpawn spawn in finds)
                if (spawn.kind == kind && spawn.prefab != null) return spawn.prefab;
            return null;
        }
    }
}
