using UnityEngine;
using UnityEngine.UIElements;

namespace EchoQuest.Caregiver
{
    // Decorative shapes for the caregiver menu. None of these are focusable or
    // added to the accessibility hierarchy: they carry no information.
    public static class MenuDecor
    {
        // The EchoQuest wordmark: each letter under its own six-dot braille cell.
        // Dots are numbered 1-3 down the left column and 4-6 down the right.
        private const string Word = "EchoQuest";
        private static readonly string[] WordBraille = { "15", "14", "125", "135", "12345", "136", "15", "234", "2345" };

        public static VisualElement Wordmark(VisualElement parent)
        {
            var row = Decorative(parent, "wordmark");
            for (int i = 0; i < Word.Length; i++)
            {
                var column = Decorative(row, "wordmark-column");
                var cell = Decorative(column, "braille-cell");
                for (int side = 0; side < 2; side++)
                {
                    var dots = Decorative(cell, "braille-column");
                    for (int dot = 1; dot <= 3; dot++)
                        Decorative(dots, WordBraille[i].Contains((char)('0' + dot + side * 3)) ? "braille-dot raised" : "braille-dot");
                }
                var letter = new Label(Word[i].ToString()) { pickingMode = PickingMode.Ignore };
                letter.AddToClassList("brand-letter");
                if (i >= 4) letter.AddToClassList("quest");
                if (i == 4) letter.AddToClassList("underline");
                column.Add(letter);
            }
            return row;
        }

        public static void Note(VisualElement parent, string name, string classes)
        {
            var note = Decorative(parent, "note " + classes);
            var label = new Label(name) { pickingMode = PickingMode.Ignore };
            note.Add(label);
        }

        public static VisualElement Decorative(VisualElement parent, string classes)
        {
            var element = new VisualElement { pickingMode = PickingMode.Ignore };
            foreach (string c in classes.Split(' ')) element.AddToClassList(c);
            parent.Add(element);
            return element;
        }

        public sealed class ClockIcon : VisualElement
        {
            public ClockIcon()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("automatic-icon");
                generateVisualContent += Draw;
            }
            private void Draw(MeshGenerationContext context)
            {
                var p = context.painter2D;
                p.strokeColor = resolvedStyle.color;
                p.lineWidth = 1.8f;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(14, 4));
                p.BezierCurveTo(new Vector2(19.5f, 4), new Vector2(24, 8.5f), new Vector2(24, 14));
                p.BezierCurveTo(new Vector2(24, 19.5f), new Vector2(19.5f, 24), new Vector2(14, 24));
                p.BezierCurveTo(new Vector2(8.5f, 24), new Vector2(4, 19.5f), new Vector2(4, 14));
                p.BezierCurveTo(new Vector2(4, 8.5f), new Vector2(8.5f, 4), new Vector2(14, 4));
                p.ClosePath();
                p.Stroke();
                p.BeginPath();
                p.MoveTo(new Vector2(14, 8));
                p.LineTo(new Vector2(14, 14));
                p.LineTo(new Vector2(18, 17));
                p.Stroke();
            }
        }

        // Ribbons along the bottom edge, after the EchoQuest artwork. Colours come from the
        // style sheet (--wave-*), so each theme draws its own: filled bands in the dark theme,
        // thin crossing lines in the light one, as in the two versions of the presentation.
        public sealed class Waves : VisualElement
        {
            private static readonly CustomStyleProperty<Color> BackProp = new CustomStyleProperty<Color>("--wave-back");
            private static readonly CustomStyleProperty<Color> FrontProp = new CustomStyleProperty<Color>("--wave-front");
            private static readonly CustomStyleProperty<Color> LineAProp = new CustomStyleProperty<Color>("--wave-line-a");
            private static readonly CustomStyleProperty<Color> LineBProp = new CustomStyleProperty<Color>("--wave-line-b");
            private static readonly CustomStyleProperty<Color> LineCProp = new CustomStyleProperty<Color>("--wave-line-c");
            private Color m_Back = new Color32(0x56, 0x24, 0x52, 0xff), m_Front = new Color32(0x3a, 0x17, 0x3c, 0xff);
            private Color m_LineA = new Color32(0xf6, 0xa2, 0x6b, 0xff), m_LineB = Color.clear, m_LineC = Color.clear;

            public Waves()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("waves");
                generateVisualContent += Draw;
                RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
                RegisterCallback<CustomStyleResolvedEvent>(e =>
                {
                    var style = e.customStyle;
                    if (style.TryGetValue(BackProp, out var back)) m_Back = back;
                    if (style.TryGetValue(FrontProp, out var front)) m_Front = front;
                    if (style.TryGetValue(LineAProp, out var a)) m_LineA = a;
                    if (style.TryGetValue(LineBProp, out var b)) m_LineB = b;
                    if (style.TryGetValue(LineCProp, out var c)) m_LineC = c;
                    MarkDirtyRepaint();
                });
            }

            private void Draw(MeshGenerationContext context)
            {
                float w = contentRect.width, h = contentRect.height;
                if (w <= 0 || h <= 0) return;
                var p = context.painter2D;
                if (m_Back.a > 0) Band(p, w, h, m_Back, 0.30f, 0.05f, 0.55f);
                if (m_Front.a > 0) Band(p, w, h, m_Front, 0.62f, 0.40f, 0.78f);
                Line(p, w, h, m_LineC, 1.2f, 0.66f, 0.42f, 0.86f, 0.52f);
                Line(p, w, h, m_LineB, 1.4f, 0.40f, 0.78f, 0.20f, 0.60f);
                Line(p, w, h, m_LineA, 2f, 0.58f, 0.30f, 0.95f, 0.42f);
            }

            private static void Line(Painter2D p, float w, float h, Color color, float width, float start, float c1, float c2, float end)
            {
                if (color.a <= 0) return;
                p.strokeColor = color;
                p.lineWidth = width;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(0, h * start));
                p.BezierCurveTo(new Vector2(w * 0.30f, h * c1), new Vector2(w * 0.55f, h * c2), new Vector2(w, h * end));
                p.Stroke();
            }

            private static void Band(Painter2D p, float w, float h, Color color, float start, float crest, float end)
            {
                p.fillColor = color;
                p.BeginPath();
                p.MoveTo(new Vector2(0, h * start));
                p.BezierCurveTo(new Vector2(w * 0.25f, h * crest), new Vector2(w * 0.60f, h * (end + 0.25f)), new Vector2(w, h * end));
                p.LineTo(new Vector2(w, h));
                p.LineTo(new Vector2(0, h));
                p.ClosePath();
                p.Fill();
            }
        }
    }
}
