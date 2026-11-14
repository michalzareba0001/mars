namespace MarsColony.Crew
{
    /// <summary>Rodzaje zadań astronautów (GDD: idź, zbuduj, napraw, upraw, odpocznij + rozładunek kapsuł).</summary>
    public enum TaskType
    {
        Move,
        Build,
        Repair,
        Tend,
        Rest,
        /// <summary>Wyjęcie paczki z kapsuły i zaniesienie jej do rakiety.</summary>
        Unload,
        /// <summary>Praca medyczna (ambulatorium) – bonus lekarza.</summary>
        Medical,
        /// <summary>Badania naukowe (centrum badań naukowych) – żadna specjalizacja nie ma tu bonusu.</summary>
        Research
    }
}
