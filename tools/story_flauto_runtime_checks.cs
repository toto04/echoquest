// Play-mode checks of chapter 4 (il flauto) and chapter 5 (il concerto), and of the held notes they brought
// (docs/capitoli-4-5.md), with the real scene data (capitolo_04/05_regia.csv, clips, timing).
// Open any story scene, set run-in-background, enter Play mode, then evaluate this file followed by
//   return await FlautoRuntimeChecks.RunHold();   (one Run method per part; RunAll runs them in order)
// (unity command script.eval --file <combined file>). Presses go through the on-screen buttons; held presses
// use StoryPlayer.PressLogicalHeld, which lets go at an exact story time.
using System;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class FlautoRuntimeChecks
{
    const string Flauto = "Assets/EchoQuest/Story/Scenes/Capitolo4_Flauto/";
    const string Concerto = "Assets/EchoQuest/Story/Scenes/Capitolo5_Concerto/";
    static int checks;
    static StoryPlayer s_Player;

    static void Check(bool condition, string label)
    {
        if (!condition) throw new Exception(label + Tail());
        checks++;
    }

    static string Tail() => s_Player == null ? "" : "\n  last log: " + string.Join(" | ", s_Player.Log.Skip(Math.Max(0, s_Player.Log.Count - 14)));

    static async Task Until(Func<bool> condition, string label, double seconds)
    {
        double end = Time.realtimeSinceStartupAsDouble + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble > end) throw new Exception("Timeout: " + label + Tail());
            await Task.Delay(5);
        }
    }

    static Task At(double time) => Until(() => s_Player.Now >= time - 0.003, "story time " + time, 30);

    static async Task<StoryPlayer> Load(string folder, string file, string section)
    {
        string path = folder + file + ".unity";
        bool loaded = false;
        void OnLoaded(Scene s, LoadSceneMode mode) { if (s.path == path) loaded = true; }
        SceneManager.sceneLoaded += OnLoaded;
        SceneManager.LoadScene(path);
        StoryPlayer p = null;
        try
        {
            await Until(() => loaded && (p = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>()) != null && p.section == section,
                "scene " + file, 20);
        }
        finally { SceneManager.sceneLoaded -= OnLoaded; }
        s_Player = p;
        p.SetSpeed(3f);
        await Task.Delay(300);
        p.Log.Clear();
        return p;
    }

    static bool Logged(StoryPlayer p, string text) => p.Log.Any(line => line.Contains(text));
    static bool Playing(StoryPlayer p, string label) => p.Active.Any(s => s != null && s.Label == label);
    static Task Ready(StoryPlayer p, string id) => Until(() => p.Current?.Id == id && p.WaitingInteractionInput, id, 60);

    /// <summary>An echo after the TOC: buttons at the call's times, each held for its length.</summary>
    static async Task Echo(StoryPlayer p, int[] buttons, double[] times, double[] holds, int calls = 2, int bars = 1)
    {
        double start = p.ExchangeStart + calls * bars * p.BattleBarSeconds;
        for (int i = 0; i < buttons.Length; i++)
        {
            await At(start + times[i]);
            p.PressLogicalHeld(buttons[i], start + times[i], (float)holds[i]);
        }
    }

    public static async Task<string> RunAll()
    {
        var results = new[]
        {
            await RunAssets(), await RunHold(), await RunEcho(), await RunBattle(), await RunFinalNote(),
            await RunHandoffs(), await RunConcertAssets(), await RunWind(), await RunRollCall(), await RunConcert(), await RunPianoHeld(),
        };
        return string.Join("\n", results);
    }

    /// <summary>Every line, sound and interaction of chapter 4 has its recording or clip.</summary>
    public static async Task<string> RunAssets()
    {
        checks = 0;
        var p = await Load(Flauto, "C4_00_Prologo", "f00");
        var missing = p.AllItems.Where(i => i.Section.StartsWith("f") && !p.HasAudio(i)).Select(i => i.Id).ToList();
        Check(missing.Count == 0, "missing audio: " + string.Join(", ", missing));
        Check(p.AllItems.Count(i => i.Kind == StoryItemKind.Interaction) >= 17, "every interaction of the script is there");
        Check(StoryPlayer.SectionName("f00") == "Prologo" && StoryPlayer.SectionName("f99") == "Epilogo", "section names for chapter 4");
        return $"Flauto assets: {checks} checks passed, {p.AllItems.Count} items";
    }

    /// <summary>Scene 1: the flute's notes last while the button is held; the line about blowing is replaced by its
    /// version without breath; hold the middle finger until "four".</summary>
    public static async Task<string> RunHold()
    {
        checks = 0;
        StoryPlayer.BreathInput = false;
        var p = await Load(Flauto, "C4_01_Scena1", "f01");
        p.JumpTo("f01_maes_02");
        await Until(() => Logged(p, "f01_maes_02 without breath: eq_f01_maes_02_ss"), "the line without breath plays", 10);
        Check(p.CurrentClip == "eq_f01_maes_02_ss", "the recording says: hold the button");

        p.JumpTo("f01_int_01");
        await Until(() => p.WaitingInteractionInput, "free play listens", 10);
        p.SetSpeed(1f);
        p.PressLogicalHeld(2, p.Now, 1.2f);
        await Task.Delay(600);
        Check(Playing(p, "x_f01_flauto_fa") && p.HeldButtons.Contains(2), "the middle finger's note is still sounding while held");
        await Task.Delay(1000);
        Check(!p.HeldButtons.Contains(2), "let go: the note stops");
        await Task.Delay(300);
        Check(!Playing(p, "x_f01_flauto_fa"), "the faded note is gone");
        p.ForcePass();

        await Ready(p, "f01_int_02");
        double t = p.Now + 0.1;
        await At(t);
        p.PressLogicalHeld(2, t, 0.7f);
        await Until(() => Logged(p, "f01_int_02 not passed"), "a short note is not long enough", 10);
        Check(p.LastAttempt.Contains("too short"), "the hold is measured");
        await Until(() => Logged(p, "without breath") || p.CurrentClip == "eq_f01_extra_01_ancora_fiato_ss", "the retry says: hold it", 10);
        await Until(() => p.WaitingInteractionInput, "try again", 20);
        t = p.Now + 0.1;
        await At(t);
        p.PressLogicalHeld(2, t, 2.0f);
        await Until(() => Logged(p, "f01_int_02 passed"), "a note held until four", 10);
        Check(p.LastAttempt.Contains("long enough"), "held long enough");
        await Ready(p, "f01_int_03");
        t = p.Now + 0.1;
        await At(t);
        p.PressLogicalHeld(1, t, 2.0f);
        await Task.Delay(400);
        Check(!Logged(p, "f01_int_03 passed") && !Logged(p, "f01_int_03 not passed"), "another finger does not count");
        await Until(() => !p.HeldButtons.Contains(1), "the index lets go", 10);
        t = p.Now + 0.1;
        await At(t);
        p.PressLogicalHeld(4, t, 2.0f);
        await Until(() => Logged(p, "f01_int_03 passed"), "the little finger held", 10);
        p.SetSpeed(3f);
        return $"Flauto hold: {checks} checks passed";
    }

    /// <summary>Scene 2: an echo with a long note passes only if the long note lasts; the comparison of breath.</summary>
    public static async Task<string> RunEcho()
    {
        checks = 0;
        var p = await Load(Flauto, "C4_02_Scena2", "f02");
        p.JumpTo("f02_int_01");
        await Ready(p, "f02_int_01");
        p.SetSpeed(1f);
        double ex = p.ExchangeStart;
        await Echo(p, new[] { 2, 2 }, new[] { 0d, .6 }, new[] { .15, .2 });
        await Until(() => Logged(p, "f02_int_01 not passed"), "a short 'fiooo' is not enough", 20);
        Check(p.LastAttempt.Contains("a long note was too short"), "right buttons and rhythm, too short");
        await Until(() => p.WaitingInteractionInput && p.ExchangeStart > ex, "the call comes back", 30);
        await Echo(p, new[] { 2, 2 }, new[] { 0d, .6 }, new[] { .15, 1.1 });
        await Until(() => Logged(p, "f02_int_01 passed"), "sof-fiooo with breath", 20);
        await Ready(p, "f02_int_02");
        await Echo(p, new[] { 3, 2 }, new[] { 0d, .6 }, new[] { .4, 1.0 });
        await Until(() => Logged(p, "f02_int_02 passed"), "su... giùùù (a short note held a little longer is fine)", 20);
        p.SetSpeed(3f);
        await Until(() => p.Current?.Id == "f02_int_03" && p.WaitingInteractionInput, "the comparison asks", 60);
        p.PressLogical(StoryInteractionRules.Yes);
        await Until(() => Logged(p, "f02_int_03 passed"), "the second has breath", 10);
        return $"Flauto echo: {checks} checks passed";
    }

    /// <summary>Scene 4: the duel with long notes, the short loop from round 3, home to F, round 4 and the attack.</summary>
    public static async Task<string> RunBattle()
    {
        checks = 0;
        var p = await Load(Flauto, "C4_04_Scena4", "f04");
        p.JumpTo("f04_sfx_03");
        await Ready(p, "f04_int_01");
        Check(p.BattleRunning, "the duel's loop runs");
        p.SetSpeed(1f);
        await Echo(p, new[] { 1, 1 }, new[] { 0d, 1.2 }, new[] { 1.0, .2 });
        await Until(() => Logged(p, "f04_int_01 passed"), "round 1: Reee, Re", 20);
        await Ready(p, "f04_int_02");
        double ex = p.ExchangeStart;
        await Echo(p, new[] { 3, 1 }, new[] { 0d, 1.2 }, new[] { .2, .2 });
        await Until(() => Logged(p, "f04_int_02 not passed"), "round 2: a short Laaa is not enough", 20);
        await Until(() => p.WaitingInteractionInput && p.ExchangeStart > ex, "the call comes back after the taunt", 40);
        await Echo(p, new[] { 3, 1 }, new[] { 0d, 1.2 }, new[] { 1.0, .2 });
        await Until(() => Logged(p, "f04_int_02 passed"), "round 2 passed", 20);
        await Ready(p, "f04_int_03");
        Check(Logged(p, "battle loop changes from x_f04_base to x_f04_corto"), "round 3 moves to the short-exchange loop");
        await Echo(p, new[] { 4, 3, 1 }, new[] { 0d, .3, .6 }, new[] { .15, .15, 1.0 }, calls: 1);
        await Until(() => Logged(p, "f04_int_03 passed"), "round 3: Sbuffo's cell", 20);
        await Ready(p, "f04_int_04");
        Check(Logged(p, "battle loop changes from x_f04_corto to x_f04_casa"), "home to F before round 4");
        await Echo(p, new[] { 4, 3, 2 }, new[] { 0d, .6, 1.2 }, new[] { .2, .2, .8 }, calls: 1);
        await Until(() => Logged(p, "f04_int_04 passed"), "round 4: the real head", 20);
        await Ready(p, "f04_int_05");
        await Echo(p, new[] { 1, 2, 1 }, new[] { 0d, 1.2, 1.5 }, new[] { .8, .15, .3 }, calls: 1);
        await Until(() => Logged(p, "f04_int_05 passed"), "the attack round from memory", 20);
        p.SetSpeed(3f);
        return $"Flauto battle: {checks} checks passed";
    }

    /// <summary>The final long note: on the four, and held for three beats.</summary>
    public static async Task<string> RunFinalNote()
    {
        checks = 0;
        var p = await Load(Flauto, "C4_04_Scena4", "f04");
        p.JumpTo("f04_int_06");
        await Ready(p, "f04_int_06");
        p.SetSpeed(1f);
        double start = p.BeatStart;
        await At(start + 1.82);
        p.PressLogicalHeld(2, start + 1.82, 0.5f);
        await Until(() => Logged(p, "f04_int_06 not passed"), "on time but let go too soon", 10);
        Check(p.LastAttempt.Contains("let go too soon"), "the hold is judged");
        await Until(() => p.WaitingInteractionInput && p.BeatStart > start, "count again", 20);
        start = p.BeatStart;
        await At(start + 1.82);
        p.PressLogicalHeld(2, start + 1.82, 2.2f);
        await Until(() => Logged(p, "f04_int_06 passed"), "the longest note", 10);
        Check(p.LastAttempt.EndsWith("BUM"), "on time and long");
        p.SetSpeed(3f);
        return $"Flauto final note: {checks} checks passed";
    }

    /// <summary>After the drum and the bell comes the flute; after the flute, the concert.</summary>
    public static async Task<string> RunHandoffs()
    {
        checks = 0;
        StoryPlayer.PlayedChapters.Clear();
        StoryPlayer.PlayedChapters.Add("C2");
        var p = await Load("Assets/EchoQuest/Story/Scenes/Capitolo3_Campanella/", "C3_99_Epilogo", "c99");
        p.JumpTo("c99_int_01");
        await Ready(p, "c99_int_01");
        p.PressLogical(StoryInteractionRules.Yes);
        await Until(() => SceneManager.GetActiveScene().name == "C4_00_Prologo", "drum and bell done: the flute", 30);
        p = await Load(Flauto, "C4_99_Epilogo", "f99");
        p.JumpTo("f99_int_01");
        await Ready(p, "f99_int_01");
        p.PressLogical(StoryInteractionRules.Yes);
        await Until(() => SceneManager.GetActiveScene().name == "C5_00_Prologo", "the flute leads to the concert", 30);
        Check(StoryPlayer.PlayedChapters.Contains("C4"), "the flute is remembered");
        return $"Flauto handoffs: {checks} checks passed";
    }

    public static async Task<string> RunConcertAssets()
    {
        checks = 0;
        var p = await Load(Concerto, "C5_00_Prologo", "o00");
        var missing = p.AllItems.Where(i => i.Section.StartsWith("o") && !p.HasAudio(i)).Select(i => i.Id).ToList();
        Check(missing.Count == 0, "missing audio: " + string.Join(", ", missing));
        Check(p.AllItems.Count(i => i.Kind == StoryItemKind.Interaction) >= 10, "every interaction of the script is there");
        return $"Concerto assets: {checks} checks passed, {p.AllItems.Count} items";
    }

    /// <summary>Scene 2: the child is the wind: a held button keeps the chimes ringing.</summary>
    public static async Task<string> RunWind()
    {
        checks = 0;
        StoryPlayer.BreathInput = false;
        var p = await Load(Concerto, "C5_02_Scena2", "o02");
        p.JumpTo("o02_maes_04");
        await Until(() => Logged(p, "o02_maes_04 without breath"), "the line without breath", 10);
        p.JumpTo("o02_int_01");
        await Until(() => p.WaitingInteractionInput, "the wind game listens", 10);
        p.SetSpeed(1f);
        p.PressLogicalHeld(3, p.Now, 2.0f);
        await Task.Delay(1200);
        Check(Playing(p, "x_o02_canna_la"), "the chimes ring while the button is held");
        await Task.Delay(1300);
        Check(!p.HeldButtons.Contains(3), "let go: the wind stops");
        p.ForcePass();
        p.SetSpeed(3f);
        return $"Concerto wind: {checks} checks passed";
    }

    /// <summary>Scene 3: who is playing? Four fingers, four instruments.</summary>
    public static async Task<string> RunRollCall()
    {
        checks = 0;
        var p = await Load(Concerto, "C5_03_Scena3", "o03");
        p.JumpTo("o03_int_01");
        await Ready(p, "o03_int_01");
        p.PressLogical(1);
        await Until(() => Logged(p, "o03_int_01 not passed"), "the piano is not the flute", 10);
        await Until(() => p.WaitingInteractionInput, "listen again", 30);
        p.PressLogical(4);
        await Until(() => Logged(p, "o03_int_01 passed"), "the flute, little finger", 10);
        await Ready(p, "o03_int_02");
        p.PressLogical(2);
        await Until(() => Logged(p, "o03_int_02 passed"), "the drums, middle finger", 10);
        await Ready(p, "o03_int_03");
        p.PressLogical(3);
        await Until(() => Logged(p, "o03_int_03 passed"), "the bell, ring finger", 10);
        return $"Concerto roll call: {checks} checks passed";
    }

    /// <summary>Scene 4-5: the chosen instrument plays in the concert; "again?" goes back to the choice.</summary>
    public static async Task<string> RunConcert()
    {
        checks = 0;
        var p = await Load(Concerto, "C5_04_Scena4", "o04");
        p.JumpTo("o04_int_01");
        await Ready(p, "o04_int_01");
        p.PressLogical(3);
        await Until(() => Logged(p, "instrument x_c01_campanella"), "the bell is chosen", 10);
        await Until(() => p.Current?.Id == "o04_int_02" && p.WaitingInteractionInput, "the warm-up listens", 30);
        p.PressLogicalHeld(1, p.Now, 1.5f);
        await Task.Delay(150);
        Check(Playing(p, "x_c01_campanella_re"), "the index plays the bell now");
        p.ForcePass();
        await Until(() => p.Current?.Id == "o05_int_01" && p.WaitingInteractionInput, "the concert starts", 60);
        Check(p.CurrentClip.StartsWith("x_o05_concerto_1"), "the first pass of the song, in the chosen register");
        p.PressLogicalHeld(4, p.Now, 1.5f);
        await Task.Delay(150);
        Check(Playing(p, "x_c01_campanella_do"), "the child plays along on the bell");
        p.JumpTo("o05_int_04");
        await Ready(p, "o05_int_04");
        p.PressLogical(StoryInteractionRules.Yes);
        await Until(() => p.Current?.Id == "o04_int_01", "again: back to the choice of the instrument", 20);
        Check(Logged(p, "jump to o04_int_01"), "the jump is logged");
        await Ready(p, "o04_int_01");
        p.PressLogical(4);
        await Until(() => Logged(p, "instrument x_f01_flauto"), "this time the flute", 10);
        p.JumpTo("o05_int_04");
        await Ready(p, "o05_int_04");
        p.PressLogical(StoryInteractionRules.No);
        await Until(() => p.section == "o99", "no more: the epilogue", 30);
        return $"Concerto: {checks} checks passed";
    }

    /// <summary>Chapter 1, Scene 2: the piano holds its note while the index is held, and explains it.</summary>
    public static async Task<string> RunPianoHeld()
    {
        checks = 0;
        var p = await Load("Assets/EchoQuest/Story/Scenes/Capitolo1_Pianoforte/", "C1_02_Scena2", "s02");
        p.JumpTo("s02_int_01");
        await Ready(p, "s02_int_01");
        p.SetSpeed(1f);
        p.PressLogicalHeld(1, p.Now, 2.0f);
        await Task.Delay(1500);
        Check(Playing(p, "x_piano_re") && p.HeldButtons.Contains(1), "the piano note goes on while the index is held");
        await Until(() => p.CurrentClip == "eq_s02_extra_05_nota_tenuta", "the Maestro explains held notes", 10);
        await Task.Delay(800);
        Check(!Playing(p, "x_piano_re"), "let go: the note stops");
        p.SetSpeed(3f);
        return $"Piano held notes: {checks} checks passed";
    }
}
