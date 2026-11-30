using System;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Story;
using UnityEngine;

public static class StoryBonusRuntimeChecks
{
    private static async Task Until(Func<bool> condition, string name)
    {
        double limit = Time.realtimeSinceStartupAsDouble + 25;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble > limit) throw new Exception("Timeout: " + name);
            await Task.Delay(10);
        }
    }
    public static async Task<string> Run()
    {
        int checks = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
        var p = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>();
        if (p == null || !p.AllItems.Any(i => i.Id == "o03_int_04")) throw new Exception("Open a chapter 5 scene in Play mode");
        p.SetSpeed(20);
        p.continueToNextSection = false;
        p.BindDynamics(new StoryDynamics());
        p.JumpTo("o03_maes_07");
        await Until(() => p.Current == null, "locked bonus skipped");
        Check(!p.Log.Any(l => l.Contains("o03_int_04")), "no bonus invitation without unlock");
        foreach (bool accept in new[] { true, false })
        {
            var state = new StoryDynamics(); state.Grant("bonus:duet");
            p.BindDynamics(state);
            p.Log.Clear();
            p.continueToNextSection = true;
            p.JumpTo("o03_maes_07");
            await Until(() => p.Current?.Id == "o03_int_04" && p.WaitingChoice, "bonus choice");
            p.PressLogical(accept ? StoryInteractionRules.Yes : StoryInteractionRules.No);
            await Until(() => p.Log.Any(l => l.Contains("o04_maes_01")), "common instrument choice");
            Check(p.Log.Any(l => l.Contains(accept ? "o03_vent_02" : "o03_maes_09")), "selected path heard");
            Check(!p.Log.Any(l => l.Contains(accept ? "o03_maes_09" : "o03_vent_02")), "other path skipped");
            Check(p.Log.Any(l => l.Contains("o03_int_05")) == accept, "duet only on yes");
            Check(StoryDynamicsSession.Current.Has("bonus:duet"), "unlock retained on yes and no");
            if (!p.Paused) p.TogglePause();
        }
        return checks + " bonus runtime checks passed";
    }
    public static async Task<string> RunDifficulty()
    {
        int checks = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
        foreach (var entry in new[] {
            ("Assets/EchoQuest/Story/Scenes/Capitolo2_Tamburo/C2_05_Scena5.unity", "t05_int_01"),
            ("Assets/EchoQuest/Story/Scenes/Capitolo3_Campanella/C3_05_Scena5.unity", "c05_int_08") })
        {
            StoryDynamicsSession.Bind(new StoryDynamics { difficulty = ChallengeDifficulty.Guided });
            UnityEngine.SceneManagement.SceneManager.LoadScene(entry.Item1);
            StoryPlayer p = null;
            await Until(() => (p = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>()) != null && p.gameObject.scene.path == entry.Item1, "load difficulty scene");
            p.SetSpeed(3);
            p.JumpTo(entry.Item2);
            await Until(() => p.WaitingInteractionInput && p.Current?.Id == entry.Item2, "guided model and answer");
            Check(p.DifficultySupported && p.EffectiveDifficulty == ChallengeDifficulty.Guided, "guided applied");
            var snapshot = p.CurrentInteraction;
            Check(!snapshot.Attack && !snapshot.ShortExchange, "two guided models");
            p.SetDifficulty(ChallengeDifficulty.Challenge);
            Check(p.CurrentInteraction == snapshot && !snapshot.Attack && !snapshot.ShortExchange, "mid-answer setting does not mutate attempt");
            if (!p.Paused) p.TogglePause();
        }
        return checks + " difficulty runtime checks passed";
    }

}
