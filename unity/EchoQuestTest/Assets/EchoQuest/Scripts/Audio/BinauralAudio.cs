using UnityEngine;
using AudioSettings = UnityEngine.AudioSettings;

namespace EchoQuest.Audio
{
    /// <summary>Direct HRTF rendering. Story distance curves and room reverb stay under the game's control.</summary>
    public static class BinauralAudio
    {
        public const string SpatializerName = "Steam Audio Spatializer";
        /// <summary>The project mixes in stereo, but Unity downmixes to the driver's layout. On a mono driver
        /// (also what Unity reports for devices it can't map, such as the 10-channel GoXLR Mini) Steam Audio's
        /// binaural output is silent, so spatial sources fall back to Unity's own panning.</summary>
        public static bool OutputIsStereo =>
            AudioSettings.GetConfiguration().speakerMode == AudioSpeakerMode.Stereo &&
            AudioSettings.driverCapabilities != AudioSpeakerMode.Mono;
        public static bool Available
        {
            get
            {
#if STEAMAUDIO_ENABLED
                return AudioSettings.GetSpatializerPluginName() == SpatializerName &&
                    !SteamAudio.SteamAudioSettings.Singleton.hrtfDisabled && OutputIsStereo;
#else
                return false;
#endif
            }
        }

        public static void SetListener(Transform listener)
        {
#if STEAMAUDIO_ENABLED
            if (Available && listener != null) SteamAudio.SteamAudioManager.NotifyAudioListenerChangedTo(listener);
#endif
        }

        public static bool Configure(AudioSource source)
        {
            if (!Available || source.spatialBlend == 0) return false;
#if STEAMAUDIO_ENABLED
            var binaural = source.GetComponent<SteamAudio.SteamAudioSource>();
            if (binaural == null) binaural = source.gameObject.AddComponent<SteamAudio.SteamAudioSource>();
            binaural.directBinaural = true;
            // Continuous wind exposes discontinuities between nearest-neighbour HRTFs.
            binaural.interpolation = SteamAudio.HRTFInterpolation.Bilinear;
            binaural.perspectiveCorrection = false;
            binaural.distanceAttenuation = false;
            binaural.airAbsorption = false;
            binaural.occlusion = false;
            binaural.transmission = false;
            binaural.reflections = false;
            binaural.pathing = false;
            source.spatialize = true;
            return true;
#else
            return false;
#endif
        }
    }
}
