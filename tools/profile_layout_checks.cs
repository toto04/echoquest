// Run in Play mode with: script run --file tools/profile_layout_checks.cs --entry ProfileLayoutChecks.Run
// Uses an in-memory store and restores the real profile; it never writes profile files.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using EchoQuest.Caregiver;
using UnityEngine;
using UnityEngine.UIElements;

public static class ProfileLayoutChecks
{
    static async Task Layout()
    {
        int frame = Time.frameCount;
        var watch = System.Diagnostics.Stopwatch.StartNew();
        while (Time.frameCount < frame + 3)
        {
            if (watch.Elapsed.TotalSeconds > 20) throw new Exception("Editor did not render profile layout");
            await Task.Delay(10);
        }
    }
    public static async Task<string> Run()
    {
        var app = CaregiverApp.Instance;
        var originalStore = app.Store;
        var originalProfile = app.SelectedProfile;
        var flags = BindingFlags.Instance | BindingFlags.NonPublic;
        var profileField = typeof(CaregiverApp).GetField("m_Profile", flags);
        var draftField = typeof(CaregiverApp).GetField("m_ProfileNameDraft", flags);
        var originalDraft = draftField.GetValue(app);
        var store = new ProfileStore(Path.Combine(Path.GetTempPath(), "echoquest-profile-layout-" + Guid.NewGuid().ToString("N")));
        var root = app.Root;
        var width = root.style.width;
        var height = root.style.height;
        try
        {
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, store);
            int checks = 0;
            foreach (var size in new[] { new Vector2(1460, 680), new Vector2(1280, 720), new Vector2(1440, 900) })
            foreach (bool large in new[] { false, true })
            foreach (int count in new[] { 0, 1, 2, 3, 4 })
            {
                root.style.width = size.x; root.style.height = size.y;
                store.Profiles.Clear();
                string[] names = { "Bianca", "Alessandro", "Sofia", "Luca", "Gabriele" };
                for (int i = 0; i < count; i++)
                    store.Profiles.Add(new PlayerProfile { id = Guid.NewGuid().ToString("N"), name = names[i] });
                profileField.SetValue(app, new PlayerProfile { name = "Layout", largeText = large });
                app.ShowProfiles(); await Layout();
                var scroll = root.Q<ScrollView>("page-scroll");
                scroll.scrollOffset = Vector2.zero; await Layout();
                string scenario = size + ", large=" + large + ", profiles=" + count;
                Fits(root, scenario); checks++;
                if (root.Query<Button>(className: "profile-button").ToList().Count != count ||
                    root.Q<Button>("profiles-next") != null || root.Q<Button>("profiles-previous") != null)
                    throw new Exception("Profiles are not all visible on one page: " + scenario);
                checks++;
                bool full = count == ProfileStore.MaxProfiles;
                if ((root.Q<TextField>("profile-name") == null) != full ||
                    (root.Q<Button>("create-profile") == null) != full ||
                    (root.Q<Label>(className: "profile-limit") != null) != full)
                    throw new Exception("Profile capacity is not reflected in the creation form: " + scenario);
                checks++;
                if (count == 4)
                {
                    var cards = root.Query<Button>(className: "profile-button").ToList();
                    if (Math.Abs(cards[0].worldBound.y - cards[1].worldBound.y) > 1 ||
                        Math.Abs(cards[2].worldBound.y - cards[3].worldBound.y) > 1 ||
                        cards[2].worldBound.y <= cards[0].worldBound.y ||
                        Math.Abs(cards[0].worldBound.x - cards[2].worldBound.x) > 1 ||
                        Math.Abs(cards[1].worldBound.x - cards[3].worldBound.x) > 1)
                        throw new Exception("Four profiles do not form a two-by-two grid: " + scenario);
                    checks++;
                }
                if (count == 0) continue;
                var last = root.Query<Button>(className: "profile-button").ToList().Last();
                Click(last); await Layout();
                if (app.Page != "home" || app.SelectedProfile.id != store.Profiles[count - 1].id)
                    throw new Exception("Profile cannot be selected: " + scenario);
                checks++;
            }
            app.ShowProfiles(); await Layout();
            var page = root.Q<VisualElement>(className: "page");
            page.style.minHeight = 1200;
            await Layout();
            var documentScroll = root.Q<ScrollView>("page-scroll");
            documentScroll.scrollOffset = Vector2.zero; await Layout();
            float headerTop = root.Q<VisualElement>(className: "header").worldBound.y;
            float footerTop = root.Q<VisualElement>(className: "footer").worldBound.y;
            documentScroll.scrollOffset = new Vector2(0, 120); await Layout();
            if (Math.Abs(headerTop - root.Q<VisualElement>(className: "header").worldBound.y - 120) > 1)
                throw new Exception("Header remains fixed while scrolling");
            checks++;
            if (Math.Abs(footerTop - root.Q<VisualElement>(className: "footer").worldBound.y - 120) > 1)
                throw new Exception("Footer remains fixed while scrolling");
            checks++;
            return "Profile layout: " + checks + " checks passed";
        }
        finally
        {
            root.style.width = width; root.style.height = height;
            typeof(CaregiverApp).GetProperty("Store").SetValue(app, originalStore);
            profileField.SetValue(app, originalProfile);
            draftField.SetValue(app, originalDraft);
            app.ShowProfiles();
        }
    }
    static void Click(Button button)
    {
        using var ev = NavigationSubmitEvent.GetPooled(); ev.target = button; button.SendEvent(ev);
    }
    static void Fits(VisualElement root, string scenario)
    {
        var scroll = root.Q<ScrollView>("page-scroll");
        var viewport = scroll.contentViewport.worldBound;
        var elements = root.Query<Button>(className: "profile-button").ToList().Cast<VisualElement>()
            .Concat(new[] { root.Q<Button>("create-profile"), root.Q<TextField>("profile-name"), root.Q<VisualElement>(className: "profile-panel") })
            .Where(element => element != null);
        foreach (var element in elements)
        {
            var bounds = element.worldBound;
            if (bounds.yMax > viewport.yMax + .5f || bounds.yMin < viewport.yMin - .5f ||
                bounds.xMin < viewport.xMin - .5f || bounds.xMax > viewport.xMax + .5f)
                throw new Exception("Profile control is clipped: " + scenario + ", control=" + element.name + ", bounds=" + bounds + ", viewport=" + viewport);
        }
        if (Math.Abs(root.Q<VisualElement>(className: "footer").worldBound.yMax - root.worldBound.yMax) > 1)
            throw new Exception("Footer does not reach the bottom of the window: " + scenario + ", footer=" + root.Q<VisualElement>(className: "footer").worldBound + ", window=" + root.worldBound);
        if (scroll.verticalScroller.highValue > .5f || scroll.scrollOffset.magnitude > .5f)
            throw new Exception("Profile page needs scrolling: " + scenario + ", overflow=" + scroll.verticalScroller.highValue);
    }
}
