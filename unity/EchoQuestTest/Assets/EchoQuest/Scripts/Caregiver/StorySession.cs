using System;
using System.IO;
using System.Linq;
using EchoQuest.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoQuest.Caregiver
{
    public static class StorySession
    {
        public static ProfileStore Store { get; private set; }
        public static PlayerProfile Profile { get; private set; }
        public static ChapterDefinition Chapter { get; private set; }
        public static StoryPlayer Player { get; private set; }
        public static string SaveProblem { get; private set; } = "";
        public static bool Active => Profile != null && Chapter != null;
        private static string s_ExpectedScene;
        public static SceneTransition Transition { get; } = new SceneTransition();
        public static bool Owns(StoryPlayer player) => Active && Player == player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reset()
        {
            // Whatever plays next without a profile must not write into the last one.
            if (StoryDynamicsSession.ProfileBound) StoryDynamicsSession.EnterDevelopment();
            if (Player != null) Player.DynamicsChanged -= SaveDynamics;
            Store = null; Profile = null; Chapter = null; Player = null;
            s_ExpectedScene = null; SaveProblem = ""; Transition.Clear();
        }

        public static void Launch(ProfileStore store, PlayerProfile profile, ChapterDefinition chapter, bool restart)
        {
            if (!store.CanSave(profile)) throw new IOException(GameLanguage.T("Questo profilo è in sola lettura: ripristina prima il salvataggio.", "This profile is read-only. Restore the save first."));
            var progress = profile.StartChapter(chapter, restart);
            Store = store; Profile = profile; Chapter = chapter; Player = null;
            Transition.Clear();
            Apply(progress.checkpoint);
            StoryDynamicsSession.Bind(profile.dynamics);
            StoryPlayer.PlayedChapters.Clear();
            foreach (var c in StoryCatalog.Chapters.Where(c => profile.Completed(c.id)))
                StoryPlayer.PlayedChapters.Add(c.sections[0].scene.Split('_')[0]);
            StoryPlayer.VoiceAnswers = profile.voiceAnswers;
            StoryPlayer.BreathInput = false;
            s_ExpectedScene = chapter.ScenePath(progress.section);
            Save();
            SceneManager.LoadScene(s_ExpectedScene);
        }

        public static void Attach(StoryPlayer player)
        {
            if (!Active) return;
            if (SceneManager.GetActiveScene().path != s_ExpectedScene ||
                player.sequence == null || player.sequence.name != Chapter.sequence)
            { EnterDevelopment(); return; }
            s_ExpectedScene = null;
            if (Player != null) Player.DynamicsChanged -= SaveDynamics;
            Player = player;
            player.DynamicsChanged -= SaveDynamics;
            player.DynamicsChanged += SaveDynamics;
            var progress = Profile.Progress(Chapter.id);
            player.section = progress.section;
            player.startFrom = "";
            player.continueToNextSection = true;
            Apply(progress.checkpoint);
        }

        public static NarrativeState Capture() => new NarrativeState
        {
            register = StoryPlayer.ChosenRegister, instrument = StoryPlayer.ChosenInstrument,
            nextScene = StoryPlayer.NextChapterScene, nextFrom = StoryPlayer.NextChapterFrom,
        };
        private static void Apply(NarrativeState state)
        {
            StoryPlayer.ChosenRegister = state.register;
            StoryPlayer.ChosenInstrument = state.instrument;
            StoryPlayer.NextChapterScene = state.nextScene;
            StoryPlayer.NextChapterFrom = state.nextFrom;
        }
        public static void Checkpoint(StoryPlayer player)
        {
            if (!Active || Player != player) return;
            Profile.Checkpoint(Chapter.id, player.section, Capture());
            Save();
        }
        public static void EndSection(StoryPlayer player)
        {
            if (!Owns(player)) return;
            Profile.FinishSection(Chapter, player.section, Capture());
            if (player.section == Chapter.sections[Chapter.sections.Length - 1].id)
                Profile.Complete(Chapter.id, Capture());
            Save();
            Transition.Begin(Profile.autoAdvance);
        }
        public static bool GoToSection(string section)
        {
            if (!Active || Player == null || !Profile.CanVisit(Chapter, section)) return false;
            var progress = Profile.Progress(Chapter.id);
            if (progress.completed) progress.replay = true;
            var entry = progress.Entry(section);
            var state = entry?.state.Copy() ?? Profile.storyState.Copy();
            if (entry == null) state.nextScene = state.nextFrom = "";
            Transition.Clear();
            Apply(state);
            Player.PlayManagedSection(section);
            return true;
        }
        public static bool NextSection()
        {
            if (!Active || Player == null) return false;
            if (Transition.AtEnd) return Transition.Request();
            int current = Array.FindIndex(Chapter.sections, s => s.id == Player.section);
            return current >= 0 && current + 1 < Chapter.sections.Length && GoToSection(Chapter.sections[current + 1].id);
        }
        // A choice or an unlocked bonus is saved at once, not only at the next checkpoint.
        private static void SaveDynamics() { if (Active) Save(); }
        public static bool Save()
        {
            if (Store == null || Profile == null) return true;
            try { Store.Save(Profile); SaveProblem = ""; return true; }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                SaveProblem = GameLanguage.T("Non riesco a salvare i progressi. La sessione resta in memoria. Controlla l'accesso alla cartella e riprova prima di chiudere.", "I can't save progress. The session remains in memory. Check folder access and try again before closing.");
                CaregiverApp.Instance?.Notify(SaveProblem);
                return false;
            }
        }
        public static bool SkipCompletedScene(string scene)
        {
            var chapter = StoryCatalog.Chapters.FirstOrDefault(c => c.sections.Any(s => s.scene == scene));
            return chapter != null && Profile.Completed(chapter.id);
        }
        public static bool Finish(StoryPlayer player)
        {
            if (!Active || Player != player) return false;
            string next = StoryPlayer.NextChapterScene;
            Profile.Complete(Chapter.id, Capture());
            bool saved = Save();
            var chapter = StoryCatalog.Chapters.FirstOrDefault(c => c.sections.Any(s => s.scene == next));
            if (saved && chapter != null && Profile.Available(chapter) && !Profile.Completed(chapter.id))
                Launch(Store, Profile, chapter, true);
            else CaregiverApp.Instance?.ShowHome();
            return true;
        }
        public static void EnterDevelopment()
        {
            if (!Active) return;
            Reset();
            StoryPlayer.NextChapterScene = StoryPlayer.NextChapterFrom = "";
            CaregiverApp.Instance?.OnDevelopmentMode();
        }
    }
}
