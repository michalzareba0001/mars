namespace MarsColony.Building
{
    /// <summary>
    /// Obiekt na siatce, który potrafi opisać swój stan graczowi (pokazywany po najechaniu / stuknięciu),
    /// np. plac budowy („budowa 45%”) albo kapsuła („3/8 paczek”).
    /// </summary>
    public interface IGridStatus
    {
        string StatusTitle { get; }
        string GetStatusText();
    }
}
