using System.Collections.Generic;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>What a pilot can see of another jet: where it is, which way its nose points and how it moves, and
    /// whether it's the pilot's (the player's) jet.</summary>
    public readonly struct JetContact
    {
        public readonly Transform Jet;
        public readonly Vector3 Position, Forward, Velocity;
        public readonly bool Pilot;

        public JetContact(Transform jet, Vector3 position, Vector3 forward, Vector3 velocity, bool pilot)
        {
            Jet = jet;
            Position = position;
            Forward = forward;
            Velocity = velocity;
            Pilot = pilot;
        }
    }

    /// <summary>
    /// How well a Program flies and fights. From shipped fighter AIs: its picture of the quarry lags by its reaction
    /// time; its shots start wide and walk onto the quarry over its warm-up, starting again whenever the quarry leaves
    /// its nose; it rests between bursts; tailing, it uses only part of the stick, so it can be shaken; courage sets how
    /// readily it defends.
    /// </summary>
    [System.Serializable]
    public struct PilotSkill
    {
        public string Name;
        /// <summary>Seconds its picture of the quarry's motion lags.</summary>
        public float Reaction;
        /// <summary>Seconds on target before its lead is full and its shots have closed to its miss.</summary>
        public float AimWarmup;
        /// <summary>Metres its shots pass from the quarry once its aim has settled. A jet is 2.4 m across and 0.6 m deep,
        /// so under about 0.6 m every shot finds a jet flying straight.</summary>
        public float Miss;
        public float BurstPause;
        /// <summary>Share of the stick it uses while tailing.</summary>
        public float TrailAuthority;
        /// <summary>0 to 1: higher holds an attack longer before defending.</summary>
        public float Courage;
        /// <summary>Seconds it will sit on the pilot's tail before it breaks away for another pass.</summary>
        public float TailLimit;
        /// <summary>Seconds after a break before it will break from a gun line again, so a pilot on its tail gets a shot.</summary>
        public float DefendRest;
        /// <summary>0 to 1: the chance it sees a given homing missile coming at all (FreeSpace 2's dice roll).</summary>
        public float MissileSense;
        /// <summary>0 to 1: in a ribbon battle, how hard it steers away from a ribbon it has seen.</summary>
        public float RibbonSense;

        public static readonly PilotSkill Rookie = new PilotSkill
        {
            Name = "Rookie", Reaction = 0.45f, AimWarmup = 3.5f, Miss = 1.2f, BurstPause = 2.2f,
            TrailAuthority = 0.6f, Courage = 0.25f, TailLimit = 6f, DefendRest = 4f, MissileSense = 0.3f,
            RibbonSense = 0.35f,
        };
        public static readonly PilotSkill Veteran = new PilotSkill
        {
            Name = "Veteran", Reaction = 0.32f, AimWarmup = 2.5f, Miss = 0.8f, BurstPause = 1.4f,
            TrailAuthority = 0.75f, Courage = 0.5f, TailLimit = 5f, DefendRest = 3f, MissileSense = 0.5f,
            RibbonSense = 0.55f,
        };
        public static readonly PilotSkill Ace = new PilotSkill
        {
            Name = "Ace", Reaction = 0.22f, AimWarmup = 1.5f, Miss = 0.4f, BurstPause = 0.8f,
            TrailAuthority = 0.9f, Courage = 0.75f, TailLimit = 4f, DefendRest = 2f, MissileSense = 0.8f,
            RibbonSense = 0.8f,
        };
    }

    /// <summary>The steering a tactic asks for this frame: a world direction, where the gun points, how much of the
    /// stick to use, the throttle (null keeps the pursuit's own), and whether the gun may fire.</summary>
    public struct TacticalSteer
    {
        public Vector3 Aim;
        /// <summary>Where its shots go with its nose near: the lead, off by its miss at this range.</summary>
        public Vector3 Gun;
        public float Authority;
        public float? Throttle;
        public bool MayFire;
    }

    /// <summary>
    /// A Program's dogfighting mind, from the patterns of shipped fighter AIs (FreeSpace 2's chase states, Freelancer's
    /// approach, pass and break) and real fighter doctrine. It picks one move at a time, five times a second, from where
    /// its nose points, where the other jet's nose points, and the range, and keeps each move long enough to read as
    /// intent:
    /// ATTACK closes on the quarry with lead pursuit; TRAIL, on its tail, holds it with part of the stick; PASS holds
    /// course through a head-on pass, firing if it can, then breaks away; EXTEND runs out to range before turning back
    /// (a pass's end, six seconds without a hit, or too long on the pilot's tail: no circling stalemates, no camping);
    /// EVADE jinks out of a gun line once a jet points at it better than it points back, after its reaction time;
    /// BRAKE pulls up and cuts the throttle with a pursuer close behind, so it overshoots. Any move returns to ATTACK after
    /// six seconds. Avoidance (floor, posts, ribbons, other jets) is layered on by the pilot and always wins.
    /// </summary>
    public sealed class ProgramTactics
    {
        public enum Move { Attack, Trail, Pass, Extend, Evade, Brake }

        public const float ThinkSeconds = 0.2f, MoveLimit = 6f, NoHitLimit = 6f, EngageRange = 500f;
        /// <summary>A jet whose nose is within this of you, this close, has you in its sights.</summary>
        public const float ThreatCone = 15f, ThreatRange = 350f;
        /// <summary>Its nose within this of the quarry, it keeps its aim warming up.</summary>
        public const float TrackCone = 30f;
        public const float BrakeRange = 120f, TailCone = 60f, TrailRange = 400f;
        /// <summary>Metres its first shots at a quarry pass wide: close enough to see go by.</summary>
        public const float FirstMiss = 6f;
        /// <summary>Its nose within this many degrees of where it points the gun, it fires, and the shot goes there (as
        /// the pilot's own auto aim helps): how near it comes is its skill's miss, not how steadily it holds its nose.</summary>
        public const float GunCone = 5f;

        public PilotSkill Skill { get; }
        public Move Current { get; private set; } = Move.Attack;
        /// <summary>Seconds the quarry has stayed near its nose (its aim's warm-up).</summary>
        public float Tracking { get; private set; }
        /// <summary>A homing missile is coming for it: it jinks, and its ribbon goes down across the missile's path.</summary>
        public bool MissileInbound { get; private set; }
        /// <summary>A ribbon battle: no guns, so it neither fears a gun line nor chases a tail; it cuts across the quarry's
        /// path, its ribbon laid behind it.</summary>
        public bool RibbonsOnly { get; set; }
        /// <summary>A ribbon fighter crosses the quarry's path this many seconds ahead of it; one that can't reach the path
        /// in time aims <see cref="CutAhead"/> seconds along it.</summary>
        public const float CutMargin = 1f, CutAhead = 2f;
        /// <summary>Metres off the quarry's line, and ahead of it along it, that count as a cut made.</summary>
        public const float CutWidth = 15f, CutReach = 80f;
        /// <summary>Missiles closer than this, homing on it, set it evading.</summary>
        public const float MissileRange = 400f;

        private readonly System.Random random;
        private float now, moveStarted, moveUntil, nextThink, noticedAt = -1f, lastHitAt, tailSince = -1f;
        private float missileNoticedAt = -1f, restUntil = -1f;
        private HomingMissile judgedMissile;
        private bool missileSeen;
        private float passRange, extendRange, errorRedrawAt;
        private Vector3 errorAxis = Vector3.up, jink, extendSide;
        private float jinkUntil;
        private bool begun;

        public ProgramTactics(PilotSkill skill, int seed)
        {
            Skill = skill;
            random = new System.Random(seed);
            passRange = Range(150f, 250f);
        }

        private float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);

        /// <summary>A shot of its landed: the clock that ends a fruitless attack starts over.</summary>
        public void Landed() => lastHitAt = now;

        /// <summary>It has a new quarry: its aim starts wide again, and the clocks of its attack and its time on a tail
        /// start over.</summary>
        public void NewQuarry()
        {
            Tracking = 0f;
            tailSince = -1f;
            lastHitAt = now;
        }

        /// <summary>Metres its shots pass from the quarry at this point of the warm-up: wide on first sight, its own
        /// miss once settled. Against a quarry that turns, the lead itself goes wrong, so flying straight is what this
        /// punishes.</summary>
        public static float MissAt(PilotSkill skill, float tracking) =>
            Mathf.Lerp(FirstMiss, skill.Miss, tracking / Mathf.Max(0.01f, skill.AimWarmup));

        /// <summary>How much of the lead it flies at this point of the warm-up, 0 to 1.</summary>
        public static float LeadShare(PilotSkill skill, float tracking) =>
            Mathf.Clamp01(tracking / Mathf.Max(0.01f, skill.AimWarmup));

        /// <summary>The jet among <paramref name="contacts"/> (not itself) with its nose most on this one, inside the
        /// threat cone and range; -1 for none. <paramref name="noseOff"/> is how far that nose is off it, degrees.</summary>
        public static int Threat(Vector3 me, Transform self, IReadOnlyList<JetContact> contacts, out float noseOff)
        {
            int worst = -1;
            noseOff = 180f;
            for (int i = 0; i < contacts.Count; i++)
            {
                JetContact c = contacts[i];
                if (c.Jet == self) continue;
                Vector3 toMe = me - c.Position;
                float range = toMe.magnitude;
                if (range > ThreatRange || range < 0.1f) continue;
                float off = Vector3.Angle(c.Forward, toMe);
                if (off > ThreatCone || off >= noseOff) continue;
                noseOff = off;
                worst = i;
            }
            return worst;
        }

        /// <summary>Picks the move (five times a second) and turns it into steering for this frame.</summary>
        /// <param name="lead">The lead-pursuit direction onto the quarry (already the jet's own law of pursuit).</param>
        public TacticalSteer Plan(float time, ArenaFlightState self, Transform selfJet, Vector3 quarry, Vector3 quarryVelocity,
            bool quarryIsPilot, Vector3 lead, IReadOnlyList<JetContact> contacts, ArenaLimits limits)
        {
            if (!begun)
            {
                // The first look: no warm-up yet, and the clocks start now.
                begun = true;
                now = moveStarted = lastHitAt = time;
            }
            float deltaTime = time - now;
            now = time;
            Vector3 forward = self.Forward;
            Vector3 offset = quarry - self.Position;
            float range = offset.magnitude;
            float myNose = Vector3.Angle(forward, offset);
            Tracking = myNose <= TrackCone ? Tracking + Mathf.Max(0f, deltaTime) : 0f; // jinking out of its nose resets it

            if (now >= nextThink)
            {
                nextThink = now + ThinkSeconds;
                Think(self, selfJet, quarry, quarryVelocity, quarryIsPilot, range, myNose, contacts, limits);
            }
            return Steer(self, offset, range, quarryVelocity, lead, limits);
        }

        private void Begin(Move move, float seconds)
        {
            bool wasAttacking = Current == Move.Attack || Current == Move.Trail;
            bool attacking = move == Move.Attack || move == Move.Trail;
            if (attacking && !wasAttacking) lastHitAt = now; // a fresh attack gets its full six seconds
            Current = move;
            moveStarted = now;
            moveUntil = now + seconds;
            jinkUntil = 0f;
            if (move == Move.Extend)
            {
                extendRange = Range(250f, 450f);
                extendSide = random.NextDouble() < 0.5 ? Vector3.left : Vector3.right;
            }
        }

        private void Think(ArenaFlightState self, Transform selfJet, Vector3 quarry, Vector3 quarryVelocity,
            bool quarryIsPilot, float range, float myNose, IReadOnlyList<JetContact> contacts, ArenaLimits limits)
        {
            // A ribbon fighter's hit is a cut: crossing close ahead of its quarry. It restarts the attack's clock.
            if (RibbonsOnly && CutMade(self.Position - quarry, quarryVelocity)) lastHitAt = now;

            // Defence first: a jet with its nose on this one, better than this one's nose is on it, seen for a reaction
            // time. Courage widens the margin it needs before it gives up its own attack.
            int threat = Threat(self.Position, selfJet, contacts, out float threatNose);
            bool defending = Current == Move.Evade || Current == Move.Brake;

            // A homing missile on it: seen at all by its skill's chance, judged once a missile, then evaded after its
            // reaction time.
            HomingMissile coming = null;
            foreach (HomingMissile missile in HomingMissile.Active)
                if (missile != null && missile.Target == selfJet
                    && (missile.transform.position - self.Position).sqrMagnitude < MissileRange * MissileRange)
                {
                    coming = missile;
                    break;
                }
            if (coming != judgedMissile)
            {
                judgedMissile = coming;
                missileSeen = coming != null && random.NextDouble() < Skill.MissileSense;
            }
            MissileInbound = coming != null && missileSeen;
            if (!MissileInbound) missileNoticedAt = -1f;
            else if (!defending)
            {
                if (missileNoticedAt < 0f) missileNoticedAt = now;
                if (now - missileNoticedAt >= Skill.Reaction)
                {
                    missileNoticedAt = -1f;
                    Begin(Move.Evade, Range(2.5f, 4f));
                    return;
                }
            }

            // A gun line on it, unless it has just broken from one: a jet with its nose on this one, better than this
            // one's is on it by a margin its courage widens, seen for a reaction time.
            bool gunLine = false;
            JetContact t = default;
            if (threat >= 0 && !defending && now >= restUntil && !RibbonsOnly)
            {
                t = contacts[threat];
                gunLine = threatNose + 10f + 30f * Skill.Courage < Vector3.Angle(self.Forward, t.Position - self.Position);
            }
            if (!gunLine) noticedAt = -1f;
            else
            {
                if (noticedAt < 0f) noticedAt = now;
                if (now - noticedAt >= Skill.Reaction)
                {
                    noticedAt = -1f;
                    Vector3 fromIt = self.Position - t.Position;
                    bool behind = Vector3.Angle(self.Forward, -fromIt) > 120f;
                    bool closing = Vector3.Dot(t.Velocity - self.Forward * self.Speed, fromIt.normalized) > 5f;
                    if (behind && closing && fromIt.magnitude < BrakeRange) Begin(Move.Brake, Range(1f, 2f));
                    else Begin(Move.Evade, Range(2.5f, 4.5f));
                    return;
                }
            }

            // A move holds until its time is up, but nothing runs past six seconds: back to the attack.
            bool due = now >= moveUntil || now - moveStarted >= MoveLimit;
            switch (Current)
            {
                case Move.Extend:
                    if (range >= extendRange || due) Begin(Move.Attack, 1f);
                    return;
                case Move.Evade:
                case Move.Brake:
                case Move.Pass:
                    if (!due) return;
                    if (Current == Move.Pass) Begin(Move.Extend, Range(1.5f, 2.5f)); // through the pass, break away
                    else
                    {
                        restUntil = now + Skill.DefendRest; // back into view for a while: a pilot on its tail gets a shot
                        Begin(Move.Attack, 1f);
                    }
                    return;
            }

            // Attacking or trailing: no circling stalemates and no camping the pilot's tail.
            if (range < EngageRange && now - lastHitAt >= NoHitLimit)
            {
                Begin(Move.Extend, Range(2f, 4f));
                return;
            }
            Vector3 toQuarry = quarry - self.Position;
            float aspect = quarryVelocity.sqrMagnitude > 1f ? Vector3.Angle(quarryVelocity, toQuarry) : 90f; // 0: on its tail
            bool onTail = aspect < TailCone && range < TrailRange;
            if (onTail && quarryIsPilot)
            {
                if (tailSince < 0f) tailSince = now;
                if (now - tailSince >= Skill.TailLimit)
                {
                    tailSince = -1f;
                    Begin(Move.Extend, Range(2f, 3.5f));
                    return;
                }
            }
            else tailSince = -1f;
            if (aspect > 130f && range < passRange && myNose < 45f)
            {
                Begin(Move.Pass, Range(1.2f, 2f));
                return;
            }
            Move next = onTail ? Move.Trail : Move.Attack;
            if (next != Current) Begin(next, 1f);
        }

        private TacticalSteer Steer(ArenaFlightState self, Vector3 offset, float range, Vector3 quarryVelocity, Vector3 lead,
            ArenaLimits limits)
        {
            Vector3 forward = self.Forward;
            Vector3 toQuarry = range > 0.01f ? offset / range : forward;
            // The gun: the lead it has warmed up to, off by its miss at this range, so its bursts start wide and walk on.
            Vector3 gun = Wander(Vector3.Slerp(toQuarry, lead, LeadShare(Skill, Tracking)),
                Mathf.Atan2(MissAt(Skill, Tracking), Mathf.Max(1f, range)) * Mathf.Rad2Deg);
            var steer = new TacticalSteer { Aim = gun, Gun = gun, Authority = 1f, Throttle = null, MayFire = false };
            switch (Current)
            {
                case Move.Attack:
                case Move.Trail:
                    steer.Authority = Current == Move.Trail ? Skill.TrailAuthority : 1f;
                    steer.MayFire = true;
                    if (RibbonsOnly) steer.Aim = CutAcross(offset, quarryVelocity, self.Speed, forward);
                    break;
                case Move.Pass:
                    steer.Aim = (forward * 2f + lead).normalized; // hold course through the pass, snapping a shot
                    steer.MayFire = true;
                    break;
                case Move.Extend:
                {
                    // Out and away, curving to one side, and back toward the middle near the arena's edge.
                    Vector3 away = -toQuarry;
                    away.y *= 0.3f;
                    Vector3 side = Quaternion.LookRotation(away.sqrMagnitude > 1e-4f ? away : forward) * extendSide;
                    Vector3 fromCentre = self.Position - limits.Center;
                    fromCentre.y = 0f;
                    float edge = Mathf.Clamp01((fromCentre.magnitude / Mathf.Max(1f, limits.Radius) - 0.6f) / 0.3f);
                    steer.Aim = (away.normalized + side * 0.35f - fromCentre.normalized * (1.5f * edge)).normalized;
                    steer.Throttle = 1f;
                    break;
                }
                case Move.Evade:
                    steer.Aim = Jink(forward);
                    steer.Throttle = 0f; // the detent, where it turns fastest
                    break;
                case Move.Brake:
                    steer.Aim = (forward + Vector3.up * 1.2f).normalized;
                    steer.Throttle = -1f;
                    break;
            }
            return steer;
        }

        /// <summary>A ribbon fighter's way in: to the quarry's path where it can meet it, then <see cref="CutMargin"/>
        /// seconds further along, so it crosses just ahead of the quarry and leaves its ribbon where the quarry is about
        /// to fly.</summary>
        public static Vector3 CutAcross(Vector3 offset, Vector3 quarryVelocity, float speed, Vector3 forward)
        {
            float meet = Intercept(offset, quarryVelocity, Mathf.Max(1f, speed));
            Vector3 cut = offset + quarryVelocity * (float.IsNaN(meet) ? CutAhead : meet + CutMargin);
            return cut.sqrMagnitude > 1e-4f ? cut.normalized : forward;
        }

        /// <summary>Whether a jet <paramref name="fromQuarry"/> from its quarry is close across its path just ahead of it,
        /// within <see cref="CutWidth"/> of its line and <see cref="CutReach"/> along it.</summary>
        public static bool CutMade(Vector3 fromQuarry, Vector3 quarryVelocity)
        {
            if (quarryVelocity.sqrMagnitude < 1f) return false;
            Vector3 path = quarryVelocity.normalized;
            float along = Vector3.Dot(fromQuarry, path);
            return along > 0f && along < CutReach && (fromQuarry - path * along).sqrMagnitude < CutWidth * CutWidth;
        }

        /// <summary>The soonest time a jet at <paramref name="speed"/> can be where a quarry at
        /// <paramref name="offset"/>, flying <paramref name="velocity"/>, will be; NaN if it can't catch it.</summary>
        public static float Intercept(Vector3 offset, Vector3 velocity, float speed)
        {
            float a = velocity.sqrMagnitude - speed * speed, b = 2f * Vector3.Dot(offset, velocity), c = offset.sqrMagnitude;
            if (Mathf.Abs(a) < 1e-4f) return b < 0f ? -c / b : float.NaN;
            float root = b * b - 4f * a * c;
            if (root < 0f) return float.NaN;
            root = Mathf.Sqrt(root);
            float first = (-b - root) / (2f * a), second = (-b + root) / (2f * a);
            float soonest = Mathf.Min(first, second) > 0f ? Mathf.Min(first, second) : Mathf.Max(first, second);
            return soonest > 0f ? soonest : float.NaN;
        }

        /// <summary>The aim turned <paramref name="degrees"/> about an axis redrawn once a second: a pilot's aim
        /// wanders, rather than shaking every frame.</summary>
        private Vector3 Wander(Vector3 aim, float degrees)
        {
            if (now >= errorRedrawAt)
            {
                errorRedrawAt = now + 1f;
                var axis = new Vector3((float)random.NextDouble() * 2f - 1f, (float)random.NextDouble() * 2f - 1f,
                    (float)random.NextDouble() * 2f - 1f);
                errorAxis = Vector3.Cross(aim, axis).normalized;
                if (errorAxis.sqrMagnitude < 0.5f) errorAxis = Vector3.Cross(aim, Vector3.up).normalized;
            }
            return Quaternion.AngleAxis(degrees, errorAxis) * aim;
        }

        /// <summary>A jink: a new direction 50° to 80° off the nose every 0.4 to 0.8 s, never the same way twice
        /// running, so a gun line never stays on it.</summary>
        private Vector3 Jink(Vector3 forward)
        {
            if (now >= jinkUntil)
            {
                jinkUntil = now + Range(0.4f, 0.8f);
                float angle = Range(50f, 80f);
                float around = Range(0f, 360f);
                Vector3 previous = jink;
                Vector3 side = Quaternion.AngleAxis(around, forward) * Vector3.Cross(forward, Vector3.up).normalized;
                jink = side;
                if (previous.sqrMagnitude > 0.5f && Vector3.Dot(previous, side) > 0f) jink = -side; // the other way
                jink = (Quaternion.AngleAxis(angle, Vector3.Cross(forward, jink)) * forward).normalized;
            }
            return jink;
        }
    }
}
