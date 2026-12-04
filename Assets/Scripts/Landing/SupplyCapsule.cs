using System.Collections.Generic;
using MarsColony.Building;
using MarsColony.ResourceSystem;
using UnityEngine;

namespace MarsColony.Landing
{
    /// <summary>Jedna paczka wyjęta z kapsuły – astronauta niesie ją do rakiety.</summary>
    public class CargoPackage
    {
        public readonly string Source;
        public readonly List<ResourceAmount> Items;

        public CargoPackage(string source, List<ResourceAmount> items)
        {
            Source = source;
            Items = items;
        }
    }

    /// <summary>
    /// Kapsuła zaopatrzenia: spada na spadochronie, potem leży na ziemi, a astronauci
    /// wynoszą z niej paczki (UnloadTask) i niosą do rakiety. Pustą kapsułę można rozebrać na materiały.
    /// </summary>
    public class SupplyCapsule : MonoBehaviour, IGridStatus
    {
        private static readonly List<SupplyCapsule> ActiveCapsules = new List<SupplyCapsule>();

        /// <summary>Kapsuła właśnie została opróżniona (załoga przejmie ją do rozbiórki).</summary>
        public static event System.Action<SupplyCapsule> Emptied;

        /// <summary>Kapsuły, które wylądowały i mają jeszcze ładunek.</summary>
        public static IReadOnlyList<SupplyCapsule> Active => ActiveCapsules;

        public CapsuleDefinition Definition { get; private set; }
        public RectInt Area { get; private set; }
        public int PackagesLeft { get; private set; }
        public bool HasLanded { get; private set; }

        public string StatusTitle => Definition.DisplayName;

        private Vector3 landingPosition;
        private float fallStartTime;
        private float fallDuration;
        private float startHeight;
        private Transform parachute;

        /// <summary>Zaczyna spadanie (czas niezależny od pauzy – gra stoi, a animacja leci).</summary>
        public void BeginFall(CapsuleDefinition definition, RectInt area, Vector3 landingPoint,
            float delaySeconds, float durationSeconds, float height)
        {
            Definition = definition;
            Area = area;
            PackagesLeft = definition.PackageCount;
            landingPosition = landingPoint;
            fallStartTime = Time.unscaledTime + delaySeconds;
            fallDuration = durationSeconds;
            startHeight = height;
            name = definition.DisplayName;

            // Kolor pasa (materiał nr 1) i spadochronu.
            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", definition.Color);
            foreach (Renderer r in GetComponentsInChildren<Renderer>())
            {
                if (r.sharedMaterials.Length > 1) r.SetPropertyBlock(block, 1);
                else if (r.name == "Parachute") r.SetPropertyBlock(block);
            }

            parachute = transform.Find("Parachute");
            transform.position = landingPosition + Vector3.up * startHeight;
        }

        /// <summary>
        /// Wczytanie zapisu: kapsuła od razu stoi na ziemi, z podaną liczbą paczek
        /// (pola na siatce i przeszkodę nawigacji ustawia wołający).
        /// </summary>
        public void RestoreLanded(CapsuleDefinition definition, RectInt area, Vector3 position, Quaternion rotation, int packagesLeft)
        {
            BeginFall(definition, area, position, 0f, 0.01f, 0f);
            PackagesLeft = Mathf.Clamp(packagesLeft, 0, definition.PackageCount);
            HasLanded = true;
            transform.SetPositionAndRotation(position, rotation);
            if (parachute != null) parachute.gameObject.SetActive(false);
            if (PackagesLeft > 0) ActiveCapsules.Add(this);
        }

        private void Update()
        {
            if (HasLanded || Definition == null) return;

            float t = Mathf.Clamp01((Time.unscaledTime - fallStartTime) / fallDuration);
            // Najpierw szybko, przy ziemi wolniej (spadochron).
            float eased = 1f - (1f - t) * (1f - t);
            transform.position = landingPosition + Vector3.up * (startHeight * (1f - eased));
            // Lekkie kołysanie na spadochronie
            transform.rotation = Quaternion.Euler(Mathf.Sin(Time.unscaledTime * 2f) * 6f * (1f - t), 0f, 0f);

            if (t >= 1f) Land();
        }

        private void Land()
        {
            HasLanded = true;
            transform.SetPositionAndRotation(landingPosition, Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
            if (parachute != null) parachute.gameObject.SetActive(false);
            ActiveCapsules.Add(this);
        }

        /// <summary>Wyjmuje jedną paczkę (null, gdy kapsuła jest pusta).</summary>
        public CargoPackage TakePackage()
        {
            if (PackagesLeft <= 0) return null;

            // Każda paczka to równa część całego ładunku. Rzeczy liczone w sztukach (części) – całe sztuki:
            // pierwsze paczki dostają o jedną więcej, aż reszta się wyczerpie (np. 10 części w 8 paczkach: 2,2,1,1,1,1,1,1).
            int count = Mathf.Max(1, Definition.PackageCount);
            int index = count - PackagesLeft; // która to paczka (0 = pierwsza)
            var items = new List<ResourceAmount>();
            foreach (ResourceAmount a in Definition.Cargo)
            {
                if (a.Resource == null) continue;
                float amount = a.Amount / count;
                if (a.Resource.Unit == "szt.")
                {
                    int total = Mathf.RoundToInt(a.Amount);
                    amount = total / count + (index < total % count ? 1 : 0);
                }

                if (amount > 0f) items.Add(new ResourceAmount(a.Resource, amount));
            }

            PackagesLeft--;
            if (PackagesLeft == 0)
            {
                ActiveCapsules.Remove(this);
                Emptied?.Invoke(this);
            }

            return new CargoPackage(Definition.DisplayName, items);
        }

        /// <summary>Część ładunku przepada (np. pożar) – ubywa paczek.</summary>
        public void LosePackages(int count)
        {
            if (count <= 0 || PackagesLeft <= 0) return;
            PackagesLeft = Mathf.Max(0, PackagesLeft - count);
            if (PackagesLeft > 0) return;
            ActiveCapsules.Remove(this);
            Emptied?.Invoke(this);
        }

        public string GetStatusText()
        {
            if (!HasLanded) return "spada…";
            if (PackagesLeft > 0) return $"ładunek: {PackagesLeft}/{Definition.PackageCount} paczek";
            var salvage = GetComponent<Salvageable>();
            return salvage != null ? "pusta – " + salvage.GetStatusText() : "pusta";
        }

        private void OnDestroy()
        {
            ActiveCapsules.Remove(this);
        }
    }
}
