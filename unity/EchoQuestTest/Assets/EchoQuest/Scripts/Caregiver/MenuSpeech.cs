using EchoQuest.Story;
using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;

namespace EchoQuest.Caregiver
{
    // Local system voices keep the menu usable where Unity has no native screen-reader bridge.
    public sealed class MenuSpeech : IDisposable
    {
        private Process m_Process;
        private const string PrefKey = "EchoQuest.Caregiver.VoiceGuide";
        // Off by default: with a mouse, hearing every click and keystroke is confusing.
        // F2 turns it on, and the choice is remembered on this computer.
        public bool Enabled
        {
            get => PlayerPrefs.GetInt(PrefKey, 0) == 1;
            set { PlayerPrefs.SetInt(PrefKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        public string Problem { get; private set; } = "";
        // force: an explicit request (F3, the F2 hint) speaks even with the guide off.
        public void Speak(string text, bool force = false)
        {
            if ((!Enabled && !force) || string.IsNullOrWhiteSpace(text)) return;
            Stop();
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            string encodedText = Convert.ToBase64String(Encoding.UTF8.GetBytes(text));
            string command = "Add-Type -AssemblyName System.Speech; $s=New-Object System.Speech.Synthesis.SpeechSynthesizer; " +
                "$s.SelectVoiceByHints([System.Speech.Synthesis.VoiceGender]::NotSet, [System.Speech.Synthesis.VoiceAge]::NotSet, 1, [System.Globalization.CultureInfo]::GetCultureInfo('" + GameLanguage.T("it", "en") + "')); $s.Speak([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String('" + encodedText + "'))); $s.Dispose()";
            string file = "powershell.exe";
            string arguments = "-NoProfile -NonInteractive -EncodedCommand " + Convert.ToBase64String(Encoding.Unicode.GetBytes(command));
#elif UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
            string file = "/usr/bin/say";
            string arguments = "-v " + GameLanguage.T("Alice", "Daniel") + " -- " + Quote(text);
#elif UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
            string file = File.Exists("/usr/bin/espeak-ng") ? "/usr/bin/espeak-ng" : "/usr/bin/espeak";
            if (!File.Exists(file)) { Problem = GameLanguage.T("Guida vocale non disponibile: installa espeak-ng sul computer.", "Voice guide unavailable: install espeak-ng on this computer."); return; }
            string arguments = "-v " + GameLanguage.T("it", "en-gb") + " -s 165 -- " + Quote(text);
#else
            Problem = GameLanguage.T("Guida vocale non disponibile su questa piattaforma.", "Voice guide unavailable on this platform.");
            return;
#endif
#if UNITY_STANDALONE || UNITY_EDITOR
            try
            {
                m_Process = Process.Start(new ProcessStartInfo(file, arguments)
                { UseShellExecute = false, CreateNoWindow = true });
                Problem = "";
            }
            catch (Exception e) when (e is System.ComponentModel.Win32Exception || e is InvalidOperationException)
            { Problem = GameLanguage.T("Non riesco ad avviare la guida vocale del computer.", "I can't start the computer's voice guide."); }
#endif
        }
        private static string Quote(string text) => "\"" + text.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        public void Stop()
        {
            if (m_Process == null) return;
            try { if (!m_Process.HasExited) m_Process.Kill(); }
            catch (InvalidOperationException) { }
            finally { m_Process.Dispose(); m_Process = null; }
        }
        public void Dispose() => Stop();
    }
}
