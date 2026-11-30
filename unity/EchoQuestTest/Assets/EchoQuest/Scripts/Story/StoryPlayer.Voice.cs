// Spoken Sì/No answers (docs/risposte-a-voce.md): where the thumbs' Yes and No count, a "sì" or "no" said into the
// microphone counts too (VoiceAnswers listens and calls VoiceAnswer). The buttons always work as well.
namespace EchoQuest.Story
{
    public partial class StoryPlayer
    {
        /// <summary>Setting for an adult: listen for spoken answers (when the speech model is installed).</summary>
        public static bool VoiceAnswers = true;

        private bool m_ListenYesNo;
        public int VoiceWindow { get; private set; }
        internal void InvalidateVoiceWindow() => VoiceWindow++;

        /// <summary>True while a Yes or No is being waited for and nobody in the story is speaking, so the microphone
        /// does not hear the Maestro's own "sì" from the loudspeakers.</summary>
        public bool ListensForYesNo => !EchoQuest.Caregiver.CaregiverApp.IsOpen && VoiceAnswers && m_CapturingInteraction && m_ListenYesNo && !Paused && !VoicePlaying;

        private bool VoicePlaying
        {
            get
            {
                foreach (var s in Active)
                    if (s != null && s.IsVoice && s.Source != null && s.Source.isPlaying) return true;
                return false;
            }
        }

        private string m_QuestionSpeaker = "MAESTRO BATTUTA";
        private StagingEntry m_QuestionStaging = StagingEntry.Default;
        private SpatialSource m_RepeatSource;
        private float m_NextRepeat;

        public static string SpeechRepeatSpeaker(string character)
        {
            string name = (character ?? "").ToLowerInvariant();
            if (name.Contains("maestro")) return "maestro";
            if (name.Contains("narratore")) return "narratore";
            if (name.Contains("vento") || name.Contains("sbuffo")) return "vento";
            return null;
        }

        /// <summary>Ask again without ending the choice or changing its answer.</summary>
        public void VoiceNotUnderstood()
        {
            if (!ListensForYesNo || UnityEngine.Time.realtimeSinceStartup < m_NextRepeat || m_RepeatSource != null) return;
            string speaker = SpeechRepeatSpeaker(m_QuestionSpeaker);
            if (speaker == null) return;
            var clip = LocalizedResource("VoiceAnswers", "eq_ripeti_" + speaker);
            if (clip == null) return;
            m_NextRepeat = UnityEngine.Time.realtimeSinceStartup + clip.length + 3f;
            Status = GameLanguage.T("Non ho sentito bene, potresti ripetere?", "I didn't quite hear. Could you say that again?");
            m_RepeatSource = Spawn(clip, m_QuestionStaging, m_QuestionSpeaker, null, isVoice: true);
        }

        private void StopVoiceRepeat()
        {
            if (m_RepeatSource != null) m_RepeatSource.Stop();
            m_RepeatSource = null;
        }

        /// <summary>A spoken answer: the same as the thumb button, and logged as heard.</summary>
        public void VoiceAnswer(int button, string heard)
        {
            if (!ListensForYesNo || (button != StoryInteractionRules.Yes && button != StoryInteractionRules.No)) return;
            LogEvent($"voice {ButtonName(button)} (heard \"{heard}\")");
            m_InteractionInput.Enqueue((button, Now));
        }
    }
}
