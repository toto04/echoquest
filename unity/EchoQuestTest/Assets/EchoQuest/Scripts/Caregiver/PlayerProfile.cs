using System;
using System.Collections.Generic;
using System.Linq;
using EchoQuest.Story;

namespace EchoQuest.Caregiver
{
    [Serializable] public sealed class NarrativeState
    {
        public string register = "", instrument = "x_piano", nextScene = "", nextFrom = "";
        public NarrativeState Copy() => new NarrativeState
        { register = register, instrument = instrument, nextScene = nextScene, nextFrom = nextFrom };
    }

    [Serializable] public sealed class SectionCheckpoint
    {
        public string section;
        public NarrativeState state = new NarrativeState();
    }

    [Serializable] public sealed class ChapterProgress
    {
        public string chapterId, section;
        public bool completed, replay;
        public NarrativeState checkpoint = new NarrativeState();
        public List<string> completedSections = new List<string>();
        public List<SectionCheckpoint> entries = new List<SectionCheckpoint>();
        public SectionCheckpoint Entry(string id) => entries.FirstOrDefault(e => e.section == id);
    }

    [Serializable] public sealed class PlayerProfile
    {
        public const int CurrentVersion = 3;
        public int version = CurrentVersion;
        public string id, name, lastChapter = "";
        public bool voiceAnswers, largeText;
        public bool autoAdvance = true;
        public NarrativeState storyState = new NarrativeState();
        /// <summary>Choices, hidden events, difficulty and wind motion: bound to the story while this profile plays.</summary>
        public StoryDynamics dynamics = new StoryDynamics();
        public List<ChapterProgress> chapters = new List<ChapterProgress>();

        public ChapterProgress Progress(string chapterId) => chapters.FirstOrDefault(c => c.chapterId == chapterId);
        public bool Completed(string chapterId) => Progress(chapterId)?.completed == true;
        public bool Available(ChapterDefinition chapter) => Completed(chapter.id) ||
            (chapter.requires ?? Array.Empty<string>()).All(Completed);
        public string State(ChapterDefinition chapter)
        {
            if (!Available(chapter)) return GameLanguage.T("Da sbloccare", "Locked");
            var progress = Progress(chapter.id);
            if (progress?.completed == true) return GameLanguage.T("Completato", "Completed");
            return progress == null ? GameLanguage.T("Disponibile", "Available") : GameLanguage.T("In corso", "In progress");
        }
        public ChapterProgress StartChapter(ChapterDefinition chapter, bool restart)
        {
            if (!Available(chapter)) throw new InvalidOperationException(GameLanguage.T("Capitolo ancora da sbloccare.", "Chapter is still locked."));
            var progress = Progress(chapter.id);
            if (progress == null)
            {
                progress = new ChapterProgress { chapterId = chapter.id };
                chapters.Add(progress);
            }
            if (restart || !chapter.HasSection(progress.section))
            {
                progress.section = chapter.sections[0].id;
                progress.checkpoint = storyState.Copy();
                progress.checkpoint.nextScene = progress.checkpoint.nextFrom = "";
                progress.replay = progress.completed;
            }
            lastChapter = chapter.id;
            return progress;
        }
        public void Checkpoint(string chapterId, string section, NarrativeState state)
        {
            var progress = Progress(chapterId) ?? throw new InvalidOperationException(GameLanguage.T("Capitolo non avviato.", "Chapter has not been started."));
            progress.section = section;
            progress.checkpoint = state.Copy();
            var entry = progress.Entry(section);
            if (entry == null)
            {
                entry = new SectionCheckpoint { section = section };
                progress.entries.Add(entry);
            }
            entry.state = state.Copy();
        }
        public bool CanVisit(ChapterDefinition chapter, string section)
        {
            if (!chapter.HasSection(section)) return false;
            var progress = Progress(chapter.id);
            return progress != null && (progress.completed || progress.section == section ||
                progress.Entry(section) != null || section == chapter.sections[0].id);
        }
        public void FinishSection(ChapterDefinition chapter, string section, NarrativeState state = null)
        {
            var progress = Progress(chapter.id) ?? throw new InvalidOperationException(GameLanguage.T("Capitolo non avviato.", "Chapter has not been started."));
            if (!chapter.HasSection(section)) throw new ArgumentException("Scena inesistente.");
            if (!progress.completedSections.Contains(section)) progress.completedSections.Add(section);
            int next = Array.FindIndex(chapter.sections, s => s.id == section) + 1;
            if (next < chapter.sections.Length && progress.Entry(chapter.sections[next].id) == null)
                progress.entries.Add(new SectionCheckpoint
                { section = chapter.sections[next].id, state = (state ?? progress.checkpoint).Copy() });
        }
        public void Upgrade()
        {
            if (version == 1) UpgradeFromVersion1();
            if (version == 2)
            {
                dynamics ??= new StoryDynamics();
                version = 3;
            }
        }
        private void UpgradeFromVersion1()
        {
            autoAdvance = true;
            foreach (var progress in chapters)
            {
                progress.entries ??= new List<SectionCheckpoint>();
                progress.completedSections ??= new List<string>();
                var chapter = StoryCatalog.Find(progress.chapterId);
                if (chapter == null) continue;
                int current = Array.FindIndex(chapter.sections, s => s.id == progress.section);
                for (int i = 0; i < chapter.sections.Length; i++)
                {
                    if (!progress.completed && i > current) break;
                    string id = chapter.sections[i].id;
                    var state = id == progress.section ? progress.checkpoint.Copy() : storyState.Copy();
                    if (id != progress.section) state.nextScene = state.nextFrom = "";
                    progress.entries.Add(new SectionCheckpoint { section = id, state = state });
                    if (progress.completed || i < current) progress.completedSections.Add(id);
                }
            }
            version = 2;
        }
        public void Complete(string chapterId, NarrativeState state)
        {
            var progress = Progress(chapterId) ?? throw new InvalidOperationException(GameLanguage.T("Capitolo non avviato.", "Chapter has not been started."));
            if (!progress.replay) storyState = state.Copy();
            progress.completed = true;
            // A finished replay offers a new replay, rather than resuming its epilogue.
            progress.section = "";
        }
    }
}
