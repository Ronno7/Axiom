using System;
using System.Collections.Generic;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>Chooses where an arena lesson arrives so the player keeps flying forward with room to act: authored
    /// stations around the arena, scored by how little the ship must turn and how close they are to a preferred
    /// distance. Angles and distances are measured flat, on the arena floor.</summary>
    public static class ArenaStations
    {
        private const float DegreesPerMetre = 0.1f, BlockedPenalty = 500f, TooClosePenalty = 1000f;

        /// <summary>Degrees between the ship's nose and a station, on the arena floor.</summary>
        public static float AngleOff(Vector3 ship, Vector3 forward, Vector3 station) =>
            Vector2.Angle(new Vector2(forward.x, forward.z), new Vector2(station.x - ship.x, station.z - ship.z));

        /// <param name="nearest">Metres under which a station is used only if every other is closer still.</param>
        /// <param name="blocked">Optional: whether scenery hides a station from the ship. Used only as a last resort.</param>
        /// <param name="avoid">Optional: a station just used, so the lessons move around. Also a last resort.</param>
        /// <returns>The chosen index, or -1 with no stations.</returns>
        public static int Pick(Vector3 ship, Vector3 forward, IReadOnlyList<Vector3> stations, float preferred, float nearest,
            Func<int, bool> blocked = null, int avoid = -1)
        {
            int best = -1;
            float bestScore = float.PositiveInfinity;
            for (int i = 0; i < stations.Count; i++)
            {
                var offset = new Vector2(stations[i].x - ship.x, stations[i].z - ship.z);
                float distance = offset.magnitude;
                float score = AngleOff(ship, forward, stations[i]) + Mathf.Abs(distance - preferred) * DegreesPerMetre;
                if (distance < nearest) score += TooClosePenalty - distance;
                if (i == avoid || blocked != null && blocked(i)) score += BlockedPenalty;
                if (score >= bestScore) continue;
                bestScore = score;
                best = i;
            }
            return best;
        }

        /// <summary>As <see cref="Pick"/>, but only among the stations <paramref name="fits"/> allows, when any do; among
        /// them all when none does.</summary>
        public static int PickFitting(Vector3 ship, Vector3 forward, IReadOnlyList<Vector3> stations, float preferred,
            float nearest, Func<int, bool> fits, Func<int, bool> blocked = null, int avoid = -1)
        {
            var allowed = new List<int>(stations.Count);
            for (int i = 0; i < stations.Count; i++) if (fits(i)) allowed.Add(i);
            if (allowed.Count == 0 || allowed.Count == stations.Count)
                return Pick(ship, forward, stations, preferred, nearest, blocked, avoid);
            var points = new Vector3[allowed.Count];
            for (int j = 0; j < points.Length; j++) points[j] = stations[allowed[j]];
            int pick = Pick(ship, forward, points, preferred, nearest,
                blocked == null ? null : (Func<int, bool>)(j => blocked(allowed[j])), allowed.IndexOf(avoid));
            return pick < 0 ? -1 : allowed[pick];
        }

        /// <summary>Whether every point stands within the pilot's reach, at least <paramref name="margin"/> in from the
        /// edge of the arena's flight limit, measured flat.</summary>
        public static bool Inside(IReadOnlyList<Vector3> points, ArenaLimits limits, float margin)
        {
            for (int i = 0; i < points.Count; i++)
            {
                var flat = new Vector2(points[i].x - limits.Center.x, points[i].z - limits.Center.z);
                if (flat.magnitude > limits.Radius - margin) return false;
            }
            return true;
        }
    }
}
