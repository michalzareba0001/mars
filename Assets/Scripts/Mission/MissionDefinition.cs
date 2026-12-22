using System;
using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Mission
{
    public enum ObjectiveType
    {
        /// <summary>Zbudowany moduł (gotowy, nie plac budowy); opcjonalnie podłączony do bazy.</summary>
        BuildModule,
        /// <summary>Zapas zasobu co najmniej tyle.</summary>
        ResourceAtLeast,
        /// <summary>Wylądowała dostawa o danym numerze (1 = pierwsza).</summary>
        DeliveryArrived,
        /// <summary>Łóżka w sprawnych sypialniach (poza rakietą) dla co najmniej „count” osób.</summary>
        BedsAtLeast,
        /// <summary>Po katastrofie: wrak rozebrany na materiały.</summary>
        WreckSalvaged,
        /// <summary>Dostawa o danym numerze wylądowała i jej kontener jest rozładowany.</summary>
        DeliveryUnloaded,
        /// <summary>Produkcja zasobu pokrywa zużycie (bilans na sol co najmniej „amount”, np. 0 = na zero).</summary>
        ResourceBalanceAtLeast,
        /// <summary>Licznik postępu („key”, np. drones, sectors, guests) co najmniej „amount” – ProgressCounters.</summary>
        CounterAtLeast,
        /// <summary>Padł sygnał fabularny „key” (np. fire_out, life1) – StoryManager.RaiseSignal.</summary>
        SignalRaised
    }

    /// <summary>Jeden cel misji (dane).</summary>
    [Serializable]
    public struct ObjectiveSpec
    {
        public ObjectiveType type;
        [Tooltip("Własny opis celu (pusty = opis automatyczny)")]
        public string label;
        [Tooltip("Cel dodatkowy – nie blokuje zakończenia misji")]
        public bool optional;

        [Header("BuildModule / BedsAtLeast (count)")]
        public ModuleDefinition module;
        [Min(1)] public int count;
        [Tooltip("Moduł musi być podłączony do bazy (kabel/rura/tory)")]
        public bool mustBeConnected;
        [Tooltip("Moduł musi być sprawny (bez awarii) – np. naprawione lądowisko")]
        public bool mustWork;
        [Tooltip("Najniższy wymagany poziom modułu (0/1 = dowolny)")]
        [Min(0)] public int minLevel;

        [Header("ResourceAtLeast / ResourceBalanceAtLeast (amount = zapas albo nadwyżka na sol)")]
        public ResourceDefinition resource;
        [Min(0f)] public float amount;

        [Header("DeliveryArrived / DeliveryUnloaded")]
        [Min(1)] public int deliveryNumber;

        [Header("CounterAtLeast / SignalRaised (amount = próg licznika)")]
        [Tooltip("Nazwa licznika albo sygnału, np. drones, sectors, expeditions, research, guests, fire_out")]
        public string key;
    }

    /// <summary>
    /// Misja w łańcuchu misji: tytuł, podpowiedź dla gracza i cele. Misje idą po kolei
    /// (lista w MissionSettings); pierwsze tworzą samouczek.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Misja.
    /// </summary>
    [CreateAssetMenu(fileName = "Mission", menuName = "Mars Colony/Misja")]
    public class MissionDefinition : ScriptableObject
    {
        [SerializeField] private string title = "Misja";
        [Tooltip("Akt (rozdział), do którego należy misja – pierwsza misja nowego aktu pokazuje planszę aktu")]
        [SerializeField] private ActDefinition act;
        [Tooltip("Podpowiedź: co zrobić i jak (pokazywana pod tytułem)")]
        [SerializeField, TextArea(2, 5)] private string hint;
        [Tooltip("Porada o sterowaniu – mysz i klawiatura (pusta = brak). Pokazywana w panelu misji pod podpowiedzią")]
        [SerializeField, TextArea(2, 4)] private string controlsMouse;
        [Tooltip("Porada o sterowaniu – ekran dotykowy (pusta = ta sama co dla myszy)")]
        [SerializeField, TextArea(2, 4)] private string controlsTouch;
        [SerializeField] private List<ObjectiveSpec> objectives = new List<ObjectiveSpec>();
        [Tooltip("Gdy zostało już tylko czekanie na statek (przylot / rozładunek), następna misja zaczyna się od razu, " +
                 "a ta kończy się w tle po przylocie (żeby nie czekać bezczynnie)")]
        [SerializeField] private bool continueWhileWaiting;

        public string Title => title;

        /// <summary>Porada o sterowaniu dla myszy albo dotyku (pusty tekst = brak porady).</summary>
        public string ControlsTip(bool touch) =>
            touch && !string.IsNullOrEmpty(controlsTouch) ? controlsTouch : controlsMouse ?? "";
        /// <summary>Akt misji (null = bez aktu, plansza się nie pokaże).</summary>
        public ActDefinition Act => act;
        public string Hint => hint;
        public IReadOnlyList<ObjectiveSpec> Objectives => objectives;
        public bool ContinueWhileWaiting => continueWhileWaiting;
    }
}
