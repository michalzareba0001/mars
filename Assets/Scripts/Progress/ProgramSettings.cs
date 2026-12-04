using UnityEngine;

namespace MarsColony.Progress
{
    /// <summary>
    /// Liczby programu kosmicznego: poparcie Ziemi, Fundusze, budżet agencji, koszt statków (Docs/Scenariusz.md).
    /// Plik: Assets/Data/Program/ProgramSettings.asset.
    /// </summary>
    [CreateAssetMenu(fileName = "ProgramSettings", menuName = "Mars Colony/Program kosmiczny (ustawienia)")]
    public class ProgramSettings : ScriptableObject
    {
        [Header("Poparcie Ziemi (0–100)")]
        [SerializeField, Range(0f, 100f)] private float startSupport = 60f;
        [Tooltip("Od którego aktu poparcie jest widoczne i liczy się")]
        [SerializeField, Min(1)] private int supportFromAct = 4;
        [SerializeField] private float supportPerSafeLanding = 3f;
        [SerializeField] private float supportPerHardLanding = -2f;
        [SerializeField] private float supportPerCatastrophe = -12f;
        [SerializeField] private float supportPerDeath = -3f;
        [SerializeField] private float supportPerBirth = 4f;
        [Tooltip("Powolny powrót poparcia do 50 (na sol) – bez wydarzeń ludzie na Ziemi tracą zainteresowanie")]
        [SerializeField, Min(0f)] private float supportDriftPerSol = 0.05f;

        [Header("Fundusze (mln)")]
        [Tooltip("Od którego aktu są Fundusze (i statki z Ziemi kosztują)")]
        [SerializeField, Min(1)] private int fundsFromAct = 5;
        [SerializeField, Min(0f)] private float startFunds = 60f;
        [Tooltip("Budżet agencji co tyle soli (wypłata)")]
        [SerializeField, Min(1)] private int budgetIntervalSols = 30;
        [Tooltip("Budżet = poparcie × ta liczba (przy 60% poparcia i 0,5 → 30 mln co okres)")]
        [SerializeField, Min(0f)] private float budgetPerSupportPoint = 0.5f;
        [Tooltip("Koszt jednego statku z Ziemi (pobierany przy starcie; za mało – start przesunięty)")]
        [SerializeField, Min(0f)] private float shipCost = 80f;
        [Tooltip("Ile soli przesunąć start, gdy brakuje Funduszy")]
        [SerializeField, Min(1)] private int shipRetrySols = 10;

        [Header("Decyzje")]
        [Tooltip("Pomnik ARES-2 (decyzja D1 B): stała premia morale na sol")]
        [SerializeField] private float memorialMoralePerSol = 0.5f;

        public float StartSupport => startSupport;
        public int SupportFromAct => supportFromAct;
        public float SupportPerSafeLanding => supportPerSafeLanding;
        public float SupportPerHardLanding => supportPerHardLanding;
        public float SupportPerCatastrophe => supportPerCatastrophe;
        public float SupportPerDeath => supportPerDeath;
        public float SupportPerBirth => supportPerBirth;
        public float SupportDriftPerSol => supportDriftPerSol;
        public int FundsFromAct => fundsFromAct;
        public float StartFunds => startFunds;
        public int BudgetIntervalSols => budgetIntervalSols;
        public float BudgetPerSupportPoint => budgetPerSupportPoint;
        public float ShipCost => shipCost;
        public int ShipRetrySols => shipRetrySols;
        public float MemorialMoralePerSol => memorialMoralePerSol;
    }
}
