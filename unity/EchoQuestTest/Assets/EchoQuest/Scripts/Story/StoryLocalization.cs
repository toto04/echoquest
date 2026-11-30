using System;
using System.Collections.Generic;
using UnityEngine;

namespace EchoQuest.Story
{
    public static class StoryLocalization
    {
        [Serializable] private sealed class Entry { public string id, text; }
        [Serializable] private sealed class Table { public Entry[] entries; }
        private static Dictionary<string, string> s_English;

        public static string Text(string id, string italian)
        {
            if (!GameLanguage.English) return italian;
            if (s_English == null)
            {
                var asset = Resources.Load<TextAsset>("en/story-texts");
                if (asset == null) throw new InvalidOperationException("English story text table is missing.");
                s_English = new Dictionary<string, string>();
                foreach (var entry in JsonUtility.FromJson<Table>(asset.text).entries)
                    s_English.Add(entry.id, entry.text);
            }
            return s_English.TryGetValue(id, out var text) ? text : "[Missing English text: " + id + "]";
        }

        public static string Character(string character)
        {
            if (!GameLanguage.English) return character;
            if (character.Contains("MAESTRO") || character.Contains("LONTANA")) return "MAESTRO BATON";
            if (character.Contains("VENTO") || character.Contains("SBUFFO")) return "PUFF";
            if (character.Contains("NARRATORE")) return "NARRATOR";
            return character;
        }
    }
}
