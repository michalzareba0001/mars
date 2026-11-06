namespace MarsColony.ResourceSystem
{
    /// <summary>
    /// Czym zasób płynie między budynkiem na zewnątrz a bazą.
    /// Energia – kablem, woda – rurą, ruda – torami (wagonikami). None = nie trzeba niczego łączyć.
    /// </summary>
    public enum TransportType
    {
        None,
        Cable,
        Pipe,
        Rail
    }
}
