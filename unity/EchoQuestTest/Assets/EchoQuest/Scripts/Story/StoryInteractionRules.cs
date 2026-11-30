using System;
using System.Collections.Generic;
using System.Globalization;

namespace EchoQuest.Story
{
    /// <summary>Battle = call and echo over the battle loop (docs/music/04-battle-cues.md).
    /// The story never asks for a timed press in a silence any more (too hard); Note is kept for
    /// configurations that still use it.</summary>
    /// FreePlay = the child plays along with a piece, any button at any time, no wrong answer (stage 0).
    /// Beat = keep the beat over a piece (chapter 2): presses near the listed beats count, a share must hit.
    /// Recognize = listen to a sound and answer with a finger (chapter 3: long or short, left or right).
    /// Count = listen to some rings and press as many times (chapter 3); only the number counts.
    /// Hold = hold one note while the Maestro counts (chapter 4, the flute): it passes when the note lasts long enough.
    public enum InteractionMode { Confirm, Rhythm, Compare, Note, Decision, Battle, FreePlay, Beat, Recognize, Count, Hold }

    public class InteractionSettings
    {
        public InteractionSettings Snapshot() => (InteractionSettings)MemberwiseClone();
        public InteractionMode Mode;
        /// <summary>Empty Prompt: the story lines before the interaction already asked, so the first
        /// attempt skips the prompt and the examples the story just played.</summary>
        public string Prompt, Success, Retry, Feedback;
        /// <summary>Button sounds, one per note button (suono_pulsante "a;b;c;d"); one entry = every button.</summary>
        public string[] Feedbacks = new string[0];
        /// <summary>Compare: the right answer (risposta "si" or "no"; default No, as in Scene 1).</summary>
        public int ExpectedAnswer = StoryInteractionRules.No;
        /// <summary>Decision: the piano register each button chooses (registro "1=grave;2=acuto").</summary>
        public Dictionary<int, string> Registers = new Dictionary<int, string>();
        /// <summary>Battle: the button of each note of the call (pulsanti "1;2;1"), matching Times.</summary>
        public int[] Buttons = new int[0];
        /// <summary>Battle: voices alternated after a success (Success) and after a failure (Retry).</summary>
        public string[] SuccessVoices = new string[0], RetryVoices = new string[0];
        /// <summary>primo_ascolto "storia": the story just played the examples, so the first attempt
        /// only asks the question (Compare) instead of playing them again.</summary>
        public bool ExamplesPlayedByStory;
        /// <summary>modalita "eco": a battle round without Sbuffo (chapter 2 practice). A miss gets no
        /// taunt; the call simply comes back on the next exchange.</summary>
        public bool Practice;
        /// <summary>Battle: scambio "corto" = call once, TOC, echo (2 bars) instead of call twice (4 bars).</summary>
        public bool ShortExchange;
        /// <summary>Battle: insieme "si" = after the attempts, the retry question offers to play it together:
        /// Yes = the drum plays the call with the child and the round is won; No = try again.</summary>
        public bool Together;
        /// <summary>Battle: attacco "si" = the attack round: the first try has no call, the child plays from
        /// memory; after a miss the riprova voice gives a hint and the call is played once.</summary>
        public bool Attack;
        /// <summary>Battle: bars of the call (battute_frase, default 1); the exchange grows to match.</summary>
        public int CallBars = 1;
        /// <summary>Beat, colpo mode: a single stroke on the beat in tempi (the final stroke).</summary>
        public bool Strike;
        /// <summary>Colpo: the sound of a stroke on time (suono_successo).</summary>
        public string StrikeSound = "";
        /// <summary>Free play: a gust (soffio) that drifts onto the child's beat, gust after gust.</summary>
        public string Gust = "";
        /// <summary>Recognize and Count: chiedi "sempre" = the question (consegna) follows the sound on the
        /// first listen too; otherwise only from the second listen (the story line just asked it).</summary>
        public bool AskFirst;
        /// <summary>Battle: what the companion plays back after a success (replica; default the call).
        /// Answer rounds (chapter 3) play the answer, not the question.</summary>
        public string Reply = "";
        /// <summary>modalita "risposta": the child answers the call with a phrase of their own (chapter 3).
        /// It passes with at least quota notes (default 2) ending on the home button (pulsanti, one value).
        /// Without riprova nothing is wrong: any answer goes on, one ending at home gets suono_successo, and
        /// with no note at all the companion answers with replica.</summary>
        public bool FreeAnswer;
        /// <summary>Battle: the call in pieces (pulsanti and tempi separated by "|", one esempi clip per piece):
        /// each piece is its own exchange, all must pass (chapter 3's lullaby, "a pezzi di due battute").</summary>
        public List<(string call, int[] buttons, float[] times)> Pieces = new List<(string, int[], float[])>();
        public string[] DeclineVoices;
        public string RetryQuestion;
        public string[] ContinueVoices;
        public int AttemptsPerRound;
        public int ConfirmButton = StoryInteractionRules.Yes;
        public string[] Examples;
        public float[] Times;
        public float Tolerance = 0.3f;
        /// <summary>Beat: how many of the beats in Times must get a press (quota).</summary>
        public int Quota;
        /// <summary>Beat: counting after a miss. Practice: one spoken model, then the instrument.
        /// Battle: help after two misses. Each model voice is demonstrated once per playback.</summary>
        public string[] Help = new string[0];
        /// <summary>Battle (chapter 4): durate = the written length in seconds of each note of the call (0 = not
        /// judged). A long note passes when it is held for at least <see cref="StoryInteractionRules.HoldShare"/> of it.</summary>
        public float[] Durations = new float[0];
        /// <summary>Hold, and colpo with durata: how long the note must last, in seconds.</summary>
        public float HoldSeconds;

        private static string[] Split(string text) =>
            (text ?? "").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);

        public static InteractionSettings Parse(Func<string, string> get)
        {
            string mode = get("modalita");
            if (string.IsNullOrEmpty(mode)) return null;
            var settings = new InteractionSettings
            {
                Mode = mode switch
                {
                    "conferma" => InteractionMode.Confirm,
                    "ritmo" => InteractionMode.Rhythm,
                    "confronto" => InteractionMode.Compare,
                    "nota" => InteractionMode.Note,
                    "scelta" => InteractionMode.Decision,
                    "sfida" or "eco" => InteractionMode.Battle,
                    "libero" => InteractionMode.FreePlay,
                    "battito" or "colpo" => InteractionMode.Beat,
                    "riconosci" => InteractionMode.Recognize,
                    "conta" => InteractionMode.Count,
                    "risposta" => InteractionMode.Battle,
                    "tenuta" => InteractionMode.Hold,
                    _ => throw new FormatException("Unknown interaction mode: " + mode),
                },
                Prompt = get("consegna"), Success = get("successo"), Retry = get("riprova"),
                Feedback = get("suono_pulsante"),
                DeclineVoices = get("attesa_no").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries),
                RetryQuestion = get("domanda_riprova"),
                ContinueVoices = get("prosegui").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries),
                Examples = get("esempi").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries),
            };
            settings.Feedbacks = Split(settings.Feedback);
            settings.Practice = mode == "eco";
            settings.FreeAnswer = mode == "risposta";
            settings.Reply = get("replica");
            settings.AskFirst = get("chiedi") switch
            {
                "" => false,
                "sempre" => true,
                _ => throw new FormatException("chiedi is sempre or empty: " + get("chiedi")),
            };
            settings.Strike = mode == "colpo";
            settings.StrikeSound = get("suono_successo");
            settings.Gust = get("soffio");
            settings.Attack = get("attacco") switch
            {
                "" or "no" => false,
                "si" or "sì" => true,
                _ => throw new FormatException("attacco is si or empty: " + get("attacco")),
            };
            string callBars = get("battute_frase");
            if (!string.IsNullOrEmpty(callBars) &&
                (!int.TryParse(callBars, NumberStyles.Integer, CultureInfo.InvariantCulture, out settings.CallBars) ||
                 settings.CallBars < 1 || settings.CallBars > 2))
                throw new FormatException("battute_frase is 1 or 2: " + callBars);
            settings.ShortExchange = get("scambio") switch
            {
                "" or "lungo" => false,
                "corto" => true,
                _ => throw new FormatException("scambio is lungo or corto: " + get("scambio")),
            };
            settings.Together = get("insieme") switch
            {
                "" or "no" => false,
                "si" or "sì" => true,
                _ => throw new FormatException("insieme is si or empty: " + get("insieme")),
            };
            settings.ExamplesPlayedByStory = get("primo_ascolto") switch
            {
                "" => false,
                "storia" => true,
                _ => throw new FormatException("primo_ascolto can only be storia: " + get("primo_ascolto")),
            };
            settings.SuccessVoices = Split(settings.Success);
            settings.RetryVoices = Split(settings.Retry);
            if (settings.SuccessVoices.Length > 1) settings.Success = settings.SuccessVoices[0];
            if (settings.RetryVoices.Length > 1) settings.Retry = settings.RetryVoices[0];
            settings.ExpectedAnswer = get("risposta") switch
            {
                "" or "no" => StoryInteractionRules.No,
                "si" or "sì" => StoryInteractionRules.Yes,
                "indice" when settings.Mode == InteractionMode.Recognize => 1,
                "medio" when settings.Mode == InteractionMode.Recognize => 2,
                "anulare" when settings.Mode == InteractionMode.Recognize => 3,
                "mignolo" when settings.Mode == InteractionMode.Recognize => 4,
                _ => throw new FormatException("risposta must be si or no (riconosci: a finger): " + get("risposta")),
            };
            foreach (var pair in get("registro").Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var kv = pair.Split('=');
                if (kv.Length != 2 || !int.TryParse(kv[0].Trim(), out int button) || kv[1].Trim() is not ("grave" or "acuto"))
                    throw new FormatException("registro must look like 1=grave;2=acuto: " + pair);
                settings.Registers[button] = kv[1].Trim();
            }
            string[] buttonPieces = get("pulsanti").Split('|'), timePieces = get("tempi").Split('|');
            if (buttonPieces.Length != timePieces.Length)
                throw new FormatException("pulsanti and tempi need the same number of pieces (|).");
            var pieceButtons = new List<int[]>();
            var pieceTimes = new List<float[]>();
            for (int k = 0; k < buttonPieces.Length; k++)
            {
                var pb = new List<int>();
                foreach (var value in Split(buttonPieces[k]))
                {
                    if (!int.TryParse(value, out int b) || b < 1 || b > 4) throw new FormatException("pulsanti are note buttons 1-4: " + value);
                    pb.Add(b);
                }
                var pt = new List<float>();
                foreach (var value in Split(timePieces[k]))
                {
                    if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float time) ||
                        float.IsNaN(time) || float.IsInfinity(time) || time < 0)
                        throw new FormatException("Invalid interaction time: " + value);
                    pt.Add(time);
                }
                pieceButtons.Add(pb.ToArray());
                pieceTimes.Add(pt.ToArray());
            }
            var buttons = new List<int>(pieceButtons[0]);
            var times = new List<float>(pieceTimes[0]);
            settings.Buttons = buttons.ToArray();
            settings.Times = times.ToArray();
            if (buttonPieces.Length > 1 && settings.Mode != InteractionMode.Battle)
                throw new FormatException("Only battle rounds have pieces (|).");
            string attempts = get("tentativi");
            if (!string.IsNullOrEmpty(attempts) &&
                (!int.TryParse(attempts, NumberStyles.Integer, CultureInfo.InvariantCulture, out settings.AttemptsPerRound) ||
                 settings.AttemptsPerRound < 1 || settings.AttemptsPerRound > 3))
                throw new FormatException("Practice rounds require one to three attempts.");
            if (settings.AttemptsPerRound > 0)
            {
                if (settings.Mode is InteractionMode.Confirm or InteractionMode.Decision)
                    throw new FormatException("Attempt limits apply only to practice exercises.");
                // Without domanda_riprova the story simply goes on after the attempts, with the prosegui voice
                // or sound (chapter 2: the drum gives the final stroke itself).
                if (settings.ContinueVoices.Length == 0)
                    throw new FormatException("Attempt limits require prosegui (and usually domanda_riprova).");
            }
            else if (!string.IsNullOrEmpty(settings.RetryQuestion) || settings.ContinueVoices.Length > 0)
                throw new FormatException("Retry choice voices require a tentativi limit.");
            settings.ConfirmButton = get("pulsante") switch
            {
                "" or "si" => StoryInteractionRules.Yes,
                "indice" => 1,
                "medio" => 2,
                "anulare" => 3,
                "mignolo" => 4,
                _ => throw new FormatException("Unknown confirmation button: " + get("pulsante")),
            };
            foreach (var value in Split(get("durate")))
            {
                if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out float d) || d < 0 || float.IsNaN(d))
                    throw new FormatException("durate are lengths in seconds: " + value);
                var list = new List<float>(settings.Durations) { d };
                settings.Durations = list.ToArray();
            }
            string hold = get("durata");
            if (!string.IsNullOrEmpty(hold) &&
                (!float.TryParse(hold, NumberStyles.Float, CultureInfo.InvariantCulture, out settings.HoldSeconds) || settings.HoldSeconds <= 0))
                throw new FormatException("durata is the seconds a note must last: " + hold);
            if (settings.Durations.Length > 0 && (settings.Mode != InteractionMode.Battle || settings.FreeAnswer))
                throw new FormatException("durate belong to echo and battle rounds.");
            if (settings.HoldSeconds > 0 && settings.Mode != InteractionMode.Hold && !settings.Strike)
                throw new FormatException("durata belongs to tenuta and colpo.");
            if (settings.Mode == InteractionMode.Hold)
            {
                // pulsante = the finger; esempi = the count that starts with the note; durata = how long it must last.
                if (settings.ConfirmButton is < 1 or > 4 || settings.HoldSeconds <= 0 || settings.Examples.Length != 1 ||
                    settings.Feedbacks.Length == 0 || string.IsNullOrEmpty(settings.Retry))
                    throw new FormatException("tenuta needs pulsante (a finger), durata, the count (esempi), suono_pulsante and riprova.");
                return settings;
            }
            if (settings.Mode == InteractionMode.Battle)
            {
                for (int k = 0; k < pieceButtons.Count; k++)
                {
                    var pt = pieceTimes[k];
                    if (pt.Length < 1 || pt[0] != 0 || pt.Length != pieceButtons[k].Length)
                        throw new FormatException("Battle rounds need tempi starting at zero and one pulsanti entry per note.");
                    for (int i = 1; i < pt.Length; i++)
                        if (pt[i] <= pt[i - 1]) throw new FormatException("Battle tempi must increase.");
                }
                if (settings.Examples.Length != pieceButtons.Count)
                    throw new FormatException("A battle round needs exactly one call clip (one per piece).");
                for (int k = 0; k < pieceButtons.Count; k++)
                    settings.Pieces.Add((settings.Examples[k], pieceButtons[k], pieceTimes[k]));
                if (settings.FreeAnswer)
                {
                    if (settings.Buttons.Length != 1 || pieceButtons.Count != 1)
                        throw new FormatException("risposta: pulsanti is the home button only, tempi 0.");
                    string minimum = get("quota");
                    settings.Quota = 2;
                    if (!string.IsNullOrEmpty(minimum) &&
                        (!int.TryParse(minimum, NumberStyles.Integer, CultureInfo.InvariantCulture, out settings.Quota) || settings.Quota < 1))
                        throw new FormatException("risposta: quota is the fewest notes of an answer: " + minimum);
                    if (settings.Attack || settings.Together)
                        throw new FormatException("risposta has no attack round and no playing together.");
                    if (settings.RetryVoices.Length == 0)
                    {
                        // Nothing is wrong (the answer to Sbuffo): no attempts, nothing to say after a miss.
                        if (settings.AttemptsPerRound > 0) throw new FormatException("risposta without riprova has no tentativi.");
                        if (string.IsNullOrEmpty(settings.Reply))
                            throw new FormatException("risposta without riprova needs replica (who answers when the child does not).");
                        return settings;
                    }
                }
                settings.Help = Split(get("aiuto"));
                if (settings.Help.Length > 1) throw new FormatException("A battle round has one help voice (aiuto).");
                if (settings.Together && (settings.AttemptsPerRound == 0 || string.IsNullOrEmpty(settings.RetryQuestion)))
                    throw new FormatException("insieme needs tentativi and domanda_riprova.");
                if (settings.Attack && settings.RetryVoices.Length == 0)
                    throw new FormatException("The attack round needs the hint voice (riprova).");
                if (settings.SuccessVoices.Length == 0 || (settings.RetryVoices.Length == 0 && !settings.Practice))
                    throw new FormatException("Battle rounds need successo and riprova voices (riprova is optional only for eco).");
                if (settings.Durations.Length > 0 && (settings.Durations.Length != settings.Buttons.Length || settings.Pieces.Count > 1))
                    throw new FormatException("durate: one length per note of the call (no pieces).");
                if (settings.Pieces.Count > 1 && (settings.Attack || settings.Together || !string.IsNullOrEmpty(settings.Reply)))
                    throw new FormatException("A call in pieces has no attack round, no playing together and no replica.");
                return settings;
            }
            if (settings.Mode == InteractionMode.Beat)
            {
                // tempi = the beats to judge, in seconds from the start of the piece (esempi).
                if (settings.Examples.Length != 1 || settings.Feedbacks.Length == 0 || times.Count < 2)
                    throw new FormatException("Keeping the beat needs the piece (esempi), the button sounds (suono_pulsante) and the beats (tempi).");
                for (int i = 1; i < times.Count; i++)
                    if (times[i] <= times[i - 1]) throw new FormatException("Beat tempi must increase.");
                string quota = get("quota"), tolerance = get("tolleranza");
                if (!int.TryParse(quota, NumberStyles.Integer, CultureInfo.InvariantCulture, out settings.Quota) ||
                    settings.Quota < 1 || settings.Quota > times.Count)
                    throw new FormatException("Beat quota must be between 1 and the number of beats: " + quota);
                if (!string.IsNullOrEmpty(tolerance) &&
                    (!float.TryParse(tolerance, NumberStyles.Float, CultureInfo.InvariantCulture, out settings.Tolerance) ||
                     settings.Tolerance <= 0 || settings.Tolerance >= 0.5f))
                    throw new FormatException("Beat tolleranza is in seconds, between 0 and 0.5: " + tolerance);
                if (string.IsNullOrEmpty(tolerance)) settings.Tolerance = settings.Strike ? 0.2f : 0.15f;
                if (settings.Strike && (times.Count != 2 || string.IsNullOrEmpty(settings.StrikeSound)))
                    throw new FormatException("colpo: tempi = the beat before and the beat of the stroke, and suono_successo.");
                settings.Help = Split(get("aiuto"));
                if (settings.Help.Length > times.Count) throw new FormatException("More help sounds (aiuto) than beats.");
                if (string.IsNullOrEmpty(settings.Retry) || string.IsNullOrEmpty(settings.Success))
                    throw new FormatException("Keeping the beat needs successo and riprova voices.");
                return settings;
            }
            if (settings.Mode == InteractionMode.FreePlay)
            {
                if (settings.Examples.Length != 1 || settings.Feedbacks.Length == 0)
                    throw new FormatException("Free play needs the piece to play along with (esempi) and the button sounds (suono_pulsante).");
                if (settings.AttemptsPerRound > 0) throw new FormatException("Free play has no attempts: there is no wrong note.");
                return settings;
            }
            if (settings.Mode is not (InteractionMode.Confirm or InteractionMode.Decision) &&
                (string.IsNullOrEmpty(settings.Retry) || settings.Examples.Length == 0))
                throw new FormatException("This interaction requires riprova and esempi.");
            if (settings.Mode is InteractionMode.Recognize or InteractionMode.Count)
            {
                if (string.IsNullOrEmpty(settings.Prompt))
                    throw new FormatException("riconosci and conta need the question (consegna), asked after the sound.");
                if (settings.Mode == InteractionMode.Recognize)
                {
                    // pulsanti = the fingers that answer (1;2 = index or middle); risposta = the right one.
                    if (settings.Buttons.Length < 2 || Array.IndexOf(settings.Buttons, settings.ExpectedAnswer) < 0)
                        throw new FormatException("riconosci: pulsanti are the answer fingers and must include risposta.");
                }
                else if (!int.TryParse(get("quota"), NumberStyles.Integer, CultureInfo.InvariantCulture, out settings.Quota) ||
                         settings.Quota < 1 || settings.Quota > 9)
                    throw new FormatException("conta: quota is how many rings there are: " + get("quota"));
                return settings;
            }
            if (settings.Mode is InteractionMode.Rhythm or InteractionMode.Note)
            {
                if (times.Count != 3 || times[0] != 0 || times[1] <= times[0] || times[2] <= times[1])
                    throw new FormatException("Timed interactions require three increasing times starting at zero.");
                if (settings.Examples.Length != 1)
                    throw new FormatException("Timed interactions require exactly one example.");
            }
            if (settings.Mode == InteractionMode.Compare && settings.Examples.Length != 2)
                throw new FormatException("Rhythm comparisons require two examples.");
            return settings;
        }
    }

    public static class StoryInteractionRules
    {
        // Logical controls; these are not physical HID button numbers.
        public const int Yes = 5, No = 6;

        /// <summary>Keeping the beat: how many beats (story times) have a press within
        /// <paramref name="tolerance"/> seconds. Each press counts for one beat at most; extra presses
        /// never count against the child (03: continuing a beat alone is the hard part, not precision).</summary>
        public static int BeatHits(IReadOnlyList<double> presses, IReadOnlyList<double> beats, double tolerance)
        {
            if (presses == null || beats == null || double.IsNaN(tolerance) || tolerance <= 0) return 0;
            var used = new bool[presses.Count];
            int hits = 0;
            foreach (double beat in beats)
            {
                int best = -1;
                double bestDistance = tolerance;
                for (int i = 0; i < presses.Count; i++)
                {
                    double d = Math.Abs(presses[i] - beat);
                    if (used[i] || double.IsNaN(d) || d > bestDistance) continue;
                    best = i;
                    bestDistance = d;
                }
                if (best < 0) continue;
                used[best] = true;
                hits++;
            }
            return hits;
        }
        public static bool MatchesRhythm(IReadOnlyList<double> taps, IReadOnlyList<float> expected)
        {
            if (taps.Count != 3 || expected.Count != 3) return false;
            foreach (float time in expected) if (float.IsNaN(time) || float.IsInfinity(time)) return false;
            double duration = taps[2] - taps[0];
            double reference = expected[2] - expected[0];
            if (reference <= 0 || duration <= 0 || double.IsNaN(duration) || double.IsInfinity(duration)) return false;
            double speed = duration / reference;
            if (speed < 0.5 || speed > 2) return false;
            for (int i = 1; i < 3; i++)
            {
                double gap = taps[i] - taps[i - 1];
                double target = (expected[i] - expected[i - 1]) * speed;
                if (gap <= 0 || target <= 0 || double.IsNaN(gap) || double.IsInfinity(gap) ||
                    Math.Abs(gap - target) > Math.Max(0.10, target * 0.30)) return false;
            }
            return true;
        }

        /// <summary>A battle echo: the same buttons in the same order, and the same relative rhythm
        /// (any speed from half to double; each gap within 0.12 s or 35%). Judged on structure, not
        /// on absolute precision (06-worked-example.md, stage 2).</summary>
        public static bool MatchesPhrase(IReadOnlyList<(int button, double time)> taps, IReadOnlyList<int> buttons, IReadOnlyList<float> expected)
        {
            if (taps.Count != buttons.Count || buttons.Count != expected.Count || taps.Count == 0) return false;
            for (int i = 0; i < taps.Count; i++)
                if (taps[i].button != buttons[i] || double.IsNaN(taps[i].time) || double.IsInfinity(taps[i].time)) return false;
            if (taps.Count == 1) return true;
            double duration = taps[taps.Count - 1].time - taps[0].time;
            double reference = expected[expected.Count - 1] - expected[0];
            if (reference <= 0 || duration <= 0) return false;
            double speed = duration / reference;
            if (speed < 0.5 || speed > 2) return false;
            for (int i = 1; i < taps.Count; i++)
            {
                double gap = taps[i].time - taps[i - 1].time;
                double target = (expected[i] - expected[i - 1]) * speed;
                if (gap <= 0 || Math.Abs(gap - target) > Math.Max(0.12, target * 0.35)) return false;
            }
            return true;
        }


        /// <summary>A spoken answer (docs/risposte-a-voce.md): the same utterance heard twice, once by a recognizer that
        /// only knows "sì" and "no" and once by a free one. It counts only when they agree, so anything else ("boh",
        /// "forse", the Maestro's own voice) is ignored: the grammar alone would force every sound into sì or no.
        /// The free recognizer often hears a short "sì" as "s" or "se". Returns Yes, No, or 0 (no answer).</summary>
        public static int YesNoFromSpeech(string grammarText, string freeText, bool english = false)
        {
            var heard = (grammarText ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var free = (freeText ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            if (heard.Length == 0 || free.Length == 0 || free.Length > 3) return 0;
            bool AllOf(string[] words, params string[] allowed)
            {
                foreach (var w in words) if (Array.IndexOf(allowed, w) < 0) return false;
                return true;
            }
            var head = free;
            if (english)
            {
                if (AllOf(heard, "yes") && AllOf(head, "yes")) return Yes;
                if (AllOf(heard, "no") && AllOf(head, "no")) return No;
                return 0;
            }
            if (AllOf(heard, "sì", "si") && AllOf(head, "sì", "si", "s", "se")) return Yes;
            if (AllOf(heard, "no") && AllOf(head, "no")) return No;
            return 0;
        }

        /// <summary>A long note counts when it lasts at least this share of its written length (docs/capitoli-4-5.md:
        /// "una nota lunga vale se è tenuta per almeno circa due terzi della sua durata").</summary>
        public const double HoldShare = 2.0 / 3.0;

        /// <summary>The long notes of an echo (chapter 4): every note with a written length (durations, seconds;
        /// 0 = not judged) must be held for at least <see cref="HoldShare"/> of it, at the child's own speed (the
        /// phrase's length against the call's). Short notes are never judged: holding them a little is fine.
        /// <paramref name="held"/> is how long each press lasted (double.PositiveInfinity = still held).</summary>
        public static bool NotesHeld(IReadOnlyList<(int button, double time)> taps, IReadOnlyList<double> held,
            IReadOnlyList<float> expected, IReadOnlyList<float> durations)
        {
            if (durations == null || durations.Count == 0) return true;
            if (taps.Count != expected.Count || held.Count != taps.Count || durations.Count != taps.Count) return false;
            double speed = 1;
            if (taps.Count > 1)
            {
                double reference = expected[expected.Count - 1] - expected[0];
                double duration = taps[taps.Count - 1].time - taps[0].time;
                if (reference > 0 && duration > 0) speed = Math.Clamp(duration / reference, 0.5, 2);
            }
            for (int i = 0; i < taps.Count; i++)
                if (durations[i] > 0 && !(held[i] >= durations[i] * speed * HoldShare)) return false;
            return true;
        }

        public static bool HitsMissingNote(double press, double start, IReadOnlyList<float> times, float tolerance, double deadline)
        {
            if (times.Count != 3 || double.IsNaN(press) || double.IsInfinity(press) ||
                double.IsNaN(start) || double.IsInfinity(start) || double.IsNaN(deadline) || double.IsInfinity(deadline) || tolerance < 0 ||
                float.IsNaN(tolerance) || float.IsInfinity(tolerance)) return false;
            foreach (float time in times) if (float.IsNaN(time) || float.IsInfinity(time)) return false;
            if (times[0] != 0 || times[1] <= 0 || times[2] <= times[1] || deadline < start + times[2]) return false;
            double relative = press - start;
            double earliest = Math.Max(times[1] + 0.05, times[2] - tolerance);
            return relative >= earliest && press <= deadline;
        }
    }
}
