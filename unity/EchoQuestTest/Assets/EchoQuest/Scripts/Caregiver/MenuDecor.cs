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

        public sealed class AutomaticIcon : VisualElement
        {
            private bool m_Active;
            public AutomaticIcon()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("automatic-icon");
                generateVisualContent += Draw;
            }
            public void SetActive(bool active) { m_Active = active; MarkDirtyRepaint(); }
            private void Draw(MeshGenerationContext context)
            {
                var p = context.painter2D;
                p.strokeColor = resolvedStyle.color;
                p.fillColor = resolvedStyle.color;
                p.lineWidth = 1.8f;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(5, 9));
                p.BezierCurveTo(new Vector2(7, 2), new Vector2(20, 2), new Vector2(22, 9));
                p.LineTo(new Vector2(22, 5));
                p.MoveTo(new Vector2(22, 9));
                p.LineTo(new Vector2(18, 9));
                p.MoveTo(new Vector2(23, 19));
                p.BezierCurveTo(new Vector2(21, 26), new Vector2(8, 26), new Vector2(6, 19));
                p.LineTo(new Vector2(6, 23));
                p.MoveTo(new Vector2(6, 19));
                p.LineTo(new Vector2(10, 19));
                p.Stroke();
                p.BeginPath();
                p.MoveTo(new Vector2(12, 10));
                p.LineTo(new Vector2(18, 14));
                p.LineTo(new Vector2(12, 18));
                p.ClosePath();
                p.Fill();
                if (!m_Active)
                {
                    p.BeginPath();
                    p.MoveTo(new Vector2(3, 25));
                    p.LineTo(new Vector2(25, 3));
                    p.Stroke();
                }
            }
        }

        // Layered paper-like ribbons along the bottom edge, after the EchoQuest artwork.
        public sealed class Waves : VisualElement
        {
            private static readonly Color Deep = new Color32(0x3a, 0x17, 0x3c, 0xff);
            private static readonly Color Mid = new Color32(0x56, 0x24, 0x52, 0xff);
            private static readonly Color Ribbon = new Color32(0xf6, 0xa2, 0x6b, 0xff);

            public Waves()
            {
                pickingMode = PickingMode.Ignore;
                AddToClassList("waves");
                generateVisualContent += Draw;
                RegisterCallback<GeometryChangedEvent>(_ => MarkDirtyRepaint());
            }

            private void Draw(MeshGenerationContext context)
            {
                float w = contentRect.width, h = contentRect.height;
                if (w <= 0 || h <= 0) return;
                var p = context.painter2D;
                Band(p, w, h, Mid, 0.30f, 0.05f, 0.55f);
                Band(p, w, h, Deep, 0.62f, 0.40f, 0.78f);
                p.strokeColor = Ribbon;
                p.lineWidth = 2;
                p.lineCap = LineCap.Round;
                p.BeginPath();
                p.MoveTo(new Vector2(0, h * 0.58f));
                p.BezierCurveTo(new Vector2(w * 0.30f, h * 0.30f), new Vector2(w * 0.55f, h * 0.95f), new Vector2(w, h * 0.42f));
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
