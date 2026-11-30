// Run in Play mode. Uses disposable profile files and restores the real store.
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

public static class ToastChecks
{
    static int checks;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Check(bool condition, string label)
    { if (!condition) throw new Exception(label); checks++; }
    static async Task Until(Func<bool> condition, string label)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!condition())
        {
            if (watch.Elapsed.TotalSeconds > 12) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    { int frame = Time.frameCount; await Until(() => Time.frameCount > frame + 2, "frames"); }
    static void Click(Button button)
    { using var ev = NavigationSubmitEvent.GetPooled(); ev.target = button; button.SendEvent(ev); }
    static async Task Toggle(CaregiverApp app)
    {
        Click(app.Root.Q<Button>("auto-advance-setting"));
        await Until(() => app.Root.focusController.focusedElement == app.Root.Q<Button>("auto-advance-setting"), "focus returns to modified control");
        await Frames();
    }
    public static async Task<string> Run()
    {
        checks = 0;
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        var noticeField = typeof(CaregiverApp).GetField("m_Notice", Private);
        var originalNotice = noticeField.GetValue(app);
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-toast-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            var profile = store.Create("Toast test");
            app.SelectProfile(profile); app.ShowSettings(); await Frames();
            float contentHeight = app.Root.Q<VisualElement>(className: "page").layout.height;
            await Toggle(app);
            var toast = app.Root.Q<Label>("preferences-toast");
            Check(toast.resolvedStyle.display == DisplayStyle.Flex && toast.text == "Preferenze salvate.", "save success shows a toast");
            Check(app.Root.Q<Label>("status-message").resolvedStyle.display == DisplayStyle.None, "success does not create a page banner");
            Check(Math.Abs(contentHeight - app.Root.Q<VisualElement>(className: "page").layout.height) < 1, "toast does not move page content");
            Check(toast.worldBound.width < app.Root.worldBound.width / 3 && toast.worldBound.height < 60, "toast is compact");
            Check(!toast.focusable && toast.pickingMode == PickingMode.Ignore, "toast does not intercept focus or clicks");
            var accessibility = (MenuAccessibility)typeof(CaregiverApp).GetField("m_Accessibility", Private).GetValue(app);
            var nodes = (Dictionary<VisualElement, AccessibilityNode>)typeof(MenuAccessibility).GetField("m_Nodes", Private).GetValue(accessibility);
            Check(nodes[toast].isActive, "visible toast is exposed to accessibility");
            var untilField = typeof(CaregiverApp).GetField("m_SavedToastUntil", Private);
            double firstDeadline = (double)untilField.GetValue(app);
            await Toggle(app);
            Check((double)untilField.GetValue(app) > firstDeadline, "a repeated save renews the toast duration");
            await Until(() => app.Root.Q<Label>("preferences-toast").resolvedStyle.display == DisplayStyle.None, "toast expires automatically");
            Check(app.Root.Q<Label>("preferences-toast").resolvedStyle.display == DisplayStyle.None, "toast automatically disappears");
            app.ShowProfiles(); await Frames();
            Check(app.Root.Q<Label>("preferences-toast").resolvedStyle.display == DisplayStyle.None &&
                app.Root.Q<Label>("status-message").resolvedStyle.display == DisplayStyle.None, "expired success does not return after navigation");
            string blocked = Path.Combine(directory, "blocked"); File.WriteAllText(blocked, "not a directory");
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, new ProfileStore(blocked));
            app.ShowSettings(); await Frames(); await Toggle(app);
            var error = app.Root.Q<Label>("status-message");
            Check(error.resolvedStyle.display == DisplayStyle.Flex && error.text.Contains("non salvata") &&
                app.Root.Q<Label>("preferences-toast").resolvedStyle.display == DisplayStyle.None, "save failure stays an error rather than a success toast");
            untilField.SetValue(app, 1d); await Frames();
            Check(error.resolvedStyle.display == DisplayStyle.Flex, "toast expiry never dismisses a save failure");
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            await Toggle(app);
            Check(app.Root.Q<Label>("status-message").resolvedStyle.display == DisplayStyle.None &&
                app.Root.Q<Label>("preferences-toast").resolvedStyle.display == DisplayStyle.Flex, "successful retry replaces the error with a toast");
            return "Save toast: " + checks + " checks passed";
        }
        finally
        {
            typeof(CaregiverApp).GetMethod("HideSavedToast", Private).Invoke(app, null);
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", Private).SetValue(app, originalProfile);
            noticeField.SetValue(app, originalNotice);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
