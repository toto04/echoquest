using EchoQuest.Story;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace EchoQuest.Caregiver
{
    [Serializable] public sealed class StoryDefinition
    {
        public string id, title, description, englishTitle, englishDescription;
        public string Title => GameLanguage.T(title, englishTitle);
        public string Description => GameLanguage.T(description, englishDescription);
        public ChapterDefinition[] chapters;
    }

    [Serializable] public sealed class ChapterDefinition
    {
        public string id, title, description, folder, sequence, staging, englishTitle, englishDescription;
        public string Title => GameLanguage.T(title, englishTitle);
        public string Description => GameLanguage.T(description, englishDescription);
        public string[] requires;
        public SectionDefinition[] sections;
        public string ScenePath(string section = null)
        {
            var entry = sections.FirstOrDefault(s => s.id == section) ?? sections[0];
            return $"Assets/EchoQuest/Story/Scenes/{folder}/{entry.scene}.unity";
        }
        public bool HasSection(string section) => sections.Any(s => s.id == section);
    }

    [Serializable] public sealed class SectionDefinition
    {
        public string id, scene, title, englishTitle;
        public string Title => GameLanguage.T(title, englishTitle);
    }

    public static class StoryCatalog
    {
        [Serializable] private sealed class Catalog { public StoryDefinition[] stories; }
        private static StoryDefinition[] s_Stories;
        public static IReadOnlyList<StoryDefinition> Stories => s_Stories ??= Load();
        public static IEnumerable<ChapterDefinition> Chapters => Stories.SelectMany(s => s.chapters);
        public static ChapterDefinition Find(string id) => Chapters.FirstOrDefault(c => c.id == id);
        public static ChapterDefinition ForSequence(string sequence) => Chapters.FirstOrDefault(c => c.sequence == sequence);

        private static StoryDefinition[] Load()
        {
            var asset = Resources.Load<TextAsset>("Caregiver/stories");
            if (asset == null) throw new InvalidOperationException("Catalogo delle storie assente.");
            var stories = JsonUtility.FromJson<Catalog>(asset.text)?.stories;
            Validate(stories);
            return stories;
        }

        public static void Validate(StoryDefinition[] stories)
        {
            if (stories == null || stories.Length == 0) throw new ArgumentException("Catalogo vuoto.");
            var ids = new HashSet<string>();
            var storyIds = new HashSet<string>();
            foreach (var story in stories)
            {
                if (string.IsNullOrWhiteSpace(story.id) || !storyIds.Add(story.id) || story.chapters == null || story.chapters.Length == 0)
                    throw new ArgumentException("Storia non valida o duplicata.");
                foreach (var chapter in story.chapters)
                {
                    if (string.IsNullOrWhiteSpace(chapter.id) || !ids.Add(chapter.id) || chapter.sections == null || chapter.sections.Length == 0)
                        throw new ArgumentException("Capitolo non valido o duplicato.");
                    if (chapter.sections.Any(s => string.IsNullOrEmpty(s.id) || string.IsNullOrEmpty(s.scene)) ||
                        chapter.sections.Select(s => s.id).Distinct().Count() != chapter.sections.Length)
                        throw new ArgumentException("Punti di ripresa non validi.");
                }
            }
            var chapters = stories.SelectMany(s => s.chapters).ToArray();
            var visited = new HashSet<string>();
            var visiting = new HashSet<string>();
            void Visit(ChapterDefinition c)
            {
                if (visited.Contains(c.id)) return;
                if (!visiting.Add(c.id)) throw new ArgumentException("Ciclo nei prerequisiti.");
                foreach (var required in c.requires ?? Array.Empty<string>())
                {
                    var parent = chapters.FirstOrDefault(p => p.id == required);
                    if (parent == null) throw new ArgumentException("Prerequisito inesistente: " + required);
                    Visit(parent);
                }
                visiting.Remove(c.id);
                visited.Add(c.id);
            }
            foreach (var c in chapters) Visit(c);
        }
    }
}
