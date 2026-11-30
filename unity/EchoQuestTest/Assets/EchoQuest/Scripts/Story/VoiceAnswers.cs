// Listens for a spoken "sì" or "no" while the story waits for one (docs/risposte-a-voce.md).
//
// The microphone of the computer or tablet is read only while StoryPlayer.ListensForYesNo is true. A simple
// level detector cuts what the child says into utterances; each utterance is recognized off the main thread by
// Vosk twice, with a grammar of only "sì" and "no" and freely, and counts only when both agree
// (StoryInteractionRules.YesNoFromSpeech). A heard answer goes to the story as if the thumb button had been
// pressed. Anything not understood is simply ignored: the child can say it again or press the button.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using UnityEngine;

namespace EchoQuest.Story
{
    [RequireComponent(typeof(StoryPlayer))]
    public class VoiceAnswers : MonoBehaviour
    {
        public static string ModelFolder => ModelFolderFor(GameLanguage.English);
        public static string ModelFolderFor(bool english) => english ? "Vosk/vosk-model-small-en-us-0.15" : "Vosk/vosk-model-small-it-0.22";
        private const int Rate = 16000;
        private const string Grammar = "[\"sì\", \"no\", \"[unk]\"]";

        [Tooltip("Level above the room's noise that starts an utterance (times the noise floor).")]
        public float startRatio = 4f;
        [Tooltip("The quietest level that can start an utterance (RMS, 0-1).")]
        public float minimumLevel = 0.01f;
        [Tooltip("Silence that ends an utterance, in seconds.")]
        public float endSilence = 0.45f;
        [Tooltip("The longest utterance kept, in seconds (a sì or a no is short).")]
        public float maxUtterance = 3f;

        /// <summary>Why spoken answers are off, or "" when they work (overlay, checks).</summary>
        public string Problem { get; private set; } = "";
        public bool Ready { get; private set; }
        /// <summary>The last thing heard and what it meant, for the overlay.</summary>
        public string LastHeard { get; private set; } = "";
        public bool Listening { get; private set; }
        public float Level { get; private set; }

        private StoryPlayer m_Player;
        // The model is loaded once per session and shared by the scenes (about 90 MB, a second to load).
        private static readonly Dictionary<string, IntPtr> s_Models = new Dictionary<string, IntPtr>();
        private static readonly object s_ModelLock = new object();
        private IntPtr m_Grammar, m_Free;
        private Thread m_Worker;
        private readonly BlockingCollection<(short[] samples, int window)> m_Utterances = new BlockingCollection<(short[] samples, int window)>(2);
        private readonly ConcurrentQueue<(int answer, string heard, int window)> m_Results = new ConcurrentQueue<(int, string, int)>();
        private string m_Device;
        private AudioClip m_Mic;
        private int m_ReadPosition;
        private int m_Window;
        private volatile bool m_Stopped;
        private float m_RetryAt;
        private readonly List<short> m_Current = new List<short>();
        private readonly Queue<short[]> m_PreRoll = new Queue<short[]>();
        private bool m_InUtterance;
        private float m_Silence, m_NoiseFloor = 0.003f;

        private void Awake() => m_Player = GetComponent<StoryPlayer>();

        private void Start()
        {
            string path = Path.Combine(Application.streamingAssetsPath, ModelFolder);
            if (!Directory.Exists(path))
            {
                Problem = "speech model not installed (tools/get_vosk.sh)";
                Debug.Log("[Voice] Spoken answers off: " + Problem);
                return;
            }
            // Loading the model takes about a second: off the main thread.
            bool english = GameLanguage.English;
            m_Worker = new Thread(() => Work(path, english)) { IsBackground = true, Name = "Vosk" };
            m_Worker.Start();
        }

        private void Work(string path, bool english)
        {
            string error = "";
            IntPtr model;
            lock (s_ModelLock)
            {
                if (!s_Models.TryGetValue(path, out model))
                {
                    model = VoskNative.LoadModel(path, out error);
                    if (model != IntPtr.Zero) s_Models.Add(path, model);
                }
            }
            if (model == IntPtr.Zero)
            {
                Problem = error;
                m_Utterances.Dispose();
                return;
            }
            try
            {
                m_Grammar = VoskNative.NewRecognizer(model, Rate, english ? "[\"yes\", \"no\", \"[unk]\"]" : Grammar);
                m_Free = VoskNative.NewRecognizer(model, Rate, null);
                if (m_Grammar == IntPtr.Zero || m_Free == IntPtr.Zero)
                {
                    Problem = "speech recognizer could not start";
                    return;
                }
                Ready = true;
                foreach (var item in m_Utterances.GetConsumingEnumerable())
                {
                    if (m_Stopped) break;
                    string grammarText = VoskNative.Recognize(m_Grammar, item.samples);
                    string freeText = VoskNative.Recognize(m_Free, item.samples);
                    m_Results.Enqueue((StoryInteractionRules.YesNoFromSpeech(grammarText, freeText, english), $"{grammarText} / {freeText}", item.window));
                }
            }
            finally
            {
                Ready = false;
                if (m_Grammar != IntPtr.Zero) VoskNative.vosk_recognizer_free(m_Grammar);
                if (m_Free != IntPtr.Zero) VoskNative.vosk_recognizer_free(m_Free);
                m_Utterances.Dispose();
            }
        }

        /// <summary>Recognizes an utterance given directly (16 kHz samples, -1..1), as if the microphone had heard it.
        /// Play-mode checks use it with recorded voices.</summary>
        public void Hear(float[] samples)
        {
            var pcm = new short[samples.Length];
            for (int i = 0; i < samples.Length; i++) pcm[i] = (short)Mathf.Clamp(samples[i] * 32767f, -32767f, 32767f);
            if (Ready && !m_Stopped && m_Player.ListensForYesNo) m_Utterances.TryAdd((pcm, m_Player.VoiceWindow));
        }

        private void Update()
        {
            while (m_Results.TryDequeue(out var result))
            {
                if (result.window != m_Player.VoiceWindow || !m_Player.ListensForYesNo) continue;
                LastHeard = result.heard + " -> " + (result.answer == 0 ? "?" : StoryPlayer.ButtonName(result.answer));
                m_Player.LogEvent("voice heard " + LastHeard);
                if (result.answer != 0) m_Player.VoiceAnswer(result.answer, result.heard);
                else m_Player.VoiceNotUnderstood();
            }
            bool listen = Ready && m_Player.ListensForYesNo;
            if (Listening && m_Window != m_Player.VoiceWindow) StopMicrophone();
            if (listen && !Listening && Time.realtimeSinceStartup >= m_RetryAt) StartMicrophone();
            else if (!listen && Listening) StopMicrophone();
            if (Listening) ReadMicrophone();
        }

        private void StartMicrophone()
        {
            m_RetryAt = Time.realtimeSinceStartup + 2f;
            if (Microphone.devices.Length == 0)
            {
                Problem = "no microphone";
                return;
            }
            m_Device = Microphone.devices[0];
            m_Mic = Microphone.Start(m_Device, true, 10, Rate);
            if (m_Mic == null) { Problem = "microphone unavailable or permission denied"; return; }
            if (m_Mic.frequency != Rate || m_Mic.channels != 1)
            {
                Problem = "microphone must support 16 kHz mono";
                Microphone.End(m_Device);
                Destroy(m_Mic);
                m_Mic = null;
                return;
            }
            Problem = "";
            m_Window = m_Player.VoiceWindow;
            m_ReadPosition = 0;
            m_Current.Clear();
            m_PreRoll.Clear();
            m_InUtterance = false;
            Listening = true;
        }

        private void StopMicrophone()
        {
            m_Player.InvalidateVoiceWindow();
            Microphone.End(m_Device);
            Destroy(m_Mic);
            m_Mic = null;
            Listening = false;
            Level = 0;
        }

        private void ReadMicrophone()
        {
            if (m_Mic == null) return;
            int position = Microphone.GetPosition(m_Device);
            int available = (position - m_ReadPosition + m_Mic.samples) % m_Mic.samples;
            const int frame = Rate * 30 / 1000;   // 30 ms frames
            while (available >= frame)
            {
                var data = new float[frame];
                m_Mic.GetData(data, m_ReadPosition);
                m_ReadPosition = (m_ReadPosition + frame) % m_Mic.samples;
                available -= frame;
                Frame(data, frame / (float)Rate);
            }
        }

        /// <summary>One 30 ms frame: start, grow or end the current utterance by its level.</summary>
        private void Frame(float[] data, float seconds)
        {
            double sum = 0;
            var pcm = new short[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                sum += data[i] * data[i];
                pcm[i] = (short)Mathf.Clamp(data[i] * 32767f, -32767f, 32767f);
            }
            float rms = (float)Math.Sqrt(sum / data.Length);
            Level = rms;
            bool loud = rms > Mathf.Max(minimumLevel, m_NoiseFloor * startRatio);
            if (!m_InUtterance)
            {
                // The room's noise: follow it down quickly, up slowly.
                m_NoiseFloor = rms < m_NoiseFloor ? Mathf.Lerp(m_NoiseFloor, rms, 0.2f) : Mathf.Lerp(m_NoiseFloor, rms, 0.01f);
                m_PreRoll.Enqueue(pcm);
                while (m_PreRoll.Count > 8) m_PreRoll.Dequeue();   // keep 240 ms before the start
                if (!loud) return;
                m_InUtterance = true;
                m_Silence = 0;
                m_Current.Clear();
                foreach (var f in m_PreRoll) m_Current.AddRange(f);
                return;
            }
            m_Current.AddRange(pcm);
            m_Silence = loud ? 0 : m_Silence + seconds;
            float length = m_Current.Count / (float)Rate;
            if (m_Silence < endSilence && length < maxUtterance) return;
            m_InUtterance = false;
            m_PreRoll.Clear();
            if (length - m_Silence >= 0.12f && length < maxUtterance) m_Utterances.TryAdd((m_Current.ToArray(), m_Window));
        }

        private void OnDisable()
        {
            if (Listening) StopMicrophone();
        }

        private void OnDestroy()
        {
            m_Stopped = true;
            if (Listening) StopMicrophone();
            if (m_Worker != null && m_Worker.IsAlive) m_Utterances.CompleteAdding();
        }
    }
}
