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
        private NoteMotion m_NoteMotion;
        private PlayerProfile m_Profile;
        private bool m_Open, m_WasPaused;
        private bool LargeText => m_Profile?.largeText == true;
        private Label m_Error, m_DeviceLabel, m_KeyboardHelp, m_SectionLabel;
        private ChapterDefinition m_PlayingChapter;
        private bool m_HintGiven;
        private string m_Notice = "", m_LastDevices = "";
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
            if (focused) m_Motion.Refresh(Time.realtimeSinceStartupAsDouble, true);
        }

        private void Update()
        {
            m_Motion.Refresh(Time.realtimeSinceStartupAsDouble);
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
                    if (m_KeyboardHelp != null) m_KeyboardHelp.text = KeyboardHelp();
                }
                if (kb.escapeKey.wasPressedThisFrame)
                {
                    if (!m_Open) ShowHome();
                    else if (CanResume) ResumeSession();
                    else if (Page != "profiles") ShowHome();
                }
                if (m_Open && kb.f3Key.wasPressedThisFrame)
                    m_Accessibility?.Announce(ScreenDescription(), true);
            }
            Root.EnableInClassList("compact", Screen.width < 900);
            if (Page == "playing") UpdatePlaying();
            if (!m_Open) return;
            if (Time.unscaledTime >= m_NextDevices)
            {
                m_NextDevices = Time.unscaledTime + 1;
                string status = DeviceStatus();
                if (status != m_LastDevices && m_DeviceLabel != null)
                {
                    m_LastDevices = status;
                    m_DeviceLabel.text = status;
                    m_Accessibility.UpdateText(m_DeviceLabel, status);
                }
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
            m_ControllerIndex = (m_ControllerIndex + direction + m_MenuButtons.Count) % m_MenuButtons.Count;
            m_MenuButtons[m_ControllerIndex].Focus();
        }
        private bool CanResume => StorySession.Active && StorySession.Player != null && StorySession.Player.Current != null;

        private void Open()
        {
            if (!m_Open)
            {
                var player = FindAnyObjectByType<StoryPlayer>();
                m_WasPaused = player != null && player.Paused;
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
            if (Page == "playing") { Page = "home"; Root.style.display = DisplayStyle.None; }
            Notify("Modalità sviluppo: i comandi di debug non modificano i progressi dei bambini.");
        }
        public void Notify(string message)
        {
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
            if (StorySession.Active && StorySession.Profile != profile) StorySession.Reset();
            m_Profile = profile;
            m_Notice = "";
            ShowHome();
        }
        private void ResumeSession()
        {
            m_Speech.Stop();
            ShowPlaying();
            if (StorySession.Player != null && StorySession.Player.Paused && !m_WasPaused) StorySession.Player.TogglePause();
        }
        public void StartChapter(ChapterDefinition chapter, bool restart)
        {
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
            Root.Clear(); m_MenuButtons.Clear(); m_ControllerIndex = -1;
            Root.styleSheets.Clear();
            var sheet = Resources.Load<StyleSheet>("Caregiver/menu");
            if (sheet != null) Root.styleSheets.Add(sheet);
            Root.AddToClassList("echoquest");
            Root.EnableInClassList("large-text", LargeText);
            Root.EnableInClassList("reduce-motion", m_Motion.Reduced);
            m_Accessibility = new MenuAccessibility(m_Speech);
            Root.Add(new MenuDecor.Waves());
            var header = Element(Root, "header");
            var brand = Element(header, "brand-block");
            MenuDecor.Wordmark(brand);
            m_Accessibility.Add(brand, "EchoQuest", AccessibilityRole.Header);
            // Without a chosen profile there is only one page, so no navigation.
            if (m_Profile != null && Page != "setup" && Page != "playing")
            {
                var nav = Element(header, "navigation");
                Tab(nav, "Profili", "profiles", ShowProfiles);
                Tab(nav, "La storia", "home", ShowHome);
                Tab(nav, "Impostazioni", "settings", ShowSettings);
            }
            var scroll = new ScrollView(ScrollViewMode.Vertical) { name = "page-scroll" };
            scroll.AddToClassList("page-scroll"); Root.Add(scroll);
            var content = Element(scroll, "page");
            if (Page == "profiles") RenderProfiles(content);
            else if (Page == "setup") RenderSetup(content);
            else if (Page == "playing") RenderPlaying(content);
            else if (Page == "settings") RenderSettings(content);
            else RenderHome(content);
            m_Error = Text(content, m_Notice, "notice");
            m_Error.name = "status-message";
            m_Error.style.display = string.IsNullOrEmpty(m_Notice) ? DisplayStyle.None : DisplayStyle.Flex;
            m_Accessibility.UpdateText(m_Error, m_Notice, !string.IsNullOrEmpty(m_Notice));
            var footer = Element(Root, "footer");
            m_KeyboardHelp = Text(footer, KeyboardHelp(), "keyboard-help");
            m_NoteMotion = new NoteMotion(Root);
            if (Page == "playing")
            {
                // Nothing to navigate while the child plays; keep screen readers quiet.
                m_Accessibility.Dispose(); m_Accessibility = null;
                return;
            }
            m_Accessibility.Activate();
            Root.schedule.Execute(() =>
            {
                if (!m_Open) return;
                if (focusName != null) Root.Q<VisualElement>(focusName)?.Focus();
                else if (m_Speech.Enabled || m_Accessibility.NativeReader) m_Accessibility.Announce(ScreenDescription());
                else if (!m_HintGiven)
                {
                    // One short spoken hint per session, so a caregiver who cannot see the screen finds the guide.
                    m_HintGiven = true;
                    m_Speech.Speak("EchoQuest. Premi F2 per la guida vocale.", true);
                }
            }).ExecuteLater(100);
        }
        // The screen shown while a chapter plays: same look as the menu, no controls,
        // no speech. The game keeps all keyboard and controller input; Esc opens the menu.
        private void ShowPlaying()
        {
            m_Open = false;
            Page = "playing";
            Root.style.display = DisplayStyle.Flex;
            Render();
        }
        private void RenderPlaying(VisualElement parent)
        {
            var chapter = StorySession.Chapter;
            m_PlayingChapter = chapter;
            var layout = Element(parent, "playing");
            Text(layout, "IN ASCOLTO" + (m_Profile != null ? " · " + m_Profile.name.ToUpperInvariant() : ""), "eyebrow");
            Text(layout, chapter?.title ?? "La storia", "intro-title");
            m_SectionLabel = Text(layout, SectionText(), "playing-section");
            Text(layout, "La storia suona nelle cuffie. Il bambino gioca con il controller.", "lead");
            var notes = MenuDecor.Decorative(layout, "notes playing-notes");
            MenuDecor.Note(notes, "Re", "note-re");
            MenuDecor.Note(notes, "Fa", "note-fa cream");
            MenuDecor.Note(notes, "Do", "note-do");
            MenuDecor.Note(notes, "La", "note-la cream");
        }
        private string SectionText()
        {
            var chapter = StorySession.Chapter;
            string id = StorySession.Player != null ? StorySession.Player.section : m_Profile?.Progress(chapter?.id ?? "")?.section;
            var section = chapter?.sections.FirstOrDefault(s => s.id == id);
            return section != null ? section.title : "";
        }
        private void UpdatePlaying()
        {
            if (!StorySession.Active) { Page = "home"; Root.style.display = DisplayStyle.None; return; }
            // A finished chapter can launch the next one by itself: follow it.
            if (StorySession.Chapter != m_PlayingChapter) { Render(); return; }
            if (m_SectionLabel != null && Time.frameCount % 30 == 0)
            {
                string text = SectionText();
                if (m_SectionLabel.text != text) m_SectionLabel.text = text;
            }
        }
        private void Tab(VisualElement nav, string text, string page, Action show)
        {
            // The current tab stays put: re-rendering would wipe what is being typed.
            Button(nav, text, () => { if (Page != page) show(); }, "nav-button" + (Page == page ? " current" : ""), page + "-tab",
                text + (Page == page ? ", pagina attuale" : ""));
        }
        private string KeyboardHelp() => Page == "playing" ? "Esc: pausa e menu del caregiver · F4: riduci movimento" :
            "Tab: sposta il focus   ·   Invio: scegli   ·   Esc: pausa / riprendi   ·   F2: guida vocale " +
            (m_Speech.Enabled ? "attiva" : "spenta") + "   ·   F3: rileggi   ·   F4: riduci movimento";
        private void RenderProfiles(VisualElement parent)
        {
            var layout = Element(parent, "profile-layout");
            var intro = Element(layout, "intro");
            Text(intro, "La storia è\nnelle tue <color=#F6A26B>mani.</color>", "intro-title", AccessibilityRole.Header, "La storia è nelle tue mani.");
            Text(intro, "Ascolta. Scegli. Suona.", "intro-copy");
            var notes = MenuDecor.Decorative(intro, "notes");
            MenuDecor.Note(notes, "Re", "note-re");
            MenuDecor.Note(notes, "Fa", "note-fa cream");
            MenuDecor.Note(notes, "Do", "note-do");
            MenuDecor.Note(notes, "La", "note-la cream");
            var panel = Element(layout, "profile-panel");
            Text(panel, "BENVENUTI IN ECHOQUEST", "eyebrow");
            Text(panel, "Chi gioca oggi?", "page-title", AccessibilityRole.Header);
            Text(panel, "Ogni bambino ha il suo percorso. Scegli un profilo o creane uno per iniziare.", "lead");
            if (Store.Profiles.Count == 0) Text(panel, "Il primo viaggio comincia da un nome.", "empty");
            foreach (var profile in Store.Profiles)
            {
                var row = Element(panel, "profile-row");
                string completed = $"{profile.chapters.Count(c => c.completed)} di {StoryCatalog.Chapters.Count()} capitoli completati";
                var button = Button(row, "", () => SelectProfile(profile), "profile-button", "profile-" + profile.id, profile.name + ", " + completed);
                var initial = MenuDecor.Decorative(button, "avatar");
                initial.Add(new Label(profile.name.Substring(0, 1).ToUpperInvariant()) { pickingMode = PickingMode.Ignore });
                var names = MenuDecor.Decorative(button, "profile-copy");
                names.Add(Decor(profile.name, "profile-name-text"));
                names.Add(Decor(completed, "profile-progress"));
            }
            foreach (var problem in Store.Problems) Text(panel, problem, "notice");
            var form = Element(panel, "profile-form");
            Text(form, "Nuovo profilo", "section-title", AccessibilityRole.Header);
            var field = new TextField("Nome o soprannome") { name = "profile-name", maxLength = 40 };
            field.AddToClassList("name-input"); form.Add(field);
            m_Accessibility.Add(field, "Nome o soprannome del nuovo profilo", AccessibilityRole.TextField);
            void Create()
            {
                try { ShowSetup(Store.Create(field.value)); }
                catch (Exception e) when (e is ArgumentException || e is IOException || e is UnauthorizedAccessException)
                { Notify(e is ArgumentException ? e.Message : "Non riesco a creare il profilo. Controlla l'accesso alla cartella dei salvataggi."); field.Focus(); }
            }
            field.RegisterCallback<KeyDownEvent>(e => { if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) { Create(); e.StopPropagation(); } });
            Button(form, "Crea profilo", Create, "primary", "create-profile");
        }
        private void RenderHome(VisualElement parent)
        {
            Text(parent, "IL PERCORSO DI " + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, "La musica ti aspetta.", "page-title", AccessibilityRole.Header);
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
            if (CanResume && StorySession.Profile == m_Profile)
                Button(hero, "Riprendi il gioco", ResumeSession, "primary", "continue");
            else if (last != null && m_Profile.Progress(last.id)?.section.Length > 0)
                Button(hero, "Continua · " + last.title, () => StartChapter(last, false), "primary", "continue");
            else
            {
                var next = story.chapters.FirstOrDefault(c => m_Profile.Available(c) && !m_Profile.Completed(c.id)) ?? story.chapters[0];
                Button(hero, count == 0 ? "Inizia dal pianoforte" : "Vai · " + next.title, () => StartChapter(next, true), "primary", "continue");
            }
            Text(parent, "Scegli uno strumento", "section-title", AccessibilityRole.Header);
            Text(parent, "Puoi riprendere un capitolo o riascoltare quelli completati.", "body-copy");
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
                    Text(parent, "Strade parallele: il bambino sceglie da quale cominciare.", "branch-caption");
                    container = Element(parent, "chapter-group");
                }
                foreach (var chapter in group) ChapterCard(container, chapter, group.Key);
            }
            DeviceInfo(parent);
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
                        Text(details, "Ripresa: " + (section?.title ?? "inizio capitolo"), "body-copy");
                        Button(actions, "Riprendi", () => StartChapter(chapter, false), "secondary", "resume-" + chapter.id, "Riprendi " + chapter.title);
                    }
                    Button(actions, m_Profile.Completed(chapter.id) ? "Rigioca" : inProgress ? "Ricomincia" : "Inizia",
                        () => StartChapter(chapter, true), "secondary", "start-" + chapter.id,
                        (m_Profile.Completed(chapter.id) ? "Rigioca " : inProgress ? "Ricomincia " : "Inizia ") + chapter.title);
                }
            }
        }
        private void RenderSettings(VisualElement parent)
        {
            Text(parent, "IL PROFILO DI " + m_Profile.name.ToUpperInvariant(), "eyebrow");
            Text(parent, "Al suo ritmo.", "page-title", AccessibilityRole.Header);
            Text(parent, "Le preferenze seguono questo profilo. I progressi e gli strumenti sbloccati rimangono al loro posto.", "lead");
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
            DeviceInfo(parent);
            var actions = Element(parent, "settings-actions");
            Button(actions, "Torna alla storia", ShowHome, "primary", "back-home");
            Text(parent, "Durante la gestione il gioco e il microfono sono in pausa. Premi Esc per tornare alla sessione in corso.", "body-copy");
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
            { m_Notice = "Scelta applicata, ma non salvata. Controlla l'accesso alla cartella dei salvataggi."; }
        }
        private void SavePreferences()
        {
            try { Store.Save(m_Profile); m_Notice = "Preferenze salvate."; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            { m_Notice = "Preferenza applicata in memoria, ma non salvata. Controlla l'accesso alla cartella dei salvataggi e riprova."; }
        }
        private void DeviceInfo(VisualElement parent)
        {
            var info = Element(parent, "device-info");
            Text(info, "Pronti per ascoltare", "section-title", AccessibilityRole.Header);
            m_LastDevices = DeviceStatus();
            m_DeviceLabel = Text(info, m_LastDevices, "body-copy");
            Text(info, "Cuffie collegate al PC, con cavo o Bluetooth. Per il controller usa l'abbinamento Bluetooth del computer.", "body-copy");
        }
        private string DeviceStatus()
        {
            string pad = EchoQuestController.current != null ? "Controller EchoQuest collegato." : "Controller non collegato. Puoi usare la tastiera.";
            string mic = m_Profile?.voiceAnswers != true ? "Risposte vocali disattivate." : Microphone.devices.Length == 0 ?
                "Nessun microfono disponibile. Puoi rispondere con i pulsanti." : "Microfono presente. L'ascolto si attiva soltanto nelle domande Sì/No.";
            var speech = FindAnyObjectByType<VoiceAnswers>();
            if (m_Profile?.voiceAnswers == true && speech != null && speech.Problem.Length > 0)
                mic = "Risposte vocali non disponibili in questa sessione. Usa i pulsanti.";
            return pad + "\n" + mic;
        }
        private string ScreenDescription() => Page == "setup" ?
            "Nuovo profilo " + m_Profile.name + ". Due domande: risposte sì no a voce, e testo più grande. Si possono cambiare dopo nelle Impostazioni. Tab per spostarti, Invio per scegliere." :
            Page == "profiles" ?
            "EchoQuest. Chi gioca oggi? Scegli un profilo o scrivi un nome per crearne uno. Tab e Maiusc Tab per spostarti, Invio per scegliere. Con il controller: indice indietro, medio avanti, anulare scegli, mignolo rileggi." :
            Page == "settings" ? "Impostazioni di " + m_Profile.name + ". Risposte Sì No a voce " + (m_Profile.voiceAnswers ? "attive." : "disattivate.") + " Testo " + (LargeText ? "più grande." : "normale.") :
            "Il percorso di " + m_Profile.name + ". Sbuffo e la canzone rubata. " + m_Profile.chapters.Count(c => c.completed) + " capitoli completati. Scegli Continua o uno strumento. Tab per spostarti, Invio per scegliere.";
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
            m_Accessibility.Add(button, spokenLabel ?? text, AccessibilityRole.Button, action);
            return button;
        }
    }
}
