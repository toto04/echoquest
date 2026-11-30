// Run in Play mode. All saves go to a disposable store, never the real profiles.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.UIElements;

public static class PauseResumeChecks
{
    static int checks;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Check(bool condition, string label)
    { if (!condition) throw new Exception(label); checks++; }
    static async Task Until(Func<bool> ready, string label)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            if (watch.Elapsed.TotalSeconds > 30) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    { int frame = Time.frameCount; await Until(() => Time.frameCount > frame + 2, "frames"); }
    static void Click(Button button)
    { using var ev = NavigationSubmitEvent.GetPooled(); ev.target = button; button.SendEvent(ev); }
    static async Task<StoryPlayer> NewPlayer(StoryPlayer previous)
    {
        await Until(() => StorySession.Player != null && StorySession.Player != previous && StorySession.Player.Current != null, "new scene starts");
        return StorySession.Player;
    }
    public static async Task<string> Run()
    {
        checks = 0;
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-pause-resume-" + Guid.NewGuid().ToString("N"));
        AudioClip clip = null;
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            var profile = store.Create("Pause test");
            profile.autoAdvance = false;
            profile.storyState.register = "grave";
            app.SelectProfile(profile);
            app.StartChapter(StoryCatalog.Find("piano"), true);
            var player = await NewPlayer(null);
            typeof(StoryPlayer).GetField("m_Items", Private).SetValue(player, StoryData.ParseSequence(
                "ordine,sezione,ramo,tipo,id,personaggio,testo,dentro_battuta\n1,p00,,voce,p00_maes_98,MAESTRO,Pausa,\n"));
            clip = AudioClip.Create("p00_maes_98_a", 16000 * 20, 1, 16000, false);
            player.clips = new[] { clip };
            typeof(StoryPlayer).GetMethod("IndexClips", Private).Invoke(player, null);
            StorySession.GoToSection("p00");
            await Until(() => UnityEngine.Object.FindObjectsByType<AudioSource>().Any(s => s.clip == clip && s.isPlaying), "synthetic narration starts");
            var voice = UnityEngine.Object.FindObjectsByType<AudioSource>().First(s => s.clip == clip && s.isPlaying);
            voice.timeSamples = 16000 * 3;
            StoryPlayer.ChosenRegister = "acuto";
            app.ShowHome(); await Frames();
            int samples = voice.timeSamples;
            Check(samples >= 16000 * 2 && player.Paused, "pause retains an audio position inside the scene");
            Check(app.Root.Q<Button>("continue").text == "Riprendi dalla pausa", "exact resume is labelled as a pause");
            await Frames();
            Check(voice.timeSamples == samples, "narration stays still while paused");
            Click(app.Root.Q<Button>("continue")); await Frames();
            Check(StorySession.Player == player && !player.Paused && voice.timeSamples >= samples && StoryPlayer.ChosenRegister == "acuto",
                "untouched pause resumes the same audio and in-scene state");
            player.TogglePause();
            app.ShowHome(); await Frames();
            Click(app.Root.Q<Button>("continue")); await Frames();
            Check(!player.Paused, "resume also releases a pause made before opening the menu");
            app.ShowSettings(); await Frames();
            Click(app.Root.Q<Button>("text-size")); await Frames();
            app.ShowHome(); await Frames();
            Check(app.Root.Q<Button>("continue").text == "Riparti dalla scena", "changing profile preferences invalidates exact resume");
            Check(app.Root.Q<Button>("resume-piano").text == "Riparti dalla scena", "chapter action explicitly restarts the saved scene");
            Click(app.Root.Q<Button>("continue"));
            var restarted = await NewPlayer(player);
            Check(restarted.section == "p00" && StoryPlayer.ChosenRegister == "grave", "preference change restarts from the scene entry state");
            StoryPlayer.ChosenRegister = "acuto";
            app.ShowHome(); await Frames();
            app.SelectProfile(profile); await Frames();
            Check(app.Root.Q<Button>("continue").text == "Riparti dalla scena", "reselecting a profile cannot resume a stale pause");
            var other = store.Create("Other child");
            app.SelectProfile(other); app.SelectProfile(profile); await Frames();
            Check(app.Root.Q<Button>("continue").text == "Riparti dalla scena", "switching profiles keeps only the saved scene entry");
            // Simulate application closure by discarding session state and loading the saved file.
            StorySession.Reset();
            var reload = new ProfileStore(directory); reload.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, reload);
            var loaded = reload.Profiles.First(p => p.id == profile.id);
            app.SelectProfile(loaded); await Frames();
            Check(loaded.Progress("piano").section == "p00" && loaded.Progress("piano").checkpoint.register == "grave",
                "disk checkpoint stores the scene entry, not the interrupted state");
            Check(app.Root.Q<Button>("continue").text == "Riparti dalla scena", "reopening never offers exact pause resume");
            Click(app.Root.Q<Button>("continue"));
            var reopened = await NewPlayer(restarted);
            Check(reopened.section == "p00" && StoryPlayer.ChosenRegister == "grave", "reopened game restarts the saved scene with its original state");
            return "Pause/resume: " + checks + " checks passed";
        }
        finally
        {
            StorySession.Reset();
            if (clip != null) UnityEngine.Object.Destroy(clip);
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", Private).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
