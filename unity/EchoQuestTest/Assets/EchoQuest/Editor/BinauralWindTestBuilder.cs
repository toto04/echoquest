using EchoQuest.Audio;
using EchoQuest.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace EchoQuest.Editor
{
    public static class BinauralWindTestBuilder
    {
        [MenuItem("EchoQuest/Audio/Open Binaural Wind Test")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Stop Play mode before opening the test.");
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var listener = new GameObject("Ascoltatore", typeof(AudioListener), typeof(ListenerRecorder));
            var camera = new GameObject("Camera", typeof(Camera));
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(0, 8, -8);
            camera.transform.LookAt(Vector3.zero);
            var story = new GameObject("Prova", typeof(StoryPlayer));
            var player = story.GetComponent<StoryPlayer>();
            player.autoStart = false;
            player.listener = listener.transform;
            player.playbackSpeed = 1;
            var test = story.AddComponent<BinauralWindProbe>();
            test.player = player;
            test.recorder = listener.GetComponent<ListenerRecorder>();
            test.wind = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/EchoQuest/Story/Audio/Sfx/s04_sfx_06.wav");
        }
    }
}
