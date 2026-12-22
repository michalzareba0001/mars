using System;
using MarsColony.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Odtwarza intro albo wstawkę (IntroSequence) na całym ekranie, nad menu: kadry przenikają się i powoli
    /// przybliżają, na dole napis, lektor przez AudioManager (muzyka cichnie, suwak „Głos” działa).
    /// Stuknięcie / klik / spacja / Enter – następny kadr; „Pomiń” albo Esc (przez GameMenus.Back) – koniec.
    /// Czas liczony bez skali czasu gry, więc intro działa też, gdy gra stoi.
    /// Elementy powstają z kodu w UIDocument menu, wygląd – klasy intro* w Assets/UI/GameMenus.uss.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class IntroPlayer : MonoBehaviour
    {
        [Tooltip("Intro gry (wstawki fabularne przychodzą z transmisji – Play(sekwencja, …))")]
        [SerializeField] private IntroSequence sequence;

        /// <summary>Stan ruchu jednego z dwóch obrazów (dwa – żeby kadry mogły się przenikać).</summary>
        private class Slide
        {
            public VisualElement element;
            public float age;
            public float duration;
            public bool zoomIn;
            public float panDirection;
        }

        private VisualElement overlay;
        private Slide front;
        private Slide back;
        private Label caption;
        private VisualElement fade;
        private Action onFinished;
        /// <summary>Co teraz leci: intro albo wstawka.</summary>
        private IntroSequence current;
        private int index = -1;
        private float panelTime;
        private float panelDuration;
        private bool finishing;
        private float finishTime;
        private float finishDuration;

        /// <summary>Czy intro jest teraz na ekranie.</summary>
        public bool IsPlaying => overlay != null && !overlay.ClassListContains("hidden");

        /// <summary>Czy jest co pokazać (dane z co najmniej jednym kadrem).</summary>
        public bool HasIntro => sequence != null && sequence.panels.Count > 0;

        private void OnEnable()
        {
            VisualElement root = GetComponent<UIDocument>().rootVisualElement;
            overlay = new VisualElement { name = "intro" };
            overlay.AddToClassList("intro");
            overlay.AddToClassList("hidden");
            overlay.RegisterCallback<ClickEvent>(_ => Next());

            back = CreateSlide(overlay);
            front = CreateSlide(overlay);

            caption = new Label { pickingMode = PickingMode.Ignore };
            caption.AddToClassList("intro__caption");
            overlay.Add(caption);

            var skip = new Button(Skip) { text = "Pomiń  ›" };
            skip.AddToClassList("intro__skip");
            // Klik w „Pomiń” nie może jednocześnie przewinąć kadru (ClickEvent tła).
            skip.RegisterCallback<ClickEvent>(evt => evt.StopPropagation());
            overlay.Add(skip);

            fade = new VisualElement { pickingMode = PickingMode.Ignore };
            fade.AddToClassList("intro__fade");
            overlay.Add(fade);

            root.Add(overlay);
        }

        private void OnDisable()
        {
            overlay?.RemoveFromHierarchy();
            overlay = null;
        }

        private static Slide CreateSlide(VisualElement parent)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            element.AddToClassList("intro__image");
            parent.Add(element);
            return new Slide { element = element };
        }

        /// <summary>Pokazuje intro od początku; po końcu albo pominięciu woła onFinished.</summary>
        public void Play(Action finished) => Play(sequence, finished);

        /// <summary>Pokazuje dany komiks (intro albo wstawkę); po końcu albo pominięciu woła onFinished.</summary>
        public void Play(IntroSequence comic, Action finished)
        {
            if (comic == null || comic.panels.Count == 0 || overlay == null)
            {
                finished?.Invoke();
                return;
            }

            current = comic;
            onFinished = finished;
            finishing = false;
            index = -1;
            front.element.style.opacity = 0f;
            back.element.style.opacity = 0f;
            fade.style.opacity = 0f;
            overlay.RemoveFromClassList("hidden");
            ShowPanel(0);
        }

        /// <summary>Następny kadr (po ostatnim – koniec intro).</summary>
        public void Next()
        {
            if (!IsPlaying || finishing) return;
            if (index + 1 < current.panels.Count) ShowPanel(index + 1);
            else Finish(current.fadeSeconds);
        }

        /// <summary>Pomija resztę intro (krótkie wyciemnienie).</summary>
        public void Skip()
        {
            if (!IsPlaying || finishing) return;
            Finish(current.fadeSeconds * 0.5f);
        }

        private void ShowPanel(int newIndex)
        {
            index = newIndex;
            IntroSequence.Panel panel = current.panels[index];

            // Nowy kadr idzie na wierzch i wyłania się nad poprzednim.
            (front, back) = (back, front);
            front.element.PlaceInFront(back.element);
            front.element.style.backgroundImage = panel.image != null ? new StyleBackground(panel.image) : StyleKeyword.None;
            front.element.style.opacity = 0f;

            panelTime = 0f;
            panelDuration = current.DurationOf(panel);
            front.age = 0f;
            front.duration = panelDuration + current.fadeSeconds;
            front.zoomIn = index % 2 == 0;
            front.panDirection = index % 4 < 2 ? 1f : -1f;
            ApplyMotion(front);

            caption.text = panel.subtitle;
            caption.EnableInClassList("hidden", string.IsNullOrEmpty(panel.subtitle));
            caption.style.opacity = 0f;

            if (panel.voice != null) GameSounds.PlayVoice(panel.voice);
            else GameSounds.StopVoice();
            if (panel.playSound) GameSounds.Play(panel.sound);
        }

        private void Update()
        {
            if (!IsPlaying) return;
            // Bez skali czasu gry; skok klatki (np. wczytywanie tekstur) nie przeskakuje kadru.
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame
                                     || keyboard.numpadEnterKey.wasPressedThisFrame))
            {
                Next();
            }

            if (!IsPlaying) return;
            float fadeSeconds = Mathf.Max(0.01f, current.fadeSeconds);
            front.age += dt;
            back.age += dt;
            ApplyMotion(front);
            ApplyMotion(back);
            float fadeIn = Mathf.Clamp01(front.age / fadeSeconds);
            front.element.style.opacity = fadeIn;
            caption.style.opacity = Mathf.Clamp01((front.age - fadeSeconds * 0.5f) / fadeSeconds);

            if (finishing)
            {
                finishTime += dt;
                float t = Mathf.Clamp01(finishTime / Mathf.Max(0.01f, finishDuration));
                fade.style.opacity = t;
                if (t >= 1f) End();
                return;
            }

            panelTime += dt;
            if (panelTime >= panelDuration) Next();
        }

        /// <summary>Powolny najazd: przybliżenie albo oddalenie i lekki przesuw w bok (od 1,05, żeby nie było widać brzegów).</summary>
        private void ApplyMotion(Slide slide)
        {
            float t = slide.duration > 0f ? Mathf.Clamp01(slide.age / slide.duration) : 0f;
            t = Mathf.SmoothStep(0f, 1f, t);
            float near = Mathf.Max(1.05f, current.zoom);
            float scale = slide.zoomIn ? Mathf.Lerp(1.05f, near, t) : Mathf.Lerp(near, 1.05f, t);
            float shift = slide.panDirection * current.pan * (t - 0.5f) * 100f;
            slide.element.style.scale = new Scale(new Vector3(scale, scale, 1f));
            slide.element.style.translate = new Translate(Length.Percent(shift), 0f);
        }

        private void Finish(float duration)
        {
            finishing = true;
            finishTime = 0f;
            finishDuration = duration;
            GameSounds.StopVoice();
        }

        private void End()
        {
            overlay.AddToClassList("hidden");
            finishing = false;
            GameSounds.StopVoice();
            Action callback = onFinished;
            onFinished = null;
            callback?.Invoke();
        }
    }
}
