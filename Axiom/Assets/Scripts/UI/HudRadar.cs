using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The HUD kit's radar: a tilted disc under the jet in the HUD's own dress (the panels' Void
    /// backing, thin Cyan rules, a RADAR caption like SHIELD and THROTTLE), heading up, 250 m at the rim and a true 100 m
    /// ring inside, near things given more room (<see cref="HudRules.RadarPoint"/>). You are the chevron at its centre and
    /// the wedge is what the camera sees. Programs are Orange arrows pointing where they fly, on stalks for height, filled
    /// when above you and hollow when below; the one you track is larger and carries its distance. Targets are Light
    /// diamonds, filled or hollow the same way; anything out of reach is a tick on the rim. Ribbons are traces: yours Cyan,
    /// a standing course ribbon Light, theirs Orange. A kill rings out where it was. Nothing sweeps or lags: every mark is where its thing is now. It comes
    /// online as the arena begins (the rim draws round, then the rings and caption, then the contacts) and folds away on
    /// the rail. Draws only.
    /// </summary>
    public sealed class HudRadar
    {
        private const float BootSeconds = 0.8f, FoldSeconds = 0.35f, Wedge = 40f, InnerRing = 100f, Level = 6f;
        private const int RimPoints = 48;

        private static readonly Color Cyan = AxiomPalette.Cyan, Light = AxiomPalette.Light, Orange = AxiomPalette.Orange;
        private static readonly Color Text = AxiomPalette.Text, Muted = AxiomPalette.Muted;

        private readonly Vector2[] rim = new Vector2[RimPoints + 1];
        private readonly Vector2[] disc = new Vector2[RimPoints];
        private readonly Vector2[] trace = new Vector2[48];
        private readonly Vector2[] wedge = new Vector2[10];
        private readonly Vector2[] outline = new Vector2[4];
        private float online;
        private bool on;

        /// <summary>The top of the disc in panel space, so the AFT edge mark can sit just above it; null while it's away.</summary>
        public float? Top { get; private set; }

        /// <summary>One frame. <paramref name="wanted"/> brings it online (the arena) or folds it away (the rail).</summary>
        public void Draw(HudStrokes marks, Transform ship, bool wanted, IReadOnlyList<ProgramPilot> programs,
            ProgramPilot tracked, IReadOnlyList<(Vector3 Point, float Age)> kills)
        {
            if (wanted && !on) online = 0f; // each arrival boots it from nothing
            on = wanted;
            online = Mathf.MoveTowards(online, wanted ? 1f : 0f, Time.unscaledDeltaTime / (wanted ? BootSeconds : FoldSeconds));
            float width = marks.layout.width, height = marks.layout.height;
            if (online <= 0f || float.IsNaN(width) || width <= 0f)
            {
                Top = null;
                return;
            }

            float rx = height * 0.105f, ry = rx * 0.58f * (wanted ? 1f : online); // folding flattens it to a line
            var c = new Vector2(width * 0.5f, height * 0.905f);
            Top = c.y - ry;
            float rimShare = wanted ? Mathf.Clamp01(online / 0.45f) : 1f; // the rim draws round first
            float body = wanted ? Mathf.Clamp01((online - 0.35f) / 0.3f) : online; // then the rings and caption
            float contacts = wanted ? Mathf.Clamp01((online - 0.6f) / 0.4f) : online; // then the contacts

            for (int i = 0; i <= RimPoints; i++) rim[i] = c + Disc(Unit(i * 360f / RimPoints), rx, ry);
            System.Array.Copy(rim, disc, RimPoints);
            marks.Fill(Alpha(AxiomPalette.Void, 0.86f * Mathf.Max(body, 0.4f * rimShare)), false, disc); // a touch denser than the panels: ribbons and pillars blaze behind it
            marks.Polyline(rim, Mathf.Max(2, Mathf.RoundToInt(RimPoints * rimShare) + 1), Alpha(Cyan, 0.9f), 1.5f);
            if (body <= 0.01f) return;

            float inner = Mathf.Pow(InnerRing / HudRules.RadarReach, HudRules.RadarPower);
            for (int i = 0; i < 24; i += 2) // the true 100 m ring, dashed
                marks.Line(c + Disc(Unit(i * 15f), rx * inner, ry * inner), c + Disc(Unit(i * 15f + 8f), rx * inner, ry * inner),
                    Alpha(Cyan, 0.4f * body), 1f);
            for (int a = 0; a < 360; a += 90) // ahead, abeam and behind; ahead in Light
                marks.Line(c + Disc(Unit(a), rx, ry), c + Disc(Unit(a), rx * 0.88f, ry * 0.88f), Alpha(a == 0 ? Light : Cyan, body), a == 0 ? 2f : 1.2f);
            wedge[0] = c;
            for (int i = 0; i < 9; i++) wedge[i + 1] = c + Disc(Unit(-Wedge + i * Wedge / 4f), rx, ry);
            marks.Fill(Alpha(Cyan, 0.07f * body), false, wedge);
            marks.Label(new Vector2(c.x - rx, c.y - ry - 16f), "RADAR", Alpha(Text, body), 20f, false, 6f);
            marks.Label(new Vector2(c.x + rx - 54f, c.y - ry - 16f), Mathf.RoundToInt(HudRules.RadarReach) + " M", Alpha(Muted, body), 18f, false, 2f);
            marks.Fill(Alpha(Light, body), true, c + new Vector2(0f, -9f), c + new Vector2(7f, 6f), c + new Vector2(0f, 2f), c + new Vector2(-7f, 6f));
            if (contacts <= 0.01f) return;

            foreach (Ribbon ribbon in Ribbon.All)
            {
                var samples = ribbon.Samples;
                int step = Mathf.Max(1, samples.Count / trace.Length), n = 0;
                for (int i = 0; i < samples.Count && n < trace.Length; i += step)
                {
                    Vector2 p = HudRules.RadarPoint(samples[i].High - ship.position, ship.forward, out bool beyond);
                    if (beyond) continue;
                    trace[n++] = c + Disc(p, rx, ry);
                }
                Color laid = ribbon.Jet == ship ? Cyan : ribbon.GetComponent<CourseRibbon>() != null ? Light : Orange; // yours, the course's, theirs
                if (n > 1) marks.Polyline(trace, n, Alpha(laid, 0.9f * contacts), 2f);
            }
            foreach (ShootableTarget target in ShootableTarget.Active)
            {
                if (target.GetComponent<ProgramPilot>() != null) continue;
                Contact(marks, c, rx, ry, ship, target.transform.position, Alpha(Light, 0.85f * contacts), false, 1f, null, Vector3.zero);
            }
            foreach (ProgramPilot program in programs)
            {
                if (program == null || !program.gameObject.activeInHierarchy) continue;
                bool mine = program == tracked;
                Contact(marks, c, rx, ry, ship, program.transform.position, Alpha(Orange, contacts), true, mine ? 1.3f : 1f,
                    mine ? Mathf.RoundToInt((program.transform.position - ship.position).magnitude).ToString() : null, program.Velocity);
            }
            foreach (var kill in kills) // a kill rings out where it was
            {
                Vector2 p = HudRules.RadarPoint(kill.Point - ship.position, ship.forward, out bool beyond);
                if (beyond || kill.Age > 0.6f) continue;
                float share = kill.Age / 0.6f, r = 4f + 14f * share;
                var ring = new Vector2[13];
                Vector2 at = c + Disc(p, rx, ry);
                for (int i = 0; i < 13; i++) ring[i] = at + new Vector2(Mathf.Cos(i * Mathf.PI / 6f) * r, Mathf.Sin(i * Mathf.PI / 6f) * r * 0.5f);
                marks.Polyline(ring, 13, Alpha(Light, (1f - share) * contacts), 1.5f, true, false);
            }
        }

        private void Contact(HudStrokes marks, Vector2 c, float rx, float ry, Transform ship, Vector3 position, Color colour,
            bool arrow, float size, string label, Vector3 velocity)
        {
            Vector3 offset = position - ship.position;
            Vector2 p = HudRules.RadarPoint(offset, ship.forward, out bool beyond);
            Vector2 at = c + Disc(p, rx, ry);
            if (beyond) // a tick on the rim pointing out to it
            {
                Vector2 away = (at - c).normalized, side = new Vector2(-away.y, away.x);
                marks.Fill(Alpha(colour, 0.7f), true, at + away * 7f, at - away * 2f + side * 4f, at - away * 2f - side * 4f);
                return;
            }
            float lift = Mathf.Clamp(offset.y / HudRules.RadarReach * ry * 2.5f, -ry * 0.9f, ry * 0.9f);
            Vector2 head = at - new Vector2(0f, lift);
            Color stalk = Alpha(colour, 0.7f);
            if (Mathf.Abs(lift) > 1.5f) marks.Line(at, head, stalk, 1.2f);
            marks.Line(at - new Vector2(3f, 0f), at + new Vector2(3f, 0f), stalk, 1.2f);
            bool below = offset.y < -Level; // hollow below you, filled level or above
            if (arrow)
            {
                Vector2 way = HudRules.RadarPoint(velocity.sqrMagnitude > 0.01f ? velocity : ship.forward, ship.forward, out _);
                way = new Vector2(way.x * rx, -way.y * ry);
                way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.down;
                Vector2 across = new Vector2(-way.y, way.x);
                float s = 8.5f * size;
                outline[0] = head + way * s;
                outline[1] = head - way * s * 0.8f + across * s * 0.8f;
                outline[2] = head - way * s * 0.35f;
                outline[3] = head - way * s * 0.8f - across * s * 0.8f;
            }
            else
            {
                outline[0] = head + new Vector2(0f, -5f);
                outline[1] = head + new Vector2(5f, 0f);
                outline[2] = head + new Vector2(0f, 5f);
                outline[3] = head + new Vector2(-5f, 0f);
            }
            if (below) marks.Polyline(outline, 4, colour, 1.5f, true);
            else marks.Fill(colour, true, outline[0], outline[1], outline[2], outline[3]);
            if (label != null) marks.Label(head + new Vector2(12f, -10f), label, colour, 18f);
        }

        /// <summary>Unit disc (x right, y ahead) to the tilted ellipse on screen (y down).</summary>
        private static Vector2 Disc(Vector2 unit, float rx, float ry) => new Vector2(unit.x * rx, -unit.y * ry);

        /// <summary>A unit direction <paramref name="degrees"/> clockwise from straight ahead.</summary>
        private static Vector2 Unit(float degrees) =>
            new Vector2(Mathf.Sin(degrees * Mathf.Deg2Rad), Mathf.Cos(degrees * Mathf.Deg2Rad));

        private static Color Alpha(Color c, float a)
        {
            c.a *= Mathf.Clamp01(a);
            return c;
        }
    }
}
