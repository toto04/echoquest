// Story choices, hidden events, difficulty and wind motion saved in the caregiver profile.
// Edit mode:  unity command script.run --file tools/caregiver_dynamics_checks.cs --entry CaregiverDynamicsChecks.RunModels
// Play mode:  unity command script.run --file tools/caregiver_dynamics_checks.cs --entry CaregiverDynamicsChecks.RunRuntime --timeout 180
//             unity command script.run --file tools/caregiver_dynamics_checks.cs --entry CaregiverDynamicsChecks.RunSettings
// All disk writes use a disposable directory, never the child's real profile store.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.UIElements;

public static class CaregiverDynamicsChecks
{
    static int checks;
    public static string Progress = "";
    static void Check(bool condition, string label)
    {
        Progress = label;
        if (!condition) throw new Exception(label);
        checks++;
    }
    static string Temp() => Path.Combine(Path.GetTempPath(), "echoquest-dynamics-" + Guid.NewGuid().ToString("N"));
    static PlayerProfile Reload(string directory, string id)
    {
        var store = new ProfileStore(directory); store.Load();
        return store.Profiles.Single(p => p.id == id);
    }

    public static string RunModels()
    {
        checks = 0;
        string directory = Temp();
        try
        {
            var store = new ProfileStore(directory); store.Load();
            var fresh = store.Create("Alex");
            Check(fresh.version == PlayerProfile.CurrentVersion && fresh.version == 3, "new profiles use version 3");
            Check(fresh.dynamics != null && fresh.dynamics.difficulty == ChallengeDifficulty.Standard &&
                  fresh.dynamics.windMotion && fresh.dynamics.events.Count == 0 && fresh.dynamics.choices.Count == 0,
                  "new profiles start with the original story behaviour");

            fresh.dynamics.difficulty = ChallengeDifficulty.Challenge;
            fresh.dynamics.windMotion = false;
            fresh.dynamics.Choose("t06_int_01", "B");
            fresh.dynamics.Grant("choice:t06_int_01:B");
            fresh.dynamics.Choose("c06_int_01", "A");
            fresh.dynamics.Grant("choice:c06_int_01:A");
            fresh.dynamics.Grant("bonus:bell-game");
            store.Save(fresh);
            var back = Reload(directory, fresh.id);
            Check(back.dynamics.difficulty == ChallengeDifficulty.Challenge && !back.dynamics.windMotion, "difficulty and wind survive a restart");
            Check(back.dynamics.Has("choice:t06_int_01:B") && back.dynamics.Has("choice:c06_int_01:A") && back.dynamics.Has("bonus:bell-game"),
                  "choices and unlocked bonus survive a restart");
            Check(back.dynamics.choices.Single(c => c.id == "c06_int_01").branch == "A", "the chosen branch is saved");
            var other = store.Create("Marta");
            Check(other.dynamics.events.Count == 0 && other.dynamics.difficulty == ChallengeDifficulty.Standard, "profiles do not share story state");

            // A version-2 file (caregiver branch before the merge) upgrades without losing progress.
            string id = Guid.NewGuid().ToString("N");
            string path = Path.Combine(directory, id + ".json");
            string v2 = "{\"version\":2,\"id\":\"" + id + "\",\"name\":\"Prima\",\"autoAdvance\":false,\"storyState\":{\"register\":\"grave\"}," +
                        "\"chapters\":[{\"chapterId\":\"piano\",\"section\":\"s03\",\"completed\":false,\"checkpoint\":{\"register\":\"grave\"}," +
                        "\"completedSections\":[\"p00\",\"s01\",\"s02\"],\"entries\":[{\"section\":\"s03\",\"state\":{\"register\":\"grave\"}}]}]}";
            File.WriteAllText(path, v2);
            store = new ProfileStore(directory); store.Load();
            Check(store.Problems.Count == 0, "version-2 profile loads without problems");
            var upgraded = store.Profiles.Single(p => p.id == id);
            Check(upgraded.version == 3 && upgraded.dynamics != null && upgraded.dynamics.events.Count == 0 &&
                  upgraded.dynamics.difficulty == ChallengeDifficulty.Standard && upgraded.dynamics.windMotion,
                  "upgrade adds an empty story state with original behaviour");
            Check(!upgraded.autoAdvance && upgraded.Progress("piano").section == "s03" && upgraded.storyState.register == "grave",
                  "upgrade keeps preferences and progress");
            store.Save(upgraded); store.Save(upgraded);
            Check(File.Exists(path + ".v2") && File.ReadAllText(path + ".v2") == v2, "the version-2 file stays readable by older builds");

            // Damaged story state: the profile is not trusted silently.
            string bad = File.ReadAllText(Path.Combine(directory, fresh.id + ".json"))
                .Replace("\"bonus:bell-game\"", "\"choice:t06_int_01:B\"");
            Check(bad.Split("\"choice:t06_int_01:B\"").Length == 3, "fixture contains a duplicated event");
            string badDir = Temp(); Directory.CreateDirectory(badDir);
            File.WriteAllText(Path.Combine(badDir, fresh.id + ".json"), bad);
            var badStore = new ProfileStore(badDir); badStore.Load();
            Check(badStore.Profiles.Count == 0 && badStore.Problems.Count == 1, "invalid story state is reported, not loaded");
            Directory.Delete(badDir, true);

            // Files from a newer build stay untouched and read-only.
            string futureId = Guid.NewGuid().ToString("N");
            File.WriteAllText(Path.Combine(directory, futureId + ".json"), v2.Replace(id, futureId).Replace("\"version\":2", "\"version\":4"));
            store = new ProfileStore(directory); store.Load();
            Check(store.Problems.Any(p => p.Contains("più recente")), "newer profile versions are preserved as read-only");
        }
        finally { if (Directory.Exists(directory)) Directory.Delete(directory, true); }
        return "Caregiver dynamics models: " + checks + " checks passed";
    }

    static async Task Until(Func<bool> condition, string label, double seconds = 60, StoryPlayer player = null)
    {
        double end = Time.realtimeSinceStartupAsDouble + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble >= end)
                throw new Exception("Timeout: " + label + (player == null ? "" :
                    " (at " + player.Current?.Id + ", paused " + player.Paused + ": " + string.Join(" / ", player.Log.Skip(Math.Max(0, player.Log.Count - 6))) + ")"));
            await Task.Delay(10);
        }
    }
    static async Task Frames(int count = 3)
    {
        int frame = Time.frameCount;
        await Until(() => Time.frameCount >= frame + count, "frames");
    }
    static StoryPlayer Fast(StoryPlayer p)
    {
        p.SetSpeed(3);
        p.pauseAfterLine = p.pauseAfterSound = p.pauseOnSpeakerChange = p.pauseBetweenSections = 0;
        return p;
    }

    public static async Task<string> RunRuntime()
    {
        checks = 0;
        if (!Application.isPlaying) throw new Exception("Enter Play mode first.");
        var app = CaregiverApp.Instance;
        var originalStore = app.Store; var originalProfile = app.SelectedProfile;
        string directory = Temp();
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            var child = store.Create("Luca");
            child.Complete(child.StartChapter(StoryCatalog.Find("piano"), true).chapterId, new NarrativeState());
            var bell = StoryCatalog.Find("bell");
            Check(child.Available(bell) && bell.HasSection("c06"), "bell chapter and its new section are reachable");
            child.StartChapter(bell, true);
            foreach (var s in bell.sections.TakeWhile(s => s.id != "c06")) child.FinishSection(bell, s.id);
            child.Checkpoint("bell", "c06", new NarrativeState());
            child.dynamics.windMotion = false;
            store.Save(child);

            // The caregiver's own path: choose the profile, resume the chapter.
            app.SelectProfile(child); await Frames();
            app.StartChapter(bell, false);
            Check(StoryDynamicsSession.ProfileBound && ReferenceEquals(StoryDynamicsSession.Current, child.dynamics), "launch binds the profile state");
            await Until(() => StorySession.Player != null && StorySession.Player.section == "c06" && StorySession.Player.Current != null, "managed bell scene c06");
            var p = Fast(StorySession.Player);
            Check(ReferenceEquals(p.Dynamics, child.dynamics) && !p.Dynamics.windMotion, "the story reads the profile preferences");

            await Until(() => p.Current?.Id == "c06_int_01" && p.WaitingChoice, "bell choice", 60, p);
            p.PressLogical(StoryInteractionRules.No);
            await Until(() => child.dynamics.Has("choice:c06_int_01:B"), "choice reaches the profile");
            await Frames();
            var disk = Reload(directory, child.id);
            Check(disk.dynamics.Has("choice:c06_int_01:B") && disk.dynamics.Has("bonus:bell-game"), "the choice and its bonus are on disk at once");
            Check(disk.dynamics.choices.Count(c => c.id == "c06_int_01") == 1, "one saved choice per decision");

            // A development jump must not write into the profile.
            p.JumpTo("c06_int_01");
            await Frames();
            Check(!StorySession.Active && !StoryDynamicsSession.ProfileBound, "debug jump detaches the profile state");
            p.SetDifficulty(ChallengeDifficulty.Challenge);
            await Until(() => p.Current?.Id == "c06_int_01" && p.WaitingChoice, "development choice", 60, p);
            p.PressLogical(StoryInteractionRules.Yes);
            await Until(() => p.Dynamics.Has("choice:c06_int_01:A"), "development choice recorded");
            Check(child.dynamics.difficulty == ChallengeDifficulty.Standard && child.dynamics.Has("choice:c06_int_01:B") &&
                  !child.dynamics.Has("choice:c06_int_01:A"), "development play leaves the profile in memory unchanged");
            disk = Reload(directory, child.id);
            Check(disk.dynamics.Has("choice:c06_int_01:B") && !disk.dynamics.Has("choice:c06_int_01:A") &&
                  disk.dynamics.difficulty == ChallengeDifficulty.Standard, "development play leaves the saved profile unchanged");

            // Another child gets their own state.
            var sister = store.Create("Marta");
            app.SelectProfile(sister); await Frames();
            app.StartChapter(StoryCatalog.Find("piano"), true);
            Check(ReferenceEquals(StoryDynamicsSession.Current, sister.dynamics) && sister.dynamics.events.Count == 0, "switching profile binds the other state");
            await Until(() => StorySession.Player != null, "managed piano scene");
            StorySession.Reset();
            Check(!StoryDynamicsSession.ProfileBound && !ReferenceEquals(StoryDynamicsSession.Current, sister.dynamics), "ending the session releases the profile");
            return "Caregiver dynamics Play mode: " + checks + " checks passed";
        }
        finally
        {
            StorySession.Reset();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }

    static async Task Submit(CaregiverApp app, string name)
    {
        var button = app.Root.Q<Button>(name) ?? throw new Exception("Missing control " + name);
        using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = button; button.SendEvent(ev); }
        await Frames();
    }
    public static async Task<string> RunSettings()
    {
        checks = 0;
        if (!Application.isPlaying) throw new Exception("Enter Play mode first.");
        var app = CaregiverApp.Instance;
        var originalStore = app.Store; var originalProfile = app.SelectedProfile;
        string directory = Temp();
        try
        {
            var store = new ProfileStore(directory); store.Load();
            var child = store.Create("Luca");
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            app.SelectProfile(child); await Frames();
            app.ShowSettings(); await Frames();
            Check(app.Root.Q<Button>("difficulty-standard").ClassListContains("selected"), "Standard is selected by default");
            Check(app.Root.Q<Button>("wind-motion").ClassListContains("on"), "wind motion starts on");
            await Submit(app, "difficulty-guided");
            Check(child.dynamics.difficulty == ChallengeDifficulty.Guided && app.Root.Q<Button>("difficulty-guided").ClassListContains("selected"), "Guidata applies from the keyboard");
            await Submit(app, "wind-motion");
            Check(!child.dynamics.windMotion && !app.Root.Q<Button>("wind-motion").ClassListContains("on"), "wind toggle applies");
            var disk = Reload(directory, child.id);
            Check(disk.dynamics.difficulty == ChallengeDifficulty.Guided && !disk.dynamics.windMotion, "both settings are saved");
            return "Caregiver dynamics settings: " + checks + " checks passed";
        }
        finally
        {
            StorySession.Reset();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
