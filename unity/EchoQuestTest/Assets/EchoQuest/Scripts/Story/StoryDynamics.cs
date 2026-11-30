using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoQuest.Story
{
    public enum ChallengeDifficulty { Guided, Standard, Challenge }

    /// <summary>Serializable state owned by a child profile, or by a separate development session.</summary>
    [Serializable]
    public sealed class StoryDynamics
    {
        [Serializable] public sealed class Choice { public string id, branch; }
        public ChallengeDifficulty difficulty = ChallengeDifficulty.Standard;
        public bool windMotion = true;
        public List<string> events = new List<string>();
        public List<Choice> choices = new List<Choice>();

        public bool Has(string id) => !string.IsNullOrEmpty(id) && events.Contains(id);
        public bool Grant(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) throw new ArgumentException("Evento privo di ID.");
            if (events.Contains(id)) return false;
            events.Add(id);
            return true;
        }
        public void Choose(string id, string branch)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(branch)) throw new ArgumentException("Scelta incompleta.");
            var choice = choices.Find(c => c.id == id);
            if (choice != null) events.Remove("choice:" + id + ":" + choice.branch);
            if (choice == null) choices.Add(new Choice { id = id, branch = branch });
            else choice.branch = branch;
        }
        public bool Allows(StagingEntry staging) =>
            (staging.RequiresEvent.Length == 0 || Has(staging.RequiresEvent)) &&
            (staging.ExcludesEvent.Length == 0 || !Has(staging.ExcludesEvent));

        public void Validate()
        {
            if (!Enum.IsDefined(typeof(ChallengeDifficulty), difficulty) || events == null || choices == null)
                throw new ArgumentException("Stato narrativo non valido.");
            var seen = new HashSet<string>();
            foreach (var id in events)
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) throw new ArgumentException("Eventi non validi.");
            seen.Clear();
            foreach (var choice in choices)
                if (choice == null || string.IsNullOrWhiteSpace(choice.id) || string.IsNullOrWhiteSpace(choice.branch) || !seen.Add(choice.id))
                    throw new ArgumentException("Scelte non valide.");
        }
        public StoryDynamics Copy()
        {
            Validate();
            return JsonUtility.FromJson<StoryDynamics>(JsonUtility.ToJson(this));
        }
    }

    public static class StoryDynamicsSession
    {
        public static StoryDynamics Current { get; private set; } = new StoryDynamics();
        public static bool ProfileBound { get; private set; }
        public static void Bind(StoryDynamics state)
        {
            if (state == null) throw new ArgumentNullException(nameof(state));
            state.Validate();
            Current = state;
            ProfileBound = true;
        }
        public static void EnterDevelopment()
        {
            if (!ProfileBound) return;
            Current = Current.Copy();
            ProfileBound = false;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetDevelopment() { Current = new StoryDynamics(); ProfileBound = false; }
    }

    public static class ChallengeSettings
    {
        public static InteractionSettings Resolve(InteractionSettings original, ChallengeDifficulty difficulty)
        {
            if (!Enum.IsDefined(typeof(ChallengeDifficulty), difficulty)) throw new ArgumentOutOfRangeException(nameof(difficulty));
            var copy = original.Snapshot();
            // Only call-and-echo rounds have authored examples suitable for this first difficulty variant.
            // Free answers, pieces and attack rounds keep their authored form and their instructions.
            if (original.Mode != InteractionMode.Battle || original.FreeAnswer || original.Attack || original.Pieces.Count > 0) return copy;
            if (difficulty == ChallengeDifficulty.Guided) copy.ShortExchange = false;
            if (difficulty == ChallengeDifficulty.Challenge) copy.ShortExchange = true;
            return copy;
        }
        public static bool Supports(InteractionSettings original) => original.Mode == InteractionMode.Battle &&
            !original.FreeAnswer && !original.Attack && original.Pieces.Count == 0;
    }

    public static class WindTrajectory
    {
        public static Vector3 Position(Vector3 centre, float radius, float startDegrees, float sweepDegrees, float progress)
        {
            if (!float.IsFinite(radius) || radius <= 0 || !float.IsFinite(startDegrees) || !float.IsFinite(sweepDegrees))
                throw new ArgumentOutOfRangeException(nameof(radius), "Traiettoria non valida.");
            float angle = (startDegrees + sweepDegrees * Mathf.Clamp01(progress)) * Mathf.Deg2Rad;
            return centre + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
        }
    }
}
