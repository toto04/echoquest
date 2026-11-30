using UnityEditor;

namespace EchoQuest.Editor
{
    /// <summary>The Vosk libraries downloaded by tools/get_vosk.sh (their .meta files are not in git): each one is
    /// enabled for its own platform, in the Editor and in the player (docs/risposte-a-voce.md). Runs when they are
    /// imported, and once when the Editor loads, so a fresh clone needs nothing by hand.</summary>
    [InitializeOnLoad]
    public class VoskPluginImporter : AssetPostprocessor
    {
        private const string Folder = "Assets/Plugins/Vosk/";

        static VoskPluginImporter() => EditorApplication.delayCall += ConfigureAll;

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            foreach (var path in imported)
                if (path.StartsWith(Folder)) Configure(path);
        }

        [MenuItem("EchoQuest/Configure Vosk Plugins")]
        public static void ConfigureAll()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Plugins/Vosk")) return;
            foreach (var guid in AssetDatabase.FindAssets("", new[] { "Assets/Plugins/Vosk" }))
                Configure(AssetDatabase.GUIDToAssetPath(guid));
        }

        private static void Configure(string path)
        {
            if (AssetImporter.GetAtPath(path) is not PluginImporter plugin) return;
            string os = path.Contains("/Linux/") ? "Linux" : path.Contains("/Windows/") ? "Windows" : path.Contains("/macOS/") ? "OSX" : null;
            if (os == null) return;
            var player = os == "Linux" ? BuildTarget.StandaloneLinux64 : os == "Windows" ? BuildTarget.StandaloneWindows64 : BuildTarget.StandaloneOSX;
            string cpu = os == "OSX" ? "AnyCPU" : "x86_64";
            if (plugin.GetCompatibleWithEditor() && plugin.GetEditorData("OS") == os && plugin.GetCompatibleWithPlatform(player) &&
                !plugin.GetCompatibleWithAnyPlatform()) return;   // already set: no reimport loop
            plugin.SetCompatibleWithAnyPlatform(false);
            foreach (var target in new[] { BuildTarget.StandaloneLinux64, BuildTarget.StandaloneWindows64, BuildTarget.StandaloneOSX })
                plugin.SetCompatibleWithPlatform(target, target == player);
            plugin.SetPlatformData(player, "CPU", cpu);
            plugin.SetCompatibleWithEditor(true);
            plugin.SetEditorData("OS", os);
            plugin.SetEditorData("CPU", cpu);
            plugin.SaveAndReimport();
        }
    }
}
