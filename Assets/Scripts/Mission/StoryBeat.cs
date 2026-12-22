using System;
using System.Collections.Generic;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>Kiedy transmisja ma się pojawić.</summary>
    public enum StoryTrigger
    {
        /// <summary>Gdy zaczyna się dana misja (też po wczytaniu zapisu, jeśli jeszcze jej nie pokazano).</summary>
        MissionActive,
        /// <summary>Gdy do lądowania danej dostawy zostało najwyżej „solsBefore” soli.</summary>
        DeliveryApproaching,
        /// <summary>Gdy minie dany sol.</summary>
        SolReached,
        /// <summary>Po wykonaniu wszystkich misji.</summary>
        AllMissionsDone,
        /// <summary>Gdy gra zgłosi sygnał fabularny (np. „fire_started”, „life1”) – StoryManager.RaiseSignal.</summary>
        Signal
    }

    /// <summary>Jedna wypowiedź w transmisji.</summary>
    [Serializable]
    public struct StoryLine
    {
        public StorySpeaker speaker;
        [Tooltip("Tekst. Wstawki: {us} – nasza misja (ARES-1), {them} – druga misja (ARES-2), {food} – na ile starczy jedzenia („na ok. 40 soli”), {delivery} – za ile soli statek, " +
                 "{sol} – bieżący sol, {lost} – kto zginął w katastrofie, {saved} – kto przeżył, {crew} – liczba osób")]
        [TextArea(3, 8)] public string text;
        [Tooltip("Nagranie tej wypowiedzi (gra je razem z tekstem). Tworzy je menu Mars Colony → Dane: głosy transmisji.")]
        public AudioClip voice;
        [Tooltip("Opcjonalnie: co ma powiedzieć lektor, gdy tekst ma wstawki z liczbami albo imionami (nagranie ich nie zna). " +
                 "Puste = tekst z okna.")]
        [TextArea(2, 6)] public string spokenText;
    }

    /// <summary>
    /// Transmisja w fabule (dane): kiedy się pojawia i co mówią postacie. Gra pokazuje ją w oknie i pauzuje,
    /// każda pojawia się raz na grę (zapis pamięta, które już były). Lista transmisji jest w StoryManager.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Transmisja (fabuła).
    /// </summary>
    [CreateAssetMenu(fileName = "Transmission", menuName = "Mars Colony/Transmisja (fabuła)")]
    public class StoryBeat : ScriptableObject
    {
        [SerializeField] private StoryTrigger trigger = StoryTrigger.MissionActive;
        [Tooltip("MissionActive: która misja")]
        [SerializeField] private MissionDefinition mission;
        [Tooltip("DeliveryApproaching: numer dostawy (1 = statek drugiej misji)")]
        [SerializeField, Min(1)] private int deliveryNumber = 1;
        [Tooltip("DeliveryApproaching: ile soli przed lądowaniem")]
        [SerializeField, Min(0f)] private float solsBefore = 3f;
        [Tooltip("SolReached: który sol")]
        [SerializeField, Min(0)] private int sol;
        [Tooltip("Signal: nazwa sygnału (np. „fire_started”)")]
        [SerializeField] private string signal;
        [Tooltip("Decyzja na końcu transmisji (dwa przyciski zamiast „Odebrano”) – puste = bez decyzji")]
        [SerializeField] private DecisionDefinition decision;
        [Tooltip("Ile sekund (prawdziwych) odczekać po spełnieniu warunku – np. żeby gracz zobaczył wrak")]
        [SerializeField, Min(0f)] private float delaySeconds = 1.5f;
        [Tooltip("Opcjonalnie: komiks (wstawka) pokazywany przed oknem transmisji – tworzy go menu Mars Colony → Dane: intro i wstawki")]
        [SerializeField] private IntroSequence cutscene;
        [SerializeField] private List<StoryLine> lines = new List<StoryLine>();

        public StoryTrigger Trigger => trigger;
        public MissionDefinition Mission => mission;
        public int DeliveryNumber => deliveryNumber;
        public float SolsBefore => solsBefore;
        public int Sol => sol;
        public float DelaySeconds => delaySeconds;
        public string SignalName => signal;
        public DecisionDefinition Decision => decision;
        public IReadOnlyList<StoryLine> Lines => lines;
        public IntroSequence Cutscene => cutscene;
    }
}
