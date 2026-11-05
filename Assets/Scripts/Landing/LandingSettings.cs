using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>
    /// Liczby dla początku gry: kapsuły, rozrzut zrzutu, strefa lądowania, czasy animacji.
    /// Plik: Assets/Data/Landing/LandingSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "LandingSettings", menuName = "Mars Colony/Ustawienia lądowania")]
    public class LandingSettings : ScriptableObject
    {
        [Header("Zrzut kapsuł")]
        [SerializeField] private List<CapsuleDefinition> capsules = new List<CapsuleDefinition>();
        [Tooltip("Odległość lądowania kapsuły od środka strefy (min–max, m)")]
        [SerializeField] private Vector2 scatterRadius = new Vector2(8f, 18f);
        [Tooltip("Najmniejsza odległość między kapsułami (m)")]
        [SerializeField, Min(0f)] private float minDistanceBetweenCapsules = 6f;
        [Tooltip("Rozmiar kapsuły w polach (kwadrat)")]
        [SerializeField, Min(1)] private int capsuleSize = 2;
        [SerializeField, Min(1f)] private float capsuleFallSeconds = 3.5f;
        [Tooltip("Odstęp między zrzutami kolejnych kapsuł (s)")]
        [SerializeField, Min(0f)] private float capsuleDelaySeconds = 1.2f;

        [Header("Lądowanie rakiety")]
        [Tooltip("Strefa, w której gracz może wybrać miejsce lądowania (pola, wokół środka mapy)")]
        [SerializeField] private Vector2Int landingZoneSize = new Vector2Int(36, 36);
        [SerializeField, Min(1f)] private float rocketDescentSeconds = 5f;

        [Header("Wspólne")]
        [Tooltip("Z jakiej wysokości spadają kapsuły i schodzi rakieta (m)")]
        [SerializeField, Min(10f)] private float startHeight = 70f;

        public IReadOnlyList<CapsuleDefinition> Capsules => capsules;
        public Vector2 ScatterRadius => scatterRadius;
        public float MinDistanceBetweenCapsules => minDistanceBetweenCapsules;
        public int CapsuleSize => capsuleSize;
        public float CapsuleFallSeconds => capsuleFallSeconds;
        public float CapsuleDelaySeconds => capsuleDelaySeconds;
        public Vector2Int LandingZoneSize => landingZoneSize;
        public float RocketDescentSeconds => rocketDescentSeconds;
        public float StartHeight => startHeight;
    }
}
