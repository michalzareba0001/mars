namespace MarsColony.World
{
    /// <summary>
    /// Ziarno mapy bieżącej gry. Każda nowa gra losuje własne (inna mapa za każdym razem), a zapis gry je pamięta,
    /// więc wczytana gra ma tę samą mapę. 0 = ziarno ustawione na scenie (GroundGrid) – np. w edytorze
    /// albo dla starych zapisów sprzed losowania map.
    /// Ustawiane przed załadowaniem sceny (GameSession), czytane przez teren, kamienie i złoża rudy.
    /// </summary>
    public static class WorldSeed
    {
        public static int Current { get; set; }

        /// <summary>Nowe losowe ziarno (1–999 999), niezależne od UnityEngine.Random.</summary>
        public static int NewRandom()
        {
            var rng = new System.Random(System.Environment.TickCount ^ System.Guid.NewGuid().GetHashCode());
            return rng.Next(1, 1000000);
        }
    }
}
