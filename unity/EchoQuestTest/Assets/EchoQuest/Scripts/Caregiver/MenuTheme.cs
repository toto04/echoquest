using EchoQuest.Story;
using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;

namespace EchoQuest.Caregiver
{
    public enum ThemeChoice { System = 0, Light = 1, Dark = 2 }

    // Light or dark menu. The choice is per computer, like reduced motion: it depends on
    // the room and the screen, not on the child. "System" follows the desktop setting.
    public sealed class MenuTheme
    {
        private const string PreferenceKey = "EchoQuest.Caregiver.Theme";
        // Until the desktop answers, keep the original dark look.
        public bool SystemLight { get; private set; }
        public ThemeChoice Choice
        {
            get => (ThemeChoice)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 0), 0, 2);
            set { PlayerPrefs.SetInt(PreferenceKey, (int)value); PlayerPrefs.Save(); }
        }
        public bool Light => Choice == ThemeChoice.Light || (Choice == ThemeChoice.System && SystemLight);

        private double m_NextRead;
        private Task<bool?> m_Read;

        public void Refresh(double now, bool force = false)
        {
            if (m_Read != null)
            {
                if (!m_Read.IsCompleted) return;
                bool? light = m_Read.IsFaulted ? null : m_Read.Result;
                if (light.HasValue) SystemLight = light.Value;
                m_Read = null;
            }
            if (Choice != ThemeChoice.System && !force) return;
            if (!force && now < m_NextRead) return;
            m_NextRead = now + 3;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            SystemLight = ReadWindows() ?? SystemLight;
#elif UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
            m_Read = Task.Run(ReadMac);
#elif UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
            m_Read = Task.Run(ReadLinux);
#endif
        }

        public static string Label(ThemeChoice choice) =>
            choice == ThemeChoice.Light ? GameLanguage.T("Chiaro", "Light") : choice == ThemeChoice.Dark ? GameLanguage.T("Scuro", "Dark") : GameLanguage.T("Sistema", "System");

#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        // HKCU\...\Themes\Personalize\AppsUseLightTheme: 1 light, 0 dark.
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int RegGetValueW(UIntPtr hkey, string subKey, string value, uint flags,
            out uint type, out uint data, ref uint size);
        private static bool? ReadWindows()
        {
            uint size = 4;
            int result = RegGetValueW(new UIntPtr(0x80000001u), @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 0x00000010 /* RRF_RT_REG_DWORD */, out _, out uint data, ref size);
            return result == 0 ? data != 0 : (bool?)null;
        }
#endif
#if UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        // "Dark" when the Mac is in dark mode; the key is missing (exit code 1) in light mode.
        private static bool? ReadMac()
        {
            var output = Run("/usr/bin/defaults", "read -g AppleInterfaceStyle", out int exit);
            if (output == null) return null;
            return !(exit == 0 && output.Trim().Equals("Dark", StringComparison.OrdinalIgnoreCase));
        }
#endif
#if UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
        // GNOME 42+ and most GTK desktops: color-scheme 'prefer-dark' / 'prefer-light' / 'default'.
        // 'default' falls back to the GTK theme name, which usually ends in "-dark".
        private static bool? ReadLinux()
        {
            string scheme = Run("gsettings", "get org.gnome.desktop.interface color-scheme", out int exit);
            if (scheme != null && exit == 0)
            {
                if (scheme.Contains("prefer-dark")) return false;
                if (scheme.Contains("prefer-light")) return true;
            }
            string theme = Run("gsettings", "get org.gnome.desktop.interface gtk-theme", out exit);
            if (theme == null || exit != 0) return null;
            return !theme.ToLowerInvariant().Contains("dark");
        }
#endif
#if !(UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR))
        private static string Run(string file, string arguments, out int exit)
        {
            exit = -1;
            try
            {
                using var process = Process.Start(new ProcessStartInfo(file, arguments)
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
                if (process == null) return null;
                if (!process.WaitForExit(1000)) { process.Kill(); return null; }
                exit = process.ExitCode;
                return process.StandardOutput.ReadToEnd();
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            { return null; }
        }
#endif
    }
}
