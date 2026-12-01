using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>Stateless firing and projectile rules, independent of scene objects.</summary>
    public static class WeaponRules
    {
        /// <summary>Hold-to-fire cadence. The first held frame fires immediately; leftover time
        /// carries between frames so the rate does not depend on frame rate. Releasing keeps any
        /// remaining cooldown, so rapid tapping cannot exceed the held rate.</summary>
        public static int ShotsThisFrame(ref float cooldown, bool fireHeld, float deltaTime, float interval)
        {
            if (deltaTime <= 0f) return 0;
            cooldown -= deltaTime;
            if (!fireHeld)
            {
                cooldown = Mathf.Max(0f, cooldown);
                return 0;
            }

            float step = Mathf.Max(0.01f, interval);
            int shots = 0;
            while (cooldown <= 0f)
            {
                shots++;
                cooldown += step;
            }
            return shots;
        }

        /// <summary>World velocity for a shot aimed from a muzzle at a point that travels with the
        /// ship. Inheriting forward speed keeps shots on the reticle at every throttle setting.</summary>
        public static Vector3 ShotVelocity(Vector3 muzzle, Vector3 aimPoint, float projectileSpeed,
            float shipForwardSpeed)
        {
            return ShotVelocity(muzzle, aimPoint, projectileSpeed, Vector3.forward * Mathf.Max(0f, shipForwardSpeed));
        }

        /// <summary>The same for a ship flying in any direction: the shot inherits the ship's full velocity.</summary>
        public static Vector3 ShotVelocity(Vector3 muzzle, Vector3 aimPoint, float projectileSpeed, Vector3 shipVelocity)
        {
            Vector3 toAim = aimPoint - muzzle;
            Vector3 direction = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector3.forward;
            return direction * Mathf.Max(0f, projectileSpeed) + shipVelocity;
        }

        /// <summary>Velocity that carries a shot from the muzzle straight through <paramref name="point"/>
        /// even though it inherits the ship's velocity: the muzzle aims off to cancel the sideways part of
        /// that velocity. Falls back to aiming straight at the point if the ship moves sideways faster than
        /// the shot.</summary>
        public static Vector3 ShotVelocityThrough(Vector3 muzzle, Vector3 point, float projectileSpeed,
            Vector3 shipVelocity)
        {
            Vector3 toPoint = point - muzzle;
            if (toPoint.sqrMagnitude <= 0.0001f) return ShotVelocity(muzzle, point, projectileSpeed, shipVelocity);
            Vector3 line = toPoint.normalized;
            Vector3 sideways = shipVelocity - Vector3.Dot(shipVelocity, line) * line;
            float speed = Mathf.Max(0f, projectileSpeed);
            float along = speed * speed - sideways.sqrMagnitude;
            if (along <= 0f) return ShotVelocity(muzzle, point, projectileSpeed, shipVelocity);
            return line * Mathf.Sqrt(along) - sideways + shipVelocity;
        }

        /// <summary>Velocity that meets a target moving at <paramref name="targetVelocity"/>: the shot, carrying the ship's
        /// velocity, arrives where the target will be, looking at most <paramref name="maxSeconds"/> ahead. A target it
        /// can't catch gets a shot through where it is now. A still target gets the same shot as
        /// <see cref="ShotVelocityThrough"/>.</summary>
        public static Vector3 ShotVelocityToMeet(Vector3 muzzle, Vector3 target, Vector3 targetVelocity,
            float projectileSpeed, Vector3 shipVelocity, float maxSeconds = 2f)
        {
            Vector3 relative = targetVelocity - shipVelocity;
            float meet = InterceptTime(target - muzzle, relative, projectileSpeed);
            if (meet <= 0f) return ShotVelocityThrough(muzzle, target, projectileSpeed, shipVelocity);
            return ShotVelocity(muzzle, target + relative * Mathf.Min(meet, maxSeconds), projectileSpeed, shipVelocity);
        }

        /// <summary>Aim assist keeps a target it has taken until it's this many times the cone off the firing line, so the
        /// sight can't flicker open and shut on the edge (a fighter's SHOOT cue comes on at a 20 ft predicted miss and goes
        /// off only past 30 ft).</summary>
        public const float AssistRelease = 1.5f;

        /// <summary>Whether a target aim assist already has stays taken: within range and within
        /// <see cref="AssistRelease"/> times <paramref name="coneDegrees"/> of the aim.</summary>
        public static bool KeepsAssist(Vector3 origin, Vector3 aimDirection, Vector3 target, float coneDegrees, float range)
        {
            Vector3 to = target - origin;
            float distance = to.magnitude;
            return distance > 0.001f && distance <= range && Vector3.Angle(aimDirection, to) <= coneDegrees * AssistRelease;
        }

        /// <summary>Aim assist: the candidate nearest the aim direction within <paramref name="coneDegrees"/>
        /// and <paramref name="range"/> of <paramref name="origin"/>, or -1 if none qualifies.</summary>
        public static int PickAssistTarget(Vector3 origin, Vector3 aimDirection, Vector3[] candidates, int count,
            float coneDegrees, float range)
        {
            int best = -1;
            float bestAngle = coneDegrees;
            for (int i = 0; i < count; i++)
            {
                Vector3 to = candidates[i] - origin;
                float distance = to.magnitude;
                if (distance <= 0.001f || distance > range) continue;
                float angle = Vector3.Angle(aimDirection, to);
                if (angle > bestAngle) continue;
                best = i;
                bestAngle = angle;
            }
            return best;
        }

        /// <summary>Swept sphere test over one frame's movement, so fast shots cannot pass
        /// through thin colliders between frames.</summary>
        /// <summary>Seconds until a shot at <paramref name="speed"/> meets a target <paramref name="offset"/> away
        /// (target minus shooter) moving at a constant <paramref name="velocity"/>; -1 if it can't.</summary>
        public static float InterceptTime(Vector3 offset, Vector3 velocity, float speed)
        {
            float a = Vector3.Dot(velocity, velocity) - speed * speed;
            float b = 2f * Vector3.Dot(offset, velocity);
            float c = Vector3.Dot(offset, offset);
            if (Mathf.Abs(a) < 1e-4f) return b < 0f ? -c / b : -1f;
            float discriminant = b * b - 4f * a * c;
            if (discriminant < 0f) return -1f;
            float root = Mathf.Sqrt(discriminant);
            float t1 = (-b - root) / (2f * a), t2 = (-b + root) / (2f * a);
            float t = Mathf.Min(t1, t2) > 0f ? Mathf.Min(t1, t2) : Mathf.Max(t1, t2);
            return t > 0f ? t : -1f;
        }

        public static bool TrySweep(Vector3 from, Vector3 to, float radius, LayerMask mask, out RaycastHit hit)
        {
            Vector3 travel = to - from;
            float distance = travel.magnitude;
            if (distance <= 0f)
            {
                hit = default;
                return false;
            }
            return Physics.SphereCast(from, Mathf.Max(0.001f, radius), travel / distance, out hit,
                distance, mask, QueryTriggerInteraction.Ignore);
        }
    }
}
