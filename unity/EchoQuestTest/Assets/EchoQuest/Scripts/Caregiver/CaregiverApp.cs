using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using EchoQuest.Input;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace EchoQuest.Caregiver
{
    [DefaultExecutionOrder(-1000)]
    public sealed class CaregiverApp : MonoBehaviour
    {
        public static CaregiverApp Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance.m_Open;
        public static bool PlayingControlFocused => Instance != null && Instance.Page == "playing" &&
            Instance.Root?.focusController?.focusedElement is Button;
        // True while the purple screen hides the scene: the menu, or the "now playing" screen.
        public static bool CoversScene => Instance != null && (Instance.m_Open || Instance.Page == "playing");
        public ProfileStore Store { get; private set; }
        public PlayerProfile SelectedProfile => m_Profile;
        public VisualElement Root => m_Document?.rootVisualElement;
        public string Page { get; private set; } = "profiles";
        private UIDocument m_Document;
        private PanelSettings m_Panel;
        private MenuAccessibility m_Accessibility;
        private readonly MenuSpeech m_Speech = new MenuSpeech();
        private readonly MenuMotion m_Motion = new MenuMotion();
        private readonly MenuTheme m_Theme = new MenuTheme();
        private Label m_IntroTitle;
        // Rich text cannot read USS variables, so the accent word is recoloured here.
        private string IntroTitle() => GameLanguage.T("La storia è\nnelle tue <color=", "The story is\nin your <color=") + (m_Theme.Light ? "#7B55A0" : "#F6A26B") + GameLanguage.T(">mani.</color>", ">hands.</color>");
        private NoteMotion m_NoteMotion;
        private PlayerProfile m_Profile;
        private bool m_Open, m_ResumeFromPause;
        private bool LargeText => m_Profile?.largeText == true;
        private Label m_Error, m_KeyboardHelp, m_SectionLabel, m_SavedToast;
        private Label m_ControllerStatus, m_ControllerHint, m_MicrophoneStatus, m_MicrophoneHint;
        private double m_SavedToastUntil;
        private bool m_AnnounceSavedToast;
        private ChapterDefinition m_PlayingChapter;
        private readonly List<Button> m_SceneCards = new List<Button>();
        private Button m_Conclude, m_StayHere, m_Automatic;
        private MenuDecor.ClockIcon m_AutomaticIcon;
        private Label m_AutomaticState;
        private Label m_TransitionLabel;
        private string m_LastBoundary = "";
        private bool m_HintGiven;
        private string m_Notice = "", m_ProfileNameDraft = "";
        private float m_NextDevices;
        private readonly List<Button> m_MenuButtons = new List<Button>();
        private int m_ControllerIndex;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => Instance = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot()
        {
            if (Instance != null) return;
            var app = new GameObject("EchoQuest caregiver").AddComponent<CaregiverApp>();
            DontDestroyOnLoad(app.gameObject);
            if (!Application.isEditor && !Environment.GetCommandLineArgs().Contains("--dev")) app.ShowProfiles();
        }

        private void Awake()
        {
            Instance = this;
            Store = new ProfileStore(Path.Combine(Application.persistentDataPath, "Profiles"));
            Store.Load();
            m_Panel = ScriptableObject.CreateInstance<PanelSettings>();
            m_Panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            m_Panel.referenceResolution = new Vector2Int(1280, 800);
            m_Panel.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            m_Panel.match = 0.5f;
            m_Panel.sortingOrder = 100;
            m_Document = gameObject.AddComponent<UIDocument>();
            m_Document.panelSettings = m_Panel;
            Root.style.display = DisplayStyle.None;
            Root.RegisterCallback<PointerDownEvent>(_ => { if (Page == "playing") StorySession.Transition.Cancel(); });
            Root.RegisterCallback<FocusInEvent>(_ => { if (Page == "playing") StorySession.Transition.Cancel(); });
        }

        private void OnDestroy()
        {
            m_Accessibility?.Dispose();
            m_Speech.Dispose();
            if (m_Panel != null) Destroy(m_Panel);
            if (Instance == this) Instance = null;
        }

        private void OnApplicationFocus(bool focused)
        {
            if (focused) { m_Motion.Refresh(Time.realtimeSinceStartupAsDouble, true); m_Theme.Refresh(Time.realtimeSinceStartupAsDouble, true); }
            else StorySession.Transition.Cancel();
        }

        private void Update()
        {
            m_Motion.Refresh(Time.realtimeSinceStartupAsDouble);
            m_Theme.Refresh(Time.realtimeSinceStartupAsDouble);
            if (Root.ClassListContains("light") != m_Theme.Light)
            {
                Root.EnableInClassList("light", m_Theme.Light);
                if (m_IntroTitle != null) m_IntroTitle.text = IntroTitle();
            }
            if (m_SavedToastUntil > 0 && Time.realtimeSinceStartupAsDouble >= m_SavedToastUntil) HideSavedToast();
            Root.EnableInClassList("reduce-motion", m_Motion.Reduced);
            bool moving = Application.isFocused && CoversScene &&
                (Page != "playing" || StorySession.Player == null || !StorySession.Player.Paused);
            m_NoteMotion?.Update(m_Motion.Reduced, moving && Screen.width >= 900, Time.unscaledDeltaTime);
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f4Key.wasPressedThisFrame)
                {
                    ToggleReducedMotion();
                    m_Accessibility?.Announce(m_Motion.Reduced ? GameLanguage.T("Movimenti decorativi ridotti.", "Decorative motion reduced.") : GameLanguage.T("Animazioni delicate attive.", "Gentle animations enabled."), true);
                }
                if (kb.f2Key.wasPressedThisFrame)
                {
                    m_Speech.Enabled = !m_Speech.Enabled;
                    m_Speech.Stop();
                    m_Speech.Speak(m_Speech.Enabled ? GameLanguage.T("Guida vocale attiva. Tab per spostarti, Invio per scegliere. F3 per rileggere la schermata.", "Voice guide on. Tab to move, Enter to choose. F3 to read the screen again.")
                        : GameLanguage.T("Guida vocale spenta. F2 per riaccenderla.", "Voice guide off. Press F2 to turn it on again."), true);
                    if (m_KeyboardHelp != null)
                    {
                        m_KeyboardHelp.text = KeyboardHelp();
                        m_Accessibility?.UpdateText(m_KeyboardHelp, m_KeyboardHelp.text);
                    }
                }
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (!m_Open) ShowHome();
                    else if (CanResume) ResumeSession();
                    else if (Page != "profiles") ShowHome();
                }
                if ((m_Open || Page == "playing") && kb.f3Key.wasPressedThisFrame)
                    m_Accessibility?.Announce(ScreenDescription(), true);
            }
            Root.EnableInClassList("compact", Screen.width < 900);
            if (Page == "playing") UpdatePlaying();
            if (!m_Open) return;
            if (Page == "settings" && Time.unscaledTime >= m_NextDevices)
            {
                m_NextDevices = Time.unscaledTime + 1;
                RefreshDevices();
            }
            var pad = EchoQuestController.current;
            if (pad == null || m_MenuButtons.Count == 0) return;
            // The same four finger buttons can browse and activate the audio menu.
            if (pad.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("button1")?.wasPressedThisFrame == true)
                FocusMenu(-1);
            if (pad.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("button2")?.wasPressedThisFrame == true)
                FocusMenu(1);
            if (pad.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("button3")?.wasPressedThisFrame == true)
            {
                var button = m_MenuButtons[Mathf.Clamp(m_ControllerIndex, 0, m_MenuButtons.Count - 1)];
                using var ev = NavigationSubmitEvent.GetPooled(); ev.target = button; button.SendEvent(ev);
            }
            if (pad.TryGetChildControl<UnityEngine.InputSystem.Controls.ButtonControl>("button4")?.wasPressedThisFrame == true)
                m_Accessibility?.Announce(ScreenDescription(), true);
        }
        private void FocusMenu(int direction)
        {
            for (int i = 0; i < m_MenuButtons.Count; i++)
            {
                m_ControllerIndex = (m_ControllerIndex + direction + m_MenuButtons.Count) % m_MenuButtons.Count;
                if (!m_MenuButtons[m_ControllerIndex].enabledInHierarchy) continue;
                m_MenuButtons[m_ControllerIndex].Focus();
                break;
            }
        }
        private bool CanResume => m_ResumeFromPause && StorySession.Active && StorySession.Profile == m_Profile &&
            StorySession.Player != null && StorySession.Player.Paused &&
            (StorySession.Player.Current != null || StorySession.Transition.AtEnd);

        private void Open()
        {
            StorySession.Transition.Cancel();
            if (!m_Open)
            {
                var player = FindAnyObjectByType<StoryPlayer>();
                m_ResumeFromPause = player != null && StorySession.Owns(player);
                if (player != null && !player.Paused) player.TogglePause();
                player?.InvalidateVoiceWindow();
            }
            m_Open = true;
            Root.style.display = DisplayStyle.Flex;
            if (DebugUi.DebugOverlay.Instance != null) DebugUi.DebugOverlay.Instance.visible = false;
        }
        public void ShowProfiles()
        {
            Open(); Page = "profiles"; Render();
        }
        public void ShowHome()
        {
            Open();
            if (m_Profile == null) { ShowProfiles(); return; }
            Page = "home"; Render();
        }
        public void ShowSettings()
        {
            Open();
            if (m_Profile == null) { ShowProfiles(); return; }
            Page = "settings"; Render();
        }
        public void OnDevelopmentMode()
        {
            // Debug commands leave the managed session: show the scene for development.
            if (Page == "playing")
            {
                Page = "home"; Root.style.display = DisplayStyle.None;
                m_Accessibility?.Dispose(); m_Accessibility = null;
            }
            Notify(GameLanguage.T("Modalità sviluppo: i comandi di debug non modificano i progressi dei bambini.", "Development mode: debug controls do not change children's progress."));
        }
        public void Notify(string message)
        {
            HideSavedToast();
            m_Notice = message;
            if (m_Error != null)
            {
                m_Error.text = message;
                m_Error.style.display = DisplayStyle.Flex;
                m_Accessibility?.UpdateText(m_Error, message);
            }
            m_Accessibility?.Announce(message);
        }
        public void SelectProfile(PlayerProfile profile)
        {
            Open();
            m_ResumeFromPause = false;
            if (StorySession.Active && StorySession.Profile != profile) StorySession.Reset();
            m_Profile = profile;
            m_Notice = "";
            ShowHome();
        }
        private void ResumeSession()
        {
            if (!CanResume) return;
            m_Speech.Stop();
            ShowPlaying();
            StorySession.Player.TogglePause();
        }
        public void StartChapter(ChapterDefinition chapter, bool restart)
        {
            m_ResumeFromPause = false;
            try
            {
                m_Speech.Stop();
                StorySession.Launch(Store, m_Profile, chapter, restart);
                ShowPlaying();
                AudioListener.pause = false;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is InvalidOperationException)
            { Notify(e.Message); }
        }

        private void Render(string focusName = null)
        {
            m_Accessibility?.Dispose();
            Root.Clear(); m_MenuButtons.Clear(); m_ControllerIndex = -1; m_IntroTitle = null;
            Root.styleSheets.Clear();
            var sheet = Resources.Load<StyleSheet>("Caregiver/menu");
            if (sheet != null) Root.styleSheets.Add(sheet);
            Root.AddToClassList("echoquest");
            Root.EnableInClassList("large-text", LargeText);
            Root.EnableInClassList("listening", Page == "playing");
            Root.EnableInClassList("choosing-profile", Page == "profiles");
            Root.EnableInClassList("reduce-motion", m_Motion.Reduced);
            Root.EnableInClassList("light", m_Theme.Light);
            m_Accessibility = new MenuAccessibility(m_Speech);
            Root.Add(new MenuDecor.Waves());
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "page-scroll" };
            scroll.AddToClassList("page-scroll"); Root.Add(scroll);
            var document = Element(scroll, "menu-document");
            scroll.contentViewport.RegisterCallback<GeometryChangedEvent>(e => document.style.minHeight = e.newRect.height);
            var header = Element(document, "header");
            var brand = Element(header, "brand-block");
            MenuDecor.Wordmark(brand);
            m_Accessibility.Add(brand, "EchoQuest", AccessibilityRole.Header);
            if (Page == "playing")
            {
                var back = Button(header, GameLanguage.T("Torna indietro", "Go back"), ShowHome, "secondary", "back-to-story",
                    GameLanguage.T("Torna indietro alla scelta degli strumenti e metti in pausa il gioco", "Go back to choosing an instrument and pause the game"));
                back.tooltip = GameLanguage.T("Metti in pausa e torna alla scelta degli strumenti.", "Pause and return to choosing an instrument.");
            }
            // Without a chosen profile there is only one page, so no navigation.
            else if (m_Profile != null && Page != "setup")
            {
                var nav = Element(header, "navigation");
                Tab(nav, GameLanguage.T("Profili", "Profiles"), "profiles", ShowProfiles);
                Tab(nav, GameLanguage.T("La storia", "The story"), "home", ShowHome);
                Tab(nav, GameLanguage.T("Impostazioni", "Settings"), "settings", ShowSettings);
            }
            if (m_Profile == null) RenderLanguageChoices(header);
            var content = Element(document, "page");
            if (Page == "profiles") RenderProfiles(content);
            else if (Page == "setup") RenderSetup(content);
            else if (Page == "playing") RenderPlaying(content);
            else if (Page == "settings") RenderSettings(content);
            else RenderHome(content);
            m_Error = Text(content, m_Notice, "notice");
            m_Error.name = "status-message";
            m_Error.style.display = string.IsNullOrEmpty(m_Notice) ? DisplayStyle.None : DisplayStyle.Flex;
            m_Accessibility.UpdateText(m_Error, m_Notice, !string.IsNullOrEmpty(m_Notice));
            var footer = Element(document, "footer");
            m_KeyboardHelp = Text(footer, KeyboardHelp(), "keyboard-help");
            m_SavedToast = Text(Root, GameLanguage.T("Preferenze salvate.", "Preferences saved."), "saved-toast");
            m_SavedToast.name = "preferences-toast";
            m_SavedToast.pickingMode = PickingMode.Ignore;
            bool toastVisible = Time.realtimeSinceStartupAsDouble < m_SavedToastUntil;
            m_SavedToast.style.display = toastVisible ? DisplayStyle.Flex : DisplayStyle.None;
            m_Accessibility.UpdateText(m_SavedToast, m_SavedToast.text, toastVisible);
            m_NoteMotion = new NoteMotion(Root);
            if (Page == "playing")
            {
                // Expose the controls without announcing them over the story.
                m_Accessibility.Activate();
                RefreshPlayingControls();
                if (focusName != null) Root.schedule.Execute(() => Root.Q<VisualElement>(focusName)?.Focus());
                return;
            }
            m_Accessibility.Activate();
            Root.schedule.Execute(() =>
            {
                if (!m_Open) return;
                string feedback = m_AnnounceSavedToast && Time.realtimeSinceStartupAsDouble < m_SavedToastUntil ? GameLanguage.T("Preferenze salvate.", "Preferences saved.")
                    : string.IsNullOrEmpty(m_Notice) ? null : m_Notice;
                m_AnnounceSavedToast = false;
                if (focusName != null) m_Accessibility.Focus(Root.Q<VisualElement>(focusName), feedback);
                else if (m_Speech.Enabled || m_Accessibility.NativeReader)
                    m_Accessibility.Announce((feedback == null ? "" : feedback + " ") + ScreenDescription());
                else if (!m_HintGiven)
                {
                    // One short spoken hint per session, so a caregiver who cannot see the screen finds the guide.
                    m_HintGiven = true;
                    m_Speech.Speak(GameLanguage.T("EchoQuest. Premi F2 per la guida vocale.", "EchoQuest. Press F2 for the voice guide. Premi F2 per la guida vocale."), true);
                }
            }).ExecuteLater(100);
        }
        private void ShowPlaying()
        {
            m_Open = false;
            m_ResumeFromPause = false;
            Page = "playing";
            Root.style.display = DisplayStyle.Flex;
            Render();
        }
        private void RenderPlaying(VisualElement parent)
        {
            var chapter = StorySession.Chapter;
            m_PlayingChapter = chapter;
            m_LastBoundary = "";
            var layout = Element(parent, "playing");
            var copy = Element(layout, "playing-copy");
            Text(copy, GameLanguage.T("IN ASCOLTO", "LISTENING") + (m_Profile != null ? " · " + m_Profile.name.ToUpperInvariant() : ""), "eyebrow");
            Text(copy, chapter?.Title ?? GameLanguage.T("La storia", "The story"), "intro-title");
            m_SectionLabel = Text(copy, SectionText(), "playing-section");
            var notes = MenuDecor.Decorative(copy, "notes playing-notes");
            MenuDecor.Note(notes, GameLanguage.T("Re", "D"), "note-re");
            MenuDecor.Note(notes, GameLanguage.T("Fa", "F"), "note-fa cream");
            MenuDecor.Note(notes, GameLanguage.T("Do", "C"), "note-do");
            MenuDecor.Note(notes, GameLanguage.T("La", "A"), "note-la cream");

            var navigation = Element(layout, "scene-navigation");
            var cards = Element(navigation, "scene-cards");
            m_SceneCards.Clear();
            if (chapter == null) return;
            for (int i = 0; i < chapter.sections.Length; i++)
            {
                var section = chapter.sections[i];
                var button = Button(cards, "", () => StorySession.GoToSection(section.id),
                    "scene-card", "scene-" + section.id, section.Title);
                bool bookend = i == 0 || i == chapter.sections.Length - 1;
                button.Add(Decor(bookend ? section.Title : i.ToString("00"),
                    "scene-card-number" + (bookend ? " scene-card-bookend" : "")));
                button.Add(Decor("", "scene-card-state"));
                m_SceneCards.Add(button);
            }
            var controls = Element(navigation, "scene-controls");
            var automaticCopy = MenuDecor.Decorative(controls, "automatic-copy");
            automaticCopy.Add(Decor(GameLanguage.T("Continua la storia", "Continue the story"), "automatic-title"));
            m_AutomaticState = Decor("", "automatic-state");
            automaticCopy.Add(m_AutomaticState);
            m_Automatic = Button(controls, "", ToggleAutomaticAdvance, "automatic-toggle", "auto-advance",
                GameLanguage.T("Continua la storia automaticamente alla prossima scena dopo cinque secondi", "Continue the story automatically to the next scene after five seconds"));
            m_AutomaticIcon = new MenuDecor.ClockIcon();
            m_Automatic.Add(m_AutomaticIcon);
            RefreshAutomaticAdvance();
            var boundary = Element(navigation, "scene-boundary");
            m_TransitionLabel = Text(boundary, "", "scene-transition");
            m_TransitionLabel.name = "scene-transition";
            m_StayHere = Button(boundary, GameLanguage.T("Resta qui", "Stay here"), () => StorySession.Transition.Cancel(), "text-button", "stay-here");
            m_Conclude = Button(navigation, GameLanguage.T("Termina capitolo", "Finish chapter"), () => StorySession.NextSection(), "secondary", "conclude-chapter");
        }
        private void ToggleAutomaticAdvance()
        {
            m_Profile.autoAdvance = !m_Profile.autoAdvance;
            if (StorySession.Transition.AtEnd) StorySession.Transition.Begin(m_Profile.autoAdvance);
            m_Notice = "";
            SaveQuietly();
            RefreshAutomaticAdvance();
            m_Accessibility.Announce(m_Automatic.tooltip + ".");
            if (!string.IsNullOrEmpty(m_Notice)) Notify(m_Notice);
        }
        private void RefreshAutomaticAdvance()
        {
            bool active = m_Profile.autoAdvance;
            m_Automatic.EnableInClassList("on", active);
            m_Automatic.tooltip = GameLanguage.T("Continua la storia in automatico: ", "Continue the story automatically: ") + (active ? GameLanguage.T("attivo", "on") : GameLanguage.T("disattivato", "off"));
            m_AutomaticState.text = active ? GameLanguage.T("Alla prossima scena dopo 5 secondi", "Next scene after 5 seconds") : GameLanguage.T("Scegli tu quando continuare", "Choose when to continue");
            m_AutomaticIcon.MarkDirtyRepaint();
            m_Accessibility.Toggle(m_Automatic, active, active ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Disattivato", "Off"));
        }

        private int CurrentSectionIndex()
        {
            var chapter = StorySession.Chapter;
            if (chapter == null) return -1;
            string id = StorySession.Player != null ? StorySession.Player.section : m_Profile?.Progress(chapter.id)?.section;
            return Array.FindIndex(chapter.sections, s => s.id == id);
        }
        private string SectionText()
        {
            int index = CurrentSectionIndex();
            return index >= 0 ? StorySession.Chapter.sections[index].Title : "";
        }
        private void UpdatePlaying()
        {
            if (!StorySession.Active) { Page = "home"; Root.style.display = DisplayStyle.None; return; }
            if (StorySession.Chapter != m_PlayingChapter) { Render(); return; }
            var player = StorySession.Player;
            if (player != null)
            {
                if (player.Paused || !Application.isFocused) StorySession.Transition.Cancel();
                else StorySession.Transition.Tick(Time.unscaledDeltaTime);
            }
            RefreshPlayingControls();
        }
        private void RefreshPlayingControls()
        {
            if (m_PlayingChapter == null || m_Accessibility == null) return;
            int index = CurrentSectionIndex();
            if (index < 0) return;
            var chapter = m_PlayingChapter;
            var progress = m_Profile.Progress(chapter.id);
            string title = chapter.sections[index].Title;
            if (m_SectionLabel.text != title)
            {
                m_SectionLabel.text = title;
                m_Accessibility.UpdateText(m_SectionLabel, title);
            }
            for (int i = 0; i < m_SceneCards.Count; i++)
            {
                var entry = chapter.sections[i];
                bool current = i == index;
                bool completed = progress.completed || progress.completedSections.Contains(entry.id);
                bool available = m_Profile.CanVisit(chapter, entry.id);
                string state = current && !StorySession.Transition.AtEnd ? GameLanguage.T("In ascolto", "Listening") : completed ? GameLanguage.T("Completata", "Completed") : available ? GameLanguage.T("Disponibile", "Available") : GameLanguage.T("Da sbloccare", "Locked");
                var card = m_SceneCards[i];
                card.EnableInClassList("current", current);
                card.EnableInClassList("complete", completed);
                card.Q<Label>(className: "scene-card-state").text = state;
                m_Accessibility.SetEnabled(card, available);
                m_Accessibility.SetSelected(card, current);
                m_Accessibility.UpdateText(card, entry.Title + ", " + state);
            }
            var transition = StorySession.Transition;
            bool last = index == chapter.sections.Length - 1;
            m_Conclude.style.display = last && transition.AtEnd ? DisplayStyle.Flex : DisplayStyle.None;
            m_Accessibility.UpdateText(m_Conclude, GameLanguage.T("Termina capitolo", "Finish chapter"), last && transition.AtEnd);
            string message = !transition.AtEnd ? "" : transition.Counting ?
                (last ? GameLanguage.T("Conclusione tra ", "Finishing in ") : GameLanguage.T("Prossima scena tra ", "Next scene in ")) + Mathf.CeilToInt(transition.Remaining) + GameLanguage.T(" secondi", " seconds") :
                GameLanguage.T("Scena completata. Prosegui quando vuoi.", "Scene completed. Continue when you're ready.");
            if (m_TransitionLabel.text != message)
            {
                m_TransitionLabel.text = message;
                m_Accessibility.UpdateText(m_TransitionLabel, message, message.Length > 0);
            }
            m_StayHere.style.display = transition.AtEnd ? DisplayStyle.Flex : DisplayStyle.None;
            m_Accessibility.UpdateText(m_StayHere, GameLanguage.T("Resta qui: ferma il passaggio automatico", "Stay here: stop automatic advance"), transition.AtEnd);
            if (transition.AtEnd && m_LastBoundary != chapter.sections[index].id)
            {
                m_LastBoundary = chapter.sections[index].id;
                m_Accessibility.Announce(title + GameLanguage.T(" completata. ", " completed. ") + message + GameLanguage.T(". Puoi fermare il passaggio con Resta qui.", ". You can stop automatic advance with Stay here."));
            }
            else if (!transition.AtEnd) m_LastBoundary = "";
        }
        private void Tab(VisualElement nav, string text, string page, Action show)
        {
            // The current tab stays put: re-rendering would wipe what is being typed.
            Button(nav, text, () => { if (Page != page) show(); }, "nav-button" + (Page == page ? " current" : ""), page + "-tab",
                text + (Page == page ? GameLanguage.T(", pagina attuale", ", current page") : ""));
        }
        private string KeyboardHelp() => Page == "playing" ?
            GameLanguage.T("Tab: scene e controlli · Invio: scegli · Esc: pausa e menu · F2: guida vocale ", "Tab: scenes and controls · Enter: choose · Esc: pause and menu · F2: voice guide ") +
            (m_Speech.Enabled ? GameLanguage.T("attiva", "on") : GameLanguage.T("spenta", "off")) + GameLanguage.T(" · F4: riduci movimento", " · F4: reduce motion") :
            GameLanguage.T("Tab: sposta il focus   ·   Invio: scegli   ·   Esc: pausa / riprendi   ·   F2: guida vocale ", "Tab: move focus   ·   Enter: choose   ·   Esc: pause / resume   ·   F2: voice guide ") +
            (m_Speech.Enabled ? GameLanguage.T("attiva", "on") : GameLanguage.T("spenta", "off")) + GameLanguage.T("   ·   F3: rileggi   ·   F4: riduci movimento", "   ·   F3: read again   ·   F4: reduce motion");
        private void RenderProfiles(VisualElement parent)
        {
            var layout = Element(parent, "profile-layout");
            var intro = Element(layout, "intro");
            m_IntroTitle = Text(intro, IntroTitle(), "intro-title", AccessibilityRole.Header, GameLanguage.T("La storia è nelle tue mani.", "The story is in your hands."));
            Text(intro, GameLanguage.T("Ascolta. Scegli. Suona.", "Listen. Choose. Play."), "intro-copy");
            var notes = MenuDecor.Decorative(intro, "notes");
            MenuDecor.Note(notes, GameLanguage.T("Re", "D"), "note-re");
            MenuDecor.Note(notes, GameLanguage.T("Fa", "F"), "note-fa cream");
            MenuDecor.Note(notes, GameLanguage.T("Do", "C"), "note-do");
            MenuDecor.Note(notes, GameLanguage.T("La", "A"), "note-la cream");
            var panel = Element(layout, "profile-panel");
            Text(panel, GameLanguage.T("Chi gioca oggi?", "Who's playing today?"), "page-title", AccessibilityRole.Header);
            var profiles = Store.Profiles.ToArray();
            var list = Element(panel, "profile-list" + (profiles.Length == 1 ? " single-profile" : ""));
            foreach (var profile in profiles)
            {
                var row = Element(list, "profile-row");
                string completed = GameLanguage.T($"{profile.chapters.Count(c => c.completed)} di {StoryCatalog.Chapters.Count()} capitoli completati", $"{profile.chapters.Count(c => c.completed)} of {StoryCatalog.Chapters.Count()} chapters completed");
                var button = Button(row, "", () => SelectProfile(profile), "profile-button", "profile-" + profile.id, profile.name + ", " + completed);
                var initial = MenuDecor.Decorative(button, "avatar");
                initial.Add(new Label(profile.name.Substring(0, 1).ToUpperInvariant()) { pickingMode = PickingMode.Ignore });
                var names = MenuDecor.Decorative(button, "profile-copy");
                names.Add(Decor(profile.name, "profile-name-text"));
                names.Add(Decor(completed, "profile-progress"));
            }
            foreach (var problem in Store.Problems) Text(panel, problem, "notice");
            if (Store.Profiles.Count >= ProfileStore.MaxProfiles)
            {
                Text(panel, Store.Profiles.Count == ProfileStore.MaxProfiles ? GameLanguage.T("4 profili su 4", "4 of 4 profiles")
                    : GameLanguage.T("Limite di 4 profili raggiunto.", "The limit of 4 profiles has been reached."), "profile-limit");
                return;
            }
            var form = Element(panel, "profile-form");
            Text(form, GameLanguage.T("Nuovo profilo", "New profile"), "section-title", AccessibilityRole.Header);
            var createRow = Element(form, "profile-create");
            var field = new TextField(GameLanguage.T("Nome o soprannome", "Name or nickname")) { name = "profile-name", maxLength = 40, value = m_ProfileNameDraft };
            field.AddToClassList("name-input"); createRow.Add(field);
            m_Accessibility.Add(field, GameLanguage.T("Nome o soprannome del nuovo profilo", "Name or nickname for the new profile"), AccessibilityRole.TextField);
            field.RegisterValueChangedCallback(e => m_ProfileNameDraft = e.newValue);
            void Create()
            {
                try
                {
                    var profile = Store.Create(field.value);
                    m_ProfileNameDraft = "";
                    ShowSetup(profile);
                }
                catch (Exception e) when (e is ArgumentException || e is InvalidOperationException || e is IOException || e is UnauthorizedAccessException)
                { Notify(e is ArgumentException || e is InvalidOperationException ? e.Message : GameLanguage.T("Non riesco a creare il profilo. Controlla l'accesso alla cartella dei salvataggi.", "I can't create the profile. Check access to the save folder.")); field.Focus(); }
            }
            field.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Create(); e.StopPropagation(); } });
            Button(createRow, GameLanguage.T("Crea profilo", "Create profile"), Create, "primary", "create-profile");
        }
        private void RenderHome(VisualElement parent)
        {
            Text(parent, GameLanguage.T("LA STORIA DI ", "THE STORY OF ") + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, GameLanguage.T("Una nota. Poi un’orchestra.", "One note. Then an orchestra."), "page-title", AccessibilityRole.Header);
            var hero = Element(parent, "story-hero");
            var info = Element(hero, "hero-copy");
            var story = StoryCatalog.Stories[0];
            Text(info, story.Title, "story-title", AccessibilityRole.Header);
            Text(info, story.Description, "hero-description");
            int count = m_Profile.chapters.Count(c => c.completed);
            var meter = MenuDecor.Decorative(info, "meter");
            foreach (var chapter in story.chapters)
                MenuDecor.Decorative(meter, "meter-step" + (m_Profile.Completed(chapter.id) ? " done" : ""));
            Text(info, GameLanguage.T($"{count} di {story.chapters.Length} capitoli completati", $"{count} of {story.chapters.Length} chapters completed"), "hero-progress");
            var last = StoryCatalog.Find(m_Profile.lastChapter);
            if (CanResume)
            {
                Text(info, GameLanguage.T("In pausa · ", "Paused · ") + StorySession.Chapter.Title, "body-copy");
                Button(hero, GameLanguage.T("Riprendi dalla pausa", "Resume playing"), ResumeSession, "primary", "continue");
            }
            else if (last != null && m_Profile.Progress(last.id)?.section.Length > 0)
            {
                var section = last.sections.FirstOrDefault(s => s.id == m_Profile.Progress(last.id).section);
                Text(info, GameLanguage.T("Dall’inizio di ", "From the start of ") + (section?.Title ?? GameLanguage.T("scena salvata", "saved scene")) + " · " + last.Title, "body-copy");
                Button(hero, GameLanguage.T("Riparti dalla scena", "Restart scene"), () => StartChapter(last, false), "primary", "continue",
                    GameLanguage.T("Riparti dall'inizio di ", "Restart from the beginning of ") + (section?.Title ?? GameLanguage.T("scena salvata", "saved scene")) + ", " + last.Title);
            }
            else
            {
                var next = story.chapters.FirstOrDefault(c => m_Profile.Available(c) && !m_Profile.Completed(c.id)) ?? story.chapters[0];
                Button(hero, count == 0 ? GameLanguage.T("Inizia dal pianoforte", "Start with the piano") : GameLanguage.T("Vai · ", "Play · ") + next.Title, () => StartChapter(next, true), "primary", "continue");
            }
            Text(parent, GameLanguage.T("Scegli uno strumento", "Choose an instrument"), "section-title", AccessibilityRole.Header);
            Text(parent, GameLanguage.T("Le scene salvate ripartono dall’inizio. Puoi riascoltare i capitoli completati.", "Saved scenes restart from the beginning. You can replay completed chapters."), "body-copy");
            // Step = 1 + the deepest prerequisite. Chapters on the same step are parallel
            // branches (the child picks which first), so they share a row.
            var step = new Dictionary<string, int>();
            foreach (var chapter in story.chapters)
                step[chapter.id] = 1 + (chapter.requires ?? Array.Empty<string>()).Select(id => step.TryGetValue(id, out int s) ? s : 0).DefaultIfEmpty(0).Max();
            foreach (var group in story.chapters.GroupBy(c => step[c.id]))
            {
                var container = parent;
                if (group.Count() > 1)
                {
                    Text(parent, GameLanguage.T("Quale suoni per primo?", "Which will you play first?"), "branch-caption");
                    container = Element(parent, "chapter-group");
                }
                foreach (var chapter in group) ChapterCard(container, chapter, group.Key);
            }
            if (!Store.CanSave(m_Profile)) Text(parent, GameLanguage.T("Profilo recuperato in sola lettura: ripristina i file di salvataggio prima di giocare.", "Recovered profile is read-only: restore the save files before playing."), "notice");
        }
        private void ChapterCard(VisualElement parent, ChapterDefinition chapter, int stepNumber)
        {
            {
                string rowState = m_Profile.Completed(chapter.id) ? " complete" : m_Profile.Available(chapter) ? " open" : " locked";
                var row = Element(parent, "chapter-row" + rowState);
                var number = Element(row, "chapter-number");
                Text(number, stepNumber.ToString("00"), "chapter-number-text", AccessibilityRole.StaticText, GameLanguage.T("Tappa ", "Stage ") + stepNumber);
                var details = Element(row, "chapter-details");
                Text(details, chapter.Title, "chapter-title", AccessibilityRole.Header);
                string state = m_Profile.State(chapter);
                Text(details, state, "chapter-state" + (m_Profile.Completed(chapter.id) ? " complete" : ""));
                if (!m_Profile.Available(chapter))
                {
                    string needed = string.Join(GameLanguage.T(" e ", " and "), chapter.requires.Where(id => !m_Profile.Completed(id)).Select(id => StoryCatalog.Find(id).Title));
                    Text(details, GameLanguage.T("Completa prima: ", "Complete first: ") + needed + ".", "body-copy");
                }
                else
                {
                    var actions = Element(row, "chapter-actions");
                    var progress = m_Profile.Progress(chapter.id);
                    bool inProgress = progress != null && !string.IsNullOrEmpty(progress.section);
                    if (inProgress)
                    {
                        var section = chapter.sections.FirstOrDefault(s => s.id == progress.section);
                        Text(details, GameLanguage.T("Scena salvata: ", "Saved scene: ") + (section?.Title ?? GameLanguage.T("inizio capitolo", "chapter beginning")), "body-copy");
                        Button(actions, GameLanguage.T("Riparti dalla scena", "Restart scene"), () => StartChapter(chapter, false), "secondary", "resume-" + chapter.id,
                            GameLanguage.T("Riparti dall'inizio di ", "Restart from the beginning of ") + (section?.Title ?? GameLanguage.T("scena salvata", "saved scene")) + ", " + chapter.Title);
                    }
                    Button(actions, m_Profile.Completed(chapter.id) ? GameLanguage.T("Rigioca", "Replay") : inProgress ? GameLanguage.T("Ricomincia", "Restart") : GameLanguage.T("Inizia", "Start"),
                        () => StartChapter(chapter, true), "secondary", "start-" + chapter.id,
                        (m_Profile.Completed(chapter.id) ? GameLanguage.T("Rigioca ", "Replay ") : inProgress ? GameLanguage.T("Ricomincia ", "Restart ") : GameLanguage.T("Inizia ", "Start ")) + chapter.Title);
                }
            }
        }
        private void RenderSettings(VisualElement parent)
        {
            parent.AddToClassList("settings-content");
            Text(parent, GameLanguage.T("IL PROFILO DI ", "PROFILE FOR ") + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, GameLanguage.T("Impostazioni", "Settings"), "page-title", AccessibilityRole.Header);
            RenderLanguageChoices(parent);
            var row = Element(parent, "setting-row");
            var copy = Element(row, "setting-copy");
            Text(copy, VoiceQuestion, "chapter-title", AccessibilityRole.Header);
            Text(copy, VoiceExplanation, "body-copy");
            var toggle = Button(row, m_Profile.voiceAnswers ? GameLanguage.T("Attive", "On") : GameLanguage.T("Disattivate", "Off"), () =>
            {
                SetVoiceAnswers(!m_Profile.voiceAnswers);
                SavePreferences(); Render("voice-toggle");
            }, "switch" + (m_Profile.voiceAnswers ? " on" : ""), "voice-toggle", VoiceQuestion);
            m_Accessibility.Toggle(toggle, m_Profile.voiceAnswers, m_Profile.voiceAnswers ? GameLanguage.T("Attive", "On") : GameLanguage.T("Disattivate", "Off"));
            var textRow = Element(parent, "setting-row");
            var textCopy = Element(textRow, "setting-copy");
            Text(textCopy, TextQuestion, "chapter-title", AccessibilityRole.Header);
            Text(textCopy, TextExplanation, "body-copy");
            var textToggle = Button(textRow, LargeText ? GameLanguage.T("Più grande", "Larger") : GameLanguage.T("Normale", "Normal"), () =>
            {
                m_Profile.largeText = !m_Profile.largeText;
                SavePreferences(); Render("text-size");
            }, "switch" + (LargeText ? " on" : ""), "text-size", TextQuestion);
            m_Accessibility.Toggle(textToggle, LargeText, LargeText ? GameLanguage.T("Più grande", "Larger") : GameLanguage.T("Normale", "Normal"));
            var motionRow = Element(parent, "setting-row");
            var motionCopy = Element(motionRow, "setting-copy");
            Text(motionCopy, GameLanguage.T("Riduci movimento", "Reduce motion"), "chapter-title", AccessibilityRole.Header);
            Text(motionCopy, GameLanguage.T("Ferma l'oscillazione delle note e gli effetti di movimento dei pulsanti. La preferenza del sistema viene sempre rispettata. Questa scelta vale per il computer.", "Stops swaying notes and button motion effects. The system preference is always respected. This setting applies to this computer."), "body-copy");
            var motionToggle = Button(motionRow, m_Motion.UserReduced ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Segui il sistema", "Follow system"), () =>
            {
                ToggleReducedMotion(); Render("motion-toggle");
            }, "switch" + (m_Motion.UserReduced ? " on" : ""), "motion-toggle", GameLanguage.T("Riduci movimento su questo computer", "Reduce motion on this computer"));
            m_Accessibility.Toggle(motionToggle, m_Motion.UserReduced, m_Motion.UserReduced ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Segui il sistema", "Follow system"));
            var themeRow = Element(parent, "setting-row");
            var themeCopy = Element(themeRow, "setting-copy");
            Text(themeCopy, GameLanguage.T("Aspetto", "Appearance"), "chapter-title", AccessibilityRole.Header);
            Text(themeCopy, GameLanguage.T("Chiaro o scuro. Sistema segue l'impostazione del computer. Questa scelta vale per il computer.", "Light or dark. System follows the computer's setting. This choice applies to this computer."), "body-copy");
            var themeChoices = Element(themeRow, "choices");
            foreach (var choice in new[] { ThemeChoice.System, ThemeChoice.Light, ThemeChoice.Dark })
            {
                bool chosen = m_Theme.Choice == choice;
                string label = MenuTheme.Label(choice);
                string name = "theme-" + choice.ToString().ToLowerInvariant();
                var button = Button(themeChoices, label, () =>
                {
                    m_Theme.Choice = choice;
                    m_Theme.Refresh(Time.realtimeSinceStartupAsDouble, true);
                    m_SavedToastUntil = Time.realtimeSinceStartupAsDouble + 4;
                    m_AnnounceSavedToast = true;
                    Render(name);
                }, "choice" + (chosen ? " selected" : ""), name, GameLanguage.T("Aspetto: ", "Appearance: ") + label);
                m_Accessibility.Toggle(button, chosen, chosen ? GameLanguage.T("Scelto", "Selected") : "");
            }
            var levelRow = Element(parent, "setting-row");
            var levelCopy = Element(levelRow, "setting-copy");
            Text(levelCopy, GameLanguage.T("Difficoltà delle sfide musicali", "Musical challenge difficulty"), "chapter-title", AccessibilityRole.Header);
            Text(levelCopy, DifficultyExplanation(m_Profile.dynamics.difficulty), "body-copy");
            var levelChoices = Element(levelRow, "choices");
            foreach (var level in new[] { ChallengeDifficulty.Guided, ChallengeDifficulty.Standard, ChallengeDifficulty.Challenge })
            {
                bool chosen = m_Profile.dynamics.difficulty == level;
                string label = DifficultyLabel(level);
                string name = "difficulty-" + level.ToString().ToLowerInvariant();
                var button = Button(levelChoices, label, () =>
                {
                    m_Profile.dynamics.difficulty = level;
                    SaveStoryPreference(); Render(name);
                }, "choice" + (chosen ? " selected" : ""), name, GameLanguage.T("Difficoltà: ", "Difficulty: ") + label);
                m_Accessibility.Toggle(button, chosen, chosen ? GameLanguage.T("Scelto", "Selected") : "");
            }
            var windRow = Element(parent, "setting-row");
            var windCopy = Element(windRow, "setting-copy");
            Text(windCopy, GameLanguage.T("Vento che gira attorno", "Moving wind"), "chapter-title", AccessibilityRole.Header);
            Text(windCopy, GameLanguage.T("In cuffia il vento si sposta attorno al bambino, anche dietro. Spegnilo se il movimento confonde o dà fastidio: il vento resta fermo e udibile.", "In headphones, the wind moves around the child, including behind them. Turn this off if the movement is confusing or uncomfortable. The wind stays still and audible."), "body-copy");
            bool wind = m_Profile.dynamics.windMotion;
            var windToggle = Button(windRow, wind ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Fermo", "Still"), () =>
            {
                m_Profile.dynamics.windMotion = !m_Profile.dynamics.windMotion;
                SaveStoryPreference(); Render("wind-motion");
            }, "switch" + (wind ? " on" : ""), "wind-motion", GameLanguage.T("Vento che gira attorno in cuffia", "Wind moving around in headphones"));
            m_Accessibility.Toggle(windToggle, wind, wind ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Fermo", "Still"));
            var advanceRow = Element(parent, "setting-row");
            var advanceCopy = Element(advanceRow, "setting-copy");
            Text(advanceCopy, GameLanguage.T("Passaggio automatico", "Automatic advance"), "chapter-title", AccessibilityRole.Header);
            Text(advanceCopy, GameLanguage.T("Dopo una scena completata, passa alla successiva in 5 secondi. Puoi fermare il conto alla rovescia con Resta qui.", "After a scene is completed, move to the next after 5 seconds. You can stop the countdown with Stay here."), "body-copy");
            var advanceToggle = Button(advanceRow, m_Profile.autoAdvance ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Disattivato", "Off"), () =>
            {
                m_Profile.autoAdvance = !m_Profile.autoAdvance;
                StorySession.Transition.Cancel();
                SavePreferences(); Render("auto-advance-setting");
            }, "switch" + (m_Profile.autoAdvance ? " on" : ""), "auto-advance-setting", GameLanguage.T("Continua la storia automaticamente alla prossima scena dopo cinque secondi", "Continue the story automatically to the next scene after five seconds"));
            m_Accessibility.Toggle(advanceToggle, m_Profile.autoAdvance, m_Profile.autoAdvance ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Disattivato", "Off"));
            var end = Element(parent, "settings-end");
            DeviceInfo(end);
            var actions = Element(end, "settings-return");
            var returnCopy = Element(actions, "settings-return-copy");
            bool savedScene = !string.IsNullOrEmpty(m_Profile.lastChapter) &&
                !string.IsNullOrEmpty(m_Profile.Progress(m_Profile.lastChapter)?.section);
            Text(returnCopy, CanResume ? GameLanguage.T("Gioco in pausa", "Game paused") : savedScene ? GameLanguage.T("Riparti dalla scena", "Restart scene") : GameLanguage.T("Scegli uno strumento", "Choose an instrument"),
                "settings-return-title", AccessibilityRole.Header);
            Text(returnCopy, CanResume ? GameLanguage.T("Dal menu puoi riprendere dal punto in cui eri.", "From the menu you can resume where you left off.")
                : savedScene ? GameLanguage.T("La scena salvata ricomincia dall’inizio.", "The saved scene restarts from the beginning.") : GameLanguage.T("Scegli un capitolo da iniziare o rigiocare.", "Choose a chapter to start or replay."), "body-copy");
            Button(actions, GameLanguage.T("Torna indietro", "Go back"), ShowHome, "primary", "back-home", GameLanguage.T("Torna indietro alla scelta degli strumenti", "Go back to choosing an instrument"));
        }

        private void RenderLanguageChoices(VisualElement parent)
        {
            var row = Element(parent, "setting-row");
            Text(row, GameLanguage.T("Lingua / Language", "Language / Lingua"), "chapter-title", AccessibilityRole.Header);
            var choices = Element(row, "choices");
            foreach (var language in new[] { Language.Italian, Language.English })
            {
                bool selected = GameLanguage.Current == language;
                string name = language == Language.Italian ? "language-it" : "language-en";
                var button = Button(choices, language == Language.Italian ? "Italiano" : "English", () =>
                {
                    m_Speech.Stop();
                    m_Notice = "";
                    StorySession.Transition.Clear();
                    m_ResumeFromPause = false;
                    GameLanguage.Current = language;
                    Render(name);
                }, "choice" + (selected ? " selected" : ""), name);
                m_Accessibility.Toggle(button, selected, selected ? GameLanguage.T("Scelto", "Selected") : "");
            }
        }

        private static string DifficultyLabel(ChallengeDifficulty level) =>
            level == ChallengeDifficulty.Guided ? GameLanguage.T("Guidata", "Guided") : level == ChallengeDifficulty.Challenge ? GameLanguage.T("Sfida", "Challenge") : "Standard";
        private static string DifficultyExplanation(ChallengeDifficulty level) =>
            (level == ChallengeDifficulty.Guided ? GameLanguage.T("Guidata: il Maestro fa sentire la frase due volte prima della risposta, anche nei turni a memoria.", "Guided: the Maestro plays the phrase twice before the answer, including memory rounds.")
            : level == ChallengeDifficulty.Challenge ? GameLanguage.T("Sfida: la frase si sente una volta; nei turni a memoria il primo tentativo è senza esempio.", "Challenge: the phrase is played once. In memory rounds, the first attempt has no example.")
            : GameLanguage.T("Standard: gli esercizi come sono stati scritti.", "Standard: exercises as originally written.")) +
            GameLanguage.T(" Vale per i giochi a eco; la prova in corso finisce con le regole con cui è iniziata.", " Applies to echo games. The current attempt keeps the rules it started with.");
        // Difficulty and wind do not invalidate an exact resume: the current attempt keeps its rules.
        private void SaveStoryPreference()
        {
            bool resume = m_ResumeFromPause;
            SavePreferences();
            m_ResumeFromPause = resume;
        }

        private void ToggleReducedMotion()
        {
            m_Motion.UserReduced = !m_Motion.UserReduced;
            Root.EnableInClassList("reduce-motion", m_Motion.Reduced);
            m_NoteMotion?.Update(m_Motion.Reduced, false, 0);
            if (Page == "settings")
            {
                var button = Root.Q<Button>("motion-toggle");
                if (button != null)
                {
                    button.text = m_Motion.UserReduced ? GameLanguage.T("Attivo", "On") : GameLanguage.T("Segui il sistema", "Follow system");
                    button.EnableInClassList("on", m_Motion.UserReduced);
                    m_Accessibility.Toggle(button, m_Motion.UserReduced, button.text);
                }
            }
        }
        private static string VoiceQuestion => GameLanguage.T("Risposte Sì/No a voce", "Spoken Yes/No answers");
        private static string VoiceExplanation => GameLanguage.T("Il bambino può dire sì o no nelle domande. I pulsanti restano sempre disponibili; la narrazione continua anche con questa opzione spenta.", "The child can say yes or no to questions. Buttons are always available. The story continues with this option off too.");
        private static string TextQuestion => GameLanguage.T("Testo più grande", "Larger text");
        private static string TextExplanation => GameLanguage.T("Ingrandisce le scritte di questo menu per chi lo legge.", "Makes the text in this menu larger for people reading it.");
        private void SetVoiceAnswers(bool value)
        {
            m_Profile.voiceAnswers = value;
            if (StorySession.Profile == m_Profile) StoryPlayer.VoiceAnswers = value;
        }
        // A new profile is saved with the defaults first, then the setup questions
        // change it; leaving early (Esc) simply keeps the defaults.
        private void ShowSetup(PlayerProfile profile)
        {
            if (StorySession.Active && StorySession.Profile != profile) StorySession.Reset();
            m_Profile = profile;
            m_Notice = "";
            Open(); Page = "setup"; Render();
        }
        private void RenderSetup(VisualElement parent)
        {
            Text(parent, GameLanguage.T("NUOVO PROFILO", "NEW PROFILE"), "eyebrow");
            Text(parent, GameLanguage.T("Due domande per ", "Two questions for ") + m_Profile.name + ".", "page-title", AccessibilityRole.Header);
            Text(parent, GameLanguage.T("Potrai cambiare queste scelte quando vuoi nelle Impostazioni.", "You can change these choices at any time in Settings."), "lead");
            Question(parent, "setup-voice", VoiceQuestion, VoiceExplanation, m_Profile.voiceAnswers, SetVoiceAnswers);
            Question(parent, "setup-text", TextQuestion, TextExplanation, m_Profile.largeText, v => m_Profile.largeText = v);
            var actions = Element(parent, "settings-actions");
            Button(actions, GameLanguage.T("Inizia il percorso", "Start the journey"), () => { SaveQuietly(); ShowHome(); }, "primary", "setup-done");
        }
        private void Question(VisualElement parent, string name, string question, string explanation, bool value, Action<bool> set)
        {
            var row = Element(parent, "setting-row");
            var copy = Element(row, "setting-copy");
            Text(copy, question, "chapter-title", AccessibilityRole.Header);
            Text(copy, explanation, "body-copy");
            var choices = Element(row, "choices");
            foreach (bool option in new[] { true, false })
            {
                bool chosen = option == value;
                string text = option ? GameLanguage.T("Sì", "Yes") : "No";
                var button = Button(choices, text, () => { set(option); SaveQuietly(); Render(name + (option ? "-yes" : "-no")); },
                    "choice" + (chosen ? " selected" : ""), name + (option ? "-yes" : "-no"), question + ": " + text);
                m_Accessibility.Toggle(button, chosen, chosen ? GameLanguage.T("Scelto", "Selected") : "");
            }
        }
        private void SaveQuietly()
        {
            try { Store.Save(m_Profile); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { HideSavedToast(); m_Notice = GameLanguage.T("Scelta applicata, ma non salvata. Controlla l'accesso alla cartella dei salvataggi.", "Choice applied but not saved. Check access to the save folder."); }
        }
        private void SavePreferences()
        {
            m_ResumeFromPause = false;
            try
            {
                Store.Save(m_Profile);
                m_Notice = "";
                m_SavedToastUntil = Time.realtimeSinceStartupAsDouble + 4;
                m_AnnounceSavedToast = true;
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                HideSavedToast();
                m_Notice = GameLanguage.T("Preferenza applicata in memoria, ma non salvata. Controlla l'accesso alla cartella dei salvataggi e riprova.", "Preference applied in memory but not saved. Check access to the save folder and try again.");
            }
        }
        private void HideSavedToast()
        {
            m_SavedToastUntil = 0;
            m_AnnounceSavedToast = false;
            if (m_SavedToast == null) return;
            m_SavedToast.style.display = DisplayStyle.None;
            m_Accessibility?.UpdateText(m_SavedToast, m_SavedToast.text, false);
        }
        private void DeviceInfo(VisualElement parent)
        {
            var info = Element(parent, "device-info");
            Text(info, GameLanguage.T("Dispositivi", "Devices"), "section-title", AccessibilityRole.Header);
            DeviceRow(info, "Controller", "controller", out m_ControllerStatus, out m_ControllerHint);
            DeviceRow(info, GameLanguage.T("Microfono", "Microphone"), "microphone", out m_MicrophoneStatus, out m_MicrophoneHint);
            DeviceRow(info, GameLanguage.T("Cuffie", "Headphones"), "headphones", out var audioStatus, out var audioHint);
            DeviceText(audioStatus, GameLanguage.T("Collegale al PC", "Connect them to the computer"));
            DeviceText(audioHint, GameLanguage.T("Puoi usare il cavo o il Bluetooth.", "You can use a cable or Bluetooth."));
            RefreshDevices();
        }
        private void DeviceRow(VisualElement parent, string title, string id, out Label status, out Label hint)
        {
            var row = Element(parent, "device-row device-" + id);
            Text(row, title, "device-name", AccessibilityRole.Header);
            var details = Element(row, "device-details");
            status = Text(details, "", "device-status"); status.name = id + "-status";
            hint = Text(details, "", "device-hint"); hint.name = id + "-hint";
        }
        private void DeviceText(Label label, string text)
        {
            label.text = text;
            label.style.display = text.Length == 0 ? DisplayStyle.None : DisplayStyle.Flex;
            m_Accessibility.UpdateText(label, text, text.Length > 0);
        }
        private void RefreshDevices()
        {
            bool connected = EchoQuestController.current != null;
            DeviceText(m_ControllerStatus, connected ? GameLanguage.T("Collegato", "Connected") : GameLanguage.T("Non collegato", "Not connected"));
            DeviceText(m_ControllerHint, connected ? "" : GameLanguage.T("Abbinalo nelle impostazioni Bluetooth del PC. Puoi usare anche la tastiera.", "Pair it in the computer's Bluetooth settings. You can also use the keyboard."));
            string status, hint;
            if (!m_Profile.voiceAnswers)
            {
                status = GameLanguage.T("Non in uso", "Not in use");
                hint = GameLanguage.T("Le risposte a voce sono disattivate per questo profilo.", "Spoken answers are turned off for this profile.");
            }
            else if (Microphone.devices.Length == 0)
            {
                status = GameLanguage.T("Non rilevato", "Not detected");
                hint = GameLanguage.T("Collega un microfono oppure usa i pulsanti.", "Connect a microphone or use the buttons.");
            }
            else
            {
                var speech = FindAnyObjectByType<VoiceAnswers>();
                bool unavailable = speech != null && speech.Problem.Length > 0;
                status = unavailable ? GameLanguage.T("Non disponibile", "Unavailable") : GameLanguage.T("Disponibile", "Available");
                hint = unavailable ? GameLanguage.T("Le risposte a voce non sono disponibili. Usa i pulsanti.", "Spoken answers are unavailable. Use the buttons.")
                    : GameLanguage.T("L’ascolto si attiva solo nelle domande Sì/No.", "The microphone listens only during Yes/No questions.");
            }
            DeviceText(m_MicrophoneStatus, status);
            DeviceText(m_MicrophoneHint, hint);
        }
        private string ScreenDescription() => Page == "playing" ?
            (StorySession.Chapter?.Title ?? GameLanguage.T("La storia", "The story")) + ". " + SectionText() + GameLanguage.T(". Torna indietro riapre la scelta degli strumenti e mette in pausa il gioco. Tab per scegliere le scene disponibili e il passaggio automatico. Esc per il menu in pausa.", ". Go back reopens instrument selection and pauses the game. Tab to choose available scenes and automatic advance. Esc for the pause menu.") :
            Page == "setup" ?
            GameLanguage.T("Nuovo profilo ", "New profile ") + m_Profile.name + GameLanguage.T(". Due domande: risposte sì no a voce, e testo più grande. Si possono cambiare dopo nelle Impostazioni. Tab per spostarti, Invio per scegliere.", ". Two questions: spoken yes or no answers, and larger text. You can change these later in Settings. Tab to move, Enter to choose.") :
            Page == "profiles" ?
            GameLanguage.T("EchoQuest. Chi gioca oggi? ", "EchoQuest. Who's playing today? ") + (Store.Profiles.Count < ProfileStore.MaxProfiles
                ? GameLanguage.T("Scegli un profilo o scrivi un nome per crearne uno. ", "Choose a profile or type a name to create one. ") : GameLanguage.T("Scegli un profilo. Il limite di quattro profili è raggiunto. ", "Choose a profile. The limit of four profiles has been reached. ")) +
            GameLanguage.T("Tab e Maiusc Tab per spostarti, Invio per scegliere. Con il controller: indice indietro, medio avanti, anulare scegli, mignolo rileggi.", "Tab and Shift Tab to move, Enter to choose. On the controller: index finger back, middle finger forward, ring finger choose, little finger read again.") :
            Page == "settings" ? GameLanguage.T("Impostazioni di ", "Settings for ") + m_Profile.name + GameLanguage.T(". Risposte Sì No a voce ", ". Spoken Yes No answers ") + (m_Profile.voiceAnswers ? GameLanguage.T("attive.", "on.") : GameLanguage.T("disattivate.", "off.")) + GameLanguage.T(" Testo ", " Text ") + (LargeText ? GameLanguage.T("più grande.", "larger.") : GameLanguage.T("normale.", "normal.")) + GameLanguage.T(" Aspetto ", " Appearance ") + MenuTheme.Label(m_Theme.Choice).ToLowerInvariant() + "." + GameLanguage.T(" Difficoltà ", " Difficulty ") + DifficultyLabel(m_Profile.dynamics.difficulty).ToLowerInvariant() + GameLanguage.T(". Vento ", ". Wind ") + (m_Profile.dynamics.windMotion ? GameLanguage.T("che gira.", "moving.") : GameLanguage.T("fermo.", "still.")) +
            GameLanguage.T(" Controller ", " Controller ") + m_ControllerStatus.text + ". " + m_ControllerHint.text + GameLanguage.T(" Microfono ", " Microphone ") + m_MicrophoneStatus.text + ". " +
            m_MicrophoneHint.text + GameLanguage.T(" Collega le cuffie al PC con cavo o Bluetooth. Torna indietro riapre la scelta degli strumenti.", " Connect headphones to the computer by cable or Bluetooth. Go back reopens instrument selection.") :
            GameLanguage.T("Il percorso di ", "The journey of ") + m_Profile.name + GameLanguage.T(". Sbuffo e la canzone rubata. ", ". Puff and the Stolen Song. ") + m_Profile.chapters.Count(c => c.completed) + GameLanguage.T(" capitoli completati. Riprendi dalla pausa continua dal punto esatto; Riparti dalla scena ricomincia la scena salvata. Scegli uno strumento. Tab per spostarti, Invio per scegliere.", " chapters completed. Resume playing continues where you left off. Restart scene starts the saved scene again. Choose an instrument. Tab to move, Enter to choose.");
        private static VisualElement Element(VisualElement parent, string classes)
        {
            var element = new VisualElement();
            foreach (string c in classes.Split(' ')) element.AddToClassList(c);
            parent.Add(element); return element;
        }
        private Label Text(VisualElement parent, string text, string classes, AccessibilityRole role = AccessibilityRole.StaticText, string spoken = null)
        {
            var label = new Label(text);
            foreach (string c in classes.Split(' ')) label.AddToClassList(c);
            parent.Add(label);
            m_Accessibility.Add(label, spoken ?? text, role);
            return label;
        }
        // Visual-only text inside a control whose spoken label already says it.
        private static Label Decor(string text, string classes)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList(classes);
            return label;
        }
        private Button Button(VisualElement parent, string text, Action action, string classes, string name, string spokenLabel = null)
        {
            var button = new Button(action) { text = text, name = name };
            foreach (string c in classes.Split(' ')) button.AddToClassList(c);
            parent.Add(button); m_MenuButtons.Add(button);
            button.RegisterCallback<FocusInEvent>(_ => m_ControllerIndex = m_MenuButtons.IndexOf(button));
            m_Accessibility.Add(button, spokenLabel ?? text, AccessibilityRole.Button, action);
            return button;
        }
    }
}
