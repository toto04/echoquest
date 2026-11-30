// Run in Play mode. Exercises the actual chapter choices and new epilogue voices,
// jumping over the musical exercises; this is not a full-story listening test.
using System;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryContinuityRuntimeChecks
{
    public static string Progress = "Not started";
    static int checks;
    static void Check(bool value, string label)
    {
        if (!value) throw new Exception(label);
        checks++;
    }
    static async Task Until(Func<bool> condition, string label)
    {
        double deadline = Time.realtimeSinceStartupAsDouble + 40;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble >= deadline) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    {
        int first = Time.frameCount;
        await Until(() => Time.frameCount > first + 1, "scene Start completed");
    }
    static async Task<StoryPlayer> Load(string path)
    {
        SceneManager.LoadScene(path);
        StoryPlayer player = null;
        await Until(() => (player = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>()) != null && player.gameObject.scene.path == path, path);
        await Frames();
        Configure(player);
        return player;
    }
    static void Configure(StoryPlayer player)
    {
        player.SetSpeed(8);
        player.pauseAfterLine = player.pauseAfterSound = player.pauseBetweenSections = player.pauseOnSpeakerChange = 0;
        player.continueToNextSection = true;
    }
    static readonly string[] Scenes = {
        "", "Assets/EchoQuest/Story/Scenes/Capitolo1_Pianoforte/C1_00_Intro.unity",
        "Assets/EchoQuest/Story/Scenes/Capitolo2_Tamburo/C2_00_Prologo.unity",
        "Assets/EchoQuest/Story/Scenes/Capitolo3_Campanella/C3_00_Prologo.unity",
        "Assets/EchoQuest/Story/Scenes/Capitolo4_Flauto/C4_00_Prologo.unity",
        "Assets/EchoQuest/Story/Scenes/Capitolo5_Concerto/C5_00_Prologo.unity"
    };
    static string Prefix(int chapter) => chapter == 2 ? "t99" : chapter == 3 ? "c99" : "f99";
    static async Task<StoryPlayer> Continue(StoryPlayer player, int chapter, int expected)
    {
        string id = Prefix(chapter) + "_int_01";
        Progress = chapter + " → " + expected;
        player.JumpTo(Prefix(chapter) + "_maes_01");
        await Until(() => player.Current?.Id == id && player.WaitingChoice, id);
        Check(player.Log.Any(l => l.Contains(Prefix(chapter) + "_maes_01")), "epilogue invitation played");
        player.PressLogical(StoryInteractionRules.Yes);
        await Until(() => SceneManager.GetActiveScene().path == Scenes[expected], "next chapter " + expected);
        var next = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>();
        Check(next != null && next.HasSpatializer, "next chapter has binaural audio");
        await Frames();
        Configure(next);
        return next;
    }
    static async Task Route(int first, int second)
    {
        StoryPlayer.PlayedChapters.Clear();
        StoryPlayer.NextChapterScene = StoryPlayer.NextChapterFrom = "";
        StoryDynamicsSession.ResetDevelopment();
        var player = await Load(Scenes[1]);
        player.JumpTo("s05_int_01");
        await Until(() => player.WaitingChoice && player.Current?.Id == "s05_int_01", "first instrument choice");
        player.PressLogical(first == 2 ? 1 : 2);
        string expected = first == 2 ? "C2_00_Prologo" : "C3_00_Prologo";
        await Until(() => StoryPlayer.NextChapterScene == expected, "choice remembers first instrument");
        Check(StoryPlayer.NextChapterScene == expected, "chapter 1 respects instrument choice");
        player.JumpTo("e00_narr_02");
        await Until(() => SceneManager.GetActiveScene().path == Scenes[first], "chapter 1 epilogue handoff");
        player = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>();
        await Frames();
        Configure(player);
        player = await Continue(player, first, second);
        player = await Continue(player, second, 4);
        await Continue(player, 4, 5);
        Check(new[] { "C1", "C2", "C3", "C4" }.All(StoryPlayer.PlayedChapters.Contains), "both instrument chapters visited before ocarina and concert");
    }
    public static async Task<string> Run()
    {
        checks = 0;
        Check(Application.isPlaying, "Run in Play mode");
        await Route(2, 3);
        await Route(3, 2);
        foreach (int chapter in new[] { 2, 3, 4 })
        {
            var player = await Load(Scenes[chapter]);
            string id = Prefix(chapter) + "_int_01";
            player.JumpTo(id);
            await Until(() => player.WaitingChoice && player.Current?.Id == id, "stop choice " + chapter);
            player.PressLogical(StoryInteractionRules.No);
            await Until(() => player.Current == null, "No finishes chapter " + chapter);
            Check(SceneManager.GetActiveScene().path == Scenes[chapter] && StoryPlayer.NextChapterScene == "", "No stays in current chapter without claiming a menu");
        }
        Progress = checks + " continuity runtime checks passed";
        return Progress;
    }
}
