// Run in Play mode. Uses temporary profiles and a virtual controller, never pairs hardware.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using EchoQuest.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

public static class SettingsLayoutChecks
{
    static int checks;
    static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
    static void Check(bool condition, string label)
    { if (!condition) throw new Exception(label); checks++; }
    static async Task Until(Func<bool> ready, string label)
    {
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (!ready())
        {
            if (watch.Elapsed.TotalSeconds > 15) throw new Exception("Timeout: " + label);
            await Task.Delay(10);
        }
    }
    static async Task Frames()
    { int frame = Time.frameCount; await Until(() => Time.frameCount > frame + 2, "frames"); }
    public static async Task<string> Run()
    {
        checks = 0;
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        var originalController = EchoQuestController.current;
        bool enabled = app.enabled, compact = app.Root.ClassListContains("compact");
        var width = app.Root.style.width; var height = app.Root.style.height;
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-settings-layout-" + Guid.NewGuid().ToString("N"));
        EchoQuestController simulated = null;
        try
        {
            var store = new ProfileStore(directory); store.Load();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            var profile = store.Create("Settings test");
            app.SelectProfile(profile); app.ShowSettings(); await Frames();
            Check(app.Root.Query<VisualElement>(className: "device-row").ToList().Count == 3, "controller, microphone and headphones have separate rows");
            Check(app.Root.Q<Label>("microphone-status").text == "Non in uso", "disabled voice answers do not claim microphone readiness");
            Check(app.Root.Q<Label>("headphones-status").text == "Collegale al PC", "headphone row gives instructions without claiming detection");
            var back = app.Root.Q<Button>("back-home");
            Check(back.text == "Torna indietro" && back.parent.ClassListContains("settings-return") &&
                back.parent.Q<VisualElement>(className: "settings-return-copy") != null, "return action and restart explanation share one group");
            simulated = InputSystem.AddDevice<EchoQuestController>(); simulated.MakeCurrent();
            var controllerStatus = app.Root.Q<Label>("controller-status");
            await Until(() => controllerStatus.text == "Collegato", "controller status refresh");
            Check(ReferenceEquals(controllerStatus, app.Root.Q<Label>("controller-status")), "connection status refreshes without rebuilding the page");
            InputSystem.RemoveDevice(simulated); simulated = null;
            if (originalController != null) originalController.MakeCurrent();
            await Until(() => controllerStatus.text == (originalController != null ? "Collegato" : "Non collegato"), "controller removal refresh");
            Check(originalController != null || app.Root.Q<Label>("controller-hint").text.Contains("Bluetooth"), "disconnected controller has its own pairing instructions");
            profile.voiceAnswers = true;
            app.ShowSettings(); await Frames();
            Check(new[] { "Disponibile", "Non rilevato", "Non disponibile" }.Contains(app.Root.Q<Label>("microphone-status").text), "enabled voice answers show actual availability");
            string spoken = (string)typeof(CaregiverApp).GetMethod("ScreenDescription", Private).Invoke(app, null);
            Check(spoken.Contains(app.Root.Q<Label>("microphone-status").text) && spoken.Contains("Collega le cuffie"), "voice guide includes device status and headphone instructions");
            profile.StartChapter(StoryCatalog.Find("piano"), true);
            profile.Checkpoint("piano", "p00", new NarrativeState());
            app.enabled = false; // Render both CSS variants independently of the physical Editor window width.
            foreach (bool narrow in new[] { false, true })
            foreach (bool large in new[] { false, true })
            {
                profile.largeText = large;
                app.Root.style.width = narrow ? 700 : 1440;
                app.Root.style.height = narrow ? 1000 : 900;
                app.ShowSettings();
                app.Root.EnableInClassList("compact", narrow);
                await Frames();
                var rows = app.Root.Query<VisualElement>(className: "device-row").ToList();
                Check(rows[0].worldBound.yMax <= rows[1].worldBound.yMin + 1 && rows[1].worldBound.yMax <= rows[2].worldBound.yMin + 1,
                    "device rows do not overlap, narrow=" + narrow + ", large=" + large);
                foreach (var row in rows)
                foreach (var label in row.Query<Label>().ToList().Where(l => l.resolvedStyle.display != DisplayStyle.None))
                    if (label.worldBound.xMin < row.worldBound.xMin - 1 || label.worldBound.xMax > row.worldBound.xMax + 1)
                        throw new Exception("Device text escapes its row");
                checks++;
                var action = app.Root.Q<Button>("back-home");
                var copy = app.Root.Q<VisualElement>(className: "settings-return-copy");
                Check(narrow ? copy.worldBound.yMax <= action.worldBound.yMin + 1 : copy.worldBound.xMax <= action.worldBound.xMin + 1,
                    "return action does not overlap its explanation, narrow=" + narrow + ", large=" + large);
            }
            var returnButton = app.Root.Q<Button>("back-home");
            using (var ev = NavigationSubmitEvent.GetPooled()) { ev.target = returnButton; returnButton.SendEvent(ev); }
            Check(app.Page == "home", "return action opens the story menu");
            return "Settings composition: " + checks + " checks passed";
        }
        finally
        {
            if (simulated != null) InputSystem.RemoveDevice(simulated);
            if (originalController != null) originalController.MakeCurrent();
            app.enabled = enabled;
            app.Root.style.width = width; app.Root.style.height = height;
            app.Root.EnableInClassList("compact", compact);
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            typeof(CaregiverApp).GetField("m_Profile", Private).SetValue(app, originalProfile);
            app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
