using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>A world-space impression of the emitter seam at one instant. Its upper edge,
    /// knee and lower edge stay where they were laid, including the jet's bank and the sweep of its keel.</summary>
    public readonly struct RibbonSample
    {
        public const int CornerCount = 6;
        public readonly Vector3 Low, Bend, High, HalfWidth;
        public readonly float Time, Distance;
        public readonly int Stroke;
        public readonly Bounds Bounds;

        public RibbonSample(Vector3 low, Vector3 high, float time, int stroke)
            : this(low, (low + high) * 0.5f, high, Vector3.zero, time, stroke, 0f) { }

        public RibbonSample(Vector3 low, Vector3 bend, Vector3 high, Vector3 halfWidth, float time, int stroke, float distance)
        {
            Low = low;
            Bend = bend;
            High = high;
            HalfWidth = halfWidth;
            Time = time;
            Stroke = stroke;
            Distance = distance;
            Vector3 reach = new Vector3(Mathf.Abs(halfWidth.x), Mathf.Abs(halfWidth.y), Mathf.Abs(halfWidth.z));
            var bounds = new Bounds();
            bounds.SetMinMax(Vector3.Min(low, Vector3.Min(bend, high)) - reach,
                Vector3.Max(low, Vector3.Max(bend, high)) + reach);
            Bounds = bounds;
        }

        // Clockwise as seen from the older end: the top lip, two right faces,
        // the bottom lip and two left faces. Both the mesh and contact use this outline.
        public Vector3 Corner(int i)
        {
            switch (i)
            {
                case 0: return High - HalfWidth;
                case 1: return High + HalfWidth;
                case 2: return Bend + HalfWidth;
                case 3: return Low + HalfWidth;
                case 4: return Low - HalfWidth;
                default: return Bend - HalfWidth;
            }
        }
    }

    public static class RibbonRules
    {
        public const float SettleDistance = 4f;

        /// <summary>The lower edge opens below the fixed top rail as the emitter travels away.</summary>
        public static RibbonSample SettledSection(RibbonSample seam, Vector3 up, float distanceBehind)
        {
            float growth = 0.18f * Mathf.SmoothStep(0f, 1f, distanceBehind / SettleDistance);
            Vector3 low = seam.Low + up * (Vector3.Dot(seam.Low - seam.High, up) * growth);
            Vector3 bend = seam.Bend + up * (Vector3.Dot(seam.Bend - seam.High, up) * growth);
            return new RibbonSample(low, bend, seam.High, seam.HalfWidth, seam.Time, seam.Stroke, seam.Distance);
        }

        /// <summary>Upright profile used by jets without authored ribbon sockets.</summary>
        public static void Strip(Vector3 tail, Quaternion attitude, float height, out Vector3 low, out Vector3 high)
        {
            high = tail;
            low = tail - attitude * Vector3.up * height;
        }

        // All three queries visit the same faces, including the diagonal two-piece cut at either end.
        private struct Probe
        {
            public Vector3 From, To, Closest;
            public bool Sweep, Crossed;
            public float BestSquared;

            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                Triangle(a, b, c);
                Triangle(a, c, d);
            }

            private void Triangle(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Sweep && SegmentCrossesTriangle(From, To, a, b, c)) Crossed = true;
                Vector3 p = ClosestOnTriangle(To, a, b, c);
                float squared = (p - To).sqrMagnitude;
                if (squared >= BestSquared) return;
                BestSquared = squared;
                Closest = p;
            }

            public void Cap(RibbonSample s)
            {
                Quad(s.Corner(0), s.Corner(1), s.Corner(2), s.Corner(5));
                Quad(s.Corner(5), s.Corner(2), s.Corner(3), s.Corner(4));
            }
        }

        private static void Visit(IReadOnlyList<RibbonSample> samples, int i, ref Probe probe)
        {
            RibbonSample a = samples[i], b = samples[i + 1];
            for (int side = 0; side < RibbonSample.CornerCount; side++)
            {
                int next = (side + 1) % RibbonSample.CornerCount;
                probe.Quad(a.Corner(side), b.Corner(side), b.Corner(next), a.Corner(next));
            }
            if (i == 0 || samples[i - 1].Stroke != a.Stroke) probe.Cap(a);
            if (i + 2 == samples.Count || samples[i + 2].Stroke != b.Stroke) probe.Cap(b);
        }

        /// <summary>Has the mover crossed a laid panel, or ended within its contact radius?</summary>
        public static bool Hits(IReadOnlyList<RibbonSample> samples, float now, float spared, bool own,
            Vector3 from, Vector3 to, float radius) =>
            Contact(samples, now, spared, own, float.PositiveInfinity, from, to, radius, out _);

        private static bool Contact(IReadOnlyList<RibbonSample> samples, float now, float spared, bool own,
            float lifetime, Vector3 from, Vector3 to, float radius, out Vector3 point)
        {
            var swept = new Bounds(from, Vector3.zero);
            swept.Encapsulate(to);
            swept.Expand(radius * 2f);
            var probe = new Probe { From = from, To = to, Closest = to, Sweep = true, BestSquared = float.PositiveInfinity };
            for (int i = 0; i + 1 < samples.Count; i++)
            {
                RibbonSample a = samples[i], b = samples[i + 1];
                if (a.Stroke != b.Stroke || (own && b.Time > now - spared) || now - a.Time > lifetime) continue;
                Bounds bounds = a.Bounds;
                bounds.Encapsulate(b.Bounds);
                if (!bounds.Intersects(swept)) continue;
                probe.BestSquared = float.PositiveInfinity;
                Visit(samples, i, ref probe);
                if (probe.Crossed || probe.BestSquared < radius * radius)
                {
                    point = probe.Closest;
                    return true;
                }
            }
            point = to;
            return false;
        }

        /// <summary>Distance and closest point on the physical ribbon, or infinity if none is eligible.</summary>
        public static float Nearest(IReadOnlyList<RibbonSample> samples, float now, float spared, bool own,
            Vector3 point, out Vector3 closest)
        {
            var probe = new Probe { To = point, Closest = point, BestSquared = float.PositiveInfinity };
            for (int i = samples.Count - 2; i >= 0; i--)
            {
                RibbonSample a = samples[i], b = samples[i + 1];
                if (a.Stroke != b.Stroke || (own && b.Time > now - spared)) continue;
                Bounds bounds = a.Bounds;
                bounds.Encapsulate(b.Bounds);
                Vector3 nearestBound = Vector3.Min(bounds.max, Vector3.Max(bounds.min, point));
                if ((point - nearestBound).sqrMagnitude >= probe.BestSquared) continue;
                Visit(samples, i, ref probe);
            }
            closest = probe.Closest;
            return Mathf.Sqrt(probe.BestSquared);
        }

        /// <summary>Seconds to contact along a straight flight, accounting for expired strips and owner grace.</summary>
        public static float FirstContact(IReadOnlyList<RibbonSample> samples, float now, float spared, bool own, float lifetime,
            Vector3 from, Vector3 velocity, float horizon, float radius, out Vector3 point)
        {
            const int Steps = 12;
            Vector3 a = from;
            for (int k = 1; k <= Steps; k++)
            {
                float t = horizon * k / Steps;
                Vector3 b = from + velocity * t;
                if (Contact(samples, now + t, spared, own, lifetime, a, b, radius, out point)) return t;
                a = b;
            }
            point = from;
            return -1f;
        }

        /// <summary>Boost charge per second for flying <paramref name="distance"/> metres beside a ribbon: the most within
        /// <paramref name="close"/>, falling to none at <paramref name="range"/>, twice as much beside an enemy's.</summary>
        public static float SkimRate(float distance, bool enemys, float close = 3f, float range = 10f,
            float rate = 0.25f)
        {
            if (distance >= range) return 0f;
            float share = 1f - Mathf.InverseLerp(close, range, distance);
            return rate * share * (enemys ? 2f : 1f);
        }

        public static bool SegmentTouchesPanel(Vector3 from, Vector3 to, float radius, Vector3 low0, Vector3 high0,
            Vector3 low1, Vector3 high1)
        {
            if (SegmentCrossesTriangle(from, to, low0, high0, high1) || SegmentCrossesTriangle(from, to, low0, high1, low1))
                return true;
            float r2 = radius * radius;
            return (ClosestOnTriangle(to, low0, high0, high1) - to).sqrMagnitude < r2
                || (ClosestOnTriangle(to, low0, high1, low1) - to).sqrMagnitude < r2;
        }

        /// <summary>Whether the segment from <paramref name="p"/> to <paramref name="q"/> passes through triangle abc.</summary>
        public static bool SegmentCrossesTriangle(Vector3 p, Vector3 q, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 dir = q - p;
            Vector3 e1 = b - a, e2 = c - a;
            Vector3 h = Vector3.Cross(dir, e2);
            float det = Vector3.Dot(e1, h);
            if (Mathf.Abs(det) < 1e-8f) return false;
            float inv = 1f / det;
            Vector3 s = p - a;
            float u = inv * Vector3.Dot(s, h);
            if (u < 0f || u > 1f) return false;
            Vector3 qv = Vector3.Cross(s, e1);
            float v = inv * Vector3.Dot(dir, qv);
            if (v < 0f || u + v > 1f) return false;
            float t = inv * Vector3.Dot(e2, qv);
            return t >= 0f && t <= 1f;
        }

        /// <summary>The point of triangle abc nearest <paramref name="p"/> (Ericson, Real-Time Collision Detection 5.1.5).</summary>
        public static Vector3 ClosestOnTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 ab = b - a, ac = c - a, ap = p - a;
            // A turn in place or coincident lips can collapse a face to a line.
            if (Vector3.Cross(ab, ac).sqrMagnitude < 1e-14f)
            {
                Vector3 start = a, edge = ab;
                if (ac.sqrMagnitude > edge.sqrMagnitude) edge = ac;
                if ((c - b).sqrMagnitude > edge.sqrMagnitude) { start = b; edge = c - b; }
                return start + edge * Mathf.Clamp01(Vector3.Dot(p - start, edge) / Mathf.Max(1e-14f, edge.sqrMagnitude));
            }
            float d1 = Vector3.Dot(ab, ap), d2 = Vector3.Dot(ac, ap);
            if (d1 <= 0f && d2 <= 0f) return a;
            Vector3 bp = p - b;
            float d3 = Vector3.Dot(ab, bp), d4 = Vector3.Dot(ac, bp);
            if (d3 >= 0f && d4 <= d3) return b;
            float vc = d1 * d4 - d3 * d2;
            if (vc <= 0f && d1 >= 0f && d3 <= 0f) return a + ab * (d1 / (d1 - d3));
            Vector3 cp = p - c;
            float d5 = Vector3.Dot(ab, cp), d6 = Vector3.Dot(ac, cp);
            if (d6 >= 0f && d5 <= d6) return c;
            float vb = d5 * d2 - d1 * d6;
            if (vb <= 0f && d2 >= 0f && d6 <= 0f) return a + ac * (d2 / (d2 - d6));
            float va = d3 * d6 - d5 * d4;
            if (va <= 0f && d4 - d3 >= 0f && d5 - d6 >= 0f) return b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6)));
            float denom = 1f / (va + vb + vc);
            return a + ab * (vb * denom) + ac * (vc * denom);
        }
    }
}
