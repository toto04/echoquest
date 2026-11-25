// Evaluate in Play mode, followed by: return await StoryMixRuntimeChecks.Run();
using System;
using System.Linq;
using System.Threading.Tasks;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class StoryMixRuntimeChecks
{
    static int checks;
    static void Check(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
        checks++;
    }

    static async Task Until(Func<bool> condition, string message, double seconds = 15)
    {
        double end = Time.realtimeSinceStartupAsDouble + seconds;
        while (!condition())
        {
            if (Time.realtimeSinceStartupAsDouble >= end) throw new Exception("Timeout: " + message);
            await Task.Delay(5);
        }
    }

    static async Task<StoryPlayer> Load(string chapter, string scene)
    {
        bool loaded = false;
        string path = "Assets/EchoQuest/Story/Scenes/" + chapter + "/" + scene + ".unity";
        void OnLoaded(Scene s, LoadSceneMode _) { if (s.path == path) loaded = true; }
        SceneManager.sceneLoaded += OnLoaded;
        StoryPlayer p = null;
        try
        {
            SceneManager.LoadScene(path);
            await Until(() => loaded && (p = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>()) != null, scene);
        }
        finally { SceneManager.sceneLoaded -= OnLoaded; }
        p.SetSpeed(1f);
        return p;
    }

    static async Task<SpatialSource> Playing(StoryPlayer p, string id)
    {
        SpatialSource source = null;
        await Until(() => (source = p.Active.FirstOrDefault(s => s != null && s.Label == id && s.Source.isPlaying)) != null, id);
        return source;
    }

    static void Focus(SpatialSource s, string id)
    {
        Check(s.InFocus && s.Source.reverbZoneMix == 0 && s.CutoffHz == 0, id + " stays clear and dry");
        if (s.Is3D)
        {
            var curve = s.Source.GetCustomCurve(AudioSourceCurveType.CustomRolloff);
            Check(s.Source.spatialBlend == 1 && s.Source.rolloffMode == AudioRolloffMode.Custom &&
                  Mathf.Approximately(curve.Evaluate(.1f), 1f) && Mathf.Approximately(curve.Evaluate(.8f), 1f),
                  id + " keeps direction without losing level at distance");
        }
    }

    public static async Task<string> Run()
    {
        checks = 0;
        foreach (var spec in new[] {
            ("Capitolo1_Pianoforte", "C1_04_Scena4", "s04_int_01", "x_piano_", "x_s04_libero", "s02_sfx_04"),
            ("Capitolo2_Tamburo", "C2_01_Scena1", "t01_int_01", "x_t01_tamburo_", "x_t01_marcia", "t00_sfx_01"),
            ("Capitolo3_Campanella", "C3_01_Scena1", "c01_int_01", "x_c01_campanella_", "x_c01_accordo", "c01_sfx_01") })
        {
            var p = await Load(spec.Item1, spec.Item2);
            p.JumpTo(spec.Item3);
            await Until(() => p.WaitingInteractionInput, "free play " + spec.Item3);
            var bed = await Playing(p, spec.Item5);
            Check(bed.Source.volume <= .401f && !bed.InFocus, spec.Item5 + " leaves room for the instrument");
            string[] names = { "re", "fa", "la", "do" };
            for (int i = 0; i < names.Length; i++)
            {
                p.PressLogical(i + 1);
                var hit = await Playing(p, spec.Item4 + names[i]);
                Focus(hit, hit.Label);
                Check(!hit.Is3D && hit.Source.volume >= .99f, hit.Label + " sounds at full level at the listener");
            }
            p.JumpTo(spec.Item6);
            var demo = await Playing(p, spec.Item6);
            Focus(demo, spec.Item6);
        }
        var orchestra = await Load("Capitolo1_Pianoforte", "C1_00_Intro");
        orchestra.JumpTo("p00_sfx_17");
        var foregroundLoop = await Playing(orchestra, "p00_sfx_17");
        Focus(foregroundLoop, "orchestra under narration");
        await Until(() => orchestra.Active.Any(s => s != null && s.IsVoice && s.Source.timeSamples > 0), "narrator over orchestra");
        Check(foregroundLoop != null && foregroundLoop.TargetGain >= .99f, "foreground orchestra remains present under narration");
        var bell = await Load("Capitolo3_Campanella", "C3_02_Scena2");
        foreach (var direction in new[] { ("c02_int_01", "x_c02_sinistra", -1), ("c02_int_02", "x_c02_destra", 1) })
        {
            bell.JumpTo(direction.Item1);
            var source = await Playing(bell, direction.Item2);
            Focus(source, direction.Item2);
            Check(source.Is3D && source.transform.position.x * direction.Item3 > 0, direction.Item2 + " keeps its side");
        }
        bell.JumpTo("c02_int_03");
        var moving = await Playing(bell, "x_c02_movimento");
        Focus(moving, "moving bell");
        Check(moving.transform.position.x > 0, "moving bell starts on the right");
        await Until(() => moving != null && moving.transform.position.x < -4.9f, "moving bell reaches the left");
        Check(moving.Source.volume >= .99f, "moving bell stays audible through the movement");
        return $"Story mix: {checks} checks passed across three chapters";
    }
}
