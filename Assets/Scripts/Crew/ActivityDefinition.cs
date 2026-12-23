using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>Potrzeby astronauty (0 = pilnie potrzebuje, 100 = w pełni zaspokojona).</summary>
    public enum NeedType
    {
        /// <summary>Sen – to samo co zmęczenie, tylko odwrotnie (100 − zmęczenie).</summary>
        Sleep,
        Food,
        Hygiene,
        Fun,
        /// <summary>
        /// Praca – zadowolenie z pracy: rośnie przy pracy zgodnej ze specjalizacją, spada przy cudzej.
        /// Nie zaspokaja jej żadna czynność w bazie (nie ma jej w Astronaut.AllNeeds), liczy się tylko do morale.
        /// </summary>
        Work
    }

    /// <summary>
    /// Czynność w bazie, np. „je posiłek”, „bierze prysznic”, „ogląda telewizję”.
    /// Segment bazy oferuje czynności (ModuleDefinition → Czynności), astronauta je wykonuje,
    /// gdy nie ma pracy albo gdy jakaś potrzeba spadnie za nisko.
    /// Nowa: prawy klik w Project → Create → Mars Colony → Czynność.
    /// </summary>
    [CreateAssetMenu(fileName = "Activity", menuName = "Mars Colony/Czynność")]
    public class ActivityDefinition : ScriptableObject
    {
        [Tooltip("Opis dla gracza, małą literą, np. „je posiłek”")]
        [SerializeField] private string displayName = "odpoczywa";
        [Tooltip("Którą potrzebę zaspokaja")]
        [SerializeField] private NeedType need = NeedType.Fun;
        [Tooltip("Ile punktów potrzeby wraca na godzinę (przy jakości 1)")]
        [SerializeField, Min(0f)] private float restorePerHour = 50f;
        [Tooltip("Zmiana morale na godzinę czynności (przy jakości 1)")]
        [SerializeField] private float moralePerHour;
        [Tooltip("Zasób potrzebny do czynności (np. jedzenie, woda). Gdy go brak – czynność nic nie daje")]
        [SerializeField] private ResourceDefinition requiredResource;
        [Tooltip("Ile zdrowia wraca na godzinę czynności (np. trening w siłowni); 0 = nie leczy")]
        [SerializeField, Min(0f)] private float healthPerHour;

        public string DisplayName => displayName;
        public NeedType Need => need;
        public float RestorePerHour => restorePerHour;
        public float MoralePerHour => moralePerHour;
        public ResourceDefinition RequiredResource => requiredResource;
        public float HealthPerHour => healthPerHour;
    }
}
