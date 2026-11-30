using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoQuest.Caregiver
{
    [Serializable] public sealed class NarrativeState
    {
        public string register = "", instrument = "x_piano", nextScene = "", nextFrom = "";
        public NarrativeState Copy() => new NarrativeState
        { register = register, instrument = instrument, nextScene = nextScene, nextFrom = nextFrom };
    }

    [Serializable] public sealed class ChapterProgress
    {
        public string chapterId, section;
        public bool completed, replay;
        public NarrativeState checkpoint = new NarrativeState();
    }

    [Serializable] public sealed class PlayerProfile
    {
        public int version = 1;
        public string id, name, lastChapter = "";
        public bool voiceAnswers, largeText;
        public NarrativeState storyState = new NarrativeState();
        public List<ChapterProgress> chapters = new List<ChapterProgress>();

        public ChapterProgress Progress(string chapterId) => chapters.FirstOrDefault(c => c.chapterId == chapterId);
        public bool Completed(string chapterId) => Progress(chapterId)?.completed == true;
        public bool Available(ChapterDefinition chapter) => Completed(chapter.id) ||
            (chapter.requires ?? Array.Empty<string>()).All(Completed);
        public string State(ChapterDefinition chapter)
        {
            if (!Available(chapter)) return "Da sbloccare";
            var progress = Progress(chapter.id);
            if (progress?.completed == true) return "Completato";
            return progress == null ? "Disponibile" : "In corso";
        }
        public ChapterProgress StartChapter(ChapterDefinition chapter, bool restart)
        {
            if (!Available(chapter)) throw new InvalidOperationException("Capitolo ancora da sbloccare.");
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
            var progress = Progress(chapterId) ?? throw new InvalidOperationException("Capitolo non avviato.");
            progress.section = section;
            progress.checkpoint = state.Copy();
        }
        public void Complete(string chapterId, NarrativeState state)
        {
            var progress = Progress(chapterId) ?? throw new InvalidOperationException("Capitolo non avviato.");
            if (!progress.replay) storyState = state.Copy();
            progress.completed = true;
            // A finished replay offers a new replay, rather than resuming its epilogue.
            progress.section = "";
        }
    }
}
