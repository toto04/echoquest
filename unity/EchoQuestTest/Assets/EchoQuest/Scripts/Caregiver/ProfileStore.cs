using EchoQuest.Story;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;

namespace EchoQuest.Caregiver
{
    public sealed class ProfileStore
    {
        public const int MaxProfiles = 4;
        public readonly string DirectoryPath;
        public readonly List<PlayerProfile> Profiles = new List<PlayerProfile>();
        private readonly List<Func<string>> m_Problems = new List<Func<string>>();
        public IReadOnlyList<string> Problems => m_Problems.Select(problem => problem()).ToArray();
        private readonly HashSet<string> m_ReadOnly = new HashSet<string>();
        public ProfileStore(string directory) { DirectoryPath = directory; }

        public void Load()
        {
            Profiles.Clear(); m_Problems.Clear(); m_ReadOnly.Clear();
            try
            {
                Directory.CreateDirectory(DirectoryPath);
                // Include orphaned backups so an interrupted first replacement is recoverable.
                var files = Directory.GetFiles(DirectoryPath, "*.json")
                    .Concat(Directory.GetFiles(DirectoryPath, "*.json.bak").Select(p => p.Substring(0, p.Length - 4)))
                    .Distinct().OrderBy(p => p, StringComparer.Ordinal);
                foreach (string path in files) LoadProfile(path);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            { m_Problems.Add(() => GameLanguage.T("Non riesco a leggere i profili. Controlla l'accesso alla cartella dei salvataggi.", "I can't read profiles. Check access to the save folder.")); }
        }

        private void LoadProfile(string path)
        {
            string id = Path.GetFileNameWithoutExtension(path);
            if (!Guid.TryParseExact(id, "N", out _)) return;
            try { Profiles.Add(Read(path, id)); }
            catch (FutureVersionException)
            {
                m_ReadOnly.Add(id);
                m_Problems.Add(() => GameLanguage.T("Un profilo richiede una versione più recente di EchoQuest. Il file è stato conservato.", "A profile requires a newer version of EchoQuest. Its file has been preserved."));
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                try
                {
                    Profiles.Add(Read(path + ".bak", id));
                    // Preserve the damaged original and backup until the caregiver can inspect them.
                    m_ReadOnly.Add(id);
                    m_Problems.Add(() => GameLanguage.T("Un profilo è stato recuperato dalla copia di sicurezza. È consultabile, ma non può salvare nuovi progressi finché il file danneggiato non viene ripristinato.", "A profile was recovered from backup. You can view it, but new progress cannot be saved until the damaged file is restored."));
                }
                catch (Exception backupError) when (backupError is IOException || backupError is UnauthorizedAccessException || backupError is ArgumentException || backupError is FutureVersionException)
                { m_Problems.Add(() => GameLanguage.T("Un profilo non è leggibile. I suoi file sono stati conservati; gli altri profili restano disponibili.", "A profile could not be read. Its files have been preserved. Other profiles are still available.")); }
            }
        }

        private static PlayerProfile Read(string path, string id)
        {
            var p = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
            if (p != null && p.version > PlayerProfile.CurrentVersion) throw new FutureVersionException();
            Validate(p, id);
            p.Upgrade();
            Validate(p, id);
            return p;
        }
        private static void Validate(PlayerProfile p, string id)
        {
            if (p == null || p.version < 1 || p.version > PlayerProfile.CurrentVersion || p.id != id || string.IsNullOrWhiteSpace(p.name) ||
                p.chapters == null || p.storyState == null || p.chapters.Any(c => c == null || string.IsNullOrEmpty(c.chapterId) || c.checkpoint == null) ||
                p.chapters.Select(c => c.chapterId).Distinct().Count() != p.chapters.Count)
                throw new ArgumentException("Salvataggio non valido.");
            if (p.version == 3)
            {
                if (p.dynamics == null) throw new ArgumentException("Stato della storia assente.");
                p.dynamics.Validate();
            }
            if (p.version >= 2 && p.chapters.Any(c => c.completedSections == null || c.entries == null ||
                c.entries.Any(e => e == null || string.IsNullOrEmpty(e.section) || e.state == null) ||
                c.entries.Select(e => e.section).Distinct().Count() != c.entries.Count ||
                c.completedSections.Distinct().Count() != c.completedSections.Count))
                throw new ArgumentException("Progressi delle scene non validi.");
        }
        public bool CanSave(PlayerProfile p) => !m_ReadOnly.Contains(p.id);
        public PlayerProfile Create(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || name.Length > 40 || name.Any(char.IsControl))
                throw new ArgumentException(GameLanguage.T("Scrivi un nome da 1 a 40 caratteri.", "Enter a name between 1 and 40 characters."));
            if (Profiles.Count >= MaxProfiles)
                throw new InvalidOperationException(GameLanguage.T("Puoi avere al massimo quattro profili su questo dispositivo.", "You can have up to four profiles on this device."));
            var profile = new PlayerProfile { id = Guid.NewGuid().ToString("N"), name = name };
            Save(profile);
            Profiles.Add(profile);
            return profile;
        }
        public void Save(PlayerProfile profile)
        {
            if (!Guid.TryParseExact(profile.id, "N", out _)) throw new ArgumentException("ID profilo non valido.");
            Validate(profile, profile.id);
            if (!CanSave(profile)) throw new IOException(GameLanguage.T("Il profilo recuperato è in sola lettura. Ripristina il salvataggio prima di giocare.", "The recovered profile is read-only. Restore the save before playing."));
            Directory.CreateDirectory(DirectoryPath);
            string path = Path.Combine(DirectoryPath, profile.id + ".json");
            string temp = path + ".tmp";
            string json = JsonUtility.ToJson(profile, true);
            using (var stream = new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush(true);
            }
            Read(temp, profile.id);
            if (File.Exists(path))
            {
                var previous = JsonUtility.FromJson<PlayerProfile>(File.ReadAllText(path));
                // Older builds cannot read newer files: keep the last copy each older version wrote.
                string old = path + ".v" + previous.version;
                if (previous.version < PlayerProfile.CurrentVersion && !File.Exists(old)) File.Copy(path, old);
                File.Replace(temp, path, path + ".bak");
            }
            else File.Move(temp, path);
        }
        private sealed class FutureVersionException : Exception { }
    }
}
