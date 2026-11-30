using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Accessibility;
using UnityEngine.UIElements;

namespace EchoQuest.Caregiver
{
    public sealed class MenuAccessibility : IDisposable
    {
        public readonly AccessibilityHierarchy Hierarchy = new AccessibilityHierarchy();
        private readonly Dictionary<VisualElement, AccessibilityNode> m_Nodes = new Dictionary<VisualElement, AccessibilityNode>();
        private readonly MenuSpeech m_Speech;
        private string m_FocusFeedback;
        // Unity has no screen reader support on Linux: setting activeHierarchy there only logs an error.
        private static bool PlatformReader => Application.platform != RuntimePlatform.LinuxPlayer &&
            Application.platform != RuntimePlatform.LinuxEditor;
        public bool NativeReader => PlatformReader && AssistiveSupport.isScreenReaderEnabled;
        public MenuAccessibility(MenuSpeech speech)
        {
            m_Speech = speech;
            AssistiveSupport.screenReaderStatusChanged += ReaderChanged;
        }
        private void ReaderChanged(bool enabled)
        {
            if (enabled && PlatformReader) { m_Speech.Stop(); AssistiveSupport.activeHierarchy = Hierarchy; }
        }
        public AccessibilityNode Add(VisualElement element, string label, AccessibilityRole role, Action invoke = null)
        {
            var node = Hierarchy.AddNode(label);
            node.role = role;
            m_Nodes.Add(element, node);
            node.frameGetter = () =>
            {
                float scale = element.panel?.scaledPixelsPerPoint ?? 1;
                return new Rect(element.worldBound.position * scale, element.worldBound.size * scale);
            };
            if (invoke != null) node.invoked += () => { if (!element.enabledInHierarchy) return false; invoke(); return true; };
            node.focusChanged += (_, focused) => { if (focused && element.focusable) element.Focus(); };
            element.RegisterCallback<FocusInEvent>(_ =>
            {
                element.GetFirstAncestorOfType<ScrollView>()?.ScrollTo(element);
                string feedback = m_FocusFeedback;
                m_FocusFeedback = null;
                if (!NativeReader) m_Speech.Speak(node.label + (string.IsNullOrEmpty(node.value) ? "" : ". " + node.value) +
                    (string.IsNullOrEmpty(feedback) ? "" : ". " + feedback));
                else
                {
                    AssistiveSupport.notificationDispatcher.SendLayoutChanged(node);
                    if (!string.IsNullOrEmpty(feedback)) Announce(feedback);
                }
            });
            if (element is TextField field)
            {
                node.value = field.value;
                field.RegisterValueChangedCallback(e =>
                {
                    node.value = e.newValue;
                    if (!NativeReader && e.newValue.Length > 0)
                        m_Speech.Speak(e.newValue.Length == 1 ? e.newValue : e.newValue.Substring(e.newValue.Length - 1));
                });
            }
            return node;
        }
        public void Focus(VisualElement element, string feedback = null)
        {
            if (element == null || !element.enabledInHierarchy || !element.focusable || element.focusController?.focusedElement == element)
            {
                if (!string.IsNullOrEmpty(feedback)) Announce(feedback);
                return;
            }
            m_FocusFeedback = feedback;
            element.Focus();
        }
        public void SetEnabled(VisualElement element, bool enabled)
        {
            element.SetEnabled(enabled);
            var node = m_Nodes[element];
            node.state = enabled ? node.state & ~AccessibilityState.Disabled : node.state | AccessibilityState.Disabled;
        }
        public void SetSelected(VisualElement element, bool selected)
        {
            var node = m_Nodes[element];
            node.state = selected ? node.state | AccessibilityState.Selected : node.state & ~AccessibilityState.Selected;
        }
        public void Toggle(VisualElement element, bool value, string valueText)
        {
            var node = m_Nodes[element];
            node.role = AccessibilityRole.Toggle;
            node.state = value ? AccessibilityState.Selected : AccessibilityState.None;
            node.value = valueText;
        }
        public void UpdateText(VisualElement element, string text, bool active = true)
        {
            if (!m_Nodes.TryGetValue(element, out var node)) return;
            node.label = text;
            node.isActive = active;
        }
        public void Activate()
        {
            if (!PlatformReader) return;
            AssistiveSupport.activeHierarchy = Hierarchy;
            if (NativeReader) AssistiveSupport.notificationDispatcher.SendScreenChanged(null);
        }
        public void Announce(string text, bool force = false)
        {
            if (NativeReader) AssistiveSupport.notificationDispatcher.SendAnnouncement(text);
            else m_Speech.Speak(text, force);
        }
        public void Dispose()
        {
            AssistiveSupport.screenReaderStatusChanged -= ReaderChanged;
            if (PlatformReader && AssistiveSupport.activeHierarchy == Hierarchy) AssistiveSupport.activeHierarchy = null;
            Hierarchy.Clear();
            m_Nodes.Clear();
        }
    }
}
