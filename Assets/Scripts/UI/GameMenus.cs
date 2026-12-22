using System;
using System.Collections;
using System.Collections.Generic;
using MarsColony.Audio;
using MarsColony.CameraControl;
using MarsColony.Landing;
using MarsColony.SaveSystem;
using MarsColony.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace MarsColony.UI
{
    /// <summary>
    /// Menu gry (UI Toolkit, Assets/UI/GameMenus.uxml):
    ///  - ekran początkowy: Kontynuuj (najnowszy zapis) / Nowa gra / Wczytaj grę / Ustawienia / Wyjdź z gry,
    ///    w tle powoli obraca się mapa, a lądowanie czeka na „Nowa gra”;
    ///  - menu pauzy (Esc albo przycisk „Menu”): Wróć / Zapisz / Wczytaj / Ustawienia / Menu główne / Wyjdź;
    ///  - lista slotów (zapis i wczytanie), ustawienia, okno „Na pewno?” i ekran „Wczytywanie…”;
    ///  - intro (IntroPlayer na tym samym obiekcie): samo przed pierwszą „Nową grą”, potem przyciskiem „Intro”.
    /// Gdy menu jest otwarte, czas gry stoi, a kamera i klawisze gry nie reagują.
    /// </summary>
    [RequireComponent(typeof(UIDocument))]
    public class GameMenus : MonoBehaviour
    {
        [SerializeField] private SaveManager saves;
        [SerializeField] private SolClock clock;
        [SerializeField] private LandingSequence landing;
        [SerializeField] private IsometricCameraController cameraController;
        [Tooltip("Interfejs gry – chowany na ekranie początkowym")]
        [SerializeField] private UIDocument hud;
        [Tooltip("Obrót kamery w tle ekranu początkowego (stopnie na sekundę)")]
        [SerializeField] private float menuCameraSpin = 2.5f;
        [Tooltip("Przybliżenie kamery w tle ekranu początkowego (większe = szerszy widok)")]
        [SerializeField] private float menuCameraZoom = 24f;

        private enum SlotsMode
        {
            Save,
            Load
        }

        private VisualElement root;
        private VisualElement mainMenu;
        private VisualElement pauseMenu;
        private VisualElement slotsScreen;
        private VisualElement settingsScreen;
        private VisualElement confirmDialog;
        private VisualElement loadingScreen;
        private Label continueInfo;
        private Button continueButton;
        private Label menuError;
        private Label pauseInfo;
        private Label slotsTitle;
        private Label slotsHint;
        private ScrollView slotsList;
        private Label confirmText;
        private Action confirmAction;
        private SlotsMode slotsMode;
        private GameSpeed speedBeforePause = GameSpeed.Normal;
        private string pauseStatus = "";
        private IPanel panel;
        /// <summary>Lista zapisów / ustawienia otwarte z menu pauzy (po „Wróć” pauza wraca).</summary>
        private bool subScreenFromPause;
        /// <summary>Przybliżenie kamery sprzed ekranu początkowego (wraca po „Nowa gra”).</summary>
        private float gameZoom;

        private Slider musicSlider;
        private Slider effectsSlider;
        private Label musicValue;
        private Label effectsValue;
        private Slider voiceSlider;
        private Label voiceValue;
        private VisualElement qualityOptions;
        private VisualElement fullscreenOptions;
        private VisualElement autosaveOptions;
        private IntroPlayer intro;

        /// <summary>Czy jakiekolwiek menu jest na ekranie (gra wtedy nie przyjmuje kliknięć ani klawiszy).</summary>
        public bool IsOpen => IsVisible(mainMenu) || IsVisible(pauseMenu) || IsVisible(slotsScreen)
                              || IsVisible(settingsScreen) || IsVisible(confirmDialog) || IsVisible(loadingScreen)
                              || (intro != null && intro.IsPlaying);

        public bool IsMainMenuOpen => IsVisible(mainMenu);

        private void OnEnable()
        {
            root = GetComponent<UIDocument>().rootVisualElement;
            root.pickingMode = PickingMode.Ignore;
            mainMenu = root.Q("main-menu");
            pauseMenu = root.Q("pause-menu");
            slotsScreen = root.Q("slots-screen");
            settingsScreen = root.Q("settings-screen");
            confirmDialog = root.Q("confirm-dialog");
            loadingScreen = root.Q("loading-screen");
            continueButton = root.Q<Button>("menu-continue");
            continueInfo = root.Q<Label>("menu-continue-info");
            menuError = root.Q<Label>("menu-error");
            pauseInfo = root.Q<Label>("pause-info");
            slotsTitle = root.Q<Label>("slots-title");
            slotsHint = root.Q<Label>("slots-hint");
            slotsList = root.Q<ScrollView>("slots-list");
            confirmText = root.Q<Label>("confirm-text");

            // Napisy w przyciskach nie łapią kliknięć – klik trafia w sam przycisk.
            root.Query<Button>().ForEach(button => button.Query<Label>().ForEach(label => label.pickingMode = PickingMode.Ignore));
            root.RegisterCallback<ClickEvent>(_ => GameSounds.Play(GameSound.Click), TrickleDown.TrickleDown);

            // Ekran początkowy
            continueButton.clicked += Continue;
            root.Q<Button>("menu-new").clicked += StartNewGame;
            root.Q<Button>("menu-load").clicked += () => OpenSlots(SlotsMode.Load);
            root.Q<Button>("menu-settings").clicked += OpenSettings;
            intro = GetComponent<IntroPlayer>();
            Button introButton = root.Q<Button>("menu-intro");
            introButton.clicked += PlayIntroFromMenu;
            introButton.EnableInClassList("hidden", intro == null || !intro.HasIntro);
            Button quit = root.Q<Button>("menu-quit");
            quit.clicked += GameSession.Quit;
            quit.EnableInClassList("hidden", !GameSession.CanQuit);

            // Pauza
            root.Q<Button>("pause-resume").clicked += ClosePause;
            root.Q<Button>("pause-save").clicked += () => OpenSlots(SlotsMode.Save);
            root.Q<Button>("pause-load").clicked += () => OpenSlots(SlotsMode.Load);
            root.Q<Button>("pause-settings").clicked += OpenSettings;
            root.Q<Button>("pause-main-menu").clicked += () =>
                Confirm("Wrócić do menu głównego? Niezapisany postęp przepadnie.", "Menu główne", GameSession.ReturnToMenu);
            Button pauseQuit = root.Q<Button>("pause-quit");
            pauseQuit.clicked += () => Confirm("Wyjść z gry? Niezapisany postęp przepadnie.", "Wyjdź", GameSession.Quit);
            pauseQuit.EnableInClassList("hidden", !GameSession.CanQuit);

            // Zapisy, ustawienia, okno potwierdzenia
            root.Q<Button>("slots-back").clicked += CloseSubScreen;
            root.Q<Button>("settings-back").clicked += CloseSubScreen;
            root.Q<Button>("confirm-no").clicked += () => Hide(confirmDialog);
            root.Q<Button>("confirm-yes").clicked += () =>
            {
                Hide(confirmDialog);
                Action action = confirmAction;
                confirmAction = null;
                action?.Invoke();
            };
            SetupSettings();

            if (saves != null) saves.Restored += OnRestored;
            panel = root.panel;
            UiHitTest.RegisterPanel(panel);
        }

        private void OnDisable()
        {
            if (saves != null) saves.Restored -= OnRestored;
            if (panel != null) UiHitTest.UnregisterPanel(panel);
            panel = null;
        }

        private void Start()
        {
            // Co pokazać na starcie sceny (tryb ustawił SaveManager.Awake).
            if (GameSession.Mode == LaunchMode.LoadSave)
            {
                Show(loadingScreen);
                SetGameInputLocked(true);
                SetHudVisible(false);
            }
            else if (GameSession.Mode == LaunchMode.MainMenu)
            {
                OpenMainMenu();
            }
        }

        private void OnRestored()
        {
            Hide(loadingScreen);
            SetGameInputLocked(false);
            SetHudVisible(true);
        }

        // ---------- Esc / przycisk wstecz ----------

        /// <summary>Esc: zamyka okno na wierzchu (potwierdzenie, zapisy, ustawienia, pauzę).</summary>
        public void Back()
        {
            if (IsVisible(loadingScreen)) return;
            if (intro != null && intro.IsPlaying) intro.Skip();
            else if (IsVisible(confirmDialog)) Hide(confirmDialog);
            else if (IsVisible(slotsScreen) || IsVisible(settingsScreen)) CloseSubScreen();
            else if (IsVisible(pauseMenu)) ClosePause();
        }

        /// <summary>Lista zapisów albo ustawienia: na czas ich otwarcia chowamy menu pauzy (nie prześwituje spod spodu).</summary>
        private void OpenSubScreen(VisualElement screen)
        {
            if (IsVisible(pauseMenu))
            {
                subScreenFromPause = true;
                Hide(pauseMenu);
            }

            Show(screen);
        }

        /// <summary>„Wróć” z listy zapisów / ustawień – do pauzy albo ekranu początkowego.</summary>
        private void CloseSubScreen()
        {
            Hide(slotsScreen);
            Hide(settingsScreen);
            if (!subScreenFromPause) return;
            subScreenFromPause = false;
            Show(pauseMenu);
            RefreshPauseInfo();
        }

        // ---------- Ekran początkowy ----------

        private void OpenMainMenu()
        {
            SetHudVisible(false);
            SetGameInputLocked(true);
            if (cameraController != null)
            {
                cameraController.IdleSpin = menuCameraSpin;
                cameraController.GetView(out Vector3 position, out gameZoom, out float yaw);
                cameraController.SetView(position, menuCameraZoom, yaw);
            }

            Show(mainMenu);
            RefreshMainMenu();
        }

        private void RefreshMainMenu()
        {
            SaveInfo latest = SaveStorage.GetLatest();
            continueButton.SetEnabled(latest != null);
            continueInfo.text = latest != null ? Describe(latest) : "Brak zapisanych gier";

            string error = saves != null ? saves.LoadError : "";
            menuError.text = error;
            menuError.EnableInClassList("hidden", string.IsNullOrEmpty(error));
        }

        private void Continue()
        {
            SaveInfo latest = SaveStorage.GetLatest();
            if (latest != null) StartCoroutine(LoadAfterFrame(latest.slot));
        }

        /// <summary>„Nowa gra”: za pierwszym razem najpierw intro, potem lądowanie.</summary>
        private void StartNewGame()
        {
            if (intro != null && intro.HasIntro && !GameSettings.IntroSeen)
            {
                GameSettings.IntroSeen = true;
                Hide(mainMenu);
                intro.Play(BeginNewGame);
            }
            else
            {
                BeginNewGame();
            }
        }

        /// <summary>Przycisk „Intro” na ekranie początkowym – po obejrzeniu wraca menu.</summary>
        private void PlayIntroFromMenu()
        {
            if (intro == null) return;
            Hide(mainMenu);
            intro.Play(() =>
            {
                Show(mainMenu);
                RefreshMainMenu();
            });
        }

        /// <summary>
        /// Wstawka fabularna (komiks) w trakcie gry: HUD schowany, kamera i klawisze gry stoją,
        /// po końcu albo „Pomiń” wszystko wraca i woła done (StoryManager pokazuje wtedy transmisję).
        /// </summary>
        public void PlayCutscene(IntroSequence comic, Action done)
        {
            if (intro == null || comic == null)
            {
                done?.Invoke();
                return;
            }

            SetHudVisible(false);
            SetGameInputLocked(true);
            intro.Play(comic, () =>
            {
                SetHudVisible(true);
                SetGameInputLocked(false);
                done?.Invoke();
            });
        }

        private void BeginNewGame()
        {
            Hide(mainMenu);
            SetHudVisible(true);
            SetGameInputLocked(false);
            if (cameraController != null)
            {
                // Po obrocie w tle wracamy do „równego” widoku (co 90° od 45°).
                cameraController.GetView(out Vector3 position, out float zoom, out float yaw);
                cameraController.SetView(position, gameZoom > 0f ? gameZoom : zoom, Mathf.Round((yaw - 45f) / 90f) * 90f + 45f);
            }

            GameSession.Mode = LaunchMode.Playing;
            if (landing != null) landing.Begin();
        }

        // ---------- Pauza ----------

        /// <summary>Czy Esc może teraz otworzyć menu pauzy.</summary>
        public bool CanOpenPause => !IsOpen && GameSession.Mode == LaunchMode.Playing;

        public void OpenPause()
        {
            if (!CanOpenPause) return;
            if (clock != null)
            {
                speedBeforePause = clock.Speed;
                clock.Pause();
            }

            SetGameInputLocked(true);
            pauseStatus = "";
            Show(pauseMenu);
            RefreshPauseInfo();
        }

        private void ClosePause()
        {
            Hide(pauseMenu);
            Hide(slotsScreen);
            Hide(settingsScreen);
            subScreenFromPause = false;
            SetGameInputLocked(false);
            if (clock != null && speedBeforePause != GameSpeed.Paused) clock.SetSpeed(speedBeforePause);
        }

        private void RefreshPauseInfo()
        {
            string time = clock != null ? clock.FormatTime() : "";
            pauseInfo.text = string.IsNullOrEmpty(pauseStatus) ? $"{time} · gra zatrzymana" : $"{time} · {pauseStatus}";
            bool canSave = saves != null && saves.CanSave(out _);
            root.Q<Button>("pause-save").SetEnabled(canSave);
        }

        // ---------- Zapisy ----------

        private void OpenSlots(SlotsMode mode)
        {
            slotsMode = mode;
            slotsTitle.text = mode == SlotsMode.Save ? "Zapisz grę" : "Wczytaj grę";
            if (mode == SlotsMode.Save && saves != null && !saves.CanSave(out string reason))
            {
                slotsHint.text = reason;
            }
            else
            {
                slotsHint.text = mode == SlotsMode.Save
                    ? "Wybierz slot. Zajęty slot zostanie nadpisany."
                    : $"Wybierz zapis. Autozapis co {AutosaveText(GameSettings.AutosaveMinutes)}.";
            }

            OpenSubScreen(slotsScreen);
            RebuildSlots();
        }

        private void RebuildSlots()
        {
            slotsList.Clear();
            foreach (string slot in SaveStorage.AllSlots())
            {
                // Do autozapisu gracz nie zapisuje ręcznie.
                if (slotsMode == SlotsMode.Save && slot == SaveStorage.AutoSlot) continue;
                SaveInfo info = SaveStorage.GetInfo(slot);
                slotsList.Add(CreateSlotRow(slot, info));
            }
        }

        private VisualElement CreateSlotRow(string slot, SaveInfo info)
        {
            var row = new VisualElement();
            row.AddToClassList("slot-row");

            var main = new Button();
            main.AddToClassList("slot-row__main");
            main.EnableInClassList("slot-row__main--empty", info == null);
            var title = new Label(SaveStorage.SlotTitle(slot)) { pickingMode = PickingMode.Ignore };
            title.AddToClassList("slot-row__title");
            var details = new Label(info != null ? Describe(info) : "pusty") { pickingMode = PickingMode.Ignore };
            details.AddToClassList("slot-row__details");
            main.Add(title);
            main.Add(details);
            row.Add(main);

            if (slotsMode == SlotsMode.Save)
            {
                main.SetEnabled(saves != null && saves.CanSave(out _));
                main.clicked += () =>
                {
                    if (info == null) SaveTo(slot);
                    else Confirm($"Nadpisać „{SaveStorage.SlotTitle(slot)}”?\n{Describe(info)}", "Nadpisz", () => SaveTo(slot));
                };
            }
            else
            {
                main.SetEnabled(info != null);
                main.clicked += () =>
                {
                    if (IsVisible(mainMenu)) StartCoroutine(LoadAfterFrame(slot));
                    else Confirm($"Wczytać „{SaveStorage.SlotTitle(slot)}”? Niezapisany postęp przepadnie.", "Wczytaj",
                        () => StartCoroutine(LoadAfterFrame(slot)));
                };
            }

            if (info != null)
            {
                var delete = new Button { text = "Usuń" };
                delete.AddToClassList("slot-row__delete");
                delete.clicked += () => Confirm($"Usunąć „{SaveStorage.SlotTitle(slot)}”? Tego nie da się cofnąć.", "Usuń", () =>
                {
                    SaveStorage.Delete(slot);
                    RebuildSlots();
                    if (IsVisible(mainMenu)) RefreshMainMenu();
                });
                row.Add(delete);
            }

            return row;
        }

        private void SaveTo(string slot)
        {
            if (saves == null) return;
            if (saves.Save(slot, out string error))
            {
                pauseStatus = $"zapisano: {SaveStorage.SlotTitle(slot)}";
                CloseSubScreen();
            }
            else
            {
                slotsHint.text = error;
            }
        }

        /// <summary>Najpierw pokazujemy „Wczytywanie…” (jedna klatka), potem scena ładuje się od nowa.</summary>
        private IEnumerator LoadAfterFrame(string slot)
        {
            Show(loadingScreen);
            yield return null;
            GameSession.LoadGame(slot);
        }

        /// <summary>Np. „Sol 42 · 14:20 · 7 osób · 12.11.2026 21:30”.</summary>
        private static string Describe(SaveInfo info)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(info.time)) parts.Add(info.time);
            if (info.population > 0) parts.Add($"{info.population} {PeopleWord(info.population)}");
            parts.Add(info.SavedAt.ToString("dd.MM.yyyy HH:mm"));
            if (info.slot == SaveStorage.AutoSlot) parts.Add("autozapis");
            return string.Join(" · ", parts);
        }

        private static string PeopleWord(int n)
        {
            if (n == 1) return "osoba";
            int lastTwo = n % 100, last = n % 10;
            return last >= 2 && last <= 4 && (lastTwo < 12 || lastTwo > 14) ? "osoby" : "osób";
        }

        // ---------- Ustawienia ----------

        private void SetupSettings()
        {
            musicSlider = root.Q<Slider>("settings-music");
            effectsSlider = root.Q<Slider>("settings-effects");
            musicValue = root.Q<Label>("settings-music-value");
            effectsValue = root.Q<Label>("settings-effects-value");
            voiceSlider = root.Q<Slider>("settings-voice");
            voiceValue = root.Q<Label>("settings-voice-value");
            qualityOptions = root.Q("settings-quality");
            fullscreenOptions = root.Q("settings-fullscreen");
            autosaveOptions = root.Q("settings-autosave");
            root.Q("settings-fullscreen-row").EnableInClassList("hidden", !GameSettings.CanToggleFullscreen);

            musicSlider.RegisterValueChangedCallback(e =>
            {
                GameSettings.MusicVolume = e.newValue / 100f;
                musicValue.text = $"{Mathf.RoundToInt(e.newValue)}%";
            });
            effectsSlider.RegisterValueChangedCallback(e =>
            {
                GameSettings.EffectsVolume = e.newValue / 100f;
                effectsValue.text = $"{Mathf.RoundToInt(e.newValue)}%";
            });
            voiceSlider.RegisterValueChangedCallback(e =>
            {
                GameSettings.VoiceVolume = e.newValue / 100f;
                voiceValue.text = $"{Mathf.RoundToInt(e.newValue)}%";
            });
        }

        private void OpenSettings()
        {
            musicSlider.SetValueWithoutNotify(GameSettings.MusicVolume * 100f);
            effectsSlider.SetValueWithoutNotify(GameSettings.EffectsVolume * 100f);
            musicValue.text = $"{Mathf.RoundToInt(GameSettings.MusicVolume * 100f)}%";
            effectsValue.text = $"{Mathf.RoundToInt(GameSettings.EffectsVolume * 100f)}%";
            voiceSlider.SetValueWithoutNotify(GameSettings.VoiceVolume * 100f);
            voiceValue.text = $"{Mathf.RoundToInt(GameSettings.VoiceVolume * 100f)}%";
            RebuildOptions();
            OpenSubScreen(settingsScreen);
        }

        private void RebuildOptions()
        {
            qualityOptions.Clear();
            string[] names = QualitySettings.names;
            // Na każdej platformie zwykle jest jeden poziom (PC – wysoki, telefon i WWW – niski): wtedy nie ma wyboru.
            qualityOptions.parent.EnableInClassList("hidden", names.Length < 2);
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < names.Length; i++)
            {
                int level = i;
                AddOption(qualityOptions, QualityLabel(names[i]), level == current, () =>
                {
                    GameSettings.QualityLevel = level;
                    RebuildOptions();
                });
            }

            fullscreenOptions.Clear();
            bool fullscreen = Screen.fullScreen;
            AddOption(fullscreenOptions, "Włączony", fullscreen, () => SetFullscreen(true));
            AddOption(fullscreenOptions, "Wyłączony", !fullscreen, () => SetFullscreen(false));

            autosaveOptions.Clear();
            foreach (int minutes in GameSettings.AutosaveOptions)
            {
                int value = minutes;
                AddOption(autosaveOptions, value == 0 ? "Wyłączony" : $"{value} min", GameSettings.AutosaveMinutes == value, () =>
                {
                    GameSettings.AutosaveMinutes = value;
                    RebuildOptions();
                });
            }
        }

        private void SetFullscreen(bool on)
        {
            GameSettings.Fullscreen = on;
            // Okno zmienia tryb dopiero w następnej klatce – zaznaczamy od razu wybraną opcję.
            fullscreenOptions.Clear();
            AddOption(fullscreenOptions, "Włączony", on, () => SetFullscreen(true));
            AddOption(fullscreenOptions, "Wyłączony", !on, () => SetFullscreen(false));
        }

        private static void AddOption(VisualElement parent, string text, bool on, Action onClick)
        {
            var button = new Button(onClick) { text = text };
            button.AddToClassList("option-btn");
            button.EnableInClassList("option-btn--on", on);
            parent.Add(button);
        }

        /// <summary>Nazwy poziomów z Project Settings → Quality po polsku.</summary>
        private static string QualityLabel(string name) => name switch
        {
            "Mobile" => "Niska",
            "PC" => "Wysoka",
            _ => name
        };

        private static string AutosaveText(int minutes) => minutes <= 0 ? "– wyłączony" : $"{minutes} min";

        // ---------- Okno „Na pewno?” ----------

        private void Confirm(string question, string yes, Action action)
        {
            confirmText.text = question;
            root.Q<Button>("confirm-yes").text = yes;
            confirmAction = action;
            Show(confirmDialog);
        }

        // ---------- Pomocnicze ----------

        /// <summary>Menu na ekranie: kamera i klawisze gry (spacja, 1, 2) nie działają.</summary>
        private void SetGameInputLocked(bool locked)
        {
            if (clock != null) clock.InputLocked = locked;
            if (cameraController != null)
            {
                cameraController.InputLocked = locked;
                if (!locked) cameraController.IdleSpin = 0f;
            }
        }

        private void SetHudVisible(bool visible)
        {
            if (hud != null && hud.rootVisualElement != null)
            {
                hud.rootVisualElement.style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;
            }
        }

        private static bool IsVisible(VisualElement element) => element != null && !element.ClassListContains("hidden");
        private static void Show(VisualElement element) => element?.RemoveFromClassList("hidden");
        private static void Hide(VisualElement element) => element?.AddToClassList("hidden");
    }
}
