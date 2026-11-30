using System;
using UnityEngine;

namespace EchoQuest.Story
{
    public enum Language { Italian = 0, English = 1 }

    // The language of the story audio, the menu and the spoken yes/no answers (docs/italiano-inglese.md).
    // It is per computer, like the theme: the adult chooses it once in the settings.
    public static class GameLanguage
    {
        private const string PreferenceKey = "EchoQuest.Language";

        // English clips have the same names as the Italian ones, under these folders.
        public const string EnglishFolder = "en";

        public static event Action Changed;

        public static bool IsSpokenSound(string name) => name == "s01_sfx_26" || name == "x_t05_bacchetta" ||
            name == "x_c05_bacchetta" || name == "x_f01_conta" || name == "x_o05_finale" ||
            name.StartsWith("x_t02_conta_", StringComparison.Ordinal);


        public static Language Current
        {
            get => (Language)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 1);
            set
            {
                if (!Enum.IsDefined(typeof(Language), value)) throw new ArgumentOutOfRangeException(nameof(value));
                if (value == Current) return;
                PlayerPrefs.SetInt(PreferenceKey, (int)value);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        public static bool English => Current == Language.English;

        /// <summary>The Italian or the English text, for the current language.</summary>
        public static string T(string italian, string english) => English ? english : italian;

        /// <summary>A Resources folder in the current language: "StoryDynamics" or "en/StoryDynamics".</summary>
        public static string ResourcesFolder(string folder) => English ? EnglishFolder + "/" + folder : folder;
    }
}
