using System.Collections.Generic;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>The HUD kit's one way of drawing: strokes and fills laid out each frame in panel space and painted with a
    /// dark backing, so a thin line of light holds over a bright floor line, plus a few labels. Fills the whole panel.</summary>
    public sealed class HudStrokes : VisualElement
    {
        private static readonly Color Backing = AxiomPalette.WithAlpha(AxiomPalette.Void, 0.65f);
        private static readonly Color LabelPlate = AxiomPalette.WithAlpha(AxiomPalette.Void, 0.8f);

        private struct Stroke
        {
            public Vector2[] Points;
            public int Count;
            public Color Colour;
            public float Width;
            public bool Closed, Filled, Backed;
        }

        private readonly List<Stroke> strokes = new List<Stroke>();
        private readonly List<Label> labels = new List<Label>();
        private int strokeCount, labelCount;

        public HudStrokes()
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.top = style.right = style.bottom = 0f;
            generateVisualContent += Paint;
        }

        public void Begin()
        {
            strokeCount = 0;
            labelCount = 0;
        }

        public void End()
        {
            for (int i = labelCount; i < labels.Count; i++) labels[i].style.display = DisplayStyle.None;
            MarkDirtyRepaint();
        }

        private Vector2[] Next(int count, Color colour, float width, bool closed, bool filled, bool backed = true)
        {
            if (strokeCount == strokes.Count) strokes.Add(new Stroke { Points = new Vector2[Mathf.Max(count, 8)] });
            Stroke s = strokes[strokeCount];
            if (s.Points.Length < count) s.Points = new Vector2[count];
            s.Count = count;
            s.Colour = colour;
            s.Width = width;
            s.Closed = closed;
            s.Filled = filled;
            s.Backed = backed;
            strokes[strokeCount++] = s;
            return s.Points;
        }

        public void Line(Vector2 a, Vector2 b, Color colour, float width)
        {
            Vector2[] p = Next(2, colour, width, false, false);
            p[0] = a;
            p[1] = b;
        }

        /// <summary>A filled shape; <paramref name="backed"/> false for a soft overlay with no dark edge.</summary>
        public void Fill(Color colour, bool backed, params Vector2[] points)
        {
            Vector2[] p = Next(points.Length, colour, 1f, true, true, backed);
            for (int i = 0; i < points.Length; i++) p[i] = points[i];
        }

        public void Ring(Vector2 at, float radius, Color colour, float width)
        {
            Vector2[] p = Next(16, colour, width, true, false);
            for (int i = 0; i < 16; i++)
                p[i] = at + new Vector2(Mathf.Cos(i * Mathf.PI / 8f), Mathf.Sin(i * Mathf.PI / 8f)) * radius;
        }

        /// <summary>A line through the first <paramref name="count"/> of <paramref name="points"/>, closed back to the
        /// first if asked.</summary>
        public void Polyline(Vector2[] points, int count, Color colour, float width, bool closed = false, bool backed = true)
        {
            if (count < 2) return;
            Vector2[] p = Next(count, colour, width, closed, false, backed);
            for (int i = 0; i < count; i++) p[i] = points[i];
        }

        /// <summary>A hexagon of radius <paramref name="radius"/>, its first corner <paramref name="degrees"/> round from
        /// the right (screen y down), each side broken at its corners by <paramref name="gap"/> of its length (0 solid).</summary>
        public void Hexagon(Vector2 at, float radius, float degrees, float gap, Color colour, float width)
        {
            gap = Mathf.Clamp(gap, 0f, 0.45f);
            if (gap <= 0.001f)
            {
                Vector2[] h = Next(6, colour, width, true, false);
                for (int i = 0; i < 6; i++) h[i] = at + Corner(radius, degrees + 60f * i);
                return;
            }
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = at + Corner(radius, degrees + 60f * i), b = at + Corner(radius, degrees + 60f * (i + 1));
                Line(Vector2.Lerp(a, b, gap), Vector2.Lerp(b, a, gap), colour, width);
            }
        }

        public static Vector2 Corner(float radius, float degrees) =>
            new Vector2(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad)) * radius;

        /// <summary>Four corners round <paramref name="at"/>; <paramref name="closed"/> 1 runs them together into a square.</summary>
        public void Bracket(Vector2 at, float half, Color colour, float closed = 0f)
        {
            float k = half * Mathf.Lerp(0.45f, 1f, Mathf.Clamp01(closed));
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                Vector2 corner = at + new Vector2(sx * half, sy * half);
                Vector2[] p = Next(3, colour, 2.5f, false, false);
                p[0] = corner - new Vector2(sx * k, 0f);
                p[1] = corner;
                p[2] = corner - new Vector2(0f, sy * k);
            }
        }

        /// <summary>Text at <paramref name="at"/>: its left edge there, or centred on it.</summary>
        /// <param name="backed">A dark plate behind the text, for a label that sits over bright light (the skim distance
        /// over a ribbon).</param>
        public void Label(Vector2 at, string text, Color colour, float size = 18f, bool centred = false, float spacing = 0f,
            bool backed = false)
        {
            if (labelCount == labels.Count)
            {
                var label = new Label { pickingMode = PickingMode.Ignore };
                label.style.position = Position.Absolute;
                label.style.unityTextOutlineColor = Backing;
                label.style.unityTextOutlineWidth = 1f;
                labels.Add(label);
                Add(label);
            }
            Label l = labels[labelCount++];
            l.style.display = DisplayStyle.Flex;
            l.style.fontSize = size;
            l.style.color = colour;
            l.style.letterSpacing = spacing;
            l.style.width = centred ? 240f : StyleKeyword.Auto;
            l.style.unityTextAlign = centred ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
            l.style.left = centred ? at.x - 120f : at.x;
            l.style.top = at.y - size * 0.7f;
            l.style.backgroundColor = backed ? LabelPlate : Color.clear;
            l.style.paddingLeft = l.style.paddingRight = backed ? 5f : 0f;
            l.style.paddingTop = l.style.paddingBottom = backed ? 1f : 0f;
            l.text = text;
        }

        private void Paint(MeshGenerationContext context)
        {
            Painter2D painter = context.painter2D;
            painter.lineJoin = LineJoin.Round;
            painter.lineCap = LineCap.Round;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int i = 0; i < strokeCount; i++)
                {
                    Stroke s = strokes[i];
                    if (s.Count < 2 || (pass == 0 && !s.Backed)) continue;
                    painter.BeginPath();
                    painter.MoveTo(s.Points[0]);
                    for (int k = 1; k < s.Count; k++) painter.LineTo(s.Points[k]);
                    if (s.Closed) painter.ClosePath();
                    if (pass == 0)
                    {
                        painter.strokeColor = AxiomPalette.WithAlpha(AxiomPalette.Void, Backing.a * s.Colour.a);
                        painter.lineWidth = s.Width + 3f;
                        painter.Stroke();
                    }
                    else if (s.Filled)
                    {
                        painter.fillColor = s.Colour;
                        painter.Fill();
                    }
                    else
                    {
                        painter.strokeColor = s.Colour;
                        painter.lineWidth = s.Width;
                        painter.Stroke();
                    }
                }
            }
        }
    }
}
