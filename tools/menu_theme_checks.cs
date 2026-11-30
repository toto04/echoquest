// Run in Play mode with script eval --file, followed by: return await MenuThemeChecks.Run();
// Uses a temporary profile store and restores the theme preference of this computer.
using System;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using UnityEngine;
using UnityEngine.UIElements;

public static class MenuThemeChecks
{
    const string Key = "EchoQuest.Caregiver.Theme";
    static int checks;
    static void Check(bool condition, string label) { if (!condition) throw new Exception(label); checks++; }
    static async Task Frames(int count = 3)
    {
        int frame = Time.frameCount;
        double end = Time.realtimeSinceStartupAsDouble + 5;
        while (Time.frameCount < frame + count && Time.realtimeSinceStartupAsDouble < end) await Task.Delay(10);
    }
    static void Submit(Button button)
    {
        using var ev = NavigationSubmitEvent.GetPooled();
        ev.target = button;
        button.SendEvent(ev);
    }

    public static async Task<string> Run()
    {
        checks = 0;
        var app = CaregiverApp.Instance;
        var profileField = typeof(CaregiverApp).GetField("m_Profile", BindingFlags.Instance | BindingFlags.NonPublic);
        var theme = (MenuTheme)typeof(CaregiverApp).GetField("m_Theme", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(app);
        var realStore = app.Store;
        var realProfile = profileField.GetValue(app);
        bool hadKey = PlayerPrefs.HasKey(Key);
        int previous = PlayerPrefs.GetInt(Key, 0);
        string directory = Path.Combine(Path.GetTempPath(), "echoquest-theme-" + Guid.NewGuid().ToString("N"));
        try
        {
            var store = new ProfileStore(directory); store.Load();
            var profile = store.Create("Prova");
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            app.SelectProfile(profile);
            app.ShowSettings();
            await Frames();

            foreach (var name in new[] { "theme-system", "theme-light", "theme-dark" })
                Check(app.Root.Q<Button>(name) != null, "settings offers " + name);

            Submit(app.Root.Q<Button>("theme-light"));
            await Frames();
            await Task.Delay(250); // focus is restored after the re-render
            Check(theme.Choice == ThemeChoice.Light && PlayerPrefs.GetInt(Key, -1) == 1, "light choice saved for the computer");
            Check(app.Root.ClassListContains("light"), "light class applied");
            Check(app.Root.Q<Button>("theme-light").ClassListContains("selected"), "light choice shown as selected");
            Check(app.Root.Q<Button>("theme-light") == app.Root.focusController.focusedElement, "focus stays on the choice");
            var page = app.Root.resolvedStyle.backgroundColor;
            Check(page.r > 0.9f && page.g > 0.9f, "light page background");

            Submit(app.Root.Q<Button>("theme-dark"));
            await Frames();
            Check(!app.Root.ClassListContains("light"), "dark choice removes light class");
            page = app.Root.resolvedStyle.backgroundColor;
            Check(page.r < 0.2f && page.g < 0.2f, "dark page background unchanged");

            Submit(app.Root.Q<Button>("theme-system"));
            await Frames();
            theme.Refresh(Time.realtimeSinceStartupAsDouble, true);
            double end = Time.realtimeSinceStartupAsDouble + 3;
            while (Time.realtimeSinceStartupAsDouble < end) { theme.Refresh(Time.realtimeSinceStartupAsDouble); await Task.Delay(50); }
            await Frames();
            Check(theme.Choice == ThemeChoice.System, "system choice saved");
            Check(app.Root.ClassListContains("light") == theme.SystemLight, "system choice follows the desktop");

            PlayerPrefs.SetInt(Key, (int)ThemeChoice.Light);
            app.ShowProfiles();
            await Frames();
            var intro = app.Root.Q<Label>(className: "intro-title");
            Check(intro != null && intro.text.Contains("#7B55A0"), "accent word purple in light theme");
            PlayerPrefs.SetInt(Key, (int)ThemeChoice.Dark);
            await Frames();
            Check(intro.text.Contains("#F6A26B"), "accent word apricot again without re-rendering");
            return "Menu theme: " + checks + " checks passed (system is " + (theme.SystemLight ? "light" : "dark") + ")";
        }
        finally
        {
            if (hadKey) PlayerPrefs.SetInt(Key, previous); else PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, realStore);
            profileField.SetValue(app, realProfile);
            if (realProfile != null) app.ShowHome(); else app.ShowProfiles();
            if (Directory.Exists(directory)) Directory.Delete(directory, true);
        }
    }
}
