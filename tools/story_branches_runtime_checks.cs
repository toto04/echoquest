// Run in Play mode: actual chapter assets, choices, activities and delayed callbacks.
using System;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryBranchesRuntimeChecks
{
    public static string Progress = "Not started";
    public static string LastError;
    static int checks;
    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label);
        checks++;
    }
    static async Task Until(Func<bool> condition, string label)
    {
        double end = Time.realtimeSinceStartupAsDouble + 40;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble >= end) throw new Exception("Timeout: " + label + " (" + Progress + ")");
            await Task.Delay(10);
        }
    }
    static async Task Frames(int count = 2)
    {
        int frame = Time.frameCount;
        await Until(() => Time.frameCount >= frame + count, "frames advance");
    }
    static async Task<StoryPlayer> Load(string scene, StoryDynamics state)
    {
        string path = "Assets/EchoQuest/Story/Scenes/" + scene + ".unity";
        bool loaded = false;
        void OnLoaded(Scene next, LoadSceneMode _) { if (next.path == path) loaded = true; }
        SceneManager.sceneLoaded += OnLoaded;
        try
        {
            SceneManager.LoadScene(path);
            await Until(() => loaded, "load " + scene);
            await Frames();
            var p = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>();
            Check(p != null && p.gameObject.scene.path == path, "new scene owns the player");
            p.BindDynamics(state);
            p.SetSpeed(3);
            p.pauseAfterLine = p.pauseAfterSound = p.pauseOnSpeakerChange = p.pauseBetweenSections = 0;
            p.continueToNextSection = false;
            p.Log.Clear();
            return p;
        }
        finally { SceneManager.sceneLoaded -= OnLoaded; }
    }
    static async Task Choice(StoryPlayer p, string id, bool yes)
    {
        await Until(() => p.Current?.Id == id && p.WaitingChoice, "choice " + id);
        await Frames();
        Check(!p.Dynamics.choices.Any(c => c.id == id), "silence does not make a new choice");
        p.PressLogical(1);
        await Frames();
        Check(p.Current?.Id == id && p.WaitingChoice, "note finger does not answer Yes/No");
        p.PressLogical(yes ? StoryInteractionRules.Yes : StoryInteractionRules.No);
        await Until(() => p.Dynamics.Has("choice:" + id + ":" + (yes ? "A" : "B")), "choice saved " + id);
        Check(!p.Dynamics.Has("choice:" + id + ":" + (yes ? "B" : "A")), "opposite choice absent");
    }
    static async Task Free(StoryPlayer p, string id, bool gusts = false)
    {
        await Until(() => p.Current?.Id == id && p.WaitingInteractionInput, "free play " + id);
        Check(p.CurrentInteraction.Mode == InteractionMode.FreePlay, "free path is playable");
        Check(!string.IsNullOrEmpty(p.CurrentInteraction.Gust) == gusts, "gust behaviour matches path");
        // Let the clip finish, including the no-input case: free play never needs a correct answer.
        if (gusts)
        {
            p.PressLogical(1); await Frames(); p.PressLogical(1); await Frames(); p.PressLogical(2);
            await Until(() => p.Log.Any(l => l.Contains("gust ")), "wind reacts in leader path");
        }
        await Until(() => p.Current?.Id != id, "free play ends " + id);
    }
    static async Task Locate(StoryPlayer p, string id, bool wrong)
    {
        string explanation = null;
        for (int attempt = 0; attempt < (wrong ? 2 : 1); attempt++)
        {
            await Until(() => p.Current?.Id == id && p.WaitingInteractionInput, "locate " + id);
            int window = p.VoiceWindow;
            int answer = p.CurrentInteraction.ExpectedAnswer;
            explanation = "eq_branch_bell_" + (answer == 1 ? "sinistra" : "destra");
            p.PressLogical(wrong ? (answer == 1 ? 2 : 1) : answer);
            await Until(() => p.VoiceWindow != window, "answer consumed " + id);
        }
        if (wrong)
        {
            await Until(() => p.CurrentClip == explanation && p.Active.Any(s => s != null && s.IsVoice && s.Source.isPlaying), "side explanation plays " + id);
            Check(p.CurrentClip == explanation, "side explained after two errors");
        }
        await Until(() => p.Current?.Id != id, "location round ends " + id);
    }
    static async Task<StoryDynamics> Percussion(bool first)
    {
        Progress = "percussion " + (first ? "A" : "B");
        var p = await Load("Capitolo2_Tamburo/C2_06_Scena6", new StoryDynamics());
        p.JumpTo("t06_maes_01");
        await Choice(p, "t06_int_01", first);
        await Free(p, first ? "t06_int_02" : "t06_int_03", gusts: !first);
        await Until(() => p.Current == null, "percussion convergence");
        Check(p.Log.Any(l => l.Contains("t06_maes_04")), "percussion common ending");
        Check(!p.Log.Any(l => l.Contains(first ? "t06_maes_03" : "t06_maes_02")), "other percussion path skipped");
        return p.Dynamics.Copy();
    }
    static async Task<StoryDynamics> Bell(StoryDynamics state, bool greeting, bool wrong = false)
    {
        Progress = "bell " + (greeting ? "A" : "B");
        var p = await Load("Capitolo3_Campanella/C3_06_Scena6", state.Copy());
        p.JumpTo("c06_maes_01");
        await Choice(p, "c06_int_01", greeting);
        Check(p.Dynamics.Has("bonus:bell-game"), "either choice unlocks a personalized bonus");
        if (greeting) await Free(p, "c06_int_02");
        else
        {
            await Locate(p, "c06_int_03", wrong);
            await Locate(p, "c06_int_04", wrong);
        }
        await Until(() => p.Current == null, "bell convergence");
        Check(p.Log.Any(l => l.Contains("c06_maes_04")), "bell common ending");
        Check(!p.Log.Any(l => l.Contains(greeting ? "c06_maes_03" : "c06_maes_02")), "other bell path skipped");
        Check(p.Dynamics.events.Count(e => e == "bonus:bell-game") == 1, "bonus is idempotent");
        return p.Dynamics.Copy();
    }
    static async Task Concert(StoryDynamics state, bool first, bool greeting, bool accept)
    {
        Progress = "concert " + first + "/" + greeting + "/" + accept;
        var p = await Load("Capitolo5_Concerto/C5_03_Scena3", state.Copy());
        p.continueToNextSection = true;
        p.JumpTo("o03_maes_07");
        string choice = greeting ? "o03_int_07" : "o03_int_10";
        await Choice(p, choice, accept);
        Check(p.Log.Any(l => l.Contains(first ? "o03_vent_03" : "o03_vent_04")), "correct percussion memory");
        Check(!p.Log.Any(l => l.Contains(first ? "o03_vent_04" : "o03_vent_03")), "opposite memory absent");
        Check(!p.Log.Any(l => l.Contains("o03_int_04")), "personalized bonus replaces old duet");
        if (accept)
        {
            if (greeting) await Free(p, "o03_int_08");
            else { await Locate(p, "o03_int_11", false); await Locate(p, "o03_int_12", false); }
        }
        await Until(() => p.Current?.Id == "o04_int_01" && p.WaitingChoice, "common concert instrument choice");
        Check(!p.Log.Any(l => l.Contains(greeting ? "o03_int_10" : "o03_int_07")), "only one personalized offer");
        Check(p.Log.Any(l => l.Contains(greeting ? "o03_int_08" : "o03_int_11")) == accept, "No skips activity");
    }
    public static async Task<string> RunState()
    {
        checks = 0;
        Progress = "choice replacement and profile isolation";
        var state = new StoryDynamics();
        state.Choose("c06_int_01", "A");
        state.Grant("choice:c06_int_01:A");
        state.Grant("bonus:bell-game");
        var p = await Load("Capitolo3_Campanella/C3_06_Scena6", state);
        int notifications = 0;
        StoryDynamics observed = null;
        p.DynamicsChanged += () => { notifications++; observed = state.Copy(); };
        // Start from a checkpoint without a development jump, which would isolate the profile.
        p.startFrom = "c06_int_01";
        p.Restart();
        await Until(() => p.Current?.Id == "c06_int_01" && p.WaitingChoice, "replacement choice");
        p.PressLogical(StoryInteractionRules.No);
        await Until(() => state.Has("choice:c06_int_01:B"), "profile choice B");
        Check(!state.Has("choice:c06_int_01:A"), "replacement removes the previous path");
        Check(state.choices.Count(c => c.id == "c06_int_01") == 1, "one saved choice per decision");
        Check(state.events.Count(e => e == "bonus:bell-game") == 1, "replacement keeps a single unlock");
        Check(notifications == 1 && observed.Has("choice:c06_int_01:B") && observed.Has("bonus:bell-game"), "profile notification sees the whole updated state");
        Check(state.Copy().Has("choice:c06_int_01:B"), "replacement survives serialization");
        p.Restart();
        await Until(() => p.Current?.Id == "c06_int_01" && p.WaitingChoice, "repeat choice");
        p.PressLogical(StoryInteractionRules.No);
        await Until(() => notifications == 2, "repeated choice notification");
        Check(state.events.Count == 2 && state.choices.Count == 1, "repeated decisions do not farm events");
        Check(!state.events.Any(e => e.StartsWith("completed:")), "a choice is not a musical achievement");
        p.Restart();
        await Until(() => p.Current?.Id == "c06_int_01" && p.WaitingChoice, "development choice");
        p.ForcePass();
        await Until(() => p.Dynamics.Has("choice:c06_int_01:A"), "forced development path");
        Check(!StoryDynamicsSession.ProfileBound && !ReferenceEquals(state, p.Dynamics), "development choice uses an isolated copy");
        Check(state.Has("choice:c06_int_01:B") && !state.Has("choice:c06_int_01:A") && notifications == 2, "development choice does not change the profile");
        Progress = checks + " choice state checks passed";
        return Progress;
    }
    public static async Task<string> Run()
    {
        checks = 0;
        LastError = null;
        try
        {
            Check(Application.isPlaying, "Run in Play mode");
            foreach (bool first in new[] { true, false })
            {
                var percussion = await Percussion(first);
                foreach (bool greeting in new[] { true, false })
                {
                    var state = await Bell(percussion, greeting, wrong: !first && !greeting);
                    // Make the legacy musical bonus eligible too, to prove the new game replaces it.
                    state.Grant("bonus:duet");
                    foreach (bool accept in new[] { true, false }) await Concert(state, first, greeting, accept);
                }
            }
            var p = await Load("Capitolo5_Concerto/C5_03_Scena3", new StoryDynamics());
            p.continueToNextSection = true; p.JumpTo("o03_maes_07");
            await Until(() => p.Current?.Id == "o04_int_01" && p.WaitingChoice, "no-history original path");
            Check(!p.Log.Any(l => l.Contains("o03_vent_03") || l.Contains("o03_vent_04") || l.Contains("o03_int_07") || l.Contains("o03_int_10")), "no invented memories or new offers without history");
            Progress = checks + " branch runtime checks passed";
            return Progress;
        }
        catch (Exception e) { LastError = e.ToString(); Progress = "FAILED: " + e.Message; throw; }
    }
}
