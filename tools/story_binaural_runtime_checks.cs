using System;
using System.Threading.Tasks;
using EchoQuest.Audio;
using EchoQuest.Story;
using UnityEngine;

public static class StoryBinauralRuntimeChecks
{
    public static async Task<string> Run()
    {
        int checks = 0;
        void Check(bool value, string name) { if (!value) throw new Exception(name); checks++; }
        Check(Application.isPlaying, "Run in Play mode in the Binaural Wind Test scene");
        Check(BinauralAudio.Available, "Steam Audio HRTF and stereo are active");
        Check(SteamAudio.SteamAudioManager.Simulator != null, "native backend initialized");
        var player = UnityEngine.Object.FindAnyObjectByType<StoryPlayer>();
        var clip = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EchoQuest/Story/Audio/Sfx/s04_sfx_06.wav");
        Check(player != null && player.listener != null && clip != null, "probe setup");
        var spatial = new GameObject("Binaural check", typeof(AudioSource), typeof(SpatialSource)).GetComponent<SpatialSource>();
        var narrator = new GameObject("Narrator check", typeof(AudioSource), typeof(SpatialSource)).GetComponent<SpatialSource>();
        try
        {
            spatial.Init(player, player.listener, clip, new StagingEntry { Position = Vector3.forward * 3, InFocus = true, Volume = .1f }, "wind", null, loop: true);
            var hrtf = spatial.GetComponent<SteamAudio.SteamAudioSource>();
            Check(spatial.Source.spatialize && hrtf != null && hrtf.directBinaural, "3D sources use HRTF");
            Check(hrtf.interpolation == SteamAudio.HRTFInterpolation.Bilinear, "smooth directional interpolation");
            Check(!hrtf.distanceAttenuation && !hrtf.airAbsorption && !hrtf.occlusion && !hrtf.reflections && !hrtf.pathing, "no duplicate distance or room simulation");
            Check(spatial.Source.rolloffMode == AudioRolloffMode.Custom && spatial.Source.reverbZoneMix == 0, "foreground mix preserved");
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            float interpolation = 0, direct = 0;
            while (!(spatial.Source.GetSpatializerFloat(7, out interpolation) && interpolation == 1 &&
                     spatial.Source.GetSpatializerFloat(30, out direct) && direct == 1))
            {
                if (Time.realtimeSinceStartupAsDouble >= deadline) throw new Exception("Native HRTF parameters did not become active");
                await Task.Delay(10);
            }
            Check(interpolation == 1 && direct == 1, "native renderer accepts interpolation and direct HRTF");
            narrator.Init(player, player.listener, clip, new StagingEntry { Volume = .01f }, "narrator", null, isVoice: true, loop: true);
            Check(narrator.Source.spatialBlend == 0 && !narrator.Source.spatialize, "narrator stays centered");
            Check(narrator.GetComponent<SteamAudio.SteamAudioSource>() == null, "narrator bypasses HRTF");
            Check(!BinauralAudio.Configure(narrator.Source), "explicit configuration also preserves 2D sources");
        }
        finally
        {
            spatial.Stop();
            narrator.Stop();
        }
        return checks + " binaural runtime checks passed";
    }
}
