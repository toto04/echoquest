using System;
using System.Collections;
using UnityEngine;

namespace EchoQuest.Story
{
    public partial class StoryPlayer
    {
        // A profile coordinator binds this explicitly. Opening a development scene keeps a separate state.
        public StoryDynamics Dynamics => StoryDynamicsSession.Current;
        public event Action DynamicsChanged;
        public ChallengeDifficulty EffectiveDifficulty { get; private set; } = ChallengeDifficulty.Standard;
        public bool DifficultySupported { get; private set; }
        public bool HasSpatializer => EchoQuest.Audio.BinauralAudio.Available;

        public void BindDynamics(StoryDynamics state)
        {
            StoryDynamicsSession.Bind(state);
        }
        public void SetDifficulty(ChallengeDifficulty difficulty)
        {
            if (!Enum.IsDefined(typeof(ChallengeDifficulty), difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));
            Dynamics.difficulty = difficulty;
            if (StoryDynamicsSession.ProfileBound) DynamicsChanged?.Invoke();
        }
        public void SetWindMotion(bool enabled)
        {
            Dynamics.windMotion = enabled;
            if (StoryDynamicsSession.ProfileBound) DynamicsChanged?.Invoke();
        }
        private void RememberDynamicChoice(StoryItem item, string branch)
        {
            Dynamics.Choose(item.Id, branch);
            Dynamics.Grant("choice:" + item.Id + ":" + branch);
            string unlock = StagingFor(item).UnlockEvent;
            if (unlock.Length > 0) Dynamics.Grant(unlock);
            if (StoryDynamicsSession.ProfileBound) DynamicsChanged?.Invoke();
        }
        private void RememberMusicalSuccess(StoryItem item)
        {
            if (m_ForcePass) return;
            bool changed = Dynamics.Grant("completed:" + item.Id);
            string unlock = StagingFor(item).UnlockEvent;
            if (unlock.Length > 0) changed |= Dynamics.Grant(unlock);
            if (changed && StoryDynamicsSession.ProfileBound) DynamicsChanged?.Invoke();
        }
        private ChallengeDifficulty? m_AnnouncedDifficulty;
        private bool m_AnnouncedMemory;

        private IEnumerator AnnounceDifficulty(InteractionSettings authored, ChallengeDifficulty selected, bool firstTry)
        {
            if (!ChallengeSettings.Supports(authored)) yield break;
            bool memory = authored.Attack && selected == ChallengeDifficulty.Challenge && firstTry;
            if (m_AnnouncedDifficulty == selected && m_AnnouncedMemory == memory ||
                m_AnnouncedDifficulty == null && selected == ChallengeDifficulty.Standard) yield break;
            var clip = Resources.Load<AudioClip>("StoryDynamics/difficulty_" + (memory ? "MemoryChallenge" : selected.ToString()));
            if (clip == null) { Debug.LogError("Missing difficulty instruction: " + selected); yield break; }
            var source = Spawn(clip, StagingEntry.Default, "MAESTRO BATTUTA", characterMarker, isVoice: true);
            yield return WaitForPlayback(source);
            m_AnnouncedDifficulty = selected;
            m_AnnouncedMemory = memory;
        }
        private InteractionSettings ResolveDifficulty(InteractionSettings authored, ChallengeDifficulty selected)
        {
            DifficultySupported = ChallengeSettings.Supports(authored);
            EffectiveDifficulty = DifficultySupported ? selected : ChallengeDifficulty.Standard;
            return ChallengeSettings.Resolve(authored, EffectiveDifficulty);
        }
    }
}
