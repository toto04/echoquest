// RunModels() in Unity; await RunRuntime() in Play mode. Uses temporary profiles and short synthetic narration.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.UIElements;

public static class SceneNavigationChecks
{
    static int checks;
    static void Check(bool condition, string label)
    { if (!condition) throw new Exception(label); checks++; }
    public static string RunModels()
    {
        checks = 0;
        var transition = new SceneTransition();
        Check(!transition.Request(), "cannot advance before the scene ends");
        transition.Begin(true); transition.Tick(4.9f);
        Check(transition.Counting && !transition.Requested && transition.Remaining > 0, "waits the full five seconds");
        transition.Tick(0.11f);
        Check(transition.Requested && !transition.Counting, "automatically advances at five seconds");
        Check(!transition.Request(), "advance can only be requested once");
        transition.Begin(true); transition.Cancel(); transition.Tick(100);
        Check(!transition.Requested && !transition.Counting, "stay-here cancels the timer");
        Check(transition.Request(), "manual advance still works after cancellation");
        transition.Begin(false); transition.Tick(100);
        Check(!transition.Requested, "automatic transition can be disabled");
        transition.Clear();
        Check(!transition.AtEnd && !transition.Requested, "navigation clears pending transitions");
        var chapter = StoryCatalog.Find("piano");
        var p = new PlayerProfile(); p.StartChapter(chapter, true);
        var initial = new NarrativeState { register = "grave" };
        p.Checkpoint("piano", "p00", initial);
        Check(!p.CanVisit(chapter, "s01"), "future scene starts locked");
        p.FinishSection(chapter, "p00", new NarrativeState { register = "acuto" });
        Check(p.CanVisit(chapter, "s01") && !p.CanVisit(chapter, "s02"), "finishing unlocks exactly the next scene");
        Check(p.Progress("piano").Entry("s01").state.register == "acuto", "next scene has its narrative entry state");
        p.Checkpoint("piano", "s01", p.Progress("piano").Entry("s01").state);
        p.Checkpoint("piano", "p00", initial);
        Check(p.CanVisit(chapter, "s01") && p.Progress("piano").completedSections.Contains("p00"), "going back does not relock progress");
        Check(p.Progress("piano").Entry("p00").state.register == "grave", "old scene retains its own entry state");
        p.Complete("piano", initial);
        Check(chapter.sections.All(s => p.CanVisit(chapter, s.id)), "completed chapter permits any scene");
        Check(!p.CanVisit(chapter, "missing"), "invalid scene is rejected");
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-scene-migration-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(directory);
            string id = Guid.NewGuid().ToString("N");
            string path = Path.Combine(directory, id + ".json");
            string old = "{\"version\":1,\"id\":\"" + id + "\",\"name\":\"Legacy\",\"storyState\":{},\"chapters\":[{\"chapterId\":\"piano\",\"section\":\"s02\",\"completed\":false,\"checkpoint\":{\"register\":\"acuto\"}}]}";
            File.WriteAllText(path, old);
            var store = new ProfileStore(directory); store.Load();
            Check(store.Profiles.Count == 1 && store.Problems.Count == 0, "version-one profile loads");
            var migrated = store.Profiles[0];
            Check(migrated.version == PlayerProfile.CurrentVersion && migrated.autoAdvance && migrated.dynamics != null, "migration sets current format and automatic transition default");
            Check(migrated.CanVisit(chapter, "s01") && migrated.CanVisit(chapter, "s02") && !migrated.CanVisit(chapter, "s03"), "migration reconstructs reached scenes");
            Check(migrated.Progress("piano").Entry("s02").state.register == "acuto", "migration preserves checkpoint state");
            store.Save(migrated); store.Save(migrated);
            Check(File.ReadAllText(path + ".v1") == old, "original legacy file remains preserved after repeated saves");
            var reload = new ProfileStore(directory); reload.Load();
            Check(reload.Profiles[0].Progress("piano").entries.Count == 3, "scene checkpoints survive restart");
        }
        finally { Directory.Delete(directory, true); }
        return "Scene navigation models: " + checks + " checks passed";
    }
    static async Task Until(Func<bool> condition, string label, int seconds = 20)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed.TotalSeconds > seconds) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    {
        int frame = Time.frameCount;
        await Until(() => Time.frameCount > frame + 2, "frames");
    }
    static void Click(Button button)
    {
        using var ev = NavigationSubmitEvent.GetPooled(); ev.target = button; button.SendEvent(ev);
    }
    public static async Task<string> RunRuntime()
    {
        checks = 0;
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-scene-runtime-" + Guid.NewGuid().ToString("N"));
        AudioClip clip = null, second = null, final = null;
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            var profile = store.Create("Scene test"); profile.autoAdvance = false;
            app.SelectProfile(profile);
            app.StartChapter(StoryCatalog.Find("piano"), true);
            await Until(() => StorySession.Player != null && StorySession.Player.Current != null, "story starts", 30);
            var player = StorySession.Player;
            // The real player and navigation, with just enough narration to reach boundaries naturally.
            string csv = "ordine,sezione,ramo,tipo,id,personaggio,testo,dentro_battuta\n" +
                "1,p00,,voce,p00_maes_98,MAESTRO,Intro,\n" +
                "2,s01,,voce,s01_maes_98,MAESTRO,Uno,\n" +
                "3,s02,,interazione,s02_int_98,,,\n" +
                "4,e00,,voce,e00_maes_98,MAESTRO,Fine,\n";
            typeof(StoryPlayer).GetField("m_Items", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player, StoryData.ParseSequence(csv));
            typeof(StoryPlayer).GetField("m_Staging", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(player,
                StoryData.ParseStaging("id,modalita\ns02_int_98,conferma\n"));
            clip = AudioClip.Create("p00_maes_98_a", 800, 1, 16000, false);
            second = AudioClip.Create("s01_maes_98_a", 800, 1, 16000, false);
            final = AudioClip.Create("e00_maes_98_a", 800, 1, 16000, false);
            player.clips = new[] { clip, second, final };
            typeof(StoryPlayer).GetMethod("IndexClips", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(player, null);
            player.pauseAfterLine = player.pauseAfterSound = player.pauseBetweenSections = 0;
            Check(StorySession.GoToSection("p00"), "normal navigation accepts current scene");
            Check(!StorySession.GoToSection("s02"), "normal navigation rejects a locked scene");
            await Until(() => StorySession.Transition.AtEnd, "intro naturally finishes");
            await Frames();
            Check(profile.Progress("piano").completedSections.Contains("p00"), "natural scene completion is saved");
            Check(app.Root.Q<Button>("scene-s01").enabledSelf, "next card unlocks");
            Check(!app.Root.Q<Button>("scene-s02").enabledSelf, "later cards remain locked");
            Check(app.Root.Q<Button>("next-scene") == null && app.Root.Q<Button>("previous-scene") == null, "cards replace redundant next and previous buttons");
            Check(!StorySession.Transition.Counting, "profile preference disables timer");
            Check(!app.Root.Query<Label>().ToList().Any(l => l.text.Contains("La storia suona nelle cuffie")), "unwanted listening explanation removed");
            var viewport = app.Root.Q<ScrollView>("page-scroll").contentViewport;
            var visible = viewport.worldBound;
            Check(app.Root.Query<Button>(className: "scene-card").ToList().All(b => visible.Contains(b.worldBound.min) && visible.Contains(b.worldBound.max)) &&
                visible.Contains(app.Root.Q<Button>("auto-advance").worldBound.max) && visible.Contains(app.Root.Q<Button>("stay-here").worldBound.max),
                "all cards and timer controls fit without scrolling");
            Check(app.Root.Q<Button>("scene-s01").Query<Label>().ToList().All(l => !l.text.Contains("Scena")) &&
                !app.Root.Query<Label>().ToList().Any(l => l.text == "Le scene"), "compact cards do not duplicate scene numbers or heading");
            Click(app.Root.Q<Button>("scene-s01"));
            await Until(() => player.section == "s01" && StorySession.Transition.AtEnd, "next card reaches scene one");
            await Frames();
            Check(StorySession.Active && app.Page == "playing", "normal next stays in managed purple screen");
            Click(app.Root.Q<Button>("scene-p00"));
            await Until(() => player.section == "p00", "intro card goes back");
            Check(profile.CanVisit(StoryCatalog.Find("piano"), "s02"), "going back retains unlocked scenes");
            await Until(() => StorySession.Transition.AtEnd, "replayed intro ends");
            StorySession.Transition.Begin(true);
            Click(app.Root.Q<Button>("stay-here"));
            StorySession.Transition.Tick(10);
            Check(!StorySession.Transition.Requested && player.section == "p00", "stay-here prevents automatic navigation");
            StorySession.Transition.Begin(true); StorySession.Transition.Tick(5);
            await Until(() => player.section == "s01", "elapsed countdown advances once");
            await Until(() => StorySession.Transition.AtEnd, "one ends again");
            StorySession.GoToSection("s02");
            await Until(() => player.WaitingInteractionInput, "interaction waits for child");
            await Frames();
            Check(!StorySession.Transition.AtEnd && !app.Root.Q<Button>("scene-s03").enabledSelf, "unfinished interaction does not unlock next");
            var back = app.Root.Q<Button>("back-to-story");
            var playingViewport = app.Root.Q<ScrollView>("page-scroll").contentViewport.worldBound;
            Check(back != null && playingViewport.Contains(back.worldBound.min) && playingViewport.Contains(back.worldBound.max),
                "playing screen has a visible return-to-story button");
            string checkpoint = profile.Progress("piano").section;
            Click(back); await Frames();
            Check(app.Page == "home" && player.Paused && StorySession.Active && profile.Progress("piano").section == checkpoint,
                "return button pauses the game and keeps the current checkpoint");
            Click(app.Root.Q<Button>("continue")); await Frames();
            Check(app.Page == "playing" && !player.Paused && player.section == checkpoint,
                "returning to the story allows resuming the same scene");
            Check(StorySession.GoToSection("p00") && StorySession.Active, "card navigation never enters development mode");
            var automatic = app.Root.Q<Button>("auto-advance");
            var scroll = app.Root.Q<ScrollView>("page-scroll");
            var offset = scroll.scrollOffset;
            Click(automatic);
            Check(profile.autoAdvance && automatic.text == "" && automatic.ClassListContains("on") && automatic.tooltip.Contains("attivo") &&
                app.Root.Q<Label>(className: "automatic-state").text == "Alla prossima scena dopo 5 secondi",
                "automatic icon exposes enabled state and tooltip");
            Click(automatic);
            var reload = new ProfileStore(directory); reload.Load();
            Check(!profile.autoAdvance && !automatic.ClassListContains("on") && !reload.Profiles[0].autoAdvance && scroll.scrollOffset == offset &&
                app.Root.Q<Label>(className: "automatic-state").text == "Scegli tu quando continuare",
                "icon toggle saves preference without rebuilding or scrolling the page");
            profile.largeText = true;
            typeof(CaregiverApp).GetMethod("Render", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(app, new object[] { null });
            await Frames();
            Check(app.Root.Q<Button>("auto-advance").worldBound.yMax <= app.Root.Q<ScrollView>("page-scroll").contentViewport.worldBound.yMax,
                "navigation remains visible with larger text");
            profile.FinishSection(StoryCatalog.Find("piano"), "s05");
            Check(StorySession.GoToSection("e00"), "reached epilogue is selectable");
            await Until(() => StorySession.Transition.AtEnd, "epilogue ends");
            await Frames();
            var conclude = app.Root.Q<Button>("conclude-chapter");
            Check(profile.Completed("piano") && conclude.resolvedStyle.display == DisplayStyle.Flex,
                "completed epilogue offers explicit chapter conclusion without arrows");
            Click(conclude);
            await Until(() => app.Page == "home", "chapter conclusion returns to menu");
            Check(app.Page == "home", "chapter can be concluded with automatic transition disabled");
            app.ShowSettings(); await Frames();
            Check(app.Root.Q<Button>("auto-advance-setting") != null, "automatic transition is configurable in settings");
            return "Scene navigation Play mode: " + checks + " checks passed";
        }
        finally
        {
            StorySession.Reset();
            if (clip != null) UnityEngine.Object.Destroy(clip);
            if (second != null) UnityEngine.Object.Destroy(second);
            if (final != null) UnityEngine.Object.Destroy(final);
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
