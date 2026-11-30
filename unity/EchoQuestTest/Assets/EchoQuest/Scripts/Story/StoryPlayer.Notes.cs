// Held notes (docs/capitoli-4-5.md, "note tenute"): a button sound marked tenuta in the staging lasts while the
// button is held and stops, with a short fade, when it is let go. Releases are also timestamped on the story
// clock, so the flute's long notes can be judged (InteractionMode.Hold, durate on an echo, durata on colpo).
// On-screen and test presses have no physical release: they let go by themselves after a short tap, unless a
// hold length is given.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace EchoQuest.Story
{
    public partial class StoryPlayer
    {
        /// <summary>How long an on-screen press lasts when nothing says otherwise (a tap).</summary>
        public const float LogicalTapSeconds = 0.15f;
        private const float NoteReleaseFade = 0.08f;

        private readonly Dictionary<int, SpatialSource> m_HeldNotes = new Dictionary<int, SpatialSource>();
        private readonly Queue<(int button, double time)> m_InteractionReleases = new Queue<(int, double)>();
        private readonly List<(int button, double time)> m_PendingReleases = new List<(int, double)>();

        /// <summary>The buttons whose note is sounding and held right now (tests, overlay).</summary>
        public IEnumerable<int> HeldButtons => m_HeldNotes.Keys;

        private void HoldNote(int button, SpatialSource source)
        {
            if (m_HeldNotes.TryGetValue(button, out var previous) && previous != null && previous != source)
                previous.FadeOut(NoteReleaseFade);
            m_HeldNotes[button] = source;
        }

        /// <summary>A button was let go at story time <paramref name="time"/>: its held note stops, and the
        /// interaction that is listening learns how long the note lasted.</summary>
        private void NoteReleased(int button, double time)
        {
            if (m_HeldNotes.TryGetValue(button, out var source))
            {
                if (source != null) source.FadeOut(NoteReleaseFade);
                m_HeldNotes.Remove(button);
            }
            if (m_CapturingInteraction) m_InteractionReleases.Enqueue((button, time));
        }

        private void ReleaseAllNotes()
        {
            foreach (var source in m_HeldNotes.Values)
                if (source != null) source.FadeOut(NoteReleaseFade);
            m_HeldNotes.Clear();
            m_PendingReleases.Clear();
            m_InteractionReleases.Clear();
        }

        /// <summary>Between interactions only releases matter: a note held past the end of one still stops.</summary>
        private void ReadReleasesOnly(InputEventPtr ev, InputDevice device, double time)
        {
            void Read(ButtonControl button, int number)
            {
                if (button != null && button.ReadValueFromEvent(ev, out float value) &&
                    value < button.pressPointOrDefault && button.isPressed)
                    NoteReleased(number, time);
            }
            if (device is Keyboard keyboard)
            {
                Read(keyboard.digit1Key, 1); Read(keyboard.digit2Key, 2);
                Read(keyboard.digit3Key, 3); Read(keyboard.digit4Key, 4);
                Read(keyboard.numpad1Key, 1); Read(keyboard.numpad2Key, 2);
                Read(keyboard.numpad3Key, 3); Read(keyboard.numpad4Key, 4);
            }
            else if (device is EchoQuest.Input.EchoQuestController)
                for (int i = 1; i <= 4; i++) Read(device.TryGetChildControl<ButtonControl>("button" + i), i);
        }

        /// <summary>On-screen and test presses let go by themselves, at their story time.</summary>
        private void UpdatePendingReleases()
        {
            double now = Now;
            for (int i = m_PendingReleases.Count - 1; i >= 0; i--)
            {
                var (button, time) = m_PendingReleases[i];
                if (time > now) continue;
                m_PendingReleases.RemoveAt(i);
                NoteReleased(button, time);
            }
        }

        /// <summary>A press from the overlay or a check that lasts <paramref name="holdSeconds"/> of story time.</summary>
        public void PressLogicalHeld(int button, double storyTime, float holdSeconds)
        {
            LogEvent($"on-screen {ButtonName(button)} held {holdSeconds:F2} s");
            if (m_CapturingInteraction && !Paused) m_InteractionInput.Enqueue((button, storyTime));
            if (button >= 1 && button <= 4) m_PendingReleases.Add((button, storyTime + holdSeconds));
        }

        /// <summary>Takes the releases that have arrived and gives each to the latest press of that button that
        /// has none yet. <paramref name="held"/> runs parallel to <paramref name="taps"/>.</summary>
        private void CollectReleases(List<(int button, double time)> taps, List<double> held)
        {
            while (held.Count < taps.Count) held.Add(double.PositiveInfinity);
            while (m_InteractionReleases.Count > 0)
            {
                var (button, time) = m_InteractionReleases.Dequeue();
                for (int i = taps.Count - 1; i >= 0; i--)
                {
                    if (taps[i].button != button || !double.IsPositiveInfinity(held[i]) || time < taps[i].time) continue;
                    held[i] = time - taps[i].time;
                    break;
                }
            }
        }

        /// <summary>Hold one note (chapter 4, scene 1): the child plays the finger in pulsante; the count (esempi)
        /// starts with the note, and the try passes once the note has lasted durata seconds. Let go too early and
        /// the count stops where it got to. Other buttons sound but do not count.</summary>
        private IEnumerator CaptureHold(InteractionSettings settings)
        {
            BeginInteractionCapture(false);
            m_InteractionReleases.Clear();
            Status = GameLanguage.T($"Tieni premuto {ButtonName(settings.ConfirmButton)} mentre il Maestro conta", $"Hold {ButtonName(settings.ConfirmButton)} while the Maestro counts");
            double start = double.NaN;
            SpatialSource count = null;
            float countLength = 0f;
            while (!Interrupted)
            {
                if (Paused) { yield return null; continue; }
                if (m_ForcePass)
                {
                    m_InteractionAttempted = m_InteractionPassed = true;
                    LastAttempt = "passed from the overlay";
                    break;
                }
                while (m_InteractionInput.Count > 0)
                {
                    var (button, time) = m_InteractionInput.Dequeue();
                    if (button < 1 || button > 4) continue;
                    InteractionTapFeedback(settings, button);
                    if (button != settings.ConfirmButton || !double.IsNaN(start)) continue;
                    start = time;
                    m_InteractionAttempted = true;
                    InteractionClip(settings.Examples[0], out var clip);
                    countLength = clip.length;
                    count = Spawn(clip, StagingFor(new StoryItem { Id = settings.Examples[0], Kind = StoryItemKind.Sound }),
                        settings.Examples[0], characterMarker, scheduledStart: System.Math.Max(Now + 0.02, time));
                }
                bool released = false;
                double releaseTime = 0;
                while (m_InteractionReleases.Count > 0)
                {
                    var (button, time) = m_InteractionReleases.Dequeue();
                    if (button == settings.ConfirmButton && !double.IsNaN(start) && time >= start) { released = true; releaseTime = time; }
                }
                if (!double.IsNaN(start))
                {
                    if (released && releaseTime - start < settings.HoldSeconds)
                    {
                        m_InteractionPassed = false;
                        LastAttempt = $"held {releaseTime - start:F2} s of {settings.HoldSeconds:F2}: too short";
                        if (count != null) count.FadeOut(0.15f);
                        break;
                    }
                    if (Now - start >= settings.HoldSeconds)
                    {
                        m_InteractionPassed = true;
                        LastAttempt = $"held {settings.HoldSeconds:F2} s: long enough";
                        break;
                    }
                }
                yield return null;
            }
            EndInteractionCapture();
            if (Interrupted) yield break;
            LogEvent("hold " + LastAttempt);
            // A passed try lets the count reach "four".
            if (m_InteractionPassed && !double.IsNaN(start))
                while (!Interrupted && Now < start + countLength) yield return null;
            else yield return Wait(0.3f);
        }
    }
}
