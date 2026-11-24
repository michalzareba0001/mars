using System.Collections.Generic;
using System.Text;
using MarsColony.Audio;
using MarsColony.Building;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Crew
{
    /// <summary>
    /// Część CrewManager: choroby, kontuzje, leczenie w ambulatorium i pochówek zmarłych na cmentarzu.
    /// (Klasa podzielona na pliki – „partial” – żeby CrewManager.cs nie rósł w nieskończoność.)
    /// </summary>
    public partial class CrewManager
    {
        [Header("Choroby, leczenie, pochówek")]
        [Tooltip("Assets/Data/Crew/MedicalSettings – jak często choroby i kontuzje, szybkość leczenia, pochówek")]
        [SerializeField] private MedicalSettings medical;

        private readonly Dictionary<Astronaut, BurialTask> burialTasks = new Dictionary<Astronaut, BurialTask>();
        /// <summary>Wynoszenie ciał poza bazę (gdy nie ma cmentarza).</summary>
        private readonly Dictionary<Astronaut, CarryOutBodyTask> carryOutTasks = new Dictionary<Astronaut, CarryOutBodyTask>();
        /// <summary>Miejsce dla zmarłych poza bazą (środek rzędu) i kierunek rzędu. Liczone przy pierwszym ciele.</summary>
        private Vector3? morgueAnchor;
        private Vector3 morgueRow = Vector3.right;
        private const float MorgueSpacing = 1.3f;
        private readonly List<string> fallen = new List<string>();

        public MedicalSettings Medical => medical;
        /// <summary>Zginęli bez ciała do pochowania (katastrofa statku) – upamiętnieni na cmentarzu.</summary>
        public IReadOnlyList<string> Fallen => fallen;

        // ---------- Losowanie chorób i kontuzji ----------

        /// <summary>Choroby: co klatkę mała szansa dla każdej osoby (brud i braki ją zwiększają).</summary>
        private void UpdateHealth()
        {
            float sols = clock.DeltaSols;
            if (medical == null || sols <= 0f) return;

            bool shortage = false;
            foreach (CrewSettings.ShortageEffect s in settings.Shortages)
            {
                if (IsShortage(s.resource)) shortage = true;
            }

            foreach (Astronaut a in members)
            {
                if (a.IsDead || a.IsPatient) continue;
                float chance = medical.IllnessChancePerSol * sols;
                if (a.Hygiene < 30f) chance *= medical.DirtyIllnessMultiplier;
                if (shortage) chance *= medical.ShortageIllnessMultiplier;
                if (Random.value < chance) Afflict(a, medical.Pick(false));
            }
        }

        /// <summary>Wypadek przy pracy (woła astronauta w trakcie pracy). Zmęczony częściej się kaleczy.</summary>
        internal void RollInjury(Astronaut astronaut, float hours)
        {
            if (medical == null || hours <= 0f || astronaut.IsPatient || astronaut.IsChild) return;
            float chance = medical.InjuryChancePerWorkHour * hours
                           * Mathf.Lerp(1f, medical.ExhaustedInjuryMultiplier, astronaut.Fatigue / 100f);
            if (Random.value < chance) Afflict(astronaut, medical.Pick(true));
        }

        /// <summary>Choroba albo kontuzja (też do testów).</summary>
        public void Afflict(Astronaut astronaut, ConditionDefinition condition)
        {
            if (astronaut == null || condition == null || astronaut.IsDead || astronaut.IsPatient) return;
            astronaut.Afflict(condition);
            if (astronaut.IsDead) return; // ciężki wypadek – komunikat o śmierci już poszedł

            bool hasMedBay = FindMedBay() != null;
            string hint = hasMedBay
                ? "Idzie do ambulatorium."
                : condition.serious
                    ? "Bez ambulatorium nie wyzdrowieje – zbuduj je szybko!"
                    : "Bez ambulatorium zdrowieje bardzo powoli.";
            string text = condition.injury
                ? $"Wypadek przy pracy! {astronaut.DisplayName}: {condition.name}. {hint}"
                : $"{astronaut.DisplayName} choruje: {condition.name}. {hint}";
            GameSounds.Play(condition.serious || condition.injury ? GameSound.Warning : GameSound.Notify);
            MessageLog.Post(text, 9f, condition.serious);
        }

        internal void OnRecovered(Astronaut astronaut)
        {
            MessageLog.Post($"{astronaut.DisplayName} wraca do zdrowia i do pracy.", 5f);
        }

        // ---------- Leczenie ----------

        /// <summary>Ambulatorium (moduł z łóżkami dla pacjentów) – null, gdy go nie ma.</summary>
        private ModuleRuntime FindMedBay()
        {
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module != null && module.PatientBeds > 0) return module;
            }

            return null;
        }

        /// <summary>Kto leży (albo idzie się położyć) w tym ambulatorium.</summary>
        public List<Astronaut> PatientsIn(ModuleRuntime place)
        {
            var result = new List<Astronaut>();
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && a.CurrentTask is TreatmentTask t && t.Place == place) result.Add(a);
            }

            return result;
        }

        /// <summary>
        /// Łóżko dla pacjenta: wolne miejsce w ambulatorium. Ciężko chory może zająć łóżko lżej chorego
        /// (ten wraca zdrowieć do bazy). Null = nie ma miejsca (pacjent odpoczywa w bazie).
        /// </summary>
        private CrewTask GetTreatmentTask(Astronaut patient)
        {
            if (patient.CurrentTask is TreatmentTask current) return current;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || module.PatientBeds <= 0) continue;
                List<Astronaut> inBeds = PatientsIn(module);
                if (inBeds.Count < module.PatientBeds) return new TreatmentTask(module, patient, grid, this);

                if (!patient.Condition.serious) continue;
                foreach (Astronaut other in inBeds)
                {
                    if (other.Condition != null && other.Condition.serious) continue;
                    other.LeaveTreatment();
                    MessageLog.Post($"{other.DisplayName} ustępuje łóżka w ambulatorium – {patient.DisplayName} jest w gorszym stanie.", 5f);
                    return new TreatmentTask(module, patient, grid, this);
                }
            }

            return null;
        }

        /// <summary>
        /// Szybkość leczenia w łóżku: bez obsługi wolno, z obsługą szybciej (lekarz +40%), wyższy poziom – jeszcze szybciej.
        /// Bez prądu albo przy awarii ambulatorium – połowa szybkości bez obsługi.
        /// </summary>
        public float TreatmentSpeed(ModuleRuntime place)
        {
            if (medical == null || place == null) return 0f;
            if (!place.IsOperational) return medical.BedSpeedUnstaffed * 0.5f;
            float speed = place.IsStaffed
                ? medical.BedSpeedUnstaffed + medical.StaffSpeedBonus * place.StaffEfficiency * 2f
                : medical.BedSpeedUnstaffed;
            return speed * place.LevelData.Effect;
        }

        // ---------- Śmierć i pochówek ----------

        /// <summary>Ile ciał czeka na pochówek.</summary>
        public int UnburiedCount
        {
            get
            {
                int count = 0;
                foreach (Astronaut a in members) if (a.IsDead && !a.IsBuried) count++;
                return count;
            }
        }

        /// <summary>Spadek morale na sol przez niepochowane ciała (0, gdy wszyscy pochowani).</summary>
        private float UnburiedMoralePenalty =>
            medical != null ? Mathf.Min(UnburiedCount, medical.MaxUnburiedCounted) * medical.UnburiedMoralePerSol : 0f;

        /// <summary>Zadania pochówku na tablicy: ciało leży, a jest cmentarz z wolnym miejscem.</summary>
        private void RefreshBurials()
        {
            foreach (Astronaut a in members)
            {
                if (!a.IsDead || a.IsBuried || burialTasks.ContainsKey(a)) continue;
                // Ciało właśnie wynoszone poza bazę – najpierw je odłożą, potem pochowają.
                if (carryOutTasks.TryGetValue(a, out CarryOutBodyTask carrying) && carrying.IsCarried) continue;
                if (Cemetery.FindFree(a.transform.position) == null) continue;
                burialTasks[a] = new BurialTask(a, grid, this);
            }

            RefreshCarryOuts();

            foreach (BurialTask task in burialTasks.Values)
            {
                bool onBoard = board.Contains(task);
                // Niesione ciało – zadanie zostaje u niosącego (nikt inny go nie weźmie).
                bool wanted = task.IsValid && !task.IsComplete && !task.IsCarried;
                if (wanted && !onBoard) board.Add(task);
                else if (!wanted && onBoard) board.Remove(task);
            }

            var done = new List<Astronaut>();
            foreach (KeyValuePair<Astronaut, BurialTask> pair in burialTasks)
            {
                if (pair.Key == null || pair.Value.IsComplete) done.Add(pair.Key);
            }

            foreach (Astronaut body in done) burialTasks.Remove(body);
        }

        /// <summary>
        /// Bez cmentarza: ciało w budynku (zmarł w środku) albo tuż przy bazie trzeba wynieść poza bazę.
        /// Ciała daleko w terenie zostają, gdzie są (i tak są „na zewnątrz”).
        /// </summary>
        private void RefreshCarryOuts()
        {
            foreach (Astronaut a in members)
            {
                if (!a.IsDead || a.IsBuried || a.BodyLaidOut || carryOutTasks.ContainsKey(a)) continue;
                if (burialTasks.TryGetValue(a, out BurialTask burial) && burial.IsCarried) continue;
                if (Cemetery.FindFree(a.transform.position) != null) continue;
                if (!a.BodyInside && !IsNearBase(a.transform.position)) continue;
                carryOutTasks[a] = new CarryOutBodyTask(a, this);
            }

            var done = new List<Astronaut>();
            foreach (KeyValuePair<Astronaut, CarryOutBodyTask> pair in carryOutTasks)
            {
                CarryOutBodyTask task = pair.Value;
                bool finished = pair.Key == null || task.IsComplete || (!task.IsValid && !task.IsCarried);
                bool wanted = !finished && task.IsValid && !task.IsCarried;
                bool onBoard = board.Contains(task);
                if (wanted && !onBoard) board.Add(task);
                else if (!wanted && onBoard) board.Remove(task);
                if (finished) done.Add(pair.Key);
            }

            foreach (Astronaut body in done) carryOutTasks.Remove(body);
        }

        /// <summary>Czy punkt jest przy samej bazie (kilka metrów od wejścia) – ciało trzeba odsunąć.</summary>
        private bool IsNearBase(Vector3 position)
        {
            var rocketModule = rocket != null ? rocket.GetComponent<ModuleRuntime>() : null;
            if (rocketModule == null) return false;
            return Vector3.Distance(position, GetBaseEntrance(position, rocketModule)) < 4f;
        }

        /// <summary>
        /// Kolejne wolne miejsce w rzędzie dla zmarłych poza bazą (pomija miejsca zajęte przez leżące ciała
        /// i zarezerwowane przez innych niosących).
        /// </summary>
        internal Vector3 NextMorgueSpot(CarryOutBodyTask asking)
        {
            if (morgueAnchor == null || !IsMorgueCellFree(morgueAnchor.Value)) ComputeMorgue();
            Vector3 anchor = morgueAnchor.Value;
            for (int k = 0; k < 40; k++)
            {
                // Od środka na zmianę w prawo i w lewo: 0, +1, -1, +2, -2...
                int step = (k + 1) / 2 * (k % 2 == 1 ? 1 : -1);
                Vector3 spot = anchor + morgueRow * (MorgueSpacing * step);
                spot.y = grid.SurfaceHeight(spot.x, spot.z);
                if (!IsSpotTaken(spot, asking)) return OnNavMesh(spot);
            }

            return OnNavMesh(anchor);
        }

        private bool IsSpotTaken(Vector3 spot, CarryOutBodyTask asking)
        {
            foreach (Astronaut a in members)
            {
                if (!a.IsDead || a.IsBuried || !a.BodyLaidOut) continue;
                if (Flat(a.transform.position - spot) < MorgueSpacing * 0.6f) return true;
            }

            foreach (CarryOutBodyTask task in carryOutTasks.Values)
            {
                if (task == asking || task.ReservedSpot == null) continue;
                if (Flat(task.ReservedSpot.Value - spot) < MorgueSpacing * 0.6f) return true;
            }

            return false;
        }

        private static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;

        private static Vector3 OnNavMesh(Vector3 point) =>
            UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, 3f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : point;

        private bool IsMorgueCellFree(Vector3 point)
        {
            Vector2Int cell = grid.WorldToCell(point);
            return grid.IsFree(cell) && grid.IsBuildable(cell);
        }

        /// <summary>
        /// Miejsce dla zmarłych: po przeciwnej stronie rakiety niż segmenty bazy, kilka metrów za ostatnim
        /// budynkiem bazy, na wolnym i płaskim polu (razem z sąsiednimi polami na rząd ciał).
        /// </summary>
        private void ComputeMorgue()
        {
            Vector3 center = rocket.transform.position;
            Vector3 mean = Vector3.zero;
            int count = 0;
            float radius = 0f;
            foreach (ModuleRuntime module in modules.Modules)
            {
                if (module == null || !module.IsBaseSegment) continue;
                RectInt area = module.Area;
                foreach (Vector3 corner in new[] { grid.CornerWorld(area.xMin, area.yMin), grid.CornerWorld(area.xMax, area.yMin),
                                                   grid.CornerWorld(area.xMin, area.yMax), grid.CornerWorld(area.xMax, area.yMax) })
                    radius = Mathf.Max(radius, Flat(corner - center));
                if (module.IsRocket) continue;
                mean += grid.AreaCenter(area);
                count++;
            }

            Vector3 direction = new Vector3(-1f, 0f, -1f);
            if (count > 0)
            {
                Vector3 toSegments = mean / count - center;
                toSegments.y = 0f;
                if (toSegments.sqrMagnitude > 1f) direction = -toSegments;
            }

            direction.y = 0f;
            direction.Normalize();
            morgueRow = Vector3.Cross(Vector3.up, direction).normalized;

            // Szukamy od kilku metrów za bazą coraz dalej, a potem pod kątem – pole i sąsiedzi w rzędzie muszą być wolni.
            float cell = grid.CellSize;
            foreach (float angle in new[] { 0f, 30f, -30f, 60f, -60f, 90f, -90f, 135f, -135f, 180f })
            {
                Vector3 dir = Quaternion.Euler(0f, angle, 0f) * direction;
                Vector3 row = Vector3.Cross(Vector3.up, dir).normalized;
                for (float distance = radius + 6f; distance < radius + 40f; distance += cell)
                {
                    Vector3 point = center + dir * distance;
                    bool free = true;
                    for (int i = -2; i <= 2 && free; i++) free = IsMorgueCellFree(point + row * (MorgueSpacing * i));
                    if (!free) continue;
                    morgueAnchor = point;
                    morgueRow = row;
                    return;
                }
            }

            morgueAnchor = center + direction * (radius + 6f);
        }

        /// <summary>Ciało wyniesione poza bazę.</summary>
        internal void OnBodyLaidOut(Astronaut body)
        {
            MessageLog.Post($"Ciało: {body.DisplayName} wyniesione poza bazę. Zbuduj cmentarz, żeby je pochować – " +
                            "niepochowane ciała obniżają morale całej załogi.", 8f);
        }

        /// <summary>Niosący ciało zginął – ciało zostaje na ziemi.</summary>
        internal void DropBody(Astronaut body, Vector3 position)
        {
            if (body == null) return;
            if (burialTasks.TryGetValue(body, out BurialTask task) && task.IsCarried) task.DropAt(position);
            else if (carryOutTasks.TryGetValue(body, out CarryOutBodyTask carry) && carry.IsCarried) carry.DropAt(position);
            else body.PlaceBody(position);
        }

        /// <summary>Ciało w drodze (na cmentarz albo poza bazę): zadanie wraca do niosącego (np. po śnie albo burzy).</summary>
        private CrewTask GetCarriedBurial(BodyPackage package)
        {
            if (burialTasks.TryGetValue(package.Body, out BurialTask task) && task.IsCarried) return task;
            if (carryOutTasks.TryGetValue(package.Body, out CarryOutBodyTask carry) && carry.IsCarried) return carry;
            return null;
        }

        internal void OnBuried(Astronaut body, Cemetery cemetery)
        {
            foreach (Astronaut a in members)
            {
                if (!a.IsDead && medical != null) a.ChangeMorale(medical.BurialMoraleBoost);
            }

            GameSounds.Play(GameSound.Notify);
            MessageLog.Post($"Pogrzeb: {body.DisplayName} spoczywa na cmentarzu. Załoga żegna przyjaciela.", 8f);
        }

        /// <summary>Zginął bez ciała (katastrofa statku) – upamiętniony na cmentarzu.</summary>
        public void RecordFallen(string name)
        {
            if (!string.IsNullOrEmpty(name)) fallen.Add(name);
        }

        /// <summary>Dopisek o śmierci: co dalej z ciałem.</summary>
        private string BurialHint(Astronaut body) => Cemetery.FindFree(body.transform.position) != null
            ? "Załoga pochowa ciało na cmentarzu."
            : body.BodyInside || IsNearBase(body.transform.position)
                ? "Załoga wyniesie ciało poza bazę. Zbuduj cmentarz, żeby go pochować – niepochowane ciało obniża morale załogi."
                : "Zbuduj cmentarz, żeby go pochować – niepochowane ciało obniża morale załogi.";

        // ---------- Zapis gry ----------

        /// <summary>Wczytanie zapisu: niepochowane ciało w zapisanym miejscu.</summary>
        public Astronaut RestoreBody(CrewSettings.CrewMember member, Vector3 position, float yaw, bool inside = false, bool laidOut = false)
        {
            Astronaut body = AddMember(member, position);
            if (consumptionFlows.TryGetValue(body, out int flow))
            {
                resources.RemoveFlow(flow);
                consumptionFlows.Remove(body);
            }

            body.RestoreAsBody(yaw, inside, laidOut);
            return body;
        }

        public void RestoreFallen(IEnumerable<string> names)
        {
            fallen.Clear();
            fallen.AddRange(names);
        }

        // ---------- Opis w panelu budynku ----------

        /// <summary>Dodatkowe linie do panelu budynku: pacjenci w ambulatorium, groby na cmentarzu.</summary>
        public string DescribeBuilding(ModuleRuntime module)
        {
            if (module == null) return "";
            var text = new StringBuilder();
            if (module.PatientBeds > 0)
            {
                List<Astronaut> patients = PatientsIn(module);
                text.Append($"\nŁóżka dla chorych: {patients.Count}/{module.PatientBeds} (więcej z poziomem ambulatorium)");
                text.Append($" · leczenie ×{TreatmentSpeed(module):0.0}");
                foreach (Astronaut p in patients)
                {
                    if (p.Condition == null) continue;
                    text.Append($"\n• {p.DisplayName}: {p.Condition.name} – {Mathf.FloorToInt(p.Recovery01 * 100f)}%");
                }

                int waiting = 0;
                foreach (Astronaut a in members) if (a.IsPatient && !a.InTreatment) waiting++;
                if (waiting > 0) text.Append($"\nCzeka na łóżko: {waiting}");
            }

            var cemetery = module.GetComponent<Cemetery>();
            if (cemetery != null)
            {
                text.Append($"\nGroby: {cemetery.Buried.Count}/{cemetery.Capacity}");
                if (cemetery.Buried.Count > 0) text.Append($"\nSpoczywają: {string.Join(", ", cemetery.Buried)}");
                if (fallen.Count > 0) text.Append($"\nPamięci ofiar katastrof: {string.Join(", ", fallen)}");
            }

            return text.ToString();
        }
    }
}
