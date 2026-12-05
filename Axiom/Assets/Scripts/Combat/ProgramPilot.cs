using System;
using System.Collections.Generic;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>A vertical post a pilot keeps clear of: where its foot stands, its radius and its height.</summary>
    public readonly struct Post
    {
        public readonly Vector3 Foot;
        public readonly float Radius, Height;

        public Post(Vector3 foot, float radius, float height)
        {
            Foot = foot;
            Radius = radius;
            Height = height;
        }
    }

    /// <summary>One frame on the controls, as <see cref="ArenaFlightModel.Fly"/> takes them: the stick (positive Y pulls
    /// the nose up), the twist, and the throttle from -1 to +1 with the cruise detent at 0.</summary>
    public struct PilotControls
    {
        public Vector2 Stick;
        public float Twist;
        public float Throttle;
    }

    /// <summary>How a pursuing pilot flies: the distance it settles at behind a lined-up target, the distance inside
    /// which it brakes for the tight circle, its gun's shot speed (which sets its lead), the room it leaves a post, and
    /// how high it keeps off the floor.</summary>
    public struct PursuitRules
    {
        public float KeepDistance;
        public float CloseFight;
        public float ShotSpeed;
        public float Clearance;
        public float FloorMargin;
    }

    /// <summary>
    /// A Program flying a jet by the player's own flight law (<see cref="ArenaFlightModel"/>) with the player's own
    /// tuning, so it rolls, pulls, brakes and boosts by the same rules and nothing else. The first enemy pilot: it chases
    /// one target with lead pursuit, rolling the target above its canopy and then pulling, as the jet turns. Far off the
    /// nose it sits on the cruise detent, where pitch is fastest; far off and close it brakes for the tightest circle;
    /// lined up it closes at full throttle. It sees only where the target is and how it moves, never its controls. It
    /// keeps clear of the floor, posts and every light ribbon by the room a pilot would leave, sidesteps a draw-fire line
    /// committed on it (not one aimed at someone else), fires short bursts with the target inside a small cone and a clear
    /// line, and when chased lays its own ribbon in bursts across the chaser's path.
    /// Touching scenery or another jet costs it a hit, as it costs the player a shield segment; its
    /// <see cref="ShootableTarget"/> takes every hit.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ShootableTarget))]
    public sealed class ProgramPilot : MonoBehaviour, IMoving
    {
        /// <summary>Within this angle of the nose the pilot trims with pitch and twist instead of rolling.</summary>
        private const float FineAim = 4f;
        /// <summary>How close to a committed line, half a second ahead, the pilot starts to sidestep it, metres.</summary>
        private const float DodgeWidth = 20f;
        /// <summary>Inside this distance, still closing, the pilot brakes rather than ram, metres.</summary>
        private const float Separation = 25f;
        /// <summary>How close to a ribbon, a moment ahead, the pilot starts to turn away from it, metres.</summary>
        private const float RibbonClearance = 25f;
        /// <summary>How far ahead the pilot watches for ribbons, seconds.</summary>
        private const float RibbonLookAhead = 0.8f;

        [Header("Ribbon")]
        [Tooltip("With the target this close behind, within the cone below, the pilot lays its ribbon.")]
        [SerializeField, Min(0f)] private float chasedWithin = 200f;
        [SerializeField, Range(0f, 90f)] private float chasedCone = 50f;
        [SerializeField, Min(0.1f)] private float ribbonBurst = 2.5f;
        [SerializeField, Min(0f)] private float ribbonRest = 3f;
        private float ribbonLeft, ribbonWait, ribbonArming;
        /// <summary>Seconds its emitter brightens before it lays: its tell.</summary>
        private const float RibbonTell = 0.4f;

        [Header("Pursuit")]
        [Tooltip("Distance it settles at behind a lined-up target, metres.")]
        [SerializeField, Min(5f)] private float keepDistance = 70f;
        [Tooltip("Inside this distance, with the target far off the nose, it brakes for the tightest circle.")]
        [SerializeField, Min(0f)] private float closeFight = 120f;
        [Tooltip("Room it leaves a post, metres beyond the post's radius.")]
        [SerializeField, Min(0f)] private float clearance = 12f;
        [SerializeField, Min(0f)] private float floorMargin = 25f;

        [Header("Gun")]
        [SerializeField, Min(1f)] private float gunRange = 220f;
        [Tooltip("Fires only with its lead point inside this half-angle of the nose, degrees.")]
        [SerializeField, Range(0.5f, 10f)] private float gunCone = 3f;
        [SerializeField, Min(1)] private int burstShots = 3;
        [SerializeField, Min(0.01f)] private float shotInterval = 0.12f;
        [SerializeField, Min(0.1f)] private float burstInterval = 1.2f;
        [SerializeField, Min(1f)] private float shotSpeed = 70f;
        [SerializeField, Min(0.1f)] private float shotLifetime = 3.5f;
        [SerializeField, Min(0f)] private float muzzleOffset = 3f;
        [SerializeField, Min(1)] private int poolSize = 9;

        [Header("Contact")]
        [Tooltip("Half size of the box that touches scenery, as the player's hull does.")]
        [SerializeField] private Vector3 hullHalfSize = new Vector3(1.2f, 0.3f, 1.3f);
        [SerializeField, Min(0f)] private float protectionAfterHit = 1.2f;

        private readonly Collider[] overlaps = new Collider[8];
        private ShootableTarget body;
        private ArenaFlightTuning tuning;
        private ArenaLimits limits;
        private Transform target;
        private IReadOnlyList<Post> posts;
        private IReadOnlyList<DrawFireTurret> turrets;
        private LayerMask shotLayers, contactLayers;
        private ProjectilePool pool;
        private ArenaFlightState state;
        private Vector3 targetVelocity, lastTargetPosition;
        private bool watching;
        private float lastRoll, protection, burstWait, shotWait;
        private int shotsLeft;

        /// <summary>A shot of its gun struck something damageable: the collider it struck.</summary>
        public event Action<Collider> ShotLanded;
        /// <summary>It touched scenery or another jet and is about to take a hit for it: what it touched.</summary>
        public event Action<Collider> Touched;

        public ArenaFlightState State => state;
        /// <summary>Its body has broken (it's derezzing).</summary>
        public bool Down => body == null || body.IsDestroyed;
        /// <summary>The jet it hunts.</summary>
        public Transform Quarry => target;
        public Vector3 Velocity => state.Forward * state.Speed;
        /// <summary>The detent's pitch rate, degrees per second: the fastest it can turn.</summary>
        public float LoopRate => tuning != null ? tuning.loopRate : 0f;
        /// <summary>While set it flies on but doesn't fire or lay its ribbon (the player's ship is down).</summary>
        public bool HoldFire { get; set; }

        /// <summary>Hunts <paramref name="quarry"/> from now on (FREE FOR ALL picks again every few seconds);
        /// <paramref name="isPilot"/>: it's the player's jet, which its tactics treat more gently.</summary>
        public void Pursue(Transform quarry, bool isPilot = false)
        {
            if (quarry != target)
            {
                watching = false; // a new quarry's motion is read afresh, not from where the old one was
                Tactics?.NewQuarry();
            }
            target = quarry;
            QuarryIsPilot = isPilot;
        }

        /// <summary>Its dogfighting mind (<see cref="ProgramTactics"/>); null flies the plain pursuit the lessons script.</summary>
        public ProgramTactics Tactics { get; set; }
        /// <summary>Every jet in the fight as its tactics see them (itself included, and skipped).</summary>
        public Func<IReadOnlyList<JetContact>> Contacts { get; set; }
        public bool QuarryIsPilot { get; private set; }

        /// <summary>The glow its gun takes before a burst: rising through the tell, 0 to 1.</summary>
        public float GunTell => gunTell > 0f ? 1f - gunTell / GunTellSeconds : 0f;
        /// <summary>Seconds its gun glows before a burst: the cue a pilot can read and break from.</summary>
        public const float GunTellSeconds = 0.3f;
        /// <summary>In a ribbon battle it lays its ribbon whenever its quarry is this close, metres, resting this long
        /// between bursts, seconds.</summary>
        public const float RibbonReach = 220f, RibbonBattleRest = 0.5f;

        /// <summary>How near it is to firing on the pilot, for the HUD's warning: 1 through its gun's glow and its burst,
        /// half while it hunts the pilot with its nose on the pilot inside half again its gun's range, 0 otherwise (and
        /// always without tactics).</summary>
        public float Threat => target == null ? 0f
            : ThreatLevel(Tactics != null && QuarryIsPilot, HoldFire || !mayFire, gunTell > 0f || shotsLeft > 0,
                Tactics != null ? Tactics.Tracking : 0f, (target.position - state.Position).magnitude, gunRange);

        public static float ThreatLevel(bool huntsPilot, bool holding, bool firing, float tracking, float range,
            float gunRange)
        {
            if (!huntsPilot || holding) return 0f;
            if (firing) return 1f;
            return tracking > 0f && range <= gunRange * 1.5f ? 0.5f : 0f;
        }
        private float gunTell;
        private const float DogfightFloorMargin = 8f;
        private bool mayFire = true;
        /// <summary>Where its tactics point its gun this frame; zero without tactics.</summary>
        private Vector3 gunAim;
        /// <summary>It steers clear of ribbons (off for the ribbon lesson's Program, so a first ribbon can catch it).</summary>
        public bool AvoidsRibbons { get; set; } = true;
        /// <summary>Metres it settles at behind a lined-up target (the ribbon lesson's Program closes right in).</summary>
        public float KeepDistance { get => keepDistance; set => keepDistance = Mathf.Max(5f, value); }
        /// <summary>Metres below its target it aims (the ribbon lesson's Program aims at where your ribbon hangs).</summary>
        public float AimBelow { get; set; }
        /// <summary>The ribbon this jet lays, if it has one.</summary>
        public Ribbon OwnRibbon { get; set; }

        /// <summary>Its ribbon emitter's glow: rising through the tell before it lays (0 to 1), full while laying.</summary>
        public float EmitterGlow => OwnRibbon != null && OwnRibbon.Laying ? 1f
            : ribbonArming > 0f ? 1f - ribbonArming / RibbonTell : 0f;

        /// <summary>A shot left its gun.</summary>
        public event Action Fired;
        /// <summary>It carries a gun (a ribbon battle's Programs don't).</summary>
        public bool HasGun => pool != null;

        /// <summary>Where its gun fires from, and where its ribbon leaves it.</summary>
        public Vector3 Muzzle => state.Position + state.Forward * muzzleOffset;
        public Vector3 Tail => state.Position - state.Forward * 2f;

        private void Awake() => body = GetComponent<ShootableTarget>();

        private void OnDestroy() => pool?.Dispose();

        /// <summary>Gives the pilot its world: the flight tuning it shares with the player (the same rules and the same
        /// presets), the arena, the jet it hunts, the posts it keeps clear of, the turrets whose committed lines it
        /// sidesteps, its gun's shot, what that shot can hit and what its hull can touch.</summary>
        public void Configure(ArenaFlightTuning flightTuning, ArenaLimits arena, Transform quarry,
            IReadOnlyList<Post> keepClearOf, IReadOnlyList<DrawFireTurret> watchedTurrets, Projectile shot,
            LayerMask hits, LayerMask touches)
        {
            tuning = flightTuning;
            limits = arena;
            target = quarry;
            posts = keepClearOf;
            turrets = watchedTurrets;
            shotLayers = hits;
            contactLayers = touches;
            pool?.Dispose();
            pool = shot != null ? new ProjectilePool(shot, poolSize, name + " Shots") : null;
        }

        /// <summary>Places the jet in flight, with a moment's protection.</summary>
        public void Launch(Vector3 position, Quaternion attitude, float speed)
        {
            state = new ArenaFlightState { Position = position, Attitude = attitude, Speed = speed, Boost = BoostState.Full };
            transform.SetPositionAndRotation(position, attitude);
            watching = false;
            lastRoll = 0f;
            shotsLeft = 0;
            burstWait = burstInterval;
            protection = protectionAfterHit;
            ribbonLeft = 0f;
            ribbonWait = ribbonArming = 0f; // a jet on its tail gets a ribbon at once, after its tell
        }


        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || tuning == null || target == null || body.IsDestroyed) return;
            protection -= deltaTime;
            Watch(deltaTime);
            var rules = new PursuitRules
            {
                KeepDistance = keepDistance, CloseFight = closeFight, ShotSpeed = shotSpeed, Clearance = clearance,
                FloorMargin = floorMargin,
            };
            PilotControls controls;
            if (Tactics != null && Contacts != null)
            {
                // Tactics pick the move and the aim; avoidance (floor, posts, ribbons, other jets) still has the last say.
                // The flight model eases a diving nose level near the floor, so a dogfighter keeps a short margin there:
                // a quarry flying low is no refuge.
                rules.FloorMargin = Mathf.Min(floorMargin, DogfightFloorMargin);
                Vector3 aimPoint = target.position - Vector3.up * AimBelow;
                Vector3 offset = aimPoint - state.Position;
                float distance = offset.magnitude;
                Vector3 velocity = Velocity;
                IReadOnlyList<JetContact> contacts = Contacts();
                TacticalSteer plan = Tactics.Plan(Time.time, state, transform, aimPoint, targetVelocity, QuarryIsPilot,
                    Lead(offset, targetVelocity - velocity, shotSpeed), contacts, limits);
                float closure = distance > 0.01f ? Vector3.Dot(velocity - targetVelocity, offset / distance) : 0f;
                controls = Toward(state, tuning, plan.Aim, distance, closure, state.Speed - targetVelocity.magnitude, rules,
                    limits, posts, Dodge() + Separate(contacts), lastRoll, plan.Authority, plan.Throttle);
                mayFire = plan.MayFire;
                gunAim = plan.Gun;
            }
            else
            {
                controls = Decide(state, tuning, target.position - Vector3.up * AimBelow, targetVelocity, rules, limits, posts,
                    Dodge(), lastRoll);
                mayFire = true;
                gunAim = Vector3.zero;
            }
            lastRoll = controls.Stick.x;
            ArenaFlightModel.Fly(ref state, controls.Stick, controls.Twist, controls.Throttle, tuning, limits, deltaTime);
            transform.SetPositionAndRotation(state.Position, state.Attitude);
            Shoot(deltaTime);
            LayRibbon(deltaTime);
            Contact();
        }

        /// <summary>Chased (the target close behind it), the pilot lays its ribbon in bursts across the chaser's path.</summary>
        private void LayRibbon(float deltaTime)
        {
            if (OwnRibbon == null) return;
            ribbonWait -= deltaTime;
            if (ribbonLeft > 0f) ribbonLeft -= deltaTime;
            else if (ribbonArming > 0f)
            {
                ribbonArming -= deltaTime; // the tell: its emitter brightens, then the ribbon comes
                if (ribbonArming <= 0f) { ribbonArming = 0f; ribbonLeft = ribbonBurst; }
            }
            else if (ribbonWait <= 0f && !HoldFire && (Chased() || Tactics != null && (Tactics.MissileInbound
                         || Tactics.RibbonsOnly && (target.position - state.Position).sqrMagnitude < RibbonReach * RibbonReach)))
            {
                ribbonArming = RibbonTell;
                // In a ribbon battle the ribbon is its only weapon: barely a rest between bursts.
                ribbonWait = RibbonTell + ribbonBurst + (Tactics != null && Tactics.RibbonsOnly ? RibbonBattleRest : ribbonRest);
            }
            OwnRibbon.Laying = ribbonLeft > 0f && !HoldFire;
        }

        private bool Chased()
        {
            Vector3 toTarget = target.position - state.Position;
            return toTarget.magnitude < chasedWithin && Vector3.Angle(-state.Forward, toTarget) < chasedCone;
        }

        /// <summary>The controls a pursuing pilot puts on this frame, from what it can see: where the target is and how it
        /// moves. Pure, so tests can fly it with the flight model.</summary>
        public static PilotControls Decide(ArenaFlightState self, ArenaFlightTuning t, Vector3 targetPosition,
            Vector3 targetVelocity, PursuitRules rules, ArenaLimits limits, IReadOnlyList<Post> posts, Vector3 dodge,
            float lastRoll)
        {
            Vector3 velocity = self.Forward * self.Speed;
            Vector3 offset = targetPosition - self.Position;
            float distance = offset.magnitude;
            float closure = distance > 0.01f ? Vector3.Dot(velocity - targetVelocity, offset / distance) : 0f;
            Vector3 aim = Lead(offset, targetVelocity - velocity, rules.ShotSpeed);
            return Toward(self, t, aim, distance, closure, self.Speed - targetVelocity.magnitude, rules, limits, posts, dodge,
                lastRoll, 1f, null);
        }

        /// <summary>The controls that fly toward <paramref name="aim"/> (a world direction) after avoidance has bent it,
        /// using <paramref name="authority"/> of the stick, with the throttle set or (null) left to the pursuit's own.</summary>
        public static PilotControls Toward(ArenaFlightState self, ArenaFlightTuning t, Vector3 aim, float distance,
            float closure, float speedEdge, PursuitRules rules, ArenaLimits limits, IReadOnlyList<Post> posts, Vector3 dodge,
            float lastRoll, float authority, float? throttle)
        {
            Vector3 velocity = self.Forward * self.Speed;
            aim = AvoidPosts(aim, self.Position, velocity, posts, rules.Clearance);
            aim = KeepOffFloor(aim, self.Position.y - limits.Center.y, velocity.y, limits, rules.FloorMargin);
            if (dodge.sqrMagnitude > 0f) aim = (aim + dodge).normalized;
            PilotControls c = Steer(self.Attitude, aim, distance, closure, speedEdge, rules.KeepDistance, rules.CloseFight,
                lastRoll);
            if (throttle.HasValue && !(distance < Separation && closure > 0f)) c.Throttle = throttle.Value;
            authority = Mathf.Clamp01(authority);
            c.Stick = new Vector2(Unshape(c.Stick.x * authority, t.stickExpo), Unshape(c.Stick.y * authority, t.stickExpo));
            c.Twist = Unshape(c.Twist * authority, t.twistExpo);
            return c;
        }

        /// <summary>A push away from any other jet this one would pass within 30 m of in the next second: pilots don't
        /// ram each other.</summary>
        private Vector3 Separate(IReadOnlyList<JetContact> contacts)
        {
            const float lookAhead = 1f, room = 30f;
            Vector3 push = Vector3.zero;
            Vector3 velocity = Velocity;
            foreach (JetContact c in contacts)
            {
                if (c.Jet == transform) continue;
                Vector3 from = state.Position - c.Position;
                if (from.sqrMagnitude > 150f * 150f) continue;
                Vector3 relative = velocity - c.Velocity;
                float t = relative.sqrMagnitude > 1e-3f ? Mathf.Clamp(-Vector3.Dot(from, relative) / relative.sqrMagnitude, 0f, lookAhead) : 0f;
                Vector3 closest = from + relative * t;
                float gap = closest.magnitude;
                if (gap >= room) continue;
                Vector3 away = gap > 0.01f ? closest / gap : Vector3.up;
                push += away * (2f * (1f - gap / room) * Mathf.Clamp01(1.25f - t / lookAhead));
            }
            return push;
        }

        /// <summary>The direction to fly for a gun solution: where the target will be, relative to this jet, when a shot
        /// fired now (carrying this jet's own velocity) would meet it, looking at most two seconds ahead.</summary>
        public static Vector3 Lead(Vector3 offset, Vector3 relativeVelocity, float shotSpeed)
        {
            float meet = WeaponRules.InterceptTime(offset, relativeVelocity, shotSpeed);
            Vector3 aim = meet > 0f ? offset + relativeVelocity * Mathf.Min(meet, 2f) : offset;
            return aim.sqrMagnitude > 1e-6f ? aim.normalized : Vector3.forward;
        }

        /// <summary>Rate fractions (before the stick's expo) that turn a jet toward <paramref name="aim"/>, a world
        /// direction: roll the aim above the canopy, then pull; within a few degrees, trim with pitch and twist. While the
        /// aim is far off the nose the throttle sits on the detent, where pitch is fastest, unless the fight is close and
        /// the target has slowed (<paramref name="speedEdge"/>, this jet's speed less the target's): then it brakes too,
        /// for the tighter circle. Lined up, it closes on <paramref name="keepDistance"/> at a rate that eases off as the
        /// gap shrinks, so it settles instead of overrunning (<paramref name="closure"/> is how fast the gap is closing).
        /// A roll of more than 135° keeps the direction it had (<paramref name="lastRoll"/>), so the pilot never dithers
        /// with the aim straight below the canopy.</summary>
        public static PilotControls Steer(Quaternion attitude, Vector3 aim, float distance, float closure, float speedEdge,
            float keepDistance, float closeFight, float lastRoll)
        {
            Vector3 local = Quaternion.Inverse(attitude) * aim;
            float off = Vector3.Angle(Vector3.forward, local);
            float roll = Mathf.Atan2(local.x, local.y) * Mathf.Rad2Deg;
            float pitch = Mathf.Atan2(local.y, local.z) * Mathf.Rad2Deg;
            var c = new PilotControls();
            if (off <= FineAim)
            {
                c.Stick = new Vector2(0f, Mathf.Clamp(pitch / 6f, -1f, 1f));
                c.Twist = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg / 3f, -1f, 1f);
            }
            else
            {
                float x = Mathf.Abs(roll) > 135f && lastRoll != 0f ? Mathf.Sign(lastRoll) : Mathf.Clamp(roll / 40f, -1f, 1f);
                x *= Mathf.Clamp01((off - FineAim) / 6f);
                float rolled = Mathf.Clamp01(1f - (Mathf.Abs(roll) - 25f) / 50f);
                c.Stick = new Vector2(x, Mathf.Clamp(pitch / 12f, -1f, 1f) * rolled);
            }
            c.Throttle = off > 35f ? (distance < closeFight && speedEdge > 3f ? -1f : 0f)
                : Mathf.Clamp(((distance - keepDistance) / 2.5f - closure) / 8f, -1f, 1f);
            if (distance < Separation && closure > 0f) c.Throttle = -1f; // a pilot leaves room: no ramming
            return c;
        }

        /// <summary>Bends <paramref name="aim"/> away from any post the jet's present path would pass within
        /// <paramref name="clearance"/> of (beyond its radius) in the next two seconds, more strongly the closer and the
        /// sooner.</summary>
        public static Vector3 AvoidPosts(Vector3 aim, Vector3 position, Vector3 velocity, IReadOnlyList<Post> posts,
            float clearance)
        {
            const float lookAhead = 2f;
            if (posts == null || clearance <= 0f) return aim;
            foreach (Post post in posts)
            {
                if (position.y > post.Foot.y + post.Height + clearance) continue;
                var from = new Vector2(position.x - post.Foot.x, position.z - post.Foot.z);
                var flat = new Vector2(velocity.x, velocity.z);
                float t = flat.sqrMagnitude > 1e-4f
                    ? Mathf.Clamp(-Vector2.Dot(from, flat) / flat.sqrMagnitude, 0f, lookAhead) : 0f;
                Vector2 closest = from + flat * t;
                float gap = closest.magnitude - post.Radius;
                if (gap >= clearance) continue;
                Vector2 away = closest.sqrMagnitude > 1e-4f ? closest.normalized : new Vector2(flat.y, -flat.x).normalized;
                float urgency = Mathf.Clamp01(1f - gap / clearance) * Mathf.Clamp01(1.25f - t / lookAhead);
                aim = (aim + new Vector3(away.x, 0f, away.y) * (2f * urgency)).normalized;
            }
            return aim;
        }

        /// <summary>Lifts <paramref name="aim"/> as the jet nears the floor, looking a second ahead, and lowers it under
        /// the ceiling.</summary>
        public static Vector3 KeepOffFloor(Vector3 aim, float altitude, float climbRate, ArenaLimits limits, float margin)
        {
            if (margin <= 0f) return aim;
            float lowest = Mathf.Min(altitude, altitude + climbRate);
            float highest = Mathf.Max(altitude, altitude + climbRate);
            float low = Mathf.Clamp01((limits.MinAltitude + margin - lowest) / margin);
            float high = Mathf.Clamp01((highest - (limits.Ceiling - margin)) / margin);
            return (aim + Vector3.up * (1.5f * (low - high))).normalized;
        }

        private static float Unshape(float rate, float expo) =>
            Mathf.Sign(rate) * Mathf.Pow(Mathf.Clamp01(Mathf.Abs(rate)), 1f / Mathf.Max(1f, expo));

        /// <summary>Estimates the target's velocity from where it is seen, smoothed over a sixth of a second.</summary>
        private void Watch(float deltaTime)
        {
            Vector3 position = target.position;
            if (watching)
            {
                Vector3 seen = Vector3.ClampMagnitude((position - lastTargetPosition) / deltaTime, 150f);
                // A pilot's picture of the quarry lags by its reaction time (a sixth of a second without tactics).
                float lag = Tactics != null ? Mathf.Max(0.05f, Tactics.Skill.Reaction) : 0.15f;
                targetVelocity = Vector3.Lerp(targetVelocity, seen, 1f - Mathf.Exp(-deltaTime / lag));
            }
            else targetVelocity = Vector3.zero;
            lastTargetPosition = position;
            watching = true;
        }

        /// <summary>A push away from any ribbon this jet would be near in a moment (its own older stretch included), and
        /// from any draw-fire line committed on it that it would be near in half a second. In a ribbon battle its eye for
        /// ribbons is its skill: it sees a fresh stretch only after its reaction time, looks that much less far ahead and
        /// steers away only as hard as its ribbon sense, so a ribbon laid across its nose can catch it (a Rookie more
        /// often than an Ace).</summary>
        private Vector3 Dodge()
        {
            Vector3 dodge = Vector3.zero;
            bool battle = Tactics != null && Tactics.RibbonsOnly;
            float unseen = battle ? Tactics.Skill.Reaction : 0f, sense = battle ? Tactics.Skill.RibbonSense : 1f;
            Vector3 soon = state.Position + Velocity * (RibbonLookAhead - unseen);
            foreach (Ribbon ribbon in Ribbon.All)
            {
                if (!AvoidsRibbons) break;
                float distance = ribbon.Nearest(soon, transform, out Vector3 closest, unseen);
                if (distance >= RibbonClearance) continue;
                Vector3 away = soon - closest;
                dodge += (away.sqrMagnitude > 0.01f ? away.normalized : Vector3.up) * (2f * sense * (1f - distance / RibbonClearance));
            }
            if (turrets == null) return dodge;
            Vector3 ahead = state.Position + Velocity * 0.5f;
            foreach (DrawFireTurret turret in turrets)
            {
                if (turret == null || !turret.isActiveAndEnabled || turret.Target != transform) continue;
                if (turret.Phase != DrawFirePhase.Committed && turret.Phase != DrawFirePhase.Firing) continue;
                Vector3 along = turret.LineDirection;
                Vector3 relative = ahead - turret.Muzzle;
                float down = Vector3.Dot(relative, along);
                if (down < 0f) continue;
                Vector3 across = relative - along * down;
                float gap = across.magnitude;
                if (gap >= DodgeWidth) continue;
                Vector3 away = gap > 0.01f ? across / gap : Vector3.Cross(along, Vector3.up).normalized;
                dodge += away * (1.5f * (1f - gap / DodgeWidth));
            }
            return dodge;
        }

        private void Shoot(float deltaTime)
        {
            burstWait -= deltaTime;
            if (shotsLeft > 0)
            {
                shotWait -= deltaTime;
                while (shotsLeft > 0 && shotWait <= 0f)
                {
                    Fire();
                    shotsLeft--;
                    shotWait += shotInterval;
                }
                return;
            }
            bool ready = !HoldFire && mayFire && pool != null && burstWait <= 0f && LinedUp() && ClearLine();
            if (Tactics != null)
            {
                // The tell: its gun glows for a moment first, and a pilot who breaks the line in time is spared.
                if (gunTell > 0f)
                {
                    if (!ready) { gunTell = 0f; return; }
                    gunTell -= deltaTime;
                    if (gunTell > 0f) return;
                    gunTell = 0f;
                }
                else
                {
                    if (ready) gunTell = GunTellSeconds;
                    return;
                }
            }
            else if (!ready) return;
            shotsLeft = burstShots;
            shotWait = 0f;
            burstWait = Tactics != null ? Tactics.Skill.BurstPause : burstInterval;
        }

        /// <summary>The gun's line is on: with tactics, its nose inside the gun cone of where they point the gun (the lead
        /// off by its miss, so early bursts pass beside the quarry and walk onto it); without, its nose on the true lead.</summary>
        private bool LinedUp()
        {
            Vector3 offset = target.position - state.Position;
            if (offset.magnitude > gunRange) return false;
            if (Tactics != null && gunAim != Vector3.zero) return Vector3.Angle(state.Forward, gunAim) <= ProgramTactics.GunCone;
            return Vector3.Angle(state.Forward, Lead(offset, targetVelocity - Velocity, shotSpeed)) <= gunCone;
        }

        private bool ClearLine()
        {
            Vector3 muzzle = state.Position + state.Forward * muzzleOffset;
            return !Physics.Linecast(muzzle, target.position, out RaycastHit hit, shotLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(target);
        }

        private void Fire()
        {
            Projectile shot = pool.Take();
            if (shot == null) return;
            Vector3 forward = state.Forward;
            // With tactics the shot goes where they point the gun, inside the gun cone, so it misses by what its skill
            // allows rather than by how steadily the jet holds its nose.
            Vector3 line = Tactics != null && gunAim != Vector3.zero
                ? Vector3.RotateTowards(forward, gunAim, ProgramTactics.GunCone * Mathf.Deg2Rad, 0f)
                : forward;
            shot.Launch(state.Position + forward * muzzleOffset, line * shotSpeed + Velocity, shotLifetime, shotLayers,
                hostile: true, struck: c =>
                {
                    Tactics?.Landed();
                    ShotLanded?.Invoke(c);
                });
            Fired?.Invoke();
        }

        /// <summary>Touching anything solid costs a hit, then a moment's protection, as the player's hull does.</summary>
        private void Contact()
        {
            if (protection > 0f || body.IsDestroyed) return;
            int count = Physics.OverlapBoxNonAlloc(state.Position, hullHalfSize, overlaps, state.Attitude, contactLayers,
                QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (overlaps[i].transform.IsChildOf(transform)) continue;
                protection = protectionAfterHit;
                Touched?.Invoke(overlaps[i]);
                body.LastHitByPlayer = false; // a crash is nobody's kill
                body.ApplyHit();
                return;
            }
        }
    }
}
