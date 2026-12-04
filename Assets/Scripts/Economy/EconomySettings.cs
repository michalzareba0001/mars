using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Economy
{
    /// <summary>
    /// Liczby ekonomii aktu V: eksport diamentów (kapsuła zwrotna z kosmoportu) i hotel z turystami.
    /// Plik: Assets/Data/Economy/EconomySettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomySettings", menuName = "Mars Colony/Ekonomia (ustawienia)")]
    public class EconomySettings : ScriptableObject
    {
        [Header("Eksport")]
        [Tooltip("Szlifowane diamenty (zasób)")]
        [SerializeField] private ResourceDefinition diamonds;
        [Tooltip("Cena: mln Funduszy za kg szlifowanych diamentów")]
        [SerializeField, Min(0f)] private float diamondPrice = 12f;
        [Tooltip("Najwięcej kg w jednej kapsule")]
        [SerializeField, Min(1f)] private float capsuleCapacity = 10f;
        [Tooltip("Paliwo i energia na start kapsuły zwrotnej")]
        [SerializeField] private List<ResourceAmount> launchCost = new List<ResourceAmount>();
        [Tooltip("Ile soli między startami (przygotowanie kolejnej kapsuły)")]
        [SerializeField, Min(0f)] private float cooldownSols = 4f;
        [SerializeField] private float supportPerExport = 2f;
        [SerializeField] private GameObject capsulePrefab;

        [Header("Turystyka")]
        [SerializeField] private GameObject touristPrefab;
        [Tooltip("Co ile soli przylatuje prom z turystami (gdy jest hotel i działający kosmoport)")]
        [SerializeField, Min(1f)] private float guestIntervalSols = 20f;
        [Tooltip("Ile soli goście zostają")]
        [SerializeField, Min(1f)] private float guestStaySols = 12f;
        [Tooltip("Opłata za przylot jednego gościa (mln)")]
        [SerializeField, Min(0f)] private float arrivalFee = 15f;
        [Tooltip("Ile płaci gość za każdy sol pobytu (mln)")]
        [SerializeField, Min(0f)] private float payPerSol = 1.5f;
        [Tooltip("Zużycie jednego gościa na sol (jedzenie, woda, tlen)")]
        [SerializeField] private List<ResourceAmount> guestConsumption = new List<ResourceAmount>();
        [SerializeField] private float supportPerGroup = 2f;
        [Tooltip("Decyzja D4: VIP płaci tyle (mln), a zużywa jak tylu gości")]
        [SerializeField, Min(0f)] private float vipFunds = 60f;
        [SerializeField, Min(1f)] private float vipConsumptionFactor = 3f;
        [Tooltip("Szansa, że gość przywiezie chorobę (od drugiej grupy)")]
        [SerializeField, Range(0f, 1f)] private float illnessChance = 0.25f;

        public ResourceDefinition Diamonds => diamonds;
        public float DiamondPrice => diamondPrice;
        public float CapsuleCapacity => capsuleCapacity;
        public IReadOnlyList<ResourceAmount> LaunchCost => launchCost;
        public float CooldownSols => cooldownSols;
        public float SupportPerExport => supportPerExport;
        public GameObject CapsulePrefab => capsulePrefab;
        public GameObject TouristPrefab => touristPrefab;
        public float GuestIntervalSols => guestIntervalSols;
        public float GuestStaySols => guestStaySols;
        public float ArrivalFee => arrivalFee;
        public float PayPerSol => payPerSol;
        public IReadOnlyList<ResourceAmount> GuestConsumption => guestConsumption;
        public float SupportPerGroup => supportPerGroup;
        public float VipFunds => vipFunds;
        public float VipConsumptionFactor => vipConsumptionFactor;
        public float IllnessChance => illnessChance;
    }
}
