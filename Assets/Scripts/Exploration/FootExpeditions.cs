using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.Crew;
using MarsColony.ResourceSystem;
using MarsColony.SaveSystem;
using MarsColony.UI;
using UnityEngine;
using UnityEngine.AI;

namespace MarsColony.Exploration
{
    /// <summary>
    /// Wyprawy piesze (akt I, zanim są drony): gracz w panelu rakiety wysyła załogę do pobliskiego sektora.
    /// Dwie osoby idą pieszo, przeszukują okolicę kilka godzin i przynoszą to, co znalazły: zwykle fragmenty żelaznych
    /// meteorytów i płyty bazaltu (materiały), czasem części zamienne, a czasem nic.
    /// Wyprawy nie odsłaniają znalezisk z fabuły (dziwna skała, złoża) – to zostaje dla dronów z aktu IV, żeby nie
    /// zmieniać kolejności scenariusza. Każdy sektor można przeszukać pieszo raz. Zapis: SaveExtensions („foot_expeditions”).
    /// Komponent dokłada sam ExplorationManager (bez zmian w scenie).
    /// </summary>
    public class FootExpeditions : MonoBehaviour, ISaveExtension, IBuildingPanelExtension
    {
        /// <summary>Ile najbliższych sektorów pokazać w panelu rakiety.</summary>
        private const int OfferedTargets = 4;
        /// <summary>Podpowiedź pojawia się, gdy materiałów zostaje mniej niż tyle (ton).</summary>
        private const float LowMaterialsHint = 5f;

        private ExplorationManager exploration;
        private CrewManager crew;
        private Rocket rocket;
        private ResourceManager resources;
        private readonly HashSet<int> surveyed = new HashSet<int>();
        private FootExpeditionTask active;
        private bool hintShown;
        /// <summary>Czy materiały były już w magazynie (po rozładunku kapsuły) – wcześniej podpowiedź nie ma sensu.</summary>
        private bool hadMaterials;

        public int Done => surveyed.Count;
        public string SaveKey => "foot_expeditions";
        private ExplorationSettings Settings => exploration.Settings;

        private void Awake()
        {
            exploration = GetComponent<ExplorationManager>();
            crew = FindAnyObjectByType<CrewManager>();
            rocket = FindAnyObjectByType<Rocket>(FindObjectsInactive.Include);
            resources = FindAnyObjectByType<ResourceManager>();
        }

        private void OnEnable()
        {
            SaveExtensions.Register(this);
            BuildingPanelExtensions.Register(this);
            CrewManager.ExternalTaskSources.Add(Tasks);
        }

        private void OnDisable()
        {
            SaveExtensions.Unregister(this);
            BuildingPanelExtensions.Unregister(this);
            CrewManager.ExternalTaskSources.Remove(Tasks);
        }

        private IEnumerable<CrewTask> Tasks()
        {
            if (active != null) yield return active;
        }

        private void Update()
        {
            if (active != null && active.IsComplete) active = null;
            ShowHint();
        }

        /// <summary>Raz na grę: gdy kończą się materiały, podpowiedź, skąd wziąć więcej (spiekarka, wyprawa).</summary>
        private void ShowHint()
        {
            if (hintShown || Settings == null || Settings.MaterialsResource == null || rocket == null || !rocket.IsReady) return;
            float amount = resources.GetAmount(Settings.MaterialsResource);
            if (amount >= LowMaterialsHint * 2f) hadMaterials = true;
            if (!hadMaterials || amount >= LowMaterialsHint) return;
            hintShown = true;
            MessageLog.Post("Kończą się materiały. Wyślij wyprawę pieszą (panel rakiety) albo postaw spiekarkę regolitu.", 8f, true);
        }

        // ---------- Cele ----------

        /// <summary>Sektory w zasięgu pieszo: niezbadane, nieprzeszukane, z dojściem. Najbliższe pierwsze.</summary>
        private List<(int sector, Vector3 point, float distance)> Targets()
        {
            var list = new List<(int, Vector3, float)>();
            if (rocket == null || !rocket.IsReady || exploration.SectorCount == 0) return list;
            Vector3 home = rocket.transform.position;
            for (int s = 0; s < exploration.SectorCount; s++)
            {
                if (surveyed.Contains(s) || exploration.IsScanned(s)) continue;
                // Cel w głębi sektora (dalej od bazy niż jego środek) – żeby wyprawa była wyprawą, a nie spacerem pod rakietę.
                Vector3 center = exploration.SectorCenter(s);
                Vector3 away = new Vector3(center.x - home.x, 0f, center.z - home.z);
                Vector3 goal = center + (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.forward) * Settings.SectorSize * 0.3f;
                if (!NavMesh.SamplePosition(goal, out NavMeshHit hit, 8f, NavMesh.AllAreas)) continue;
                float distance = Vector3.Distance(new Vector3(hit.position.x, home.y, hit.position.z), home);
                if (distance > Settings.FootRange) continue;
                list.Add((s, hit.position, distance));
            }

            list.Sort((a, b) => a.Item3.CompareTo(b.Item3));
            return list;
        }

        public bool Send(int sector, Vector3 point)
        {
            if (active != null || surveyed.Contains(sector)) return false;
            active = new FootExpeditionTask(this, sector, point, Settings.FootWorkHours, Settings.FootWorkers);
            MessageLog.Post($"Wyprawa piesza wyrusza do sektora {exploration.SectorName(sector)}.", 4f);
            GameSounds.Play(GameSound.Click);
            return true;
        }

        /// <summary>Koniec przeszukiwania: łup i morale. Wynik losowy, ale stały dla mapy i sektora.</summary>
        internal void Complete(FootExpeditionTask task)
        {
            surveyed.Add(task.Sector);
            foreach (Astronaut a in task.Workers) if (a != null && !a.IsDead) a.ChangeMorale(Settings.FootMorale);

            var random = new System.Random(Settings.Seed * 7 + MarsColony.World.WorldSeed.Current * 31 + task.Sector * 101);
            string name = exploration.SectorName(task.Sector);
            double roll = random.NextDouble();
            if (roll < Settings.FootEmptyChance)
            {
                MessageLog.Post($"Wyprawa wraca z sektora {name}: sam piasek i luźne kamienie – nic przydatnego.", 6f);
            }
            else if (roll < Settings.FootEmptyChance + Settings.FootPartsChance && Settings.PartsResource != null)
            {
                int parts = random.Next(Settings.FootParts.x, Settings.FootParts.y + 1);
                resources.Add(Settings.PartsResource, parts);
                MessageLog.Post($"Wyprawa wraca z sektora {name}: szczątki osłony z lądowania – da się odzyskać {parts} części zamienne!", 7f, true);
            }
            else if (Settings.MaterialsResource != null)
            {
                float tons = Mathf.Lerp(Settings.FootMaterials.x, Settings.FootMaterials.y, (float)random.NextDouble());
                resources.Add(Settings.MaterialsResource, tons);
                MessageLog.Post($"Wyprawa wraca z sektora {name}: fragmenty żelaznych meteorytów i płyty bazaltu – {TextFormat.Number(tons)} t materiałów.", 7f, true);
            }

            GameSounds.Play(GameSound.Warning);
        }

        // ---------- Panel rakiety ----------

        public BuildingPanelInfo Describe(ModuleRuntime module)
        {
            if (module == null || Settings == null || module.GetComponent<Rocket>() == null || !rocket.IsReady) return null;
            var info = new BuildingPanelInfo { Title = $"Wyprawy piesze · przeszukane sektory: {Done}" };
            if (active != null)
            {
                info.Text = $"Wyprawa do sektora {exploration.SectorName(active.Sector)}: " +
                            (active.Workers.Count == 0 ? "czeka na wolne osoby" : $"{active.Workers.Count} os., {active.Progress}");
                info.Add("Odwołaj wyprawę", true, () =>
                {
                    active.Cancel();
                    active = null;
                    GameSounds.Play(GameSound.Click);
                });
                return info;
            }

            List<(int sector, Vector3 point, float distance)> targets = Targets();
            if (targets.Count == 0)
            {
                info.Text = "W zasięgu pieszo nie ma już nieprzeszukanych sektorów – dalej polecą drony.";
                return info;
            }

            info.Text = $"{Settings.FootWorkers} osoby idą pieszo do sektora, przeszukują go kilka godzin i przynoszą to, co znajdą " +
                        "(zwykle materiały, czasem części). W burzę nikt nie wychodzi.";
            bool banned = exploration.OutdoorBanned;
            for (int i = 0; i < targets.Count && i < OfferedTargets; i++)
            {
                (int sector, Vector3 point, float distance) t = targets[i];
                info.Add($"Wyprawa piesza: sektor {exploration.SectorName(t.sector)} ({Mathf.RoundToInt(t.distance)} m)", !banned,
                    () => Send(t.sector, t.point));
            }

            return info;
        }

        // ---------- Zapis ----------

        [Serializable]
        private class State
        {
            public List<int> surveyed = new List<int>();
            public int activeSector = -1;
            public Vector3 activePoint;
            public float activeHours;
            public bool hintShown, hadMaterials;
        }

        public string Capture(Func<ModuleRuntime, int> idOf)
        {
            var s = new State { hintShown = hintShown, hadMaterials = hadMaterials };
            s.surveyed.AddRange(surveyed);
            if (active != null && !active.IsComplete)
            {
                s.activeSector = active.Sector;
                s.activePoint = active.Point;
                s.activeHours = active.HoursDone;
            }

            return JsonUtility.ToJson(s);
        }

        public void Restore(string state, Func<int, ModuleRuntime> moduleOf)
        {
            surveyed.Clear();
            active = null;
            if (string.IsNullOrEmpty(state)) return;
            var s = JsonUtility.FromJson<State>(state);
            foreach (int sector in s.surveyed) surveyed.Add(sector);
            hintShown = s.hintShown;
            hadMaterials = s.hadMaterials;
            if (s.activeSector >= 0)
                active = new FootExpeditionTask(this, s.activeSector, s.activePoint, Settings.FootWorkHours, Settings.FootWorkers, s.activeHours);
        }
    }

    /// <summary>Zadanie załogi: dojść do punktu w sektorze i przeszukać okolicę (praca na zewnątrz, do 2 osób).</summary>
    public class FootExpeditionTask : CrewTask
    {
        private readonly FootExpeditions owner;
        private readonly float workHours;
        private readonly int workers;
        private bool done, cancelled;

        public FootExpeditionTask(FootExpeditions owner, int sector, Vector3 point, float workHours, int workers, float hoursDone = 0f)
        {
            this.owner = owner;
            Sector = sector;
            Point = point;
            this.workHours = workHours;
            this.workers = workers;
            HoursDone = hoursDone;
        }

        public int Sector { get; }
        public Vector3 Point { get; }
        public float HoursDone { get; private set; }

        public override TaskType Type => TaskType.Research;
        public override string Title => "Wyprawa piesza";
        public override int MaxWorkers => workers;
        public override bool IsValid => !cancelled && owner != null;
        public override bool IsComplete => done || cancelled;
        // Rozkaz gracza – ważniejszy niż zwykłe prace, ale budowa i naprawy mają pierwszeństwo.
        public override float BasePriority => 48f;
        public override string Progress => $"{Mathf.FloorToInt(Mathf.Clamp01(HoursDone / workHours) * 100f)}%";
        public override Vector3 GetWorkPosition(Vector3 from) => Point;

        public override bool TryGetWorkTarget(out Vector3 point)
        {
            // Pochyla się nad skałami tuż obok punktu.
            point = Point + new Vector3(0.8f, 0f, 0.8f);
            return true;
        }

        public override void DoWork(Astronaut astronaut, float hours)
        {
            if (done || cancelled) return;
            HoursDone += hours;
            if (HoursDone < workHours) return;
            done = true;
            owner.Complete(this);
        }

        public void Cancel() => cancelled = true;
    }
}
