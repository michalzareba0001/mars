using UnityEngine;

namespace MarsColony.ResourceSystem
{
    /// <summary>
    /// Opis jednego zasobu (tlen, woda, jedzenie, energia, materiały...).
    /// Nowy zasób: prawy klik w Project → Create → Mars Colony → Zasób.
    /// </summary>
    [CreateAssetMenu(fileName = "Resource", menuName = "Mars Colony/Zasób")]
    public class ResourceDefinition : ScriptableObject
    {
        [Tooltip("Nazwa wyświetlana w grze")]
        [SerializeField] private string displayName = "Zasób";

        [Tooltip("Jednostka, np. kg, L, kWh, t")]
        [SerializeField] private string unit = "kg";

        [Tooltip("Ile mamy na początku gry")]
        [SerializeField, Min(0f)] private float startingAmount;

        [Tooltip("Czy zasób ma ograniczony magazyn (np. energia – pojemność baterii)")]
        [SerializeField] private bool hasCapacity;

        [Tooltip("Pojemność magazynu bez żadnych modułów (gdy Has Capacity)")]
        [SerializeField, Min(0f)] private float baseCapacity;

        [Tooltip("Kolor zasobu w interfejsie")]
        [SerializeField] private Color color = Color.white;

        [Tooltip("Tekst, gdy modułowi brakuje tego zasobu, np. „brak prądu”")]
        [SerializeField] private string shortageLabel;

        [Tooltip("Jak zasób płynie między budynkiem na zewnątrz a bazą: kabel (energia), rura (woda), " +
                 "tory (ruda). None = nie trzeba łączyć")]
        [SerializeField] private TransportType transport;

        [Tooltip("Surowiec pośredni (odpady, nawóz) – w górnym pasku razem w jednym kafelku „Surowce”")]
        [SerializeField] private bool secondary;

        public string DisplayName => displayName;
        public string Unit => unit;
        public float StartingAmount => startingAmount;
        public bool HasCapacity => hasCapacity;
        public float BaseCapacity => baseCapacity;
        public Color Color => color;
        public TransportType Transport => transport;
        public bool Secondary => secondary;
        public string ShortageLabel => string.IsNullOrEmpty(shortageLabel) ? $"brak: {displayName}" : shortageLabel;
    }
}
