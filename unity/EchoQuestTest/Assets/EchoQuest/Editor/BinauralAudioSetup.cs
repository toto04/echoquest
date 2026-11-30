using EchoQuest.Audio;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using AudioSettings = UnityEngine.AudioSettings;

namespace EchoQuest.Editor
{
    public sealed class BinauralAudioSetup : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;

        [MenuItem("EchoQuest/Audio/Configure Binaural Audio")]
        public static void Configure()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode before configuring audio.");
#if STEAMAUDIO_ENABLED
            var manager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0];
            var serialized = new SerializedObject(manager);
            serialized.FindProperty("m_SpatializerPlugin").stringValue = BinauralAudio.SpatializerName;
            serialized.FindProperty("Default Speaker Mode").intValue = (int)AudioSpeakerMode.Stereo;
            serialized.ApplyModifiedProperties();
            var settings = SteamAudio.SteamAudioSettings.Singleton;
            // The vendor creates its settings with a null array, but its startup expects Length.
            settings.SOFAFiles ??= System.Array.Empty<SteamAudio.SOFAFile>();
            settings.audioEngine = SteamAudio.AudioEngineType.Unity;
            settings.hrtfDisabled = false;
            settings.perspectiveCorrection = false;
            settings.hrtfVolumeGainDB = 0;
            settings.sceneType = SteamAudio.SceneType.Default;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
#else
            throw new BuildFailedException("Install the pinned Steam Audio Unity plugin before configuring binaural audio.");
#endif
        }

        public void OnPreprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            bool desktop = target == BuildTarget.StandaloneLinux64 || target == BuildTarget.StandaloneWindows64 || target == BuildTarget.StandaloneOSX;
            if (desktop && !BinauralAudio.Available)
                throw new BuildFailedException("Desktop binaural build requires Steam Audio Spatializer, HRTF enabled and stereo output. Run EchoQuest/Audio/Configure Binaural Audio.");
        }
    }
}
