using System;
using System.Collections.Generic;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>Jeden wybór w decyzji fabularnej (przycisk w oknie transmisji) i jego skutki.</summary>
    [Serializable]
    public struct DecisionOption
    {
        [Tooltip("Napis na przycisku, np. „Rozebrać do końca”")]
        public string label;
        [Tooltip("Krótki opis skutków pod przyciskiem")]
        [TextArea(1, 3)] public string description;
        [Tooltip("Zmiana poparcia Ziemi (−100…100)")]
        public float support;
        [Tooltip("Zmiana Funduszy (mln)")]
        public float funds;
        [Tooltip("Jednorazowa zmiana morale całej załogi")]
        public float morale;
        [Tooltip("Zasoby, które dostajemy od razu")]
        public List<ResourceAmount> gain;
        [Tooltip("Zasoby, które od razu tracimy (koszt)")]
        public List<ResourceAmount> cost;
        [Tooltip("Sygnał fabularny po wyborze (np. „d1_memorial”) – inne systemy i transmisje mogą na niego reagować")]
        public string signal;
    }

    /// <summary>
    /// Decyzja fabularna (Docs/Scenariusz.md, D1–D5): pytanie i dwa wybory z konsekwencjami. Dołączona do transmisji –
    /// na jej ostatniej wypowiedzi zamiast „Odebrano” są dwa przyciski. Wybór zapisuje się w zapisie gry.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Decyzja (fabuła).
    /// </summary>
    [CreateAssetMenu(fileName = "Decision", menuName = "Mars Colony/Decyzja (fabuła)")]
    public class DecisionDefinition : ScriptableObject
    {
        [Tooltip("Krótki identyfikator (D1, D2…) – w zapisie gry")]
        [SerializeField] private string id = "D1";
        [Tooltip("Pytanie nad przyciskami")]
        [SerializeField, TextArea(1, 3)] private string question;
        [SerializeField] private DecisionOption optionA;
        [SerializeField] private DecisionOption optionB;

        public string Id => id;
        public string Question => question;
        public DecisionOption OptionA => optionA;
        public DecisionOption OptionB => optionB;
        public DecisionOption Option(int index) => index == 0 ? optionA : optionB;
    }
}
