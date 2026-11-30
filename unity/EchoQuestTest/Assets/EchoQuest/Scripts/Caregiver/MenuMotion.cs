using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UIElements;

namespace EchoQuest.Caregiver
{
    public sealed class MenuMotion
    {
        private const string PreferenceKey = "EchoQuest.Caregiver.ReduceMotion";
        // Keep decorations still until the system preference is known.
        public bool SystemReduced { get; private set; } = true;
        public bool Reduced => SystemReduced || UserReduced;
        public bool UserReduced
        {
            get => PlayerPrefs.GetInt(PreferenceKey, 0) == 1;
            set { PlayerPrefs.SetInt(PreferenceKey, value ? 1 : 0); PlayerPrefs.Save(); }
        }
        private double m_NextRead;
#if UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
        private Task<bool> m_LinuxRead;
#endif
        public void Refresh(double now, bool force = false)
        {
#if UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
            if (m_LinuxRead != null)
            {
                if (!m_LinuxRead.IsCompleted) return;
                SystemReduced = m_LinuxRead.GetAwaiter().GetResult();
                m_LinuxRead = null;
            }
#endif
            if (!force && now < m_NextRead) return;
            m_NextRead = now + 2;
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            SystemReduced = !SystemParametersInfo(0x1042, 0, out bool enabled, 0) || !enabled;
#elif UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
            IntPtr workspace = SendObject(objc_getClass("NSWorkspace"), sel_registerName("sharedWorkspace"));
            SystemReduced = workspace == IntPtr.Zero || SendBool(workspace, sel_registerName("accessibilityDisplayShouldReduceMotion"));
#elif UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
            m_LinuxRead = Task.Run(ReadLinux);
#else
            SystemReduced = true;
#endif
        }
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
        [DllImport("user32.dll", EntryPoint = "SystemParametersInfoW")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SystemParametersInfo(uint action, uint param,
            [MarshalAs(UnmanagedType.Bool)] out bool value, uint flags);
#elif UNITY_EDITOR_OSX || (UNITY_STANDALONE_OSX && !UNITY_EDITOR)
        private const string ObjC = "/usr/lib/libobjc.A.dylib";
        [DllImport(ObjC)] private static extern IntPtr objc_getClass(string name);
        [DllImport(ObjC)] private static extern IntPtr sel_registerName(string name);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")] private static extern IntPtr SendObject(IntPtr target, IntPtr selector);
        [DllImport(ObjC, EntryPoint = "objc_msgSend")]
        [return: MarshalAs(UnmanagedType.I1)]
        private static extern bool SendBool(IntPtr target, IntPtr selector);
#elif UNITY_EDITOR_LINUX || (UNITY_STANDALONE_LINUX && !UNITY_EDITOR)
        private static bool ReadLinux()
        {
            // This is the GTK/GNOME preference; desktops without it keep decorations still.
            try
            {
                using var process = Process.Start(new ProcessStartInfo("gsettings", "get org.gnome.desktop.interface enable-animations")
                { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true });
                if (process == null) return true;
                if (!process.WaitForExit(1000)) { process.Kill(); return true; }
                return process.ExitCode != 0 || process.StandardOutput.ReadToEnd().Trim() != "true";
            }
            catch (Exception e) when (e is Win32Exception || e is InvalidOperationException)
            { return true; }
        }
#endif
    }

    public sealed class NoteMotion
    {
        private readonly VisualElement[] m_Notes;
        private float m_Elapsed;
        private bool m_AtRest = true;
        public NoteMotion(VisualElement root) => m_Notes = root.Query<VisualElement>(className: "note").ToList().ToArray();

        public void Update(bool reduced, bool visibleAndFocused, float deltaTime)
        {
            if (reduced)
            {
                if (!m_AtRest)
                    foreach (var note in m_Notes) note.style.translate = new Translate(0, 0);
                m_AtRest = true;
                m_Elapsed = 0;
                return;
            }
            if (!visibleAndFocused) return;
            // Clamp the first frame after a pause so returning to the app never jumps ahead.
            m_Elapsed += Mathf.Clamp(deltaTime, 0, 0.05f);
            m_AtRest = false;
            for (int i = 0; i < m_Notes.Length; i++)
            {
                float phase = i * 1.25f;
                float t = m_Elapsed * (2 * Mathf.PI / (6.2f + i * 0.55f));
                // Ease in from the resting illustration; keep letterforms upright.
                float start = Mathf.SmoothStep(0, 1, m_Elapsed / 1.2f);
                float x = Mathf.Sin(t * 0.65f + phase) * 2 * start;
                float y = Mathf.Sin(t + phase) * (4 + i % 2) * start;
                m_Notes[i].style.translate = new Translate(x, y);
            }
        }
    }
}
