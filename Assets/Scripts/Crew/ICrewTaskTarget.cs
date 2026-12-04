namespace MarsColony.Crew
{
    /// <summary>
    /// Obiekt na siatce, do którego gracz może wysłać załogę rozkazem (klik w obiekt przy zaznaczonych astronautach),
    /// np. pożar → gaszenie. Zadanie powinno być tym samym, które jest na tablicy załogi (CrewManager.ExternalTaskSources).
    /// </summary>
    public interface ICrewTaskTarget
    {
        CrewTask GetOrderTask();
    }
}
