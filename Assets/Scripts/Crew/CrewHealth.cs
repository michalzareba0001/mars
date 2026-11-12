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
                if (Cemetery.FindFree(a.transform.position) == null) continue;
                burialTasks[a] = new BurialTask(a, grid, this);
            }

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

        /// <summary>Niosący ciało zginął – ciało zostaje na ziemi.</summary>
        internal void DropBody(Astronaut body, Vector3 position)
        {
            if (body == null) return;
            if (burialTasks.TryGetValue(body, out BurialTask task)) task.DropAt(position);
            else body.PlaceBody(position);
        }

        /// <summary>Ciało w drodze na cmentarz: zadanie wraca do niosącego (np. po śnie).</summary>
        private CrewTask GetCarriedBurial(BodyPackage package) =>
            burialTasks.TryGetValue(package.Body, out BurialTask task) ? task : null;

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
            : "Zbuduj cmentarz, żeby go pochować – niepochowane ciało obniża morale załogi.";

        // ---------- Zapis gry ----------

        /// <summary>Wczytanie zapisu: niepochowane ciało w zapisanym miejscu.</summary>
        public Astronaut RestoreBody(CrewSettings.CrewMember member, Vector3 position, float yaw)
        {
            Astronaut body = AddMember(member, position);
            if (consumptionFlows.TryGetValue(body, out int flow))
            {
                resources.RemoveFlow(flow);
                consumptionFlows.Remove(body);
            }

            body.RestoreAsBody(yaw);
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
