using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The HUD kit's gun sight and target mark, one hexagon language with the derez mark. The
    /// sight: a hexagon broken at its corners with flight wings, on the firing line; the corner nearest an
    /// off-line target lights Orange and points to it. When the auto aim takes a target the sight flies onto it, turns 30°
    /// and closes solid inside a second, broken frame, and the wings fold in: these shots will hit. The target: a broken
    /// Orange hexagon, its distance and one bar per hit it can take; a hit lights two edges white-hot and fires six ticks.
    /// Draws only; the kit says where and when.
    /// </summary>
    public sealed class HexSight
    {
        /// <summary>A hit's flash holds full for <see cref="FlashHold"/> and is gone by <see cref="FlashSeconds"/>.</summary>
        public const float Radius = 24f, TargetRadius = 21f, FlashHold = 0.1f, FlashSeconds = 0.35f;

        private static readonly Color Cyan = AxiomPalette.Cyan, Light = AxiomPalette.Light, Orange = AxiomPalette.Orange;
        private static readonly Color Hot = AxiomPalette.Hot;

        /// <summary>How solid the sight draws: slightly see-through, so the target and world show through it.</summary>
        public const float Opacity = 0.8f;

        /// <summary>The sight at <paramref name="at"/>. <paramref name="locked"/> 0 to 1 as it closes on a target;
        /// <paramref name="scale"/> above 1 while it pops on arming; <paramref name="steer"/> the screen direction to an
        /// off-line target, in degrees (y down), or null; <paramref name="roll"/> the horizon's tilt on screen, in degrees,
        /// which the wings and their ticks follow like an attitude indicator.</summary>
        public void DrawSight(HudStrokes marks, Vector2 at, float locked, float scale, float? steer, float roll)
        {
            float k = Mathf.SmoothStep(0f, 1f, locked);
            marks.Hexagon(at, Radius * scale, 30f * k, Mathf.Lerp(0.2f, 0f, k), Fade(Color.Lerp(Cyan, Light, k), 1f), 2f);
            if (k > 0.01f) marks.Hexagon(at, (Radius + 10f) * scale, 30f, 0.32f, Fade(Light, 0.55f * k), 1.1f);
            marks.Ring(at, 2f, Fade(Light, 1f), 2f);
            float outer = Mathf.Lerp(66f, 52f, k) * scale, inner = Mathf.Lerp(36f, 30f, k) * scale;
            Color wing = Fade(Light, 1f), drop = Fade(Light, 1f - k);
            for (int s = -1; s <= 1; s += 2)
            {
                marks.Line(at + Turn(new Vector2(s * outer, 0f), roll), at + Turn(new Vector2(s * inner, 0f), roll), wing, 1.6f);
                if (drop.a > 0.01f)
                    marks.Line(at + Turn(new Vector2(s * inner, 0f), roll), at + Turn(new Vector2(s * inner, 8f), roll), drop, 1.6f);
            }
            if (drop.a > 0.01f)
                marks.Line(at + Turn(new Vector2(0f, -32f * scale), roll), at + Turn(new Vector2(0f, -42f * scale), roll), drop, 1.4f);
            if (steer == null || k > 0.5f) return;
            float corner = Mathf.Round(steer.Value / 60f) * 60f;
            Vector2[] edge = { at + HudStrokes.Corner(Radius * scale, corner - 48f), at + HudStrokes.Corner(Radius * scale, corner),
                at + HudStrokes.Corner(Radius * scale, corner + 48f) };
            marks.Polyline(edge, 3, Fade(Orange, 1f), 2f);
            marks.Fill(Fade(Orange, 1f), true, at + HudStrokes.Corner(40f * scale, corner), at + HudStrokes.Corner(30f * scale, corner - 8f),
                at + HudStrokes.Corner(30f * scale, corner + 8f));
        }

        private static Color Fade(Color c, float a)
        {
            c.a = Opacity * Mathf.Clamp01(a);
            return c;
        }

        /// <summary><paramref name="v"/> turned <paramref name="degrees"/> about the origin (screen y down).</summary>
        private static Vector2 Turn(Vector2 v, float degrees)
        {
            float r = degrees * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        /// <summary>A target at <paramref name="at"/>: its broken Orange hexagon (fading as the sight closes round it), its
        /// distance, and a bar per hit it can take, filled for those left. The distance reads Light while the target is in
        /// LOCK range (<paramref name="lockable"/>). <paramref name="flash"/> 1 just after a hit.</summary>
        public void DrawTarget(HudStrokes marks, Vector2 at, float locked, string distance, bool lockable, int hitsLeft,
            int hitsTotal, float flash)
        {
            float k = Mathf.SmoothStep(0f, 1f, locked);
            Color ring = Orange;
            ring.a = 1f - k;
            if (ring.a > 0.01f) marks.Hexagon(at, TargetRadius, 30f, 0.25f, ring, 2f);
            Color text = lockable ? Light : Color.Lerp(Orange, Light, k);
            marks.Label(at + new Vector2(Mathf.Lerp(32f, 62f, k), Mathf.Lerp(-22f, -24f, k)), distance, text, 20f);
            float y = Mathf.Lerp(36f, 50f, k);
            hitsTotal = Mathf.Clamp(hitsTotal, 0, 8);
            for (int i = 0; i < hitsTotal; i++)
            {
                Vector2 c = at + new Vector2((i - (hitsTotal - 1) * 0.5f) * 18f, y);
                Vector2 a = c + new Vector2(-7f, -2.5f), b = c + new Vector2(7f, -2.5f), d = c + new Vector2(7f, 2.5f), e = c + new Vector2(-7f, 2.5f);
                if (i < hitsLeft) marks.Fill(Orange, true, a, b, d, e);
                else marks.Polyline(new[] { a, b, d, e }, 4, Orange, 1.5f, true);
            }
            if (flash <= 0.01f) return;
            Color hot = Hot;
            hot.a = flash;
            for (int i = 0; i < 6; i += 3) // two opposite edges of the closed sight
                marks.Line(at + HudStrokes.Corner(Radius, 30f + 60f * i), at + HudStrokes.Corner(Radius, 90f + 60f * i), hot, 3.5f);
            for (int i = 0; i < 6; i++)
                marks.Line(at + HudStrokes.Corner(Radius + 16f, 60f * i), at + HudStrokes.Corner(Radius + 26f + 8f * flash, 60f * i), hot, 2f);
        }
    }
}
