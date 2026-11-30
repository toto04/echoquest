// The few functions of the Vosk speech recognition library (Apache 2.0, https://alphacephei.com/vosk) that the
// spoken Sì/No answers use. The library and the Italian model are not in the repository: tools/get_vosk.sh
// downloads them into Assets/Plugins/Vosk and Assets/StreamingAssets/Vosk. Without them Available is false and
// the game simply does not listen.
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace EchoQuest.Story
{
    internal static class VoskNative
    {
        private const string Lib = "libvosk";

        [DllImport(Lib)] private static extern void vosk_set_log_level(int level);
        [DllImport(Lib)] private static extern IntPtr vosk_model_new(byte[] path);
        [DllImport(Lib)] public static extern void vosk_model_free(IntPtr model);
        [DllImport(Lib)] private static extern IntPtr vosk_recognizer_new(IntPtr model, float sampleRate);
        [DllImport(Lib)] private static extern IntPtr vosk_recognizer_new_grm(IntPtr model, float sampleRate, byte[] grammar);
        [DllImport(Lib)] private static extern int vosk_recognizer_accept_waveform_s(IntPtr recognizer, short[] data, int length);
        [DllImport(Lib)] private static extern IntPtr vosk_recognizer_final_result(IntPtr recognizer);
        [DllImport(Lib)] private static extern void vosk_recognizer_reset(IntPtr recognizer);
        [DllImport(Lib)] public static extern void vosk_recognizer_free(IntPtr recognizer);

        private static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text + "\0");

        /// <summary>Loads a model folder; IntPtr.Zero if the library or the model is missing.</summary>
        public static IntPtr LoadModel(string path, out string error)
        {
            error = "";
            try
            {
                vosk_set_log_level(-1);
                var model = vosk_model_new(Utf8(path));
                if (model == IntPtr.Zero) error = "the model did not load: " + path;
                return model;
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
            {
                error = "the Vosk library is missing (run tools/get_vosk.sh): " + e.Message;
                return IntPtr.Zero;
            }
        }

        /// <summary>A recognizer limited to a JSON list of phrases ("[\"sì\", \"no\", \"[unk]\"]"), or free with null.</summary>
        public static IntPtr NewRecognizer(IntPtr model, float sampleRate, string grammar) =>
            grammar == null ? vosk_recognizer_new(model, sampleRate) : vosk_recognizer_new_grm(model, sampleRate, Utf8(grammar));

        /// <summary>The words heard in a whole utterance (16-bit samples); the recognizer is reset for the next one.</summary>
        public static string Recognize(IntPtr recognizer, short[] samples)
        {
            vosk_recognizer_accept_waveform_s(recognizer, samples, samples.Length);
            string json = Marshal.PtrToStringUTF8(vosk_recognizer_final_result(recognizer)) ?? "";
            vosk_recognizer_reset(recognizer);
            // {"text" : "sì"}: the only field asked for; a full JSON parser is not needed.
            int key = json.IndexOf("\"text\"", StringComparison.Ordinal);
            if (key < 0) return "";
            int open = json.IndexOf('"', json.IndexOf(':', key) + 1);
            int close = open < 0 ? -1 : json.IndexOf('"', open + 1);
            return open < 0 || close < 0 ? "" : json.Substring(open + 1, close - open - 1).Trim();
        }
    }
}
