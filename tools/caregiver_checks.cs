// Evaluate in Unity (Play mode for RunRuntime) using script eval --file, followed by
// return CaregiverChecks.RunModels(); or return await CaregiverChecks.RunRuntime();
// All disk writes use a disposable directory, never the child's real profile store.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

public static class CaregiverChecks
{
    static int checks;
    static void Check(bool condition, string label)
    { if (!condition) throw new Exception(label); checks++; }
    static void Throws(Action action, string label)
    {
        bool thrown = false;
        try { action(); } catch (Exception e) when (e is ArgumentException || e is IOException || e is InvalidOperationException) { thrown = true; }
        Check(thrown, label);
    }
    static string Temp() => Path.Combine(Path.GetTempPath(), "echoquest-caregiver-" + Guid.NewGuid().ToString("N"));
    public static string RunModels()
    {
        checks = 0;
        string directory = Temp();
        try
        {
            var store = new ProfileStore(directory); store.Load();
            var a = store.Create("Alex"); var b = store.Create("Alex");
            Check(a.id != b.id && store.Profiles.Count == 2, "same display name, separate identities");
            Throws(() => store.Create("  "), "empty names rejected");
            Throws(() => store.Create(new string('a', 41)), "name length bounded");
            var piano = StoryCatalog.Find("piano"); var drum = StoryCatalog.Find("drum");
            var bell = StoryCatalog.Find("bell"); var flute = StoryCatalog.Find("flute");
            var concert = StoryCatalog.Find("concert");
            Check(a.Available(piano) && !a.Available(drum) && !a.Available(bell), "initial prerequisites");
            a.StartChapter(piano, true);
            Check(!a.Available(drum), "starting does not complete piano");
            var state = new NarrativeState { register = "acuto", nextScene = "C2_00_Prologo", nextFrom = piano.sequence };
            a.Checkpoint("piano", "s05", state);
            state.register = "grave";
            Check(a.Progress("piano").checkpoint.register == "acuto", "checkpoint owns a copy");
            a.voiceAnswers = true; store.Save(a);
            var loaded = new ProfileStore(directory); loaded.Load();
            var resumed = loaded.Profiles.Single(p => p.id == a.id);
            Check(resumed.voiceAnswers && resumed.Progress("piano").section == "s05", "preferences and checkpoint round trip");
            Check(!loaded.Profiles.Single(p => p.id == b.id).voiceAnswers && b.chapters.Count == 0, "profiles isolated");
            a.Complete("piano", new NarrativeState { register = "acuto" });
            Check(a.Available(drum) && a.Available(bell) && !a.Available(flute), "piano unlocks both branches");
            a.StartChapter(drum, true); a.Complete("drum", a.storyState);
            Check(!a.Available(flute), "drum alone does not unlock flute");
            a.StartChapter(bell, true); a.Complete("bell", a.storyState);
            Check(a.Available(flute) && !a.Available(concert), "both branches required");
            a.StartChapter(flute, true); a.Complete("flute", a.storyState);
            Check(a.Available(concert), "flute unlocks concert");
            a.StartChapter(piano, true);
            a.Checkpoint("piano", "s02", new NarrativeState { register = "grave" });
            Check(a.Completed("piano") && a.Available(drum), "interrupted replay keeps completion");
            a.Complete("piano", new NarrativeState { register = "grave" });
            Check(a.storyState.register == "acuto", "replay does not overwrite canonical choice");
            a.StartChapter(piano, false);
            Check(a.Progress("piano").section == "p00", "finished replay starts at beginning");
            Throws(() => b.StartChapter(flute, true), "locked chapter rejected by model");
            store.Save(a); store.Save(a);
            string path = Path.Combine(directory, a.id + ".json");
            Check(File.Exists(path + ".bak"), "previous valid copy kept");
            File.WriteAllText(path, "{broken");
            var recovery = new ProfileStore(directory); recovery.Load();
            Check(recovery.Profiles.Any(p => p.id == a.id) && recovery.Problems.Count == 1, "corruption recovers backup with notice");
            Check(File.ReadAllText(path) == "{broken", "damaged file preserved");
            string future = JsonUtility.ToJson(b).Replace("\"version\":" + b.version, "\"version\":9");
            File.WriteAllText(Path.Combine(directory, b.id + ".json"), future);
            recovery.Load();
            Check(recovery.Problems.Any(p => p.Contains("recente")) && !recovery.Profiles.Any(p => p.id == b.id), "future format preserved without downgrade");
            Check(File.ReadAllText(Path.Combine(directory, b.id + ".json")) == future, "future file untouched");
            string blocked = Path.Combine(directory, "not-a-directory"); File.WriteAllText(blocked, "x");
            Throws(() => new ProfileStore(blocked).Create("Test"), "write failure is observable");
            var capacity = new ProfileStore(Path.Combine(directory, "capacity")); capacity.Load();
            for (int i = 0; i < 4; i++) capacity.Create("Child " + i);
            Check(capacity.Profiles.Count == 4, "four local profiles can be created");
            var beforeLimit = Directory.GetFiles(capacity.DirectoryPath).OrderBy(p => p).ToArray();
            Throws(() => capacity.Create("Fifth child"), "fifth profile is rejected");
            Check(Directory.GetFiles(capacity.DirectoryPath).OrderBy(p => p).SequenceEqual(beforeLimit) && capacity.Profiles.Count == 4,
                "capacity rejection leaves existing files and profiles untouched");
            var legacy = new PlayerProfile { id = Guid.NewGuid().ToString("N"), name = "Existing extra profile" };
            capacity.Save(legacy);
            var legacyLoad = new ProfileStore(capacity.DirectoryPath); legacyLoad.Load();
            Check(legacyLoad.Profiles.Count == 5 && legacyLoad.Profiles.Any(p => p.id == legacy.id), "older extra profiles are loaded without deletion");
            Throws(() => legacyLoad.Create("Another child"), "legacy overflow still prevents new profiles");
            StoryCatalog.Validate(StoryCatalog.Stories.ToArray());
            Check(StoryCatalog.Chapters.Count() == 5, "five chapters from shared catalog");
            foreach (var c in StoryCatalog.Chapters)
                foreach (var s in c.sections)
                    Check(File.Exists(c.ScenePath(s.id)), "scene exists: " + s.scene);
            var invalid = new[] { new StoryDefinition { id = "x", chapters = new[] {
                new ChapterDefinition { id = "a", requires = new[] { "b" }, sections = new[] { new SectionDefinition { id = "a00", scene = "a" } } },
                new ChapterDefinition { id = "b", requires = new[] { "a" }, sections = new[] { new SectionDefinition { id = "b00", scene = "b" } } },
            } } };
            Throws(() => StoryCatalog.Validate(invalid), "catalog rejects prerequisite cycles");
            invalid[0].chapters[0].requires = new[] { "missing" };
            Throws(() => StoryCatalog.Validate(invalid), "catalog rejects unknown prerequisites");
            return "Caregiver model/store/catalog: " + checks + " checks passed";
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
    }
    static async Task Until(Func<bool> condition, string label, int seconds = 12)
    {
        double end = Time.realtimeSinceStartupAsDouble + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble > end) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    {
        int frame = Time.frameCount;
        await Until(() => Time.frameCount > frame + 2, "frames");
    }
    public static async Task<string> RunRuntime()
    {
        checks = 0;
        string directory = Temp();
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        var store = new ProfileStore(directory); store.Load();
        var keyboard = InputSystem.AddDevice<Keyboard>();
        // In the Editor, keys go to the Editor instead of the game whenever the Unity window
        // lacks OS focus, which made the Escape check depend on the active window.
        var inputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        try
        {
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            app.ShowProfiles(); await Frames();
            Check(app.Root.Q<TextField>("profile-name") != null, "first-run name field visible");
            Check(app.Root.Q<Button>("create-profile") != null, "create action reachable");
            var field = app.Root.Q<TextField>("profile-name"); field.value = "Luca";
            using (var ev = NavigationSubmitEvent.GetPooled())
            { ev.target = app.Root.Q<Button>("create-profile"); app.Root.Q<Button>("create-profile").SendEvent(ev); }
            await Frames();
            Check(app.Page == "setup" && app.SelectedProfile.name == "Luca", "new profile opens the setup questions");
            Check(app.Root.Q<Button>("text-size") == null, "text size only in settings");
            var yes = app.Root.Q<Button>("setup-text-yes");
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = yes; yes.SendEvent(ev); }
            await Frames();
            Check(app.SelectedProfile.largeText && app.Root.ClassListContains("large-text"), "setup answer applies large text");
            var done = app.Root.Q<Button>("setup-done");
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = done; done.SendEvent(ev); }
            await Frames();
            Check(app.Page == "home", "setup leads to the story");
            var afterSetup = new ProfileStore(directory); afterSetup.Load();
            Check(afterSetup.Profiles[0].largeText && !afterSetup.Profiles[0].voiceAnswers, "setup answers saved");
            Check(app.Root.Q<Button>("start-piano") != null && app.Root.Q<Button>("start-flute") == null, "locked chapters have no launch action");
            app.ShowSettings(); await Frames();
            var toggle = app.Root.Q<Button>("voice-toggle");
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = toggle; toggle.SendEvent(ev); }
            await Frames();
            Check(app.SelectedProfile.voiceAnswers, "voice preference toggles via keyboard submit");
            var reloaded = new ProfileStore(directory); reloaded.Load();
            Check(reloaded.Profiles[0].voiceAnswers, "voice preference saved by UI");
            app.ShowHome();
            app.StartChapter(StoryCatalog.Find("piano"), true);
            await Until(() => StorySession.Player != null && StorySession.Player.Current != null, "managed story starts", 25);
            var p = StorySession.Player;
            Check(!CaregiverApp.IsOpen && StorySession.Active, "game leaves menu in managed mode");
            Check(app.Page == "playing" && CaregiverApp.CoversScene, "playing screen covers the scene");
            Check(p.section == "p00" && app.SelectedProfile.Progress("piano").section == "p00", "chapter checkpoint saved");
            app.ShowSettings(); await Frames();
            Check(p.Paused && !p.ListensForYesNo, "caregiver pauses audio and microphone");
            // Simulate Escape through the real keyboard path, rather than invoking a private method.
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Escape));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
            Check(!CaregiverApp.IsOpen && !p.Paused, "Escape resumes the session");
            Check(app.Page == "playing", "resuming returns to the playing screen");
            p.JumpTo("s01_maes_01"); await Frames();
            Check(!StorySession.Active, "debug jump detaches persistent profile");
            Check(!CaregiverApp.CoversScene, "development mode shows the scene");
            Check(app.SelectedProfile.Progress("piano").section == "p00" && !app.SelectedProfile.Completed("piano"), "debug does not award progress");
            var other = store.Create("Marta");
            app.SelectProfile(other); await Frames();
            Check(other.chapters.Count == 0 && !other.voiceAnswers, "profile switch isolates progress and preferences");
            return "Caregiver Play mode: " + checks + " checks passed";
        }
        finally
        {
            StorySession.Reset(); InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = inputBehavior;
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
