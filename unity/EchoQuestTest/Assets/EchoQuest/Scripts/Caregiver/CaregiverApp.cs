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
        private string IntroTitle() => "La storia è\nnelle tue <color=" + (m_Theme.Light ? "#7B55A0" : "#F6A26B") + ">mani.</color>";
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
                    m_Accessibility?.Announce(m_Motion.Reduced ? "Movimenti decorativi ridotti." : "Animazioni delicate attive.", true);
                }
                if (kb.f2Key.wasPressedThisFrame)
                {
                    m_Speech.Enabled = !m_Speech.Enabled;
                    m_Speech.Stop();
                    m_Speech.Speak(m_Speech.Enabled ? "Guida vocale attiva. Tab per spostarti, Invio per scegliere. F3 per rileggere la schermata."
                        : "Guida vocale spenta. F2 per riaccenderla.", true);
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
            Notify("Modalità sviluppo: i comandi di debug non modificano i progressi dei bambini.");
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
                var back = Button(header, "Torna indietro", ShowHome, "secondary", "back-to-story",
                    "Torna indietro alla scelta degli strumenti e metti in pausa il gioco");
                back.tooltip = "Metti in pausa e torna alla scelta degli strumenti.";
            }
            // Without a chosen profile there is only one page, so no navigation.
            else if (m_Profile != null && Page != "setup")
            {
                var nav = Element(header, "navigation");
                Tab(nav, "Profili", "profiles", ShowProfiles);
                Tab(nav, "La storia", "home", ShowHome);
                Tab(nav, "Impostazioni", "settings", ShowSettings);
            }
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
            m_SavedToast = Text(Root, "Preferenze salvate.", "saved-toast");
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
                string feedback = m_AnnounceSavedToast && Time.realtimeSinceStartupAsDouble < m_SavedToastUntil ? "Preferenze salvate."
                    : string.IsNullOrEmpty(m_Notice) ? null : m_Notice;
                m_AnnounceSavedToast = false;
                if (focusName != null) m_Accessibility.Focus(Root.Q<VisualElement>(focusName), feedback);
                else if (m_Speech.Enabled || m_Accessibility.NativeReader)
                    m_Accessibility.Announce((feedback == null ? "" : feedback + " ") + ScreenDescription());
                else if (!m_HintGiven)
                {
                    // One short spoken hint per session, so a caregiver who cannot see the screen finds the guide.
                    m_HintGiven = true;
                    m_Speech.Speak("EchoQuest. Premi F2 per la guida vocale.", true);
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
            Text(copy, "IN ASCOLTO" + (m_Profile != null ? " · " + m_Profile.name.ToUpperInvariant() : ""), "eyebrow");
            Text(copy, chapter?.title ?? "La storia", "intro-title");
            m_SectionLabel = Text(copy, SectionText(), "playing-section");
            var notes = MenuDecor.Decorative(copy, "notes playing-notes");
            MenuDecor.Note(notes, "Re", "note-re");
            MenuDecor.Note(notes, "Fa", "note-fa cream");
            MenuDecor.Note(notes, "Do", "note-do");
            MenuDecor.Note(notes, "La", "note-la cream");

            var navigation = Element(layout, "scene-navigation");
            var cards = Element(navigation, "scene-cards");
            m_SceneCards.Clear();
            if (chapter == null) return;
            for (int i = 0; i < chapter.sections.Length; i++)
            {
                var section = chapter.sections[i];
                var button = Button(cards, "", () => StorySession.GoToSection(section.id),
                    "scene-card", "scene-" + section.id, section.title);
                bool bookend = i == 0 || i == chapter.sections.Length - 1;
                button.Add(Decor(bookend ? section.title : i.ToString("00"),
                    "scene-card-number" + (bookend ? " scene-card-bookend" : "")));
                button.Add(Decor("", "scene-card-state"));
                m_SceneCards.Add(button);
            }
            var controls = Element(navigation, "scene-controls");
            var automaticCopy = MenuDecor.Decorative(controls, "automatic-copy");
            automaticCopy.Add(Decor("Continua la storia", "automatic-title"));
            m_AutomaticState = Decor("", "automatic-state");
            automaticCopy.Add(m_AutomaticState);
            m_Automatic = Button(controls, "", ToggleAutomaticAdvance, "automatic-toggle", "auto-advance",
                "Continua la storia automaticamente alla prossima scena dopo cinque secondi");
            m_AutomaticIcon = new MenuDecor.ClockIcon();
            m_Automatic.Add(m_AutomaticIcon);
            RefreshAutomaticAdvance();
            var boundary = Element(navigation, "scene-boundary");
            m_TransitionLabel = Text(boundary, "", "scene-transition");
            m_TransitionLabel.name = "scene-transition";
            m_StayHere = Button(boundary, "Resta qui", () => StorySession.Transition.Cancel(), "text-button", "stay-here");
            m_Conclude = Button(navigation, "Termina capitolo", () => StorySession.NextSection(), "secondary", "conclude-chapter");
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
            m_Automatic.tooltip = "Continua la storia in automatico: " + (active ? "attivo" : "disattivato");
            m_AutomaticState.text = active ? "Alla prossima scena dopo 5 secondi" : "Scegli tu quando continuare";
            m_AutomaticIcon.MarkDirtyRepaint();
            m_Accessibility.Toggle(m_Automatic, active, active ? "Attivo" : "Disattivato");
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
            return index >= 0 ? StorySession.Chapter.sections[index].title : "";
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
            string title = chapter.sections[index].title;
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
                string state = current && !StorySession.Transition.AtEnd ? "In ascolto" : completed ? "Completata" : available ? "Disponibile" : "Da sbloccare";
                var card = m_SceneCards[i];
                card.EnableInClassList("current", current);
                card.EnableInClassList("complete", completed);
                card.Q<Label>(className: "scene-card-state").text = state;
                m_Accessibility.SetEnabled(card, available);
                m_Accessibility.SetSelected(card, current);
                m_Accessibility.UpdateText(card, entry.title + ", " + state);
            }
            var transition = StorySession.Transition;
            bool last = index == chapter.sections.Length - 1;
            m_Conclude.style.display = last && transition.AtEnd ? DisplayStyle.Flex : DisplayStyle.None;
            m_Accessibility.UpdateText(m_Conclude, "Termina capitolo", last && transition.AtEnd);
            string message = !transition.AtEnd ? "" : transition.Counting ?
                (last ? "Conclusione tra " : "Prossima scena tra ") + Mathf.CeilToInt(transition.Remaining) + " secondi" :
                "Scena completata. Prosegui quando vuoi.";
            if (m_TransitionLabel.text != message)
            {
                m_TransitionLabel.text = message;
                m_Accessibility.UpdateText(m_TransitionLabel, message, message.Length > 0);
            }
            m_StayHere.style.display = transition.AtEnd ? DisplayStyle.Flex : DisplayStyle.None;
            m_Accessibility.UpdateText(m_StayHere, "Resta qui: ferma il passaggio automatico", transition.AtEnd);
            if (transition.AtEnd && m_LastBoundary != chapter.sections[index].id)
            {
                m_LastBoundary = chapter.sections[index].id;
                m_Accessibility.Announce(title + " completata. " + message + ". Puoi fermare il passaggio con Resta qui.");
            }
            else if (!transition.AtEnd) m_LastBoundary = "";
        }
        private void Tab(VisualElement nav, string text, string page, Action show)
        {
            // The current tab stays put: re-rendering would wipe what is being typed.
            Button(nav, text, () => { if (Page != page) show(); }, "nav-button" + (Page == page ? " current" : ""), page + "-tab",
                text + (Page == page ? ", pagina attuale" : ""));
        }
        private string KeyboardHelp() => Page == "playing" ?
            "Tab: scene e controlli · Invio: scegli · Esc: pausa e menu · F2: guida vocale " +
            (m_Speech.Enabled ? "attiva" : "spenta") + " · F4: riduci movimento" :
            "Tab: sposta il focus   ·   Invio: scegli   ·   Esc: pausa / riprendi   ·   F2: guida vocale " +
            (m_Speech.Enabled ? "attiva" : "spenta") + "   ·   F3: rileggi   ·   F4: riduci movimento";
        private void RenderProfiles(VisualElement parent)
        {
            var layout = Element(parent, "profile-layout");
            var intro = Element(layout, "intro");
            m_IntroTitle = Text(intro, IntroTitle(), "intro-title", AccessibilityRole.Header, "La storia è nelle tue mani.");
            Text(intro, "Ascolta. Scegli. Suona.", "intro-copy");
            var notes = MenuDecor.Decorative(intro, "notes");
            MenuDecor.Note(notes, "Re", "note-re");
            MenuDecor.Note(notes, "Fa", "note-fa cream");
            MenuDecor.Note(notes, "Do", "note-do");
            MenuDecor.Note(notes, "La", "note-la cream");
            var panel = Element(layout, "profile-panel");
            Text(panel, "Chi gioca oggi?", "page-title", AccessibilityRole.Header);
            var profiles = Store.Profiles.ToArray();
            var list = Element(panel, "profile-list" + (profiles.Length == 1 ? " single-profile" : ""));
            foreach (var profile in profiles)
            {
                var row = Element(list, "profile-row");
                string completed = $"{profile.chapters.Count(c => c.completed)} di {StoryCatalog.Chapters.Count()} capitoli completati";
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
                Text(panel, Store.Profiles.Count == ProfileStore.MaxProfiles ? "4 profili su 4"
                    : "Limite di 4 profili raggiunto.", "profile-limit");
                return;
            }
            var form = Element(panel, "profile-form");
            Text(form, "Nuovo profilo", "section-title", AccessibilityRole.Header);
            var createRow = Element(form, "profile-create");
            var field = new TextField("Nome o soprannome") { name = "profile-name", maxLength = 40, value = m_ProfileNameDraft };
            field.AddToClassList("name-input"); createRow.Add(field);
            m_Accessibility.Add(field, "Nome o soprannome del nuovo profilo", AccessibilityRole.TextField);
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
                { Notify(e is ArgumentException || e is InvalidOperationException ? e.Message : "Non riesco a creare il profilo. Controlla l'accesso alla cartella dei salvataggi."); field.Focus(); }
            }
            field.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Create(); e.StopPropagation(); } });
            Button(createRow, "Crea profilo", Create, "primary", "create-profile");
        }
        private void RenderHome(VisualElement parent)
        {
            Text(parent, "LA STORIA DI " + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, "Una nota. Poi un’orchestra.", "page-title", AccessibilityRole.Header);
            var hero = Element(parent, "story-hero");
            var info = Element(hero, "hero-copy");
            var story = StoryCatalog.Stories[0];
            Text(info, story.title, "story-title", AccessibilityRole.Header);
            Text(info, story.description, "hero-description");
            int count = m_Profile.chapters.Count(c => c.completed);
            var meter = MenuDecor.Decorative(info, "meter");
            foreach (var chapter in story.chapters)
                MenuDecor.Decorative(meter, "meter-step" + (m_Profile.Completed(chapter.id) ? " done" : ""));
            Text(info, $"{count} di {story.chapters.Length} capitoli completati", "hero-progress");
            var last = StoryCatalog.Find(m_Profile.lastChapter);
            if (CanResume)
            {
                Text(info, "In pausa · " + StorySession.Chapter.title, "body-copy");
                Button(hero, "Riprendi dalla pausa", ResumeSession, "primary", "continue");
            }
            else if (last != null && m_Profile.Progress(last.id)?.section.Length > 0)
            {
                var section = last.sections.FirstOrDefault(s => s.id == m_Profile.Progress(last.id).section);
                Text(info, "Dall’inizio di " + (section?.title ?? "scena salvata") + " · " + last.title, "body-copy");
                Button(hero, "Riparti dalla scena", () => StartChapter(last, false), "primary", "continue",
                    "Riparti dall'inizio di " + (section?.title ?? "scena salvata") + ", " + last.title);
            }
            else
            {
                var next = story.chapters.FirstOrDefault(c => m_Profile.Available(c) && !m_Profile.Completed(c.id)) ?? story.chapters[0];
                Button(hero, count == 0 ? "Inizia dal pianoforte" : "Vai · " + next.title, () => StartChapter(next, true), "primary", "continue");
            }
            Text(parent, "Scegli uno strumento", "section-title", AccessibilityRole.Header);
            Text(parent, "Le scene salvate ripartono dall’inizio. Puoi riascoltare i capitoli completati.", "body-copy");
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
                    Text(parent, "Quale suoni per primo?", "branch-caption");
                    container = Element(parent, "chapter-group");
                }
                foreach (var chapter in group) ChapterCard(container, chapter, group.Key);
            }
            if (!Store.CanSave(m_Profile)) Text(parent, "Profilo recuperato in sola lettura: ripristina i file di salvataggio prima di giocare.", "notice");
        }
        private void ChapterCard(VisualElement parent, ChapterDefinition chapter, int stepNumber)
        {
            {
                string rowState = m_Profile.Completed(chapter.id) ? " complete" : m_Profile.Available(chapter) ? " open" : " locked";
                var row = Element(parent, "chapter-row" + rowState);
                var number = Element(row, "chapter-number");
                Text(number, stepNumber.ToString("00"), "chapter-number-text", AccessibilityRole.StaticText, "Tappa " + stepNumber);
                var details = Element(row, "chapter-details");
                Text(details, chapter.title, "chapter-title", AccessibilityRole.Header);
                string state = m_Profile.State(chapter);
                Text(details, state, "chapter-state" + (m_Profile.Completed(chapter.id) ? " complete" : ""));
                if (!m_Profile.Available(chapter))
                {
                    string needed = string.Join(" e ", chapter.requires.Where(id => !m_Profile.Completed(id)).Select(id => StoryCatalog.Find(id).title));
                    Text(details, "Completa prima: " + needed + ".", "body-copy");
                }
                else
                {
                    var actions = Element(row, "chapter-actions");
                    var progress = m_Profile.Progress(chapter.id);
                    bool inProgress = progress != null && !string.IsNullOrEmpty(progress.section);
                    if (inProgress)
                    {
                        var section = chapter.sections.FirstOrDefault(s => s.id == progress.section);
                        Text(details, "Scena salvata: " + (section?.title ?? "inizio capitolo"), "body-copy");
                        Button(actions, "Riparti dalla scena", () => StartChapter(chapter, false), "secondary", "resume-" + chapter.id,
                            "Riparti dall'inizio di " + (section?.title ?? "scena salvata") + ", " + chapter.title);
                    }
                    Button(actions, m_Profile.Completed(chapter.id) ? "Rigioca" : inProgress ? "Ricomincia" : "Inizia",
                        () => StartChapter(chapter, true), "secondary", "start-" + chapter.id,
                        (m_Profile.Completed(chapter.id) ? "Rigioca " : inProgress ? "Ricomincia " : "Inizia ") + chapter.title);
                }
            }
        }
        private void RenderSettings(VisualElement parent)
        {
            parent.AddToClassList("settings-content");
            Text(parent, "IL PROFILO DI " + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, "Impostazioni", "page-title", AccessibilityRole.Header);
            var row = Element(parent, "setting-row");
            var copy = Element(row, "setting-copy");
            Text(copy, VoiceQuestion, "chapter-title", AccessibilityRole.Header);
            Text(copy, VoiceExplanation, "body-copy");
            var toggle = Button(row, m_Profile.voiceAnswers ? "Attive" : "Disattivate", () =>
            {
                SetVoiceAnswers(!m_Profile.voiceAnswers);
                SavePreferences(); Render("voice-toggle");
            }, "switch" + (m_Profile.voiceAnswers ? " on" : ""), "voice-toggle", VoiceQuestion);
            m_Accessibility.Toggle(toggle, m_Profile.voiceAnswers, m_Profile.voiceAnswers ? "Attive" : "Disattivate");
            var textRow = Element(parent, "setting-row");
            var textCopy = Element(textRow, "setting-copy");
            Text(textCopy, TextQuestion, "chapter-title", AccessibilityRole.Header);
            Text(textCopy, TextExplanation, "body-copy");
            var textToggle = Button(textRow, LargeText ? "Più grande" : "Normale", () =>
            {
                m_Profile.largeText = !m_Profile.largeText;
                SavePreferences(); Render("text-size");
            }, "switch" + (LargeText ? " on" : ""), "text-size", TextQuestion);
            m_Accessibility.Toggle(textToggle, LargeText, LargeText ? "Più grande" : "Normale");
            var motionRow = Element(parent, "setting-row");
            var motionCopy = Element(motionRow, "setting-copy");
            Text(motionCopy, "Riduci movimento", "chapter-title", AccessibilityRole.Header);
            Text(motionCopy, "Ferma l'oscillazione delle note e gli effetti di movimento dei pulsanti. La preferenza del sistema viene sempre rispettata. Questa scelta vale per il computer.", "body-copy");
            var motionToggle = Button(motionRow, m_Motion.UserReduced ? "Attivo" : "Segui il sistema", () =>
            {
                ToggleReducedMotion(); Render("motion-toggle");
            }, "switch" + (m_Motion.UserReduced ? " on" : ""), "motion-toggle", "Riduci movimento su questo computer");
            m_Accessibility.Toggle(motionToggle, m_Motion.UserReduced, m_Motion.UserReduced ? "Attivo" : "Segui il sistema");
            var themeRow = Element(parent, "setting-row");
            var themeCopy = Element(themeRow, "setting-copy");
            Text(themeCopy, "Aspetto", "chapter-title", AccessibilityRole.Header);
            Text(themeCopy, "Chiaro o scuro. Sistema segue l'impostazione del computer. Questa scelta vale per il computer.", "body-copy");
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
                }, "choice" + (chosen ? " selected" : ""), name, "Aspetto: " + label);
                m_Accessibility.Toggle(button, chosen, chosen ? "Scelto" : "");
            }
            var levelRow = Element(parent, "setting-row");
            var levelCopy = Element(levelRow, "setting-copy");
            Text(levelCopy, "Difficoltà delle sfide musicali", "chapter-title", AccessibilityRole.Header);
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
                }, "choice" + (chosen ? " selected" : ""), name, "Difficoltà: " + label);
                m_Accessibility.Toggle(button, chosen, chosen ? "Scelto" : "");
            }
            var windRow = Element(parent, "setting-row");
            var windCopy = Element(windRow, "setting-copy");
            Text(windCopy, "Vento che gira attorno", "chapter-title", AccessibilityRole.Header);
            Text(windCopy, "In cuffia il vento si sposta attorno al bambino, anche dietro. Spegnilo se il movimento confonde o dà fastidio: il vento resta fermo e udibile.", "body-copy");
            bool wind = m_Profile.dynamics.windMotion;
            var windToggle = Button(windRow, wind ? "Attivo" : "Fermo", () =>
            {
                m_Profile.dynamics.windMotion = !m_Profile.dynamics.windMotion;
                SaveStoryPreference(); Render("wind-motion");
            }, "switch" + (wind ? " on" : ""), "wind-motion", "Vento che gira attorno in cuffia");
            m_Accessibility.Toggle(windToggle, wind, wind ? "Attivo" : "Fermo");
            var advanceRow = Element(parent, "setting-row");
            var advanceCopy = Element(advanceRow, "setting-copy");
            Text(advanceCopy, "Passaggio automatico", "chapter-title", AccessibilityRole.Header);
            Text(advanceCopy, "Dopo una scena completata, passa alla successiva in 5 secondi. Puoi fermare il conto alla rovescia con Resta qui.", "body-copy");
            var advanceToggle = Button(advanceRow, m_Profile.autoAdvance ? "Attivo" : "Disattivato", () =>
            {
                m_Profile.autoAdvance = !m_Profile.autoAdvance;
                StorySession.Transition.Cancel();
                SavePreferences(); Render("auto-advance-setting");
            }, "switch" + (m_Profile.autoAdvance ? " on" : ""), "auto-advance-setting", "Continua la storia automaticamente alla prossima scena dopo cinque secondi");
            m_Accessibility.Toggle(advanceToggle, m_Profile.autoAdvance, m_Profile.autoAdvance ? "Attivo" : "Disattivato");
            var end = Element(parent, "settings-end");
            DeviceInfo(end);
            var actions = Element(end, "settings-return");
            var returnCopy = Element(actions, "settings-return-copy");
            bool savedScene = !string.IsNullOrEmpty(m_Profile.lastChapter) &&
                !string.IsNullOrEmpty(m_Profile.Progress(m_Profile.lastChapter)?.section);
            Text(returnCopy, CanResume ? "Gioco in pausa" : savedScene ? "Riparti dalla scena" : "Scegli uno strumento",
                "settings-return-title", AccessibilityRole.Header);
            Text(returnCopy, CanResume ? "Dal menu puoi riprendere dal punto in cui eri."
                : savedScene ? "La scena salvata ricomincia dall’inizio." : "Scegli un capitolo da iniziare o rigiocare.", "body-copy");
            Button(actions, "Torna indietro", ShowHome, "primary", "back-home", "Torna indietro alla scelta degli strumenti");
        }

        private static string DifficultyLabel(ChallengeDifficulty level) =>
            level == ChallengeDifficulty.Guided ? "Guidata" : level == ChallengeDifficulty.Challenge ? "Sfida" : "Standard";
        private static string DifficultyExplanation(ChallengeDifficulty level) =>
            (level == ChallengeDifficulty.Guided ? "Guidata: il Maestro fa sentire la frase due volte prima della risposta, anche nei turni a memoria."
            : level == ChallengeDifficulty.Challenge ? "Sfida: la frase si sente una volta; nei turni a memoria il primo tentativo è senza esempio."
            : "Standard: gli esercizi come sono stati scritti.") +
            " Vale per i giochi a eco; la prova in corso finisce con le regole con cui è iniziata.";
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
                    button.text = m_Motion.UserReduced ? "Attivo" : "Segui il sistema";
                    button.EnableInClassList("on", m_Motion.UserReduced);
                    m_Accessibility.Toggle(button, m_Motion.UserReduced, button.text);
                }
            }
        }
        private const string VoiceQuestion = "Risposte Sì/No a voce";
        private const string VoiceExplanation = "Il bambino può dire sì o no nelle domande. I pulsanti restano sempre disponibili; la narrazione continua anche con questa opzione spenta.";
        private const string TextQuestion = "Testo più grande";
        private const string TextExplanation = "Ingrandisce le scritte di questo menu per chi lo legge.";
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
            Text(parent, "NUOVO PROFILO", "eyebrow");
            Text(parent, "Due domande per " + m_Profile.name + ".", "page-title", AccessibilityRole.Header);
            Text(parent, "Potrai cambiare queste scelte quando vuoi nelle Impostazioni.", "lead");
            Question(parent, "setup-voice", VoiceQuestion, VoiceExplanation, m_Profile.voiceAnswers, SetVoiceAnswers);
            Question(parent, "setup-text", TextQuestion, TextExplanation, m_Profile.largeText, v => m_Profile.largeText = v);
            var actions = Element(parent, "settings-actions");
            Button(actions, "Inizia il percorso", () => { SaveQuietly(); ShowHome(); }, "primary", "setup-done");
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
                string text = option ? "Sì" : "No";
                var button = Button(choices, text, () => { set(option); SaveQuietly(); Render(name + (option ? "-yes" : "-no")); },
                    "choice" + (chosen ? " selected" : ""), name + (option ? "-yes" : "-no"), question + ": " + text);
                m_Accessibility.Toggle(button, chosen, chosen ? "Scelto" : "");
            }
        }
        private void SaveQuietly()
        {
            try { Store.Save(m_Profile); }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { HideSavedToast(); m_Notice = "Scelta applicata, ma non salvata. Controlla l'accesso alla cartella dei salvataggi."; }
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
                m_Notice = "Preferenza applicata in memoria, ma non salvata. Controlla l'accesso alla cartella dei salvataggi e riprova.";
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
            Text(info, "Dispositivi", "section-title", AccessibilityRole.Header);
            DeviceRow(info, "Controller", "controller", out m_ControllerStatus, out m_ControllerHint);
            DeviceRow(info, "Microfono", "microphone", out m_MicrophoneStatus, out m_MicrophoneHint);
            DeviceRow(info, "Cuffie", "headphones", out var audioStatus, out var audioHint);
            DeviceText(audioStatus, "Collegale al PC");
            DeviceText(audioHint, "Puoi usare il cavo o il Bluetooth.");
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
            DeviceText(m_ControllerStatus, connected ? "Collegato" : "Non collegato");
            DeviceText(m_ControllerHint, connected ? "" : "Abbinalo nelle impostazioni Bluetooth del PC. Puoi usare anche la tastiera.");
            string status, hint;
            if (!m_Profile.voiceAnswers)
            {
                status = "Non in uso";
                hint = "Le risposte a voce sono disattivate per questo profilo.";
            }
            else if (Microphone.devices.Length == 0)
            {
                status = "Non rilevato";
                hint = "Collega un microfono oppure usa i pulsanti.";
            }
            else
            {
                var speech = FindAnyObjectByType<VoiceAnswers>();
                bool unavailable = speech != null && speech.Problem.Length > 0;
                status = unavailable ? "Non disponibile" : "Disponibile";
                hint = unavailable ? "Le risposte a voce non sono disponibili. Usa i pulsanti."
                    : "L’ascolto si attiva solo nelle domande Sì/No.";
            }
            DeviceText(m_MicrophoneStatus, status);
            DeviceText(m_MicrophoneHint, hint);
        }
        private string ScreenDescription() => Page == "playing" ?
            (StorySession.Chapter?.title ?? "La storia") + ". " + SectionText() + ". Torna indietro riapre la scelta degli strumenti e mette in pausa il gioco. Tab per scegliere le scene disponibili e il passaggio automatico. Esc per il menu in pausa." :
            Page == "setup" ?
            "Nuovo profilo " + m_Profile.name + ". Due domande: risposte sì no a voce, e testo più grande. Si possono cambiare dopo nelle Impostazioni. Tab per spostarti, Invio per scegliere." :
            Page == "profiles" ?
            "EchoQuest. Chi gioca oggi? " + (Store.Profiles.Count < ProfileStore.MaxProfiles
                ? "Scegli un profilo o scrivi un nome per crearne uno. " : "Scegli un profilo. Il limite di quattro profili è raggiunto. ") +
            "Tab e Maiusc Tab per spostarti, Invio per scegliere. Con il controller: indice indietro, medio avanti, anulare scegli, mignolo rileggi." :
            Page == "settings" ? "Impostazioni di " + m_Profile.name + ". Risposte Sì No a voce " + (m_Profile.voiceAnswers ? "attive." : "disattivate.") + " Testo " + (LargeText ? "più grande." : "normale.") + " Aspetto " + MenuTheme.Label(m_Theme.Choice).ToLowerInvariant() + "." + " Difficoltà " + DifficultyLabel(m_Profile.dynamics.difficulty).ToLowerInvariant() + ". Vento " + (m_Profile.dynamics.windMotion ? "che gira." : "fermo.") +
            " Controller " + m_ControllerStatus.text + ". " + m_ControllerHint.text + " Microfono " + m_MicrophoneStatus.text + ". " +
            m_MicrophoneHint.text + " Collega le cuffie al PC con cavo o Bluetooth. Torna indietro riapre la scelta degli strumenti." :
            "Il percorso di " + m_Profile.name + ". Sbuffo e la canzone rubata. " + m_Profile.chapters.Count(c => c.completed) + " capitoli completati. Riprendi dalla pausa continua dal punto esatto; Riparti dalla scena ricomincia la scena salvata. Scegli uno strumento. Tab per spostarti, Invio per scegliere.";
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
