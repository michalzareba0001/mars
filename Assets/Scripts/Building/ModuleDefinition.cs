using System;
using System.Collections.Generic;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Building
{
    /// <summary>Jak moduł łączy się z bazą.</summary>
    public enum ModulePlacement
    {
        /// <summary>Segment bazy: podpinany do złącza rakiety albo innego segmentu (wnętrze, bez skafandra).</summary>
        Docked,
        /// <summary>Stoi osobno na zewnątrz w dowolnym miejscu na płaskim terenie (panele, ekstraktor, lądowisko).</summary>
        Freestanding
    }

    /// <summary>Zakładka w menu budowy.</summary>
    public enum BuildCategory
    {
        Energy,
        LifeSupport,
        Food,
        Crew,
        Production,
        Logistics
    }

    /// <summary>Budynek, który musi już stać (i działać), żeby odblokować ten – np. prysznice wymagają sypialni.</summary>
    /// <summary>
    /// Przepis: co budynek robi do wyboru (teraz żaden budynek nie ma kilku – warsztat robi tylko materiały).
    /// Zużycie i produkcja przepisu dochodzą do stałych (np. prądu) z definicji modułu.
    /// </summary>
    [Serializable]
    public class ProductionRecipe
    {
        [Tooltip("Nazwa przepisu w panelu budynku, np. „Materiały budowlane”")]
        public string name;
        [Tooltip("Dodatkowe zużycie na sol (np. ruda)")]
        public List<ResourceAmount> consumption = new List<ResourceAmount>();
        [Tooltip("Produkcja na sol (np. materiały)")]
        public List<ResourceAmount> production = new List<ResourceAmount>();
    }

    [Serializable]
    public struct ModuleRequirement
    {
        public ModuleDefinition module;
        [Tooltip("Minimalny poziom wymaganego budynku (1 = wystarczy, że stoi)")]
        [Min(1)] public int minLevel;

        public int MinLevel => Mathf.Max(1, minLevel);
    }

    /// <summary>
    /// Czynność dostępna w segmencie, np. sypialnia → „śpi”. Jakość &lt; 1 = wolniej i gorzej
    /// (np. rakieta: „je racje” zamiast posiłku w kuchni).
    /// </summary>
    [Serializable]
    public struct ActivityOffer
    {
        public ActivityDefinition activity;
        [Tooltip("1 = normalnie, 0.5 = dwa razy wolniej")]
        [Range(0.1f, 2f)] public float quality;
        [Tooltip("Własny opis w tym miejscu (pusty = opis czynności), np. „je racje”")]
        public string label;
        [Tooltip("Do ilu najwyżej czynność podnosi potrzebę (np. chusteczki w rakiecie – 50); 0 = do pełna")]
        [Range(0f, 100f)] public float needCap;
        [Tooltip("Ilu mieszkańców obsłuży jeden poziom budynku (np. prysznice – 4); 0 = bez limitu. " +
                 "Gdy mieszkańców jest więcej, czynność idzie wolniej, a potrzeba spada szybciej")]
        [Min(0)] public int usersPerLevel;

        public string Label => string.IsNullOrEmpty(label) && activity != null ? activity.DisplayName : label;
        /// <summary>Jakość (nowy, nieustawiony wpis ma 0 – traktujemy go jak 1).</summary>
        public float Quality => quality <= 0f ? 1f : quality;
    }

    /// <summary>
    /// Kolejny poziom modułu (ulepszenie): koszt, praca załogi i efekty na tym poziomie
    /// (wartości dla tego poziomu, nie przyrosty: np. produkcja ×1,6 na poziomie 3).
    /// </summary>
    [Serializable]
    public struct ModuleLevel
    {
        [Tooltip("Koszt ulepszenia (materiały, części)")]
        public List<ResourceAmount> cost;
        [Tooltip("Ile godzin pracy załogi trwa ulepszenie")]
        [Min(0f)] public float buildHours;
        [Tooltip("Mnożnik produkcji (1 = jak poziom 1)")]
        [Min(0f)] public float productionMultiplier;
        [Tooltip("Mnożnik magazynu (bateria)")]
        [Min(0f)] public float storageMultiplier;
        [Tooltip("Dodatkowe łóżka (sypialnia)")]
        [Min(0)] public int extraBeds;
        [Tooltip("Mnożnik szybkości czynności w segmencie (kuchnia, prysznice, relaks)")]
        [Min(0f)] public float activityMultiplier;
        [Tooltip("Mnożnik szansy na awarię (0.5 = o połowę rzadziej)")]
        [Min(0f)] public float breakdownMultiplier;
        [Tooltip("Mnożnik efektów specjalnych: morale (kino, siłownia...), leczenie, dorastanie dzieci, stacja meteo")]
        [Min(0f)] public float effectMultiplier;
        [Tooltip("Dodatkowe miejsca na pojazdy (garaż: łaziki, fabryka: roboty i łaziki transportowe)")]
        [Min(0)] public int extraVehicles;
        [Tooltip("Dodatkowe miejsca pracy (obsługa) na tym poziomie, np. centrum badań: +3 na poziomie 2")]
        [Min(0)] public int extraWorkers;
        [Tooltip("Od tego poziomu budynek musi mieć też rurę do bazy (np. lądowisko poz. 2 – instalacja paliwowa). " +
                 "Dodaj „Pipe” do dodatkowych połączeń (Optional Connections), żeby dało się ją poprowadzić")]
        public bool needsPipe;

        // Nieustawione pole (0) traktujemy jak „bez zmian”.
        public float Production => productionMultiplier > 0f ? productionMultiplier : 1f;
        public float Storage => storageMultiplier > 0f ? storageMultiplier : 1f;
        public float Activity => activityMultiplier > 0f ? activityMultiplier : 1f;
        public float Breakdown => breakdownMultiplier > 0f ? breakdownMultiplier : 1f;
        public float Effect => effectMultiplier > 0f ? effectMultiplier : 1f;
    }

    /// <summary>
    /// Opis jednego typu modułu (dane do balansu, bez kodu).
    /// Nowy moduł: prawy klik w Project → Create → Mars Colony → Moduł.
    /// Koszt, produkcja, zużycie i magazyn są w sekcji „Zasoby” – balans zmieniasz bez kodu.
    /// </summary>
    [CreateAssetMenu(fileName = "Module", menuName = "Mars Colony/Moduł")]
    public class ModuleDefinition : ScriptableObject
    {
        [Tooltip("Nazwa wyświetlana w grze")]
        [SerializeField] private string displayName = "Moduł";

        [Tooltip("Krótki opis dla gracza")]
        [SerializeField, TextArea] private string description;

        [Tooltip("Rozmiar w polach. X = szerokość, Y = głębokość (u dokowanych: w głąb od rakiety)")]
        [SerializeField] private Vector2Int footprint = new Vector2Int(2, 2);

        [SerializeField] private ModulePlacement placement = ModulePlacement.Docked;
        [Tooltip("Segment bazy: ile złączy na każdym boku (1 = jedno na środku; centrum kolonii – 2)")]
        [SerializeField, Range(1, 3)] private int connectorsPerSide = 1;
        [Tooltip("Centrum kolonii: klik otwiera panel bazy (jak rakieta) – serce bazy po rozbudowie")]
        [SerializeField] private bool colonyCenter;

        [Header("Menu budowy")]
        [Tooltip("Zakładka w menu budowy")]
        [SerializeField] private BuildCategory category = BuildCategory.Crew;
        [Tooltip("Misja, od której budynek pojawia się w menu budowy (puste = od początku gry). Wcześniej jest ukryty – " +
                 "budynki odsłaniają się zgodnie ze scenariuszem. Ustawia je menu Mars Colony → Dane: odsłanianie budynków.")]
        [SerializeField] private MarsColony.Mission.MissionDefinition revealedBy;
        [Tooltip("Budynki, które muszą już stać, żeby ten był dostępny (puste = od razu dostępny)")]
        [SerializeField] private List<ModuleRequirement> requirements = new List<ModuleRequirement>();
        [Tooltip("Ile takich budynków można mieć (0 = bez limitu). Np. kuchnia, prysznice: 1; sypialnie: bez limitu")]
        [SerializeField, Min(0)] private int maxCount;
        [Tooltip("Ilu mieszkańców musi mieć baza, żeby budynek się odblokował (0 = bez wymagania). Np. hodowla ryb: 6")]
        [SerializeField, Min(0)] private int minPopulation;
        [Tooltip("Dostępny dopiero po narodzinach pierwszego dziecka w kolonii (np. szkoła)")]
        [SerializeField] private bool requiresChild;
        [Tooltip("Miniatura w menu budowy (generuje ją: Mars Colony → Grafika: miniatury budynków)")]
        [SerializeField] private Texture2D icon;
        [Tooltip("Szara sylwetka w menu budowy, gdy budynek nie jest jeszcze dostępny")]
        [SerializeField] private Texture2D lockedIcon;

        [Header("Połączenia (budynki na zewnątrz)")]
        [Tooltip("Włącz, żeby samemu wybrać, jakich połączeń wymaga budynek (zamiast liczyć z zasobów). " +
                 "Np. warsztat: tylko kabel – rudę dowożą łaziki, bez torów")]
        [SerializeField] private bool overrideConnections;
        [SerializeField] private List<TransportType> requiredConnections = new List<TransportType>();

        [Tooltip("Model modułu. Punkt zaczepienia (pivot) = środek podstawy")]
        [SerializeField] private GameObject prefab;

        [Header("Zasoby")]
        [Tooltip("Jednorazowy koszt budowy")]
        [SerializeField] private List<ResourceAmount> cost = new List<ResourceAmount>();

        [Tooltip("Produkcja na sol")]
        [SerializeField] private List<ResourceAmount> production = new List<ResourceAmount>();

        [Tooltip("Zużycie na sol")]
        [SerializeField] private List<ResourceAmount> consumption = new List<ResourceAmount>();

        [Tooltip("Dodatkowa pojemność magazynu (np. bateria: energia)")]
        [SerializeField] private List<ResourceAmount> storage = new List<ResourceAmount>();

        [Tooltip("Przepisy do wyboru w panelu budynku (puste = jedna stała produkcja)")]
        [SerializeField] private List<ProductionRecipe> recipes = new List<ProductionRecipe>();

        [Tooltip("Tory muszą prowadzić do jednego z tych budynków (np. kopalnia → warsztat). Puste = tory do bazy.")]
        [SerializeField] private List<ModuleDefinition> railPartners = new List<ModuleDefinition>();

        [Tooltip("Połączenia, które budynek przyjmuje, choć ich nie wymaga (np. warsztat – tory z kopalni; rudę dowożą też łaziki)")]
        [SerializeField] private List<TransportType> optionalConnections = new List<TransportType>();

        [Header("Wzmocnienie (np. kompostownik dla szklarni)")]
        [Tooltip("Budynek, który wzmacnia ten (np. kompostownik → szklarnia). Każdy działający taki budynek " +
                 "wzmacnia JEDEN budynek tego typu. Pusty = bez wzmocnienia")]
        [SerializeField] private ModuleDefinition boostProvider;
        [Tooltip("Mnożnik produkcji ze wzmocnieniem (np. 1.25 = +25%)")]
        [SerializeField, Min(1f)] private float boostMultiplier = 1f;

        [Header("Działanie")]
        [Tooltip("Gdy brakuje prądu/wody, najpierw zasilane są moduły z wyższym priorytetem")]
        [SerializeField] private int priority = 50;

        [Tooltip("Ile soli pracy, zanim moduł zacznie produkować (np. szklarnia: czas do pierwszych plonów)")]
        [SerializeField, Min(0f)] private float productionDelaySols;

        [Tooltip("Produkuje tylko w dzień, najwięcej w południe (panele słoneczne). Produkcja = średnia na sol")]
        [SerializeField] private bool needsSunlight;

        [Tooltip("Turbina wiatrowa: produkuje cały czas (dzień i noc), a w czasie burzy piaskowej mocniej")]
        [SerializeField] private bool windPowered;

        [Tooltip("Mnożnik produkcji turbiny wiatrowej w czasie burzy piaskowej (i cyklonu)")]
        [SerializeField, Min(1f)] private float stormPowerBoost = 3f;

        [Header("Załoga")]
        [Tooltip("Ile godzin pracy astronauty potrzeba, żeby zbudować moduł (0 = od razu gotowy)")]
        [SerializeField, Min(0f)] private float buildHours = 8f;

        [Tooltip("Ile godzin opieki na sol potrzebuje moduł (stary system – teraz szklarnia ma stałą obsługę). Bez opieki nie produkuje")]
        [SerializeField, Min(0f)] private float careHoursPerSol;

        [Header("Obsługa (przydział załogi)")]
        [Tooltip("Ile osób najwyżej może tu pracować (0 = budynek nie potrzebuje obsługi). " +
                 "Produkcja rośnie z liczbą osób na miejscu: 1 z 3 = 1/3 produkcji")]
        [SerializeField, Min(0)] private int maxWorkers;
        [Tooltip("Ile osób musi być na miejscu, żeby budynek w ogóle działał")]
        [SerializeField, Min(1)] private int minWorkers = 1;
        [Tooltip("Obsługują roboty, nie astronauci: wolny robot sam przyjeżdża i zostaje na stałe (np. wiertnia głębinowa)")]
        [SerializeField] private bool robotOperated;
        [Tooltip("Rodzaj pracy – decyduje o bonusie specjalizacji (Tend = uprawa: botanik, Repair = technika: inżynier)")]
        [SerializeField] private TaskType staffTaskType = TaskType.Tend;

        [Tooltip("Ile osób może tu mieszkać i odpoczywać (0 = to nie są kwatery)")]
        [SerializeField, Min(0)] private int quartersCapacity;

        [Tooltip("Wieżowiec (sypialnia): ile osób mieszka na jednym piętrze (0 = budynek bez pięter). " +
                 "Liczba pięter = poziom sypialni (do maxFloors), więc miejsca = osoby na piętro × piętra.")]
        [SerializeField, Min(0)] private int bedsPerFloor;
        [Tooltip("Najwięcej pięter (wieżowiec)")]
        [SerializeField, Min(1)] private int maxFloors = 1;

        [Tooltip("Zmiana morale na sol u osób mieszkających tutaj (np. ciasna rakieta −3, habitat +2)")]
        [SerializeField] private float quartersMoralePerSol;

        [Header("Efekty specjalne")]
        [Tooltip("Ambulatorium: o ile szybciej leczy się cała załoga przy pełnej obsadzie (1.5 = +150%)")]
        [SerializeField, Min(0f)] private float healingBonus;
        [Tooltip("Łóżka dla chorych i rannych (ambulatorium) na poziomie 1")]
        [SerializeField, Min(0)] private int patientBeds;
        [Tooltip("Ile łóżek przybywa z każdym kolejnym poziomem (bazy)")]
        [SerializeField, Min(0)] private int patientBedsPerLevel;
        [Tooltip("Stacja meteo: o ile soli wcześniej przychodzi prognoza burzy, gdy budynek działa")]
        [SerializeField, Min(0f)] private float stormWarningBonusSols;
        [Tooltip("Stacja meteo: ile godzin przed burzą alarm „nadciąga burza” (załoga zdąży się schować). " +
                 "Na wzniesieniu więcej, w dolinie mniej (wydajność terenu, najwyżej ×1,35)")]
        [SerializeField, Min(0f)] private float stormAlarmHours;
        [Tooltip("Budynek socjalny: o ile rośnie morale WSZYSTKICH mieszkańców na sol, dopóki budynek działa (kino, szkoła, pokój relaksu)")]
        [SerializeField] private float moraleAuraPerSol;
        [Tooltip("Budynek socjalny: o ile szybciej CAŁA załoga odpoczywa i odsypia zmęczenie, dopóki budynek działa " +
                 "(0.15 = o 15% szybciej; rośnie z poziomem budynku, premie kilku budynków się sumują)")]
        [SerializeField, Min(0f)] private float restBonus;
        [Tooltip("Szkoła: o ile szybciej dorastają dzieci (0.5 = o 50% szybciej)")]
        [SerializeField, Min(0f)] private float childGrowthBonus;
        [Tooltip("Centrum badań naukowych: obsługa prowadzi badania (drzewko umiejętności) zamiast produkować")]
        [SerializeField] private bool researchCenter;
        [Tooltip("Stacja meteo: o ile soli krótsza jest burza piaskowa, gdy budynek działa (burza trwa min. 1 sol)")]
        [SerializeField, Min(0f)] private float stormShortenSols;

        [Header("Eksploracja (akt IV)")]
        [Tooltip("Stacja dronów: ile dronów obsługuje (+„Extra Vehicles” z poziomu)")]
        [SerializeField, Min(0)] private int droneCapacity;
        [Tooltip("Garaż: od tego poziomu można zbudować łazik ekspedycyjny (0 = nigdy)")]
        [SerializeField, Min(0)] private int expeditionFromLevel;
        [Tooltip("Laboratorium astrobiologiczne: obsada bada próbki z wypraw")]
        [SerializeField] private bool sampleLab;

        [Header("Akt V – wydobycie i turystyka")]
        [Tooltip("Budynek trzeba postawić przy odkrytym znalezisku tego rodzaju (-1 = gdziekolwiek; 2 = złoże diamentów, 3 = złoże aresytu)")]
        [SerializeField] private int requiredFind = -1;
        [Tooltip("Jak blisko znaleziska (pola od krawędzi budynku)")]
        [SerializeField, Min(0)] private int requiredFindRadius = 6;
        [Tooltip("Hotel: ilu gości mieści (+3 na każdy kolejny poziom)")]
        [SerializeField, Min(0)] private int guestCapacity;

        [Header("Akt VI – daleki transport i trzęsienia")]
        [Tooltip("Wiertnia: ile kg urobku na sol (zamiast zwykłej produkcji). Część trafia do bazy windą wiertni, resztę trzeba dowieźć")]
        [SerializeField, Min(0f)] private float haulRate;
        [Tooltip("Wiertnia: co wydobywa (zasób)")]
        [SerializeField] private ResourceDefinition haulProduct;
        [Tooltip("Wiertnia: magazyn urobku na miejscu (kg)")]
        [SerializeField, Min(0f)] private float haulBuffer = 8f;
        [Tooltip("Stacja sejsmiczna: ostrzega przed trzęsieniem (godziny wcześniej)")]
        [SerializeField, Min(0f)] private float seismicWarningHours;
        [Tooltip("Dworzec (stacja przeładunkowa): wiertnie podłączone torami do bazy wysyłają więcej (premia)")]
        [SerializeField, Min(0f)] private float railBonus;

        [Header("Akt VII – kopuły")]
        [Tooltip("Kopuła: środek zostaje wolny – można w nim stawiać budynki (domy, odwiert), da się po nim chodzić")]
        [SerializeField] private bool isDome;
        [Tooltip("Budynek musi stać pod kopułą (w całości w jej środku)")]
        [SerializeField] private bool requiresDome;

        [Header("Łaziki")]
        [Tooltip("Czy w tym budynku można zbudować łazik (warsztat)")]
        [SerializeField] private bool buildsRovers;
        [Tooltip("Pierwszy łazik w cenie budynku: po zbudowaniu sam zaczyna składać jednego łazika za darmo (garaż)")]
        [SerializeField] private bool firstRoverFree;
        [Tooltip("Ile łazików obsługuje budynek (warsztat 3, garaż +2). Suma po wszystkich budynkach = limit łazików")]
        [SerializeField, Min(0)] private int roverCapacity;

        [Header("Roboty")]
        [Tooltip("Czy w tym budynku można zbudować robota (fabryka robotów)")]
        [SerializeField] private bool buildsRobots;
        [Tooltip("Ile robotów obsługuje budynek (fabryka 4). Suma po wszystkich budynkach = limit robotów")]
        [SerializeField, Min(0)] private int robotCapacity;
        [Tooltip("Ile łazików transportowych obsługuje budynek (fabryka robotów 2) – budowane są w nim")]
        [SerializeField, Min(0)] private int transportCapacity;

        [Header("Zdarzenia")]
        [Tooltip("Czy moduł może się zepsuć (losowe awarie)")]
        [SerializeField] private bool canBreakDown = true;

        [Header("Teren")]
        [Tooltip("Gdzie moduł działa najlepiej (wydajność zależy od miejsca)")]
        [SerializeField] private TerrainPreference terrainPreference;
        [Tooltip("Poniżej tej wydajności nie da się postawić (np. kopalnia poza kraterem = 0)")]
        [SerializeField, Range(0f, 1.5f)] private float minTerrainEfficiency;
        [Tooltip("Dopuszczalna nierówność pola (m). 0 = jak dla bazy (płasko). Budynki na zewnątrz mogą stać na zboczu")]
        [SerializeField, Min(0f)] private float maxHeightDifference;

        [Header("Poziomy")]
        [Tooltip("Ulepszenia: element 0 = poziom 2, element 1 = poziom 3 …")]
        [SerializeField] private List<ModuleLevel> upgrades = new List<ModuleLevel>();

        [Header("Czynności w segmencie")]
        [Tooltip("Co astronauci mogą tu robić (spać, jeść, myć się, odpoczywać)")]
        [SerializeField] private List<ActivityOffer> activities = new List<ActivityOffer>();

        public string DisplayName => displayName;
        public string Description => description;
        public Vector2Int Footprint => new Vector2Int(Mathf.Max(1, footprint.x), Mathf.Max(1, footprint.y));
        public ModulePlacement Placement => placement;
        public int ConnectorsPerSide => Mathf.Clamp(connectorsPerSide, 1, 3);
        public bool IsColonyCenter => colonyCenter;
        public BuildCategory Category => category;
        public IReadOnlyList<ModuleRequirement> Requirements => requirements;
        /// <summary>Misja, od której budynek widać w menu budowy (null = od początku).</summary>
        public MarsColony.Mission.MissionDefinition RevealedBy => revealedBy;
        public int MaxCount => maxCount;
        public int MinPopulation => minPopulation;
        public bool RequiresChild => requiresChild;
        public bool OverrideConnections => overrideConnections;
        public IReadOnlyList<TransportType> RequiredConnections => requiredConnections;
        public GameObject Prefab => prefab;
        public Texture2D Icon => icon;
        public Texture2D LockedIcon => lockedIcon;
        public IReadOnlyList<ResourceAmount> Cost => cost;
        public IReadOnlyList<ResourceAmount> Production => production;
        public IReadOnlyList<ResourceAmount> Consumption => consumption;
        public IReadOnlyList<ResourceAmount> Storage => storage;
        public IReadOnlyList<ProductionRecipe> Recipes => recipes;
        public ModuleDefinition BoostProvider => boostMultiplier > 1f ? boostProvider : null;
        public float BoostMultiplier => boostMultiplier;
        public IReadOnlyList<ModuleDefinition> RailPartners => railPartners;

        // Połączone listy (stałe + przepis) – liczone raz na przepis, żeby nie tworzyć ich co klatkę.
        [NonSerialized] private List<ResourceAmount>[] productionCache;
        [NonSerialized] private List<ResourceAmount>[] consumptionCache;

        private int RecipeSlot(int recipe) => recipes.Count == 0 ? -1 : Mathf.Clamp(recipe, 0, recipes.Count - 1);

        /// <summary>Produkcja na sol z wybranym przepisem (bez przepisów – stała produkcja).</summary>
        public IReadOnlyList<ResourceAmount> GetProduction(int recipe) => Combined(recipe, production, true);

        /// <summary>Zużycie na sol z wybranym przepisem.</summary>
        public IReadOnlyList<ResourceAmount> GetConsumption(int recipe) => Combined(recipe, consumption, false);

        private IReadOnlyList<ResourceAmount> Combined(int recipe, List<ResourceAmount> fixedPart, bool isProduction)
        {
            int slot = RecipeSlot(recipe);
            if (slot < 0) return fixedPart;
            ref List<ResourceAmount>[] cache = ref isProduction ? ref productionCache : ref consumptionCache;
            if (cache == null || cache.Length != recipes.Count) cache = new List<ResourceAmount>[recipes.Count];
            if (cache[slot] == null)
            {
                cache[slot] = new List<ResourceAmount>(fixedPart);
                cache[slot].AddRange(isProduction ? recipes[slot].production : recipes[slot].consumption);
            }

            return cache[slot];
        }

        private void OnValidate()
        {
            productionCache = null;
            consumptionCache = null;
        }
        public int Priority => priority;
        public float ProductionDelaySols => productionDelaySols;
        public bool NeedsSunlight => needsSunlight;
        public bool WindPowered => windPowered;
        public float StormPowerBoost => stormPowerBoost;
        /// <summary>
        /// Wspólny mnożnik czasu budowy (z ColonySettings, ustawia go SolClock na starcie gry).
        /// Statyczny, bo definicja modułu to plik danych i nie zna ustawień kolonii.
        /// </summary>
        public static float BuildTimeMultiplier { get; set; } = 1f;

        /// <summary>Godziny pracy potrzebne do zbudowania (już z mnożnikiem czasu budowy).</summary>
        public float BuildHours => buildHours * BuildTimeMultiplier;
        public float CareHoursPerSol => careHoursPerSol;
        /// <summary>Czy budynek potrzebuje przydzielonej obsługi (szklarnia, warsztat).</summary>
        public bool NeedsStaff => maxWorkers > 0;
        /// <summary>Obsadę stanowią roboty (RobotManager.PickPost), astronautów nie da się przydzielić.</summary>
        public bool RobotOperated => robotOperated && maxWorkers > 0;
        public int MaxWorkers => maxWorkers;
        public int MinWorkers => Mathf.Clamp(minWorkers, 1, Mathf.Max(1, maxWorkers));
        public TaskType StaffTaskType => staffTaskType;
        public int QuartersCapacity => quartersCapacity;
        public int BedsPerFloor => bedsPerFloor;
        public int MaxFloors => Mathf.Max(1, maxFloors);
        public float QuartersMoralePerSol => quartersMoralePerSol;
        public bool CanBreakDown => canBreakDown;
        public bool BuildsRovers => buildsRovers;
        public bool FirstRoverFree => buildsRovers && firstRoverFree;
        public int DroneCapacity => droneCapacity;
        public int ExpeditionFromLevel => expeditionFromLevel;
        public bool IsSampleLab => sampleLab;
        public int RequiredFind => requiredFind;
        public int RequiredFindRadius => requiredFindRadius;
        public int GuestCapacity => guestCapacity;
        public float HaulRate => haulRate;
        public ResourceDefinition HaulProduct => haulProduct;
        public float HaulBuffer => haulBuffer;
        public float SeismicWarningHours => seismicWarningHours;
        public float RailBonus => railBonus;
        public bool IsDome => isDome;
        public bool RequiresDome => requiresDome;
        public bool BuildsRobots => buildsRobots;
        public int RobotCapacity => robotCapacity;
        public int TransportCapacity => transportCapacity;
        public float HealingBonus => healingBonus;
        public int PatientBeds => patientBeds;
        public int PatientBedsPerLevel => patientBedsPerLevel;
        public float StormWarningBonusSols => stormWarningBonusSols;
        public float StormAlarmHours => stormAlarmHours;
        public float StormShortenSols => stormShortenSols;
        public float MoraleAuraPerSol => moraleAuraPerSol;
        public float RestBonus => restBonus;
        public float ChildGrowthBonus => childGrowthBonus;
        public bool IsResearchCenter => researchCenter;
        public int RoverCapacity => roverCapacity;
        public IReadOnlyList<ActivityOffer> Activities => activities;
        public TerrainPreference TerrainPreference => terrainPreference;
        public IReadOnlyList<ModuleLevel> Upgrades => upgrades;
        public int MaxLevel => 1 + upgrades.Count;

        /// <summary>Dane poziomu (1 = podstawowy – same jedynki).</summary>
        public ModuleLevel GetLevel(int level)
        {
            if (level <= 1 || upgrades.Count == 0) return default;
            return upgrades[Mathf.Min(level - 2, upgrades.Count - 1)];
        }
        public float MinTerrainEfficiency => minTerrainEfficiency;
        public float MaxHeightDifference => maxHeightDifference;

        /// <summary>Czy do budynku można poprowadzić takie połączenie (wymagane albo dodatkowe, np. tory do warsztatu).</summary>
        public bool AcceptsTransport(TransportType type) => UsesTransport(type) || optionalConnections.Contains(type);

        /// <summary>Czy moduł wysyła/odbiera zasób danym rodzajem połączenia (np. panele – kablem).</summary>
        public bool UsesTransport(TransportType type)
        {
            if (type == TransportType.None) return false;
            if (overrideConnections) return requiredConnections.Contains(type);
            if (HasTransport(production, type) || HasTransport(consumption, type) || HasTransport(storage, type)) return true;
            foreach (ProductionRecipe recipe in recipes)
            {
                if (HasTransport(recipe.production, type) || HasTransport(recipe.consumption, type)) return true;
            }

            return false;
        }

        private static bool HasTransport(List<ResourceAmount> items, TransportType type)
        {
            foreach (ResourceAmount a in items)
            {
                if (a.Resource != null && a.Resource.Transport == type) return true;
            }

            return false;
        }

        /// <summary>Np. „2 t” – koszt w skrócie do menu.</summary>
        public string FormatCost()
        {
            var parts = new List<string>();
            foreach (ResourceAmount a in cost)
            {
                if (a.Resource == null) continue;
                parts.Add($"{ResourceManager.FormatNumber(a.Amount)} {a.Resource.Unit}");
            }

            return parts.Count > 0 ? string.Join(", ", parts) : "za darmo";
        }

        /// <summary>Rejestruje produkcję, zużycie i magazyn modułu w menedżerze zasobów.</summary>
        public int RegisterFlow(ResourceManager resources, int level = 1, int recipe = 0)
        {
            float storageMultiplier = GetLevel(level).Storage;
            var scaledStorage = new List<ResourceAmount>();
            foreach (ResourceAmount a in storage) scaledStorage.Add(new ResourceAmount(a.Resource, a.Amount * storageMultiplier));
            return resources.AddFlow(displayName, GetProduction(recipe), GetConsumption(recipe), scaledStorage);
        }
    }
}
