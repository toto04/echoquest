// RunModels in Unity; await RunRuntime in Play mode. All test profiles and clips are temporary.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.UIElements;

public static class LanguageChecks
{
    static int checks;
    static void Check(bool value, string message)
    { if (!value) throw new Exception(message); checks++; }

    public static string RunModels()
    {
        checks = 0;
        var previous = GameLanguage.Current;
        try
        {
            Check(StoryInteractionRules.YesNoFromSpeech("yes", "yes", true) == StoryInteractionRules.Yes, "English yes");
            Check(StoryInteractionRules.YesNoFromSpeech("no no", "no no", true) == StoryInteractionRules.No, "English repeated no");
            foreach (string value in new[] { "sì", "si", "maybe", "yes please", "[unk]", "", "yes no" })
                Check(StoryInteractionRules.YesNoFromSpeech("yes", value, true) == 0, "reject English unrelated speech: " + value);
            Check(StoryInteractionRules.YesNoFromSpeech("yes", "no", true) == 0, "English recognizers must agree");
            Check(StoryInteractionRules.YesNoFromSpeech("sì", "se") == StoryInteractionRules.Yes, "Italian recognition preserved");
            Check(StoryInteractionRules.YesNoFromSpeech("yes", "yes") == 0, "Italian rejects English yes");
            Check(VoiceAnswers.ModelFolderFor(true) != VoiceAnswers.ModelFolderFor(false), "models are separate");
            foreach (var language in new[] { Language.Italian, Language.English })
            {
                GameLanguage.Current = language;
                foreach (var chapter in StoryCatalog.Chapters)
                {
                    Check(!string.IsNullOrEmpty(chapter.Title) && !string.IsNullOrEmpty(chapter.Description), "chapter copy " + chapter.id);
                    Check(chapter.sections.All(s => !string.IsNullOrEmpty(s.Title)), "section titles " + chapter.id);
                    var path = "Assets/EchoQuest/Story/Script/" + chapter.sequence + ".csv";
                    foreach (var item in StoryData.ParseSequence(File.ReadAllText(path)).Where(i => i.Kind == StoryItemKind.Voice))
                        Check(!item.Text.StartsWith("[Missing English"), "translation coverage " + item.Id);
                }
            }
            Check(StoryCatalog.Find("piano").Title == "The piano", "English chapter name");
            GameLanguage.Current = Language.Italian;
            Check(StoryCatalog.Find("piano").Title == "Il pianoforte", "same catalog switches back");
            return "Language models and copy: " + checks + " checks passed";
        }
        finally { GameLanguage.Current = previous; }
    }

    public static string RunAudioCoverage()
    {
        checks = 0;
        var previous = GameLanguage.Current;
        try
        {
            foreach (var language in new[] { Language.Italian, Language.English })
            {
                GameLanguage.Current = language;
                foreach (string speaker in new[] { "maestro", "narratore", "vento" })
                    Check(StoryPlayer.LocalizedResource("VoiceAnswers", "eq_ripeti_"+speaker) != null, "repeat prompt " + language + speaker);
                foreach (string level in new[] { "Guided", "Standard", "Challenge", "MemoryChallenge" })
                    Check(StoryPlayer.LocalizedResource("StoryDynamics", "difficulty_"+level) != null, "difficulty prompt " + language + level);
                foreach (var chapter in StoryCatalog.Chapters)
                {
                    var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(chapter.ScenePath());
                    var player = scene.GetRootGameObjects().SelectMany(go => go.GetComponentsInChildren<StoryPlayer>()).Single();
                    Check(player.clips.Length > 0 && player.englishClips.Length > 400, "separate scene references " + chapter.id);
                    var flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var staging = StoryData.ParseStaging(player.staging.text);
                    typeof(StoryPlayer).GetField("m_Staging", flags).SetValue(player, staging);
                    typeof(StoryPlayer).GetMethod("IndexClips", flags).Invoke(player, null);
                    var voice = typeof(StoryPlayer).GetMethod("InteractionVoiceClips", flags);
                    void Exists(string id)
                    {
                        if (string.IsNullOrEmpty(id)) return;
                        var clips = voice.Invoke(player, new object[] { id }) as System.Collections.ICollection;
                        // This nonverbal Italian placeholder predates localisation (voci CSV: da registrare).
                        if (language == Language.Italian && id == "p00_vent_01" && clips == null)
                        {
                            Debug.Log("Existing Italian placeholder without recording: p00_vent_01 (Ffffffffff...)");
                            return;
                        }
                        Check(clips != null && clips.Count > 0, language + " recording " + id);
                    }
                    Exists(StoryPlayer.RetryYesVoice);
                    foreach (var item in StoryData.ParseSequence(player.sequence.text).Where(i => i.Kind == StoryItemKind.Voice)) Exists(item.Id);
                    foreach (var entry in staging.Values)
                    {
                        if (!string.IsNullOrEmpty(entry.WithoutBreath)) Exists(entry.WithoutBreath);
                        var interaction = entry.Interaction;
                        if (interaction == null) continue;
                        Exists(interaction.Prompt); Exists(interaction.Success); Exists(interaction.Retry); Exists(interaction.RetryQuestion);
                        foreach (var id in interaction.SuccessVoices.Concat(interaction.RetryVoices).Concat(interaction.ContinueVoices).Concat(interaction.DeclineVoices)) Exists(id);
                    }
                }
            }
            return "Bilingual audio coverage: " + checks + " checks passed";
        }
        finally
        {
            GameLanguage.Current = previous;
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        }
    }

    public static async Task<string> RunRuntime()
    {
        checks = 0;
        var previous = GameLanguage.Current;
        var app = CaregiverApp.Instance;
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-language-" + Guid.NewGuid().ToString("N"));
        var originalStore = app.Store;
        var selectedProfile = app.SelectedProfile;
        var speech = typeof(CaregiverApp).GetField("m_Speech", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app) as MenuSpeech;
        bool guide = speech.Enabled;
        GameObject root = null;
        AudioClip italian = null, english = null;
        try
        {
            speech.Enabled = false;
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            app.SelectProfile(store.Create("Language test"));
            app.ShowSettings();
            foreach (var language in new[] { Language.English, Language.Italian })
            {
                var button = app.Root.Q<Button>(language == Language.English ? "language-en" : "language-it");
                Check(button != null, "language control exists");
                using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = button; button.SendEvent(ev); }
                Check(GameLanguage.Current == language, "keyboard/controller submit changes language");
                Check(app.Root.Query<Label>().ToList().Any(l => l.text == (language == Language.English ? "Settings" : "Impostazioni")), "settings text changes");
                Check(app.Root.Q<Button>("back-home").text == (language == Language.English ? "Go back" : "Torna indietro"), "buttons change");
            }
            // A language switch must stop the previous voice and discard its answer window, even while paused.
            root = new GameObject("Language playback regression"); root.SetActive(false);
            var player = root.AddComponent<StoryPlayer>();
            var listener = new GameObject("Test listener"); listener.transform.SetParent(root.transform);
            listener.AddComponent<AudioListener>(); player.listener = listener.transform;
            player.sequence = new TextAsset("sezione,ramo,tipo,id,personaggio,testo,dentro_battuta\np00,,voce,p00_narr_01,NARRATORE,Test,\n");
            player.clips = new[] { italian = AudioClip.Create("p00_narr_01_a", 44100, 1, 44100, false) };
            player.englishClips = new[] { english = AudioClip.Create("p00_narr_01_a", 44100, 1, 44100, false) };
            root.SetActive(true);
            player.Restart();
            await Task.Yield();
            Check(player.Active.Any(s => s.Source.clip == italian), "Italian clip selected");
            if (!player.Paused) player.TogglePause();
            int window = player.VoiceWindow;
            var oldRecognizer = root.GetComponent<VoiceAnswers>();
            GameLanguage.Current = Language.English;
            Check(player.Paused, "switch retains pause");
            Check(player.VoiceWindow > window, "switch invalidates old answers");
            Check(!oldRecognizer.enabled, "old recognizer disabled immediately");
            Check(player.Active.All(s => s.Source.clip != italian || !s.Source.isPlaying), "old Italian audio stopped");
            player.TogglePause();
            var watch = System.Diagnostics.Stopwatch.StartNew();
            while (!player.Active.Any(s => s.Source.clip == english))
            {
                if (watch.Elapsed.TotalSeconds > 5) throw new Exception("English playback did not start");
                await Task.Yield();
            }
            Check(player.Current.Text != "Test" && !player.Current.Text.StartsWith("[Missing"), "narrative text changes too");
            GameLanguage.Current = Language.Italian;
            GameLanguage.Current = Language.English;
            Check(root.GetComponents<VoiceAnswers>().Count(v => v.enabled) == 1, "one active recognizer after rapid switches");
            return "Language runtime: " + checks + " checks passed";
        }
        finally
        {
            if (root != null) UnityEngine.Object.DestroyImmediate(root);
            if (italian != null) UnityEngine.Object.DestroyImmediate(italian);
            if (english != null) UnityEngine.Object.DestroyImmediate(english);
            GameLanguage.Current = previous;
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            if (selectedProfile != null) app.SelectProfile(selectedProfile); else app.ShowProfiles();
            speech.Enabled = guide;
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
