using MarsColony.Audio;
using MarsColony.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Okno transmisji (fabuła): nagłówek ze stacją i opóźnieniem sygnału, kółko z inicjałami, kto mówi
    /// i tekst wpisywany litera po literze. „Dalej” (albo stuknięcie w okno, Enter, spacja) najpierw
    /// pokazuje cały tekst, potem przechodzi do następnej wypowiedzi. Jeśli wypowiedź ma nagranie, lektor ją czyta
    /// (przejście dalej przerywa nagranie). Gra stoi, dopóki okno jest otwarte (StoryManager).
    /// </summary>
    public class HudTransmission
    {
        /// <summary>Tempo wpisywania tekstu (znaki na sekundę, czas rzeczywisty – gra jest wtedy na pauzie).</summary>
        private const float CharsPerSecond = 60f;

        private readonly StoryManager story;
        private readonly GameMenus menus;
        private readonly VisualElement overlay;
        private readonly Label station;
        private readonly Label delay;
        private readonly VisualElement avatar;
        private readonly Label initials;
        private readonly Label speaker;
        private readonly Label role;
        private readonly Label text;
        private readonly Label page;
        private readonly Button next;
        private readonly VisualElement actCard;
        private readonly Label actNumber;
        private readonly Label actTitle;
        private readonly Label actIntro;
        private readonly VisualElement decision;
        private readonly Label question;
        private readonly Button choiceA, choiceB;
        private readonly Label choiceADesc, choiceBDesc;

        private string fullText = "";
        private float shownChars;

        public HudTransmission(VisualElement root, StoryManager story, GameMenus menus)
        {
            this.story = story;
            this.menus = menus;
            overlay = root.Q("transmission");
            station = root.Q<Label>("transmission-station");
            delay = root.Q<Label>("transmission-delay");
            avatar = root.Q("transmission-avatar");
            initials = root.Q<Label>("transmission-initials");
            speaker = root.Q<Label>("transmission-speaker");
            role = root.Q<Label>("transmission-role");
            text = root.Q<Label>("transmission-text");
            page = root.Q<Label>("transmission-page");
            next = root.Q<Button>("transmission-next");
            actCard = root.Q("act-card");
            actNumber = root.Q<Label>("act-card-number");
            actTitle = root.Q<Label>("act-card-title");
            actIntro = root.Q<Label>("act-card-intro");
            decision = root.Q("transmission-decision");
            question = root.Q<Label>("transmission-question");
            choiceA = root.Q<Button>("transmission-choice-a");
            choiceB = root.Q<Button>("transmission-choice-b");
            choiceADesc = root.Q<Label>("transmission-choice-a-desc");
            choiceBDesc = root.Q<Label>("transmission-choice-b-desc");
            if (overlay == null) return;

            if (decision != null)
            {
                choiceA.focusable = false;
                choiceB.focusable = false;
                choiceA.clicked += () => Choose(0);
                choiceB.clicked += () => Choose(1);
            }

            if (actCard != null)
            {
                Button actNext = root.Q<Button>("act-card-next");
                actNext.focusable = false;
                // Przycisk sam zatrzymuje kliknięcie (nie dociera do planszy), więc potrzebuje własnej akcji.
                actNext.clicked += Continue;
                // Stuknięcie w dowolne inne miejsce planszy – też dalej.
                actCard.RegisterCallback<PointerDownEvent>(e =>
                {
                    if (!(e.target is VisualElement target) || !actNext.Contains(target)) Continue();
                });
            }

            // Bez fokusu: spacja/Enter obsługujemy sami (inaczej przycisk z fokusem dostałby je drugi raz).
            next.focusable = false;
            next.clicked += Continue;
            // Stuknięcie w dowolne miejsce okna działa jak „Dalej” (wygodne na dotyk).
            overlay.RegisterCallback<PointerDownEvent>(e =>
            {
                if (!(e.target is VisualElement target) || !next.Contains(target)) Continue();
            });

            if (story != null) story.Changed += Show;
            Show();
        }

        public void Unsubscribe()
        {
            if (story != null) story.Changed -= Show;
        }

        /// <summary>Co klatkę: wpisywanie tekstu i klawisze Enter / spacja.</summary>
        public void Update()
        {
            if (overlay == null || story == null || !story.IsShowing) return;
            if (menus != null && menus.IsOpen) return; // menu pauzy na wierzchu – klawisze należą do menu

            if (shownChars < fullText.Length)
            {
                shownChars = Mathf.Min(fullText.Length, shownChars + CharsPerSecond * Time.unscaledDeltaTime);
                text.text = fullText.Substring(0, Mathf.FloorToInt(shownChars));
                if (shownChars >= fullText.Length) UpdateButton();
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame ||
                                     keyboard.spaceKey.wasPressedThisFrame))
                Continue();
        }

        private bool IsTyping => shownChars < fullText.Length;

        private void Choose(int option)
        {
            if (story == null || !story.AwaitingDecision || IsTyping) return;
            GameSounds.Play(GameSound.Click);
            story.Choose(option);
        }

        private void Continue()
        {
            if (story == null || !story.IsShowing) return;
            if (IsTyping)
            {
                shownChars = fullText.Length;
                text.text = fullText;
                UpdateButton();
                return;
            }

            story.Advance();
        }

        private void Show()
        {
            if (overlay == null) return;
            if (decision != null) decision.EnableInClassList("hidden", true);
            next.EnableInClassList("hidden", false);
            ActDefinition act = story != null ? story.CurrentAct : null;
            if (actCard != null) actCard.EnableInClassList("hidden", act == null);
            if (act != null)
            {
                overlay.EnableInClassList("hidden", true);
                GameSounds.StopVoice();
                fullText = "";
                shownChars = 0f;
                actNumber.text = act.Label.ToUpperInvariant();
                actTitle.text = act.Title;
                actIntro.text = story.FormatText(act.Intro);
                return;
            }

            bool showing = story != null && story.IsShowing;
            overlay.EnableInClassList("hidden", !showing);
            if (!showing)
            {
                GameSounds.StopVoice();
                return;
            }

            StoryLine line = story.CurrentLine;
            GameSounds.PlayVoice(line.voice);
            StorySpeaker who = line.speaker;
            station.text = who != null ? $"TRANSMISJA · {story.FormatText(who.Station)}" : "TRANSMISJA";
            delay.text = who != null && who.FromEarth
                ? $"opóźnienie sygnału: {story.SignalDelayMinutes} min"
                : "łącze bezpośrednie";
            initials.text = who != null ? who.Initials : "?";
            avatar.style.backgroundColor = who != null ? who.Color : Color.gray;
            speaker.text = who != null ? who.DisplayName : "";
            role.text = who != null ? story.FormatText(who.Role) : "";
            role.EnableInClassList("hidden", string.IsNullOrEmpty(role.text));

            fullText = story.FormatText(line.text);
            shownChars = 0f;
            text.text = "";
            page.text = story.LineCount > 1 ? $"{story.LineIndex + 1}/{story.LineCount}" : "";
            UpdateButton();
        }

        private void UpdateButton()
        {
            bool last = story.LineIndex + 1 >= story.LineCount;
            next.text = IsTyping ? "Pokaż całość" : last ? "Odebrano" : "Dalej ▸";

            // Decyzja: po wpisaniu ostatniej wypowiedzi zamiast „Odebrano” – dwa wybory.
            bool choosing = story.AwaitingDecision && !IsTyping;
            next.EnableInClassList("hidden", choosing);
            if (decision == null) return;
            decision.EnableInClassList("hidden", !choosing);
            if (!choosing) return;
            DecisionDefinition d = story.Current.Decision;
            question.text = story.FormatText(d.Question);
            choiceA.text = d.OptionA.label;
            choiceB.text = d.OptionB.label;
            choiceADesc.text = story.FormatText(d.OptionA.description);
            choiceBDesc.text = story.FormatText(d.OptionB.description);
        }
    }
}
