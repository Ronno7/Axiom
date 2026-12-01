using UnityEngine;

namespace GeometricFlight.Player
{
    /// <summary>Third-person chase camera. It sits behind and above the ship and springs after it in position
    /// (clamped, so a fast ship never leaves the frame). It looks a little ahead of the ship, turns with it through
    /// loops and rolls, easing after it briefly, and widens the field of view above cruise. In the arena, free look
    /// swings the view around the ship and back behind it when let go; it never turns the ship. Once the ship leaves
    /// the rail the camera eases further back and up (the arena framing), to show more of the fight around it. A press of
    /// the target view button swings it round to frame the ship and <see cref="Tracked"/> (Ace Combat's target camera),
    /// keeping its side when the target passes close overhead; another press, or a beat after the target derezzes, eases
    /// it back to the chase view.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Camera))]
    public sealed class ChaseCamera : MonoBehaviour
    {
        [SerializeField] private ShipFlight target;
        [SerializeField, Min(1f)] private float distance = 7.5f;
        [SerializeField] private float height = 2f;
        [Tooltip("Seconds for the position spring to catch up (smooth time).")]
        [SerializeField, Min(0f)] private float positionLag = 0.15f;
        [Tooltip("Furthest the camera may trail its ideal spot, metres.")]
        [SerializeField, Min(0f)] private float maxLag = 2f;
        [SerializeField, Min(0f)] private float lookAhead = 20f;
        [Tooltip("Seconds for the camera's turn to catch up with the ship's.")]
        [SerializeField, Min(0f)] private float rotationLag = 0.06f;
        [SerializeField, Range(30f, 100f)] private float baseFieldOfView = 62f;
        [Tooltip("Extra field of view at full throttle.")]
        [SerializeField, Range(0f, 30f)] private float speedFieldOfView = 10f;

        [Header("Arena framing")]
        [Tooltip("Distance behind the ship once it leaves the rail, metres.")]
        [SerializeField, Min(1f)] private float arenaDistance = 24f;
        [SerializeField] private float arenaHeight = 7f;
        [Tooltip("Seconds to ease out to the arena framing after the rail releases the ship.")]
        [SerializeField, Min(0.01f)] private float framingTime = 1.2f;

        [Header("Target view (arena only)")]
        [Tooltip("Seconds to swing to the target view, and back.")]
        [SerializeField, Min(0.01f)] private float targetViewTime = 0.25f;
        [Tooltip("Distance behind the ship, on the line from the target through it, metres.")]
        [SerializeField, Min(1f)] private float targetViewDistance = 24f;
        [SerializeField] private float targetViewHeight = 8f;
        [Tooltip("Fastest the view's direction may turn, degrees a second, so a target passing close overhead can't whip it round.")]
        [SerializeField, Min(1f)] private float targetViewTurnRate = 120f;
        [Tooltip("Seconds the target view stays on a target after it derezzes, before swinging back.")]
        [SerializeField, Min(0f)] private float targetViewKillHold = 0.8f;

        [Header("Free look (arena only)")]
        [Tooltip("How far free look turns the view left or right of the nose, degrees.")]
        [SerializeField, Range(0f, 180f)] private float lookAcross = 150f;
        [Tooltip("How far it turns the view up or down, degrees.")]
        [SerializeField, Range(0f, 85f)] private float lookUpDown = 60f;
        [Tooltip("Seconds for the view to follow the stick, and to swing back behind the ship when it's let go.")]
        [SerializeField, Min(0f)] private float lookLag = 0.12f;

        /// <summary>The camera stays exactly where it is: it holds on a crash, and still over a rebuild.</summary>
        public bool Held { get; set; }

        /// <summary>What the target view frames, set by whoever selects targets; null for none.</summary>
        public Transform Tracked { get; set; }

        /// <summary>The target view button works: a press frames <see cref="Tracked"/>, or looks back over the tail when
        /// there's none, until the next press. The HUD kit turns it on while it runs.</summary>
        public bool TargetViewEnabled { get; set; }

        /// <summary>The pad's right stick turns the view. The HUD kit turns it off, since the target view replaces it
        /// (free look made it hard to hold where you want to look).</summary>
        public bool FreeLookEnabled { get; set; } = true;

        /// <summary>The target view is (mostly) on.</summary>
        public bool InTargetView => targetBlend > 0.5f;

        private Camera view;
        private Vector3 springVelocity;
        /// <summary>The chase spring's own position, behind the ship, before free look turns it around the ship.</summary>
        private Vector3 chase;
        /// <summary>Free look: degrees right (x) and up (y) of straight ahead.</summary>
        private Vector2 look, lookVelocity;
        private bool placed;
        private int resetFrame = -1;
        /// <summary>How far the framing has eased from the rail's (0) to the arena's (1).</summary>
        private float framing;
        /// <summary>How far the view has swung to the target view (0 chase, 1 target view).</summary>
        private float targetBlend;
        /// <summary>The target view's eased direction from the target through the ship (zero when off), and where the
        /// target was last seen, so the view can swing back even if the target is gone.</summary>
        private Vector3 trackDirection, trackedAt;
        /// <summary>The target taken when the view was switched on, kept until it's off even if another is selected
        /// meanwhile, and how long it has been gone (negative while it's there).</summary>
        private Transform heldTarget;
        private bool targetViewOn, heldHadTarget, buttonWasDown;
        private float heldGoneFor = -1f;
        /// <summary>The chase view's own lagging rotation, kept apart while the target view blends over it.</summary>
        private Quaternion chaseRotation;

        private void Awake()
        {
            view = GetComponent<Camera>();
            if (target == null)
            {
                Debug.LogError("Assign a ShipFlight target to ChaseCamera before playing.", this);
                enabled = false;
            }
        }

        /// <summary>The settled chase pose for the current actor state, without moving the camera.
        /// Includes the spring's steady trailing distance at the ship's current velocity, so a camera
        /// placed here and handed over with ResetToTarget keeps still instead of dropping back.</summary>
        public void GetTargetPose(out Vector3 position, out Quaternion rotation, out float fieldOfView)
        {
            ArenaFlightState s = target.State;
            position = s.Position + s.Attitude * Offset()
                + SteadyTrail(target.Velocity, positionLag, maxLag);
            rotation = RotationAt(s, position);
            fieldOfView = FieldOfViewAt(s.Speed);
        }

        /// <summary>Where SmoothDamp settles behind a target moving at constant velocity: about
        /// velocity × smoothing time behind it, never more than the maximum lag.</summary>
        public static Vector3 SteadyTrail(Vector3 velocity, float smoothTime, float maxTrail) =>
            Vector3.ClampMagnitude(-velocity * smoothTime, maxTrail);

        /// <summary>Hands the camera back from entry already moving with the ship, so the spring
        /// continues from its steady state. Free look starts again from straight ahead.</summary>
        public void ResetToTarget()
        {
            if (view == null) view = GetComponent<Camera>();
            GetTargetPose(out Vector3 position, out Quaternion rotation, out float fieldOfView);
            transform.SetPositionAndRotation(position, rotation);
            view.fieldOfView = fieldOfView;
            chase = position;
            springVelocity = target.Velocity;
            framing = target.RailReleased ? 1f : 0f;
            look = lookVelocity = Vector2.zero;
            chaseRotation = rotation;
            targetBlend = 0f;
            trackDirection = Vector3.zero;
            targetViewOn = false;
            heldTarget = null;
            placed = true;
            // The ship hasn't moved yet this frame; integrating now would nudge the camera ahead of it.
            resetFrame = Time.frameCount;
        }

        /// <summary>The arena framing, from the dev panel while a framing is being chosen.</summary>
        public void SetArenaFraming(float distanceBehind, float heightAbove)
        {
            arenaDistance = Mathf.Max(1f, distanceBehind);
            arenaHeight = heightAbove;
        }

        public float ArenaDistance => arenaDistance;

        /// <summary>The camera's place behind and above the ship, in the ship's frame, eased from the rail's framing
        /// to the arena's.</summary>
        private Vector3 Offset()
        {
            float share = Mathf.SmoothStep(0f, 1f, framing);
            return new Vector3(0f, Mathf.Lerp(height, arenaHeight, share), -Mathf.Lerp(distance, arenaDistance, share));
        }

        /// <summary>The target view's direction from the target through the ship, turned from <paramref name="previous"/>
        /// by at most <paramref name="maxDegrees"/> (zero <paramref name="previous"/> starts it straight away).</summary>
        public static Vector3 TrackDirection(Vector3 previous, Vector3 ship, Vector3 tracked, float maxDegrees)
        {
            Vector3 wanted = ship - tracked;
            if (wanted.sqrMagnitude < 1e-4f) return previous;
            wanted.Normalize();
            if (previous.sqrMagnitude < 1e-4f) return wanted;
            return Vector3.RotateTowards(previous, wanted, maxDegrees * Mathf.Deg2Rad, 0f).normalized;
        }

        /// <summary>Whether the target view is on after this frame: a press switches it; it goes off where it isn't
        /// <paramref name="allowed"/> (on the rail, the ship down) and once its target has been gone
        /// <paramref name="hold"/> seconds (<paramref name="goneFor"/> is negative while the target is there).</summary>
        public static bool TargetViewOn(bool on, bool pressed, bool allowed, float goneFor, float hold)
        {
            if (!allowed) return false;
            if (pressed) return !on;
            return on && !(goneFor >= 0f && goneFor >= hold);
        }

        /// <summary>The target view's pose: behind the ship along <paramref name="direction"/>, raised, looking at a point
        /// between the ship and the target so the ship sits low in frame and the target beyond it; the horizon level.</summary>
        public static void TargetViewPose(Vector3 ship, Vector3 tracked, Vector3 direction, float distance, float height,
            out Vector3 position, out Quaternion rotation)
        {
            position = ship + direction * distance + Vector3.up * height;
            Vector3 forward = Vector3.Lerp(ship, tracked, 0.55f) - position;
            if (forward.sqrMagnitude < 1e-4f) forward = -direction;
            Vector3 up = Mathf.Abs(Vector3.Dot(forward.normalized, Vector3.up)) > 0.95f ? -direction : Vector3.up;
            rotation = Quaternion.LookRotation(forward, up);
        }

        private Quaternion RotationAt(ArenaFlightState s, Vector3 position)
        {
            Vector3 ahead = s.Position + s.Attitude * (Vector3.forward * lookAhead) - position;
            return Quaternion.LookRotation(ahead, s.Attitude * Vector3.up);
        }

        /// <summary>Free look as a turn about the ship: <paramref name="angles"/> degrees right (x) and up (y) in the
        /// ship's own frame, whichever way up it is.</summary>
        public static Quaternion Orbit(Quaternion ship, Vector2 angles) =>
            ship * Quaternion.Euler(-angles.y, angles.x, 0f) * Quaternion.Inverse(ship);

        /// <summary>The view follows the stick in the arena. On the rail, or with the stick let go, it swings back
        /// behind the ship.</summary>
        private void FollowLook()
        {
            Vector2 stick = FreeLookEnabled && target.enabled && target.RailReleased ? target.CurrentInput.Look : Vector2.zero;
            var aim = new Vector2(stick.x * lookAcross, stick.y * lookUpDown);
            look = Vector2.SmoothDamp(look, aim, ref lookVelocity, lookLag, Mathf.Infinity, Time.deltaTime);
        }

        private float FieldOfViewAt(float speed)
        {
            float boost = Mathf.InverseLerp(target.CruiseSpeed, target.MaxSpeed, speed);
            return baseFieldOfView + speedFieldOfView * boost;
        }

        private void LateUpdate()
        {
            if (Held) return;
            ArenaFlightState s = target.State;
            framing = Mathf.MoveTowards(framing, target.RailReleased ? 1f : 0f, Time.deltaTime / framingTime);
            Vector3 ideal = s.Position + s.Attitude * Offset();
            if (!placed || Time.deltaTime <= 0f || Time.frameCount == resetFrame)
            {
                if (!placed) chase = ideal;
                placed = true;
            }
            else
            {
                Vector3 p = Vector3.SmoothDamp(chase, ideal, ref springVelocity, positionLag);
                Vector3 trail = p - ideal;
                chase = trail.magnitude > maxLag ? ideal + trail.normalized * maxLag : p;
            }

            FollowLook();
            Quaternion orbit = Orbit(s.Attitude, look);
            Vector3 chasePosition = s.Position + orbit * (chase - s.Position);
            Quaternion goal = orbit * RotationAt(s, chase);
            float share = Time.deltaTime > 0f && rotationLag > 0f ? 1f - Mathf.Exp(-Time.deltaTime / rotationLag) : 1f;
            if (targetBlend <= 0f) chaseRotation = transform.rotation; // anything that moved the camera meanwhile stands
            chaseRotation = Quaternion.Slerp(chaseRotation, goal, share);

            // A press: the view frames the target selected then, through its derez (it keeps the last place it saw it)
            // and a beat after, or looks back over the tail when there was none. Another press: back to the chase view.
            bool allowed = TargetViewEnabled && target.enabled && target.RailReleased;
            bool down = allowed && target.CurrentInput.TargetViewHeld, pressed = down && !buttonWasDown;
            buttonWasDown = down;
            bool wasOn = targetViewOn;
            targetViewOn = TargetViewOn(targetViewOn, pressed, allowed, heldGoneFor, targetViewKillHold);
            if (targetViewOn && !wasOn)
            {
                heldTarget = Tracked;
                heldHadTarget = heldTarget != null;
                heldGoneFor = -1f;
            }
            bool tracking = targetViewOn;
            if (!tracking) heldTarget = null;
            else if (heldTarget != null && heldTarget.gameObject.activeInHierarchy) trackedAt = heldTarget.position;
            else if (!heldHadTarget) trackedAt = s.Position - s.Attitude * Vector3.forward * 60f; // looking back
            if (tracking && heldHadTarget && (heldTarget == null || !heldTarget.gameObject.activeInHierarchy))
                heldGoneFor = Mathf.Max(0f, heldGoneFor) + Time.deltaTime;
            targetBlend = Mathf.MoveTowards(targetBlend, tracking ? 1f : 0f, Time.deltaTime / targetViewTime);
            if (targetBlend <= 0f)
            {
                trackDirection = Vector3.zero;
                transform.SetPositionAndRotation(chasePosition, chaseRotation);
            }
            else
            {
                trackDirection = TrackDirection(trackDirection, s.Position, trackedAt, targetViewTurnRate * Time.deltaTime);
                TargetViewPose(s.Position, trackedAt, trackDirection, targetViewDistance, targetViewHeight,
                    out Vector3 viewPosition, out Quaternion viewRotation);
                float swing = Mathf.SmoothStep(0f, 1f, targetBlend);
                transform.SetPositionAndRotation(Vector3.Lerp(chasePosition, viewPosition, swing),
                    Quaternion.Slerp(chaseRotation, viewRotation, swing));
            }

            view.fieldOfView = FieldOfViewAt(s.Speed);
        }
    }
}
