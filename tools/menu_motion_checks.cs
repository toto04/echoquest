// Run with Unity script eval --file, followed by Run(), or await RunRuntime() in Play mode.
// Runtime checks use a temporary profile store and restore the app preference; OS settings are read only.
using System;
using System.IO;
using System.Threading.Tasks;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using EchoQuest.Caregiver;
using UnityEngine;
using UnityEngine.UIElements;

public static class MenuMotionChecks
{
    private static async Task Frames(int count = 3)
    {
        int start = Time.frameCount;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (Time.frameCount < start + count)
        {
            if (watch.Elapsed.TotalSeconds > 10) throw new Exception("Game view is not updating.");
            await Task.Delay(10);
        }
    }
    public static async Task<string> RunRuntime()
    {
        const string key = "EchoQuest.Caregiver.ReduceMotion";
        bool hadPreference = PlayerPrefs.HasKey(key);
        int originalPreference = PlayerPrefs.GetInt(key);
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        var keyboard = InputSystem.AddDevice<Keyboard>();
        var inputBehavior = InputSystem.settings.editorInputBehaviorInPlayMode;
        InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-motion-" + Guid.NewGuid().ToString("N"));
        int checks = 0;
        void Check(bool condition, string label)
        { if (!condition) throw new Exception(label); checks++; }
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            app.ShowProfiles(); await Frames();
            // F4 works before a profile exists, without depending on OS preference.
            PlayerPrefs.SetInt(key, 0);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F4));
            await Frames();
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            await Frames();
            Check(PlayerPrefs.GetInt(key) == 1 && app.Root.ClassListContains("reduce-motion"), "F4 enables reduced motion on first-run screen");
            foreach (var note in app.Root.Query<VisualElement>(className: "note").ToList())
                Check(note.style.translate.value.y.value == 0, "first-run notes are static under reduced motion");
            app.SelectProfile(store.Create("Motion test"));
            app.ShowSettings(); await Frames();
            var toggle = app.Root.Q<Button>("motion-toggle");
            Check(toggle != null && toggle.text == "Attivo", "settings expose current manual preference");
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = toggle; toggle.SendEvent(ev); }
            await Frames();
            Check(PlayerPrefs.GetInt(key) == 0 && app.Root.Q<Button>("motion-toggle").text == "Segui il sistema", "settings restore system behavior");
            return "Menu motion Play mode: " + checks + " checks passed";
        }
        finally
        {
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = inputBehavior;
            if (hadPreference) PlayerPrefs.SetInt(key, originalPreference); else PlayerPrefs.DeleteKey(key);
            PlayerPrefs.Save();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
    public static string Run()
    {
        int checks = 0;
        void Check(bool condition, string label)
        { if (!condition) throw new Exception(label); checks++; }
        var root = new VisualElement();
        var notes = new VisualElement[4];
        for (int i = 0; i < notes.Length; i++)
        {
            notes[i] = new VisualElement { pickingMode = PickingMode.Ignore };
            notes[i].AddToClassList("note"); root.Add(notes[i]);
        }
        var motion = new NoteMotion(root);
        for (int frame = 0; frame < 240; frame++) motion.Update(false, true, 1f / 60);
        bool moved = false;
        foreach (var note in notes)
        {
            var position = note.style.translate.value;
            Check(Mathf.Abs(position.x.value) <= 2 && Mathf.Abs(position.y.value) <= 5, "small decorative movement");
            moved |= Mathf.Abs(position.y.value) > 0.1f;
            Check(!note.focusable && note.pickingMode == PickingMode.Ignore, "decorations stay outside interaction");
        }
        Check(moved, "notes oscillate with motion allowed");
        Check(notes[0].style.translate.value.y.value != notes[1].style.translate.value.y.value, "notes are out of phase");
        float before = notes[0].style.translate.value.y.value;
        motion.Update(false, false, 2);
        Check(notes[0].style.translate.value.y.value == before, "hidden or unfocused screen freezes movement");
        motion.Update(true, true, 0.016f);
        foreach (var note in notes)
            Check(note.style.translate.value.x.value == 0 && note.style.translate.value.y.value == 0, "reduced motion restores static artwork");
        for (int frame = 0; frame < 60; frame++) motion.Update(true, true, 0.016f);
        Check(notes[0].style.translate.value.y.value == 0, "reduced motion stays still");
        motion.Update(false, true, 10);
        Check(Mathf.Abs(notes[0].style.translate.value.y.value) < 0.1f, "resume eases in without catching up to elapsed time");
        return "Menu motion: " + checks + " checks passed";
    }
}
