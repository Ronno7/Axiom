using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>The HUD kit's decisions, with no scene: when a target counts as dead astern, where an off-screen mark sits
    /// on the screen's edge, where things sit on the radar, and how far along the firing line the gun cross sits.</summary>
    public static class HudRules
    {
        /// <summary>Degrees either side of the tail inside which a target counts as dead astern (its edge mark held still
        /// at the bottom), and the wider angle it must pass to leave, so the mark doesn't flick on the boundary.</summary>
        public const float AftCone = 20f, AftRelease = 26f;

        /// <summary>Whether a target <paramref name="toTarget"/> away from a ship facing <paramref name="forward"/> is
        /// dead astern: within <see cref="AftCone"/> of its tail, or <see cref="AftRelease"/> if it already was.</summary>
        public static bool Aft(Vector3 forward, Vector3 toTarget, bool wasAft = false) =>
            toTarget.sqrMagnitude > 1e-6f && Vector3.Angle(-forward, toTarget) <= (wasAft ? AftRelease : AftCone);

        /// <summary>Nearest and furthest the gun cross is drawn along the firing line, metres, and where it sits with no
        /// target ahead.</summary>
        public const float CrossNear = 40f, CrossFar = 170f, CrossIdle = 120f;

        /// <summary>How far along the firing line the gun cross sits: at the target's own distance when one is ahead, so
        /// putting the cross on its bracket is true from a camera behind and above the ship, at any range.</summary>
        public static float CrossDepth(float targetAhead) =>
            targetAhead > 0f ? Mathf.Clamp(targetAhead, CrossNear, CrossFar) : CrossIdle;

        /// <summary>Where a mark pointing along <paramref name="direction"/> (screen space, y down) from the centre of
        /// <paramref name="area"/> meets the area's edge.</summary>
        public static Vector2 EdgePoint(Rect area, Vector2 direction)
        {
            Vector2 centre = area.center;
            if (direction.sqrMagnitude < 1e-8f) return new Vector2(centre.x, area.yMax);
            float sx = Mathf.Abs(direction.x) > 1e-6f ? (area.width * 0.5f) / Mathf.Abs(direction.x) : float.PositiveInfinity;
            float sy = Mathf.Abs(direction.y) > 1e-6f ? (area.height * 0.5f) / Mathf.Abs(direction.y) : float.PositiveInfinity;
            return centre + direction * Mathf.Min(sx, sy);
        }

        /// <summary>The radar's reach, metres, and how much room near things get (distance is drawn as (d / reach) ^ this).</summary>
        public const float RadarReach = 250f, RadarPower = 0.6f;

        /// <summary>Where something <paramref name="offset"/> from the ship sits on the radar's unit disc, heading up: x right,
        /// y ahead, from the ship's heading on the level (its pitch and roll don't tip the disc). Beyond reach it sits on the
        /// rim; <paramref name="beyond"/> says so. Height is read separately.</summary>
        public static Vector2 RadarPoint(Vector3 offset, Vector3 shipForward, out bool beyond)
        {
            Vector3 ahead = new Vector3(shipForward.x, 0f, shipForward.z);
            ahead = ahead.sqrMagnitude > 1e-6f ? ahead.normalized : Vector3.forward;
            Vector3 right = new Vector3(ahead.z, 0f, -ahead.x);
            var flat = new Vector2(Vector3.Dot(offset, right), Vector3.Dot(offset, ahead));
            float distance = flat.magnitude;
            beyond = distance > RadarReach;
            if (distance < 1e-3f) return Vector2.zero;
            return flat / distance * Mathf.Pow(Mathf.Min(1f, distance / RadarReach), RadarPower);
        }
    }
}
