using System.Collections.Generic;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>Meta UI: angular impact pulses on the screen's edge, with a clear centre. A shot lights a stretch of the
    /// edge toward where it came from (from behind reads at the bottom); any other hit lights all four edges. A pulse
    /// holds full for 0.2 s and is gone by 0.8 s, and at most four show at once. Driven only by accepted shield hits.
    /// No persistent low-health flashing.</summary>
    [UxmlElement]
    public partial class DamageFeedback : VisualElement
    {
        private const float Hold = 0.2f, Duration = 0.8f;
        /// <summary>The share of an edge one directional pulse covers.</summary>
        private const float Span = 0.34f;
        private const int MostAtOnce = 4;

        private struct Impact
        {
            public float Age;
            /// <summary>Screen angle toward the source, degrees anticlockwise from the right; null lights every edge.</summary>
            public float? Toward;
            public bool Fatal;
        }

        private readonly List<Impact> impacts = new List<Impact>();

        public DamageFeedback()
        {
            pickingMode = PickingMode.Ignore;
            focusable = false;
            generateVisualContent += Draw;
        }

        /// <param name="toward">Screen angle toward the hit's source, degrees anticlockwise from the right; null when it
        /// has no direction.</param>
        public void Pulse(bool depleted, float? toward = null)
        {
            if (impacts.Count >= MostAtOnce) impacts.RemoveAt(0);
            impacts.Add(new Impact { Toward = toward, Fatal = depleted });
            MarkDirtyRepaint();
        }

        public void Tick(float deltaTime)
        {
            if (impacts.Count == 0) return;
            for (int i = impacts.Count - 1; i >= 0; i--)
            {
                Impact impact = impacts[i];
                impact.Age += deltaTime;
                if (impact.Age >= Duration) impacts.RemoveAt(i);
                else impacts[i] = impact;
            }
            MarkDirtyRepaint();
        }

        public void ResetPulse()
        {
            impacts.Clear();
            MarkDirtyRepaint();
        }

        private void Draw(MeshGenerationContext context)
        {
            if (impacts.Count == 0 || contentRect.width <= 0f || contentRect.height <= 0f) return;
            float w = contentRect.width, h = contentRect.height;
            Painter2D p = context.painter2D;
            foreach (Impact impact in impacts)
            {
                float fade = Mathf.Clamp01((impact.Age - Hold) / (Duration - Hold));
                float strength = 1f - fade * fade;
                float depth = Mathf.Min(w, h) * Mathf.Lerp(0.018f, 0.065f, strength);
                // Dark outer facets stay legible over bright scenery; the pale inner line reads on black.
                p.fillColor = AxiomPalette.WithAlpha(Color.Lerp(AxiomPalette.Void, AxiomPalette.Ember, 0.2f),
                    strength * (impact.Fatal ? 0.72f : 0.52f));
                p.strokeColor = AxiomPalette.WithAlpha(AxiomPalette.Hot, strength * 0.85f);
                p.lineWidth = 2f;
                if (impact.Toward.HasValue) Toward(p, impact.Toward.Value, w, h, depth);
                else
                {
                    Edge(p, new Vector2(0, 0), new Vector2(0, h), new Vector2(depth, 0));
                    Edge(p, new Vector2(w, h), new Vector2(w, 0), new Vector2(-depth, 0));
                    Edge(p, new Vector2(w, 0), new Vector2(0, 0), new Vector2(0, depth));
                    Edge(p, new Vector2(0, h), new Vector2(w, h), new Vector2(0, -depth));
                }
            }
        }

        /// <summary>A stretch of the edge where a line from the centre at <paramref name="degrees"/> leaves the screen.</summary>
        private static void Toward(Painter2D p, float degrees, float w, float h, float depth)
        {
            float r = degrees * Mathf.Deg2Rad;
            var d = new Vector2(Mathf.Cos(r), -Mathf.Sin(r)); // screen y runs down
            float tx = Mathf.Abs(d.x) > 1e-4f ? w * 0.5f / Mathf.Abs(d.x) : float.PositiveInfinity;
            float ty = Mathf.Abs(d.y) > 1e-4f ? h * 0.5f / Mathf.Abs(d.y) : float.PositiveInfinity;
            Vector2 at = new Vector2(w * 0.5f, h * 0.5f) + d * Mathf.Min(tx, ty);
            if (tx < ty) // a side edge
            {
                float y0 = Mathf.Clamp(at.y - Span * h * 0.5f, 0f, h - Span * h), y1 = y0 + Span * h;
                if (d.x < 0f) Edge(p, new Vector2(0, y0), new Vector2(0, y1), new Vector2(depth, 0));
                else Edge(p, new Vector2(w, y1), new Vector2(w, y0), new Vector2(-depth, 0));
            }
            else
            {
                float x0 = Mathf.Clamp(at.x - Span * w * 0.5f, 0f, w - Span * w), x1 = x0 + Span * w;
                if (d.y < 0f) Edge(p, new Vector2(x1, 0), new Vector2(x0, 0), new Vector2(0, depth));
                else Edge(p, new Vector2(x0, h), new Vector2(x1, h), new Vector2(0, -depth));
            }
        }

        private static void Edge(Painter2D p, Vector2 start, Vector2 end, Vector2 inward)
        {
            Vector2 along = end - start;
            p.BeginPath();
            p.MoveTo(start);
            p.LineTo(end);
            p.LineTo(start + along * 0.8f + inward);
            p.LineTo(start + along * 0.5f + inward * 0.55f);
            p.LineTo(start + along * 0.2f + inward);
            p.ClosePath();
            p.Fill();
            p.BeginPath();
            p.MoveTo(start + along * 0.2f + inward);
            p.LineTo(start + along * 0.5f + inward * 0.55f);
            p.LineTo(start + along * 0.8f + inward);
            p.Stroke();
        }
    }
}
