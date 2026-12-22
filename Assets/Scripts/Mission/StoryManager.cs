using System;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.Crew;
using MarsColony.Landing;
using MarsColony.ResourceSystem;
using MarsColony.Simulation;
using MarsColony.UI;
using UnityEngine;

namespace MarsColony.Mission
{
    /// <summary>
    /// Fabuła: transmisje z Ziemi i od załogi drugiej misji. Pilnuje warunków z listy transmisji (StoryBeat),
    /// ustawia je w kolejce i pokazuje po jednej – gra stoi, dopóki gracz nie przeczyta (przycisk „Dalej”).
    /// Każda transmisja pojawia się raz na grę; zapis gry pamięta, które już były.
    /// Wygląd okna: HudTransmission (UI).
    /// </summary>
    public class StoryManager : MonoBehaviour
    {
        [SerializeField] private SolClock clock;
        [Tooltip("Nazwa naszej misji (np. ARES-1) – do wstawek {us} i {them}")]
        [SerializeField] private ColonySettings colony;
        [SerializeField] private MissionController mission;
        [SerializeField] private DeliveryManager deliveries;
        [SerializeField] private CrewManager crew;
        [SerializeField] private ResourceManager resources;
        [SerializeField] private LandingSequence landing;
        [Tooltip("Menu gry – gdy jest otwarte, transmisja czeka")]
        [SerializeField] private GameMenus menus;
        [Tooltip("Jedzenie – do wstawki {food} (na ile soli starczy)")]
        [SerializeField] private ResourceDefinition food;
        [Tooltip("Wszystkie transmisje w grze")]
        [SerializeField] private List<StoryBeat> beats = new List<StoryBeat>();

        /// <summary>Transmisja na ekranie (null = żadnej).</summary>
        public StoryBeat Current { get; private set; }
        /// <summary>Która wypowiedź bieżącej transmisji jest na ekranie (od 0).</summary>
        public int LineIndex { get; private set; }
        /// <summary>Zmieniła się transmisja albo wypowiedź – okno się odświeża.</summary>
        public event Action Changed;

        /// <summary>Plansza aktu na ekranie (null = żadnej). Pokazuje się przed transmisjami pierwszej misji aktu.</summary>
        public ActDefinition CurrentAct { get; private set; }
        /// <summary>Akty, których plansza już była (zapis gry).</summary>
        private readonly HashSet<string> shownActs = new HashSet<string>();
        /// <summary>Przedrostek nazw aktów w liście zapisu (wspólnej z transmisjami).</summary>
        private const string ActSavePrefix = "act:";

        /// <summary>Sygnały fabularne, które już padły (np. „fire_started”) – zapis gry z przedrostkiem „sig:”.</summary>
        private readonly HashSet<string> signals = new HashSet<string>();
        private const string SignalSavePrefix = "sig:";
        /// <summary>Podjęte decyzje: id → wybór (0 = A, 1 = B) – zapis gry „dec:D1=0”.</summary>
        private readonly Dictionary<string, int> decisions = new Dictionary<string, int>();
        private const string DecisionSavePrefix = "dec:";

        /// <summary>Gracz wybrał opcję decyzji (decyzja, numer wyboru). Skutki stosuje ColonyProgram.</summary>
        public event Action<DecisionDefinition, int> DecisionMade;
        /// <summary>Padł nowy sygnał fabularny.</summary>
        public event Action<string> SignalRaised;

        /// <summary>Jedyny StoryManager na scenie (dla systemów, które zgłaszają sygnały).</summary>
        public static StoryManager Instance { get; private set; }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Zgłasza sygnał fabularny (raz na grę) – transmisje z warunkiem Signal mogą się pojawić.</summary>
        public void RaiseSignal(string signal)
        {
            if (string.IsNullOrEmpty(signal) || !signals.Add(signal)) return;
            SignalRaised?.Invoke(signal);
        }

        public bool HasSignal(string signal) => !string.IsNullOrEmpty(signal) && signals.Contains(signal);

        /// <summary>Wybór w decyzji (−1 = jeszcze nie podjęta).</summary>
        public int GetDecision(string id) => id != null && decisions.TryGetValue(id, out int choice) ? choice : -1;

        /// <summary>Transmisja na ekranie czeka na wybór (ostatnia wypowiedź transmisji z decyzją).</summary>
        public bool AwaitingDecision => Current != null && Current.Decision != null && LineIndex + 1 >= Current.Lines.Count
                                        && GetDecision(Current.Decision.Id) < 0;

        /// <summary>Przycisk wyboru w oknie transmisji (0 = A, 1 = B): zapisuje decyzję i zamyka transmisję.</summary>
        public void Choose(int option)
        {
            if (!AwaitingDecision) return;
            DecisionDefinition decision = Current.Decision;
            decisions[decision.Id] = Mathf.Clamp(option, 0, 1);
            DecisionMade?.Invoke(decision, decisions[decision.Id]);
            string signal = decision.Option(option).signal;
            if (!string.IsNullOrEmpty(signal)) RaiseSignal(signal);
            Advance();
        }

        private readonly HashSet<StoryBeat> played = new HashSet<StoryBeat>();
        private readonly List<StoryBeat> queue = new List<StoryBeat>();
        /// <summary>Kiedy (czas rzeczywisty) warunek transmisji spełnił się po raz pierwszy – do opóźnienia.</summary>
        private readonly Dictionary<StoryBeat, float> readySince = new Dictionary<StoryBeat, float>();
        private GameSpeed speedBeforeTransmission = GameSpeed.Normal;

        /// <summary>Na ekranie jest transmisja albo plansza aktu – gra stoi.</summary>
        public bool IsShowing => Current != null || CurrentAct != null || PlayingCutscene;

        /// <summary>Leci komiks (wstawka) przed transmisją – gra stoi, okno transmisji jeszcze zamknięte.</summary>
        public bool PlayingCutscene { get; private set; }
        public StoryLine CurrentLine => Current != null && LineIndex < Current.Lines.Count ? Current.Lines[LineIndex] : default;
        public int LineCount => Current != null ? Current.Lines.Count : 0;

        private void Update()
        {
            if (IsShowing)
            {
                // Gra stoi, dopóki transmisja jest na ekranie (spacja też jej nie wznowi).
                clock.InputLocked = true;
                if (clock.Speed != GameSpeed.Paused && !IsMenuOpen) clock.Pause();
                return;
            }

            if (!CanShow()) return;

            // Nowy akt: najpierw plansza aktu, potem transmisje jego misji.
            ActDefinition act = mission.Current != null ? mission.Current.Act : null;
            if (act != null && !shownActs.Contains(act.name))
            {
                ShowAct(act);
                return;
            }

            CheckTriggers();
            if (queue.Count > 0) Show(queue[0]);
        }

        private bool IsMenuOpen => menus != null && menus.IsOpen;

        /// <summary>Nie w trakcie lądowania, scenek z przylotem statku, menu ani po końcu gry.</summary>
        /// <summary>Koniunkcja słoneczna: Słońce między Marsem a Ziemią – brak łączności, transmisje czekają.</summary>
        public bool CommsBlackout { get; set; }

        private bool CanShow()
        {
            if (CommsBlackout) return false;
            if (mission.IsOver || IsMenuOpen || clock.IsFrozen) return false;
            if (crew.Members.Count == 0 || (landing != null && !landing.IsFinished)) return false;
            return !deliveries.ShipInProgress;
        }

        private void CheckTriggers()
        {
            foreach (StoryBeat beat in beats)
            {
                if (beat == null || played.Contains(beat) || queue.Contains(beat)) continue;
                if (!IsTriggered(beat))
                {
                    readySince.Remove(beat);
                    continue;
                }

                if (!readySince.TryGetValue(beat, out float since))
                {
                    since = Time.unscaledTime;
                    readySince[beat] = since;
                }

                if (Time.unscaledTime - since >= beat.DelaySeconds) queue.Add(beat);
            }
        }

        private bool IsTriggered(StoryBeat beat)
        {
            switch (beat.Trigger)
            {
                case StoryTrigger.MissionActive:
                    return mission.IsActive(beat.Mission); // bieżąca albo czekająca w tle na statek
                case StoryTrigger.DeliveryApproaching:
                    return deliveries.NextDeliveryNumber == beat.DeliveryNumber &&
                           deliveries.NextDeliverySol - clock.TotalSols <= beat.SolsBefore;
                case StoryTrigger.SolReached:
                    return clock.CurrentSol >= beat.Sol;
                case StoryTrigger.AllMissionsDone:
                    return mission.Current == null;
                case StoryTrigger.Signal:
                    return HasSignal(beat.SignalName);
                default:
                    return false;
            }
        }

        private void Show(StoryBeat beat)
        {
            queue.Remove(beat);
            readySince.Remove(beat);
            if (beat.Lines.Count == 0 && beat.Cutscene == null)
            {
                played.Add(beat);
                return;
            }

            PauseForStory();
            if (beat.Cutscene != null && menus != null)
            {
                // Najpierw komiks, potem okno transmisji. Zapis w trakcie wstawki nie zna tej transmisji –
                // po wczytaniu wstawka poleci jeszcze raz.
                PlayingCutscene = true;
                menus.PlayCutscene(beat.Cutscene, () =>
                {
                    PlayingCutscene = false;
                    ShowLines(beat);
                });
                return;
            }

            ShowLines(beat);
        }

        /// <summary>Okno transmisji z pierwszą wypowiedzią (gra już stoi).</summary>
        private void ShowLines(StoryBeat beat)
        {
            if (beat.Lines.Count == 0)
            {
                played.Add(beat);
                if (queue.Count == 0) ResumeAfterStory();
                return;
            }

            Current = beat;
            LineIndex = 0;
            GameSounds.Play(GameSound.Warning);
            Changed?.Invoke();
        }

        private void ShowAct(ActDefinition act)
        {
            CurrentAct = act;
            PauseForStory();
            Changed?.Invoke();
        }

        private void PauseForStory()
        {
            speedBeforeTransmission = clock.Speed;
            clock.Pause();
            clock.InputLocked = true;
        }

        /// <summary>Przycisk „Dalej”: następna wypowiedź albo koniec transmisji.</summary>
        public void Advance()
        {
            if (!IsShowing) return;
            if (CurrentAct != null)
            {
                shownActs.Add(CurrentAct.name);
                CurrentAct = null;
                if (queue.Count == 0) ResumeAfterStory();
                Changed?.Invoke();
                return;
            }

            if (LineIndex + 1 < Current.Lines.Count)
            {
                LineIndex++;
                Changed?.Invoke();
                return;
            }

            // Decyzja: „Dalej” nie zamyka – trzeba wybrać jeden z przycisków.
            if (AwaitingDecision) return;

            played.Add(Current);
            Current = null;
            LineIndex = 0;
            if (queue.Count == 0) ResumeAfterStory();

            Changed?.Invoke();
        }

        /// <summary>Wznowienie gry z prędkością sprzed transmisji (chyba że gracz miał pauzę albo otworzył menu).</summary>
        private void ResumeAfterStory()
        {
            if (!IsMenuOpen) clock.InputLocked = false;
            if (!IsMenuOpen && speedBeforeTransmission != GameSpeed.Paused) clock.SetSpeed(speedBeforeTransmission);
        }

        // ---------- Tekst ----------

        /// <summary>Tekst wypowiedzi z podstawionymi wstawkami ({food}, {delivery}, {lost}…).</summary>
        public string FormatText(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            if (text.Contains("{us}")) text = text.Replace("{us}", OurMission);
            if (text.Contains("{them}")) text = text.Replace("{them}", SecondMission);
            if (text.Contains("{food}")) text = text.Replace("{food}", FoodSolsText());
            if (text.Contains("{delivery}"))
                text = text.Replace("{delivery}", TextFormat.Sols(Mathf.Max(0, Mathf.CeilToInt((float)(deliveries.NextDeliverySol - clock.TotalSols)))));
            if (text.Contains("{sol}")) text = text.Replace("{sol}", clock.CurrentSol.ToString());
            if (text.Contains("{crew}")) text = text.Replace("{crew}", crew.AliveCount.ToString());
            if (text.Contains("{lost}")) text = text.Replace("{lost}", JoinNames(crew.Fallen, "nikt"));
            if (text.Contains("{saved}")) text = text.Replace("{saved}", JoinNames(deliveries.LastArrivedNames, "nikt"));
            return text;
        }

        /// <summary>Nasza misja, np. „ARES-1”.</summary>
        private string OurMission => colony != null && !string.IsNullOrEmpty(colony.MissionName) ? colony.MissionName : "Baza";

        /// <summary>Druga misja: „ARES-1” → „ARES-2” (inna nazwa → „… II”).</summary>
        private string SecondMission
        {
            get
            {
                string us = OurMission;
                if (us.EndsWith("1")) return us.Substring(0, us.Length - 1) + "2";
                return us + " II";
            }
        }

        /// <summary>„na ok. 40 soli” albo „na długo” (gdy jedzenia przybywa).</summary>
        private string FoodSolsText()
        {
            if (food == null) return "na kilkadziesiąt soli";
            float sols = resources.SolsUntilEmpty(food);
            if (float.IsInfinity(sols) || sols > 999f) return "na długo";
            return "na ok. " + TextFormat.Sols(Mathf.Max(0, Mathf.FloorToInt(sols)));
        }

        private static string JoinNames(IReadOnlyList<string> names, string none)
        {
            if (names == null || names.Count == 0) return none;
            if (names.Count == 1) return names[0];
            var list = new List<string>(names);
            string last = list[list.Count - 1];
            list.RemoveAt(list.Count - 1);
            return string.Join(", ", list) + " i " + last;
        }

        /// <summary>
        /// Opóźnienie sygnału Mars–Ziemia w minutach: od ok. 4 (planety najbliżej) do ok. 24 (najdalej),
        /// zmienia się z okresem ok. 780 dni (dla klimatu – nie wpływa na rozgrywkę).
        /// </summary>
        public int SignalDelayMinutes
        {
            get
            {
                double phase = (clock.TotalSols + 200.0) / 760.0 * 2.0 * Math.PI;
                return Mathf.RoundToInt(4f + 20f * (float)(0.5 - 0.5 * Math.Cos(phase)));
            }
        }

        // ---------- Zapis gry ----------

        public List<string> CaptureState()
        {
            var names = new List<string>();
            foreach (StoryBeat beat in played) names.Add(beat.name);
            foreach (string act in shownActs) names.Add(ActSavePrefix + act);
            foreach (string signal in signals) names.Add(SignalSavePrefix + signal);
            foreach (KeyValuePair<string, int> pair in decisions) names.Add($"{DecisionSavePrefix}{pair.Key}={pair.Value}");
            return names;
        }

        /// <summary>
        /// Wczytanie zapisu: które transmisje i plansze aktów już były (reszta pojawi się, gdy spełni się ich warunek).
        /// Starszy zapis nie zna aktów – plansza bieżącego aktu pokaże się wtedy raz po wczytaniu.
        /// </summary>
        public void RestoreState(List<string> playedNames)
        {
            played.Clear();
            shownActs.Clear();
            signals.Clear();
            decisions.Clear();
            queue.Clear();
            readySince.Clear();
            if (Current != null || CurrentAct != null)
            {
                Current = null;
                CurrentAct = null;
                clock.InputLocked = false;
                Changed?.Invoke();
            }

            if (playedNames == null) return;
            foreach (string name in playedNames)
            {
                if (name == null) continue;
                if (name.StartsWith(ActSavePrefix)) shownActs.Add(name.Substring(ActSavePrefix.Length));
                else if (name.StartsWith(SignalSavePrefix)) signals.Add(name.Substring(SignalSavePrefix.Length));
                else if (name.StartsWith(DecisionSavePrefix))
                {
                    string[] parts = name.Substring(DecisionSavePrefix.Length).Split('=');
                    if (parts.Length == 2 && int.TryParse(parts[1], out int choice)) decisions[parts[0]] = choice;
                }
            }

            foreach (StoryBeat beat in beats)
            {
                if (beat != null && playedNames.Contains(beat.name)) played.Add(beat);
            }
        }
    }
}
