using System;
using System.Collections.Generic;
using UnityEngine;

namespace MarsColony.SaveSystem
{
    // Dane zapisu gry. JsonUtility zapisuje tylko publiczne pola klas oznaczonych [Serializable]
    // (bez słowników i bez null – puste obiekty zapisują się z wartościami domyślnymi).
    // Definicje (moduły, zasoby, kable...) zapisujemy po nazwie pliku assetu – patrz SaveRegistry.

    /// <summary>Prostokąt pól na siatce (RectInt w wersji do JSON-a).</summary>
    [Serializable]
    public struct CellRect
    {
        public int x, y, w, h;

        public CellRect(RectInt r)
        {
            x = r.x;
            y = r.y;
            w = r.width;
            h = r.height;
        }

        public RectInt ToRect() => new RectInt(x, y, w, h);
    }

    /// <summary>Ilość zasobu, np. „Materials: 3,5”.</summary>
    [Serializable]
    public class AmountSave
    {
        public string resource;
        public float amount;
    }

    /// <summary>Cały stan rozgrywki w jednym slocie.</summary>
    [Serializable]
    public class SaveGame
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public double totalSols;
        /// <summary>Ziarno mapy (0 = stary zapis – mapa ze sceny).</summary>
        public int worldSeed;
        /// <summary>Rozmiar mapy w polach (0 = stary zapis – mapa 192 m).</summary>
        public int mapCells;
        public Vector3 rocketPosition;
        public ModuleSave rocket = new ModuleSave();
        public List<AmountSave> resources = new List<AmountSave>();
        public List<BuildingSave> buildings = new List<BuildingSave>();
        public List<LinkSave> links = new List<LinkSave>();
        public List<CapsuleSave> capsules = new List<CapsuleSave>();
        public List<WreckSave> wrecks = new List<WreckSave>();
        public List<DepositSave> deposits = new List<DepositSave>();
        /// <summary>Złoża są już na całej mapie (false = zapis sprzed tej zmiany – dalekie złoża dojdą przy wczytaniu).</summary>
        public bool farDeposits;
        public List<AstronautSave> crew = new List<AstronautSave>();
        public int childCounter;
        /// <summary>Okres narodzin (pół roku) i ile dzieci urodziło się w nim (1 dziecko na 10 mieszkańców na okres).</summary>
        public int birthPeriod = -1;
        public int birthsInPeriod;
        /// <summary>Zginęli bez ciała (katastrofa) – upamiętnieni na cmentarzu.</summary>
        public List<string> fallen = new List<string>();
        public VehiclesSave robots = new VehiclesSave();
        public VehiclesSave rovers = new VehiclesSave();
        public VehiclesSave transports = new VehiclesSave();
        /// <summary>Badania naukowe: ukończone, postęp rozpoczętych i bieżące.</summary>
        public ResearchSave research = new ResearchSave();
        /// <summary>Fabuła: nazwy transmisji, które już się pojawiły.</summary>
        public List<string> storyPlayed = new List<string>();
        public List<int> freeRoverGranted = new List<int>();
        public List<int> freeRoverBuilds = new List<int>();
        public int missionIndex;
        /// <summary>Nazwa pliku bieżącej misji (np. „05_SecondMission”) – odporna na wstawianie nowych misji. Pusta w starych zapisach.</summary>
        public string missionId = "";
        public DeliverySave delivery = new DeliverySave();
        public EventSave events = new EventSave();
        /// <summary>Zadania z priorytetem: klucze obiektów („b3” = budynek 3, „l0” = połączenie 0, „c1” = kapsuła, „w0” = wrak).</summary>
        public List<string> priorities = new List<string>();
        public CameraSave camera = new CameraSave();
        /// <summary>Systemy z własnym zapisem (SaveExtensions): drony, skany, Fundusze, hotel, kopuły…</summary>
        public List<ExtensionSave> extensions = new List<ExtensionSave>();
    }

    /// <summary>Stan działającego modułu (poziom, uprawa, awaria, kurz, ulepszanie).</summary>
    [Serializable]
    public class ModuleSave
    {
        public int level = 1;
        public float workedSols;
        public float careHours;
        public float repairLeft;
        public float repairTotal;
        public float dust;
        public float cleanLeft;
        public float upgradeLeft;
        public float upgradeTotal;
        /// <summary>Wybrany przepis (budynki z kilkoma przepisami; stare zapisy warsztatu: 1 = części, teraz zawsze materiały).</summary>
        public int recipe;
    }

    public enum BuildingPhase
    {
        Construction = 0,
        Working = 1,
        Demolishing = 2
    }

    /// <summary>Budynek postawiony przez gracza. Numer budynku = indeks na liście + 1 (0 to rakieta).</summary>
    [Serializable]
    public class BuildingSave
    {
        public string definition;
        public CellRect area;
        public float rotationY;
        /// <summary>Segment, do którego ten jest podpięty (numer budynku, -1 = wolnostojący).</summary>
        public int host = -1;
        /// <summary>Kierunek złącza gospodarza (np. (0,1) = północ).</summary>
        public Vector2Int hostDirection;
        /// <summary>Pole złącza gospodarza – gdy na boku jest kilka złączy (centrum kolonii). Starsze zapisy go nie mają.</summary>
        public Vector2Int hostCell;
        public bool hasHostCell;
        public BuildingPhase phase;
        public float workDone;
        public ModuleSave module = new ModuleSave();
        public SalvageSave salvage = new SalvageSave();
        /// <summary>Cmentarz: imiona pochowanych.</summary>
        public List<string> graves = new List<string>();
    }

    /// <summary>Rozbiórka (budynek, pusta kapsuła, wrak): ile pracy zostało i co odzyskamy.</summary>
    [Serializable]
    public class SalvageSave
    {
        public string name;
        public string label;
        public float priority;
        public float hoursTotal;
        public float hoursLeft;
        public List<AmountSave> yields = new List<AmountSave>();
        public List<CellRect> cells = new List<CellRect>();
    }

    /// <summary>Kabel, rura albo tory między dwoma budynkami.</summary>
    [Serializable]
    public class LinkSave
    {
        public string definition;
        public int a;
        public int b;
        /// <summary>Pola trasy: x0, y0, x1, y1... (krócej niż lista obiektów).</summary>
        public List<int> cells = new List<int>();
        public float paidCost;
        public float workDone;
        /// <summary>Ile pracy wymagało połączenie przy zapisie (0 = stary zapis, sprzed dopłaty za długie trasy).</summary>
        public float workRequired;
        public bool dismantling;
    }

    /// <summary>Kapsuła albo kontener z ładunkiem (pusta – do rozbiórki).</summary>
    [Serializable]
    public class CapsuleSave
    {
        /// <summary>Asset kapsuły, z którego bierzemy wygląd (model, kolor).</summary>
        public string look;
        public string displayName;
        public List<AmountSave> cargo = new List<AmountSave>();
        public int packageCount;
        public int packagesLeft;
        public CellRect area;
        public Vector3 position;
        public Quaternion rotation;
        public bool hasSalvage;
        public SalvageSave salvage = new SalvageSave();
    }

    /// <summary>Wrak statku po katastrofie.</summary>
    [Serializable]
    public class WreckSave
    {
        public Vector3 position;
        public Quaternion rotation;
        public CellRect area;
        public SalvageSave salvage = new SalvageSave();
    }

    /// <summary>Złoże rudy.</summary>
    [Serializable]
    public class DepositSave
    {
        public CellRect area;
        public Vector3 position;
        public Quaternion rotation;
        public float tonsLeft;
        public float tonsTotal;
    }

    /// <summary>Stan drzewka badań (nazwy plików badań z Assets/Data/Research).</summary>
    [Serializable]
    public class ResearchSave
    {
        public string current = "";
        public List<string> completed = new List<string>();
        public List<ResearchProgressSave> progress = new List<ResearchProgressSave>();
    }

    [Serializable]
    public class ResearchProgressSave
    {
        public string research;
        /// <summary>Wykonana praca w osobo-solach.</summary>
        public float personSols;
    }

    /// <summary>Astronauta albo dziecko (zmarłych nie zapisujemy).</summary>
    [Serializable]
    public class AstronautSave
    {
        public string name;
        /// <summary>Specjalizacja dorosłego albo zawód wybrany dziecku w szkole (pusty = losowy).</summary>
        public string specialization;
        public float health;
        public float fatigue;
        public float morale;
        public float food;
        public float hygiene;
        public float fun;
        /// <summary>Praca – zadowolenie z pracy (-1 = zapis sprzed tej statystyki).</summary>
        public float work = -1f;
        /// <summary>Ile soli osoba jest na Marsie (szybciej się nudzi, tęskni za Ziemią).</summary>
        public float solsOnMars;
        /// <summary>Godziny bez osłony w trwającej burzy.</summary>
        public float stormExposure;
        public bool child;
        public float growthSols;
        public Vector3 position;
        /// <summary>Przydział do budynku (numer budynku, -1 = brak).</summary>
        public int workplace = -1;
        public bool carrying;
        public string carriedFrom;
        /// <summary>Choroba / kontuzja (nazwa z MedicalSettings, pusta = zdrowy) i postęp leczenia.</summary>
        public string condition = "";
        public float treatmentLeft;
        public float treatmentTotal;
        /// <summary>Niepochowane ciało (leży na ziemi).</summary>
        public bool dead;
        /// <summary>Ciało jeszcze w budynku (zmarł w środku) – trzeba je wynieść.</summary>
        public bool bodyInside;
        /// <summary>Ciało wyniesione poza bazę (miejsce dla zmarłych, czeka na cmentarz).</summary>
        public bool bodyLaidOut;
        public float yaw;
        public List<AmountSave> carried = new List<AmountSave>();
    }

    /// <summary>Roboty, łaziki albo łaziki transportowe: pojazdy, budowy w toku i licznik nazw.</summary>
    [Serializable]
    public class VehiclesSave
    {
        public int nextNumber = 1;
        public List<VehicleSave> vehicles = new List<VehicleSave>();
        public List<VehicleBuildSave> builds = new List<VehicleBuildSave>();
    }

    [Serializable]
    public class VehicleSave
    {
        public string name;
        public Vector3 position;
        public float rotationY;
        /// <summary>Budynek macierzysty łazika (numer budynku, -1 = brak).</summary>
        public int home = -1;
        public float cargo;
    }

    [Serializable]
    public class VehicleBuildSave
    {
        public int building;
        public float hours;
    }

    /// <summary>Statki z Ziemi: termin, licznik dostaw, statek stojący na ziemi.</summary>
    [Serializable]
    public class DeliverySave
    {
        public int nextDeliverySol;
        public int arrived;
        public bool delayed;
        public bool delayDecided;
        public int nextNewcomer;
        public int lastOutcome;
        public bool reminded5;
        public bool reminded1;
        public bool shipLanded;
        public string shipName;
        public Vector3 shipPosition;
        public Quaternion shipRotation;
        public Vector3 shipTarget;
        public CellRect shipArea;
        public bool shipOccupiesGrid;
        public int landingPad = -1;
        public double landedAtSol;
        public Vector2Int fallDirection;
        public CellRect wreckArea;
    }

    /// <summary>Burze i cyklony.</summary>
    [Serializable]
    public class EventSave
    {
        public double nextCycloneSol;
        public double stormStart;
        public double stormEnd;
        public float warningSols;
        public bool forecastAnnounced;
        public bool cyclone;
        public bool stormActive;
        public float intensity;
    }

    [Serializable]
    public class CameraSave
    {
        public Vector3 position;
        public float zoom;
        public float yaw;
    }

    /// <summary>Krótki opis slotu do listy zapisów (bez wczytywania całej gry).</summary>
    [Serializable]
    public class SaveInfo
    {
        public string slot;
        /// <summary>Czas zapisu (DateTime.ToBinary – do sortowania i wyświetlania).</summary>
        public long savedAt;
        public string time;
        public int population;
        public int buildings;
        public string mission;
        public int sizeBytes;

        public DateTime SavedAt => DateTime.FromBinary(savedAt);
    }
}
