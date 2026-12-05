using System;
using GeometricFlight.Core;
using GeometricFlight.Input;
using UnityEngine;

namespace GeometricFlight.Player
{
    /// <summary>Flies the ship: the nose-led rail (RailFlightModel) up to the rail's end, then free flight in the arena
    /// (ArenaFlightModel). The stick rolls and pitches, the twist is a rudder, the throttle sets speed and how hard the
    /// ship turns. Reads its input source once per Update and exposes that snapshot, so nothing else
    /// reads the input a second time.</summary>
    [DisallowMultipleComponent]
    public sealed class ShipFlight : MonoBehaviour
    {
        [SerializeField] private FlightInputSource inputSource;
        [SerializeField] private ArenaBounds arena;
        [SerializeField] private ArenaFlightTuning tuning = new ArenaFlightTuning();
        [Tooltip("Push the stick forward to dive, as in an aircraft. Off: forward climbs, like the rail course. "
               + "The Options invert setting flips either.")]
        [SerializeField] private bool pushToDive = true;
        [Tooltip("World Z where the rail ends and the arena's flight takes over.")]
        [SerializeField] private float railEndZ = 900f;
        [Tooltip("How far the nose can turn from straight ahead on the rail at cruise and above.")]
        [SerializeField, Range(40f, 55f)] private float railHeadingLimit = 45f;
        [Tooltip("The same at the slowest throttle; the limit widens toward it as the ship slows, so slowing down buys a "
               + "tighter turn. Below 90, so the ship always travels forward.")]
        [SerializeField, Range(45f, 80f)] private float railSlowHeadingLimit = 70f;

        private ArenaFlightState state;
        private ArenaFlightState spawn;

        /// <summary>The ship flew between these two points along the rail this frame.</summary>
        public event Action<Vector3, Vector3> RailFlown;
        /// <summary>Raw input snapshot for this frame (before player options are applied).</summary>
        public FlightInput CurrentInput { get; private set; }
        /// <summary>When locked, input is ignored: no steering, cruise throttle, no fire or pause.</summary>
        public bool InputLocked { get; set; }
        public ArenaFlightState State => state;
        public ArenaFlightTuning Tuning => tuning;
        public float RailHeadingLimit => railHeadingLimit;
        public RailHeading RailHeading => new RailHeading(railHeadingLimit, railSlowHeadingLimit);
        /// <summary>The ship has crossed the rail's end. Nothing else changes at that moment: no input or weapon reset.</summary>
        public bool RailReleased { get; private set; }
        /// <summary>Entry presentation owns the pose; input remains current without advancing flight.</summary>
        public bool EntryHeld { get; private set; }
        public int InputSampleFrame { get; private set; } = -1;
        /// <summary>This frame's throttle after the cruise notch, -1 to +1.</summary>
        public float Throttle { get; private set; }
        /// <summary>The speed the ship is flying: zero while flight is off (destroyed, or rebuilding at a checkpoint),
        /// when it stands still.</summary>
        public float CurrentSpeed => enabled ? state.Speed : 0f;
        /// <summary>World velocity this frame; shots inherit it.</summary>
        public Vector3 Velocity => state.Forward * state.Speed;
        public float CruiseSpeed => SpeedAt(0f);
        public float MinSpeed => SpeedAt(-1f);
        public float MaxSpeed => SpeedAt(1f);
        public float TargetSpeed => state.Boost.Active ? tuning.boost.speed
            : SpeedAt(ThrottleBoost.Lever(Throttle, tuning.boost));
        /// <summary>Forward lever position where normal full throttle ends and the boost gate begins (1 = no boost).</summary>
        public float BoostGate => tuning.boost.enabled ? tuning.boost.gate : 1f;
        public float BoostSpeed => tuning.boost.enabled ? tuning.boost.speed : MaxSpeed;
        public BoostStatus Boost => ThrottleBoost.Status(state.Boost, tuning.boost);
        /// <summary>0 = empty, 1 = full.</summary>
        public float BoostCharge => tuning.boost.enabled ? state.Boost.Charge : 0f;

        private void Awake()
        {
            if (inputSource == null || arena == null)
            {
                Debug.LogError("Assign a FlightInputSource and an ArenaBounds to ShipFlight before playing.", this);
                enabled = false;
                return;
            }
            Vector3 forward = transform.forward;
            state = new ArenaFlightState
            {
                Position = transform.position,
                Attitude = Quaternion.Euler(0f, Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg, 0f),
                Speed = CruiseSpeed,
                Boost = BoostState.Full,
            };
            transform.rotation = state.Attitude;
            spawn = state;
        }

        /// <summary>The starting heading and cruise speed at <paramref name="position"/> (a checkpoint). The boost
        /// keeps its charge; the lever must come back before it fires.</summary>
        public void Respawn(Vector3 position)
        {
            BoostState boost = state.Boost;
            state = spawn;
            state.Position = position;
            state.Boost = boost;
            state.Boost.Remaining = 0f;
            state.Boost.Armed = false;
            transform.SetPositionAndRotation(state.Position, state.Attitude);
        }

        /// <summary>Full boost charge with no recharge delay (the developer infinite boost). A burst in progress runs on.</summary>
        public void RefillBoost()
        {
            state.Boost.Charge = 1f;
            state.Boost.Delay = 0f;
        }

        /// <summary>Spends the whole charge (the ribbon lesson empties it, so skimming visibly fills it again).</summary>
        public void EmptyBoost() => state.Boost.Charge = 0f;

        /// <summary>A ribbon skim this frame, 0–1 by how close: speed surges past the boost speed, and the surge holds
        /// a moment once the skim ends, then fades over Surge Fade.</summary>
        public void Surge(float share) => ArenaFlightModel.Skim(ref state, share, Tuning);

        /// <summary>The skim's surge now, 0–1 (the view, the sound and the lights follow it).</summary>
        public float SurgeLevel => state.Surge;

        /// <summary>A skim's surge is pulling the ship's speed up.</summary>
        public bool Surging => state.Surge > 0.05f && !state.Boost.Active;

        /// <summary>Adds boost charge, as flying close beside a light ribbon does. A burst in progress runs on.</summary>
        public void AddBoostCharge(float amount) =>
            state.Boost.Charge = Mathf.Clamp01(state.Boost.Charge + Mathf.Max(0f, amount));

        public void HoldForEntry() => EntryHeld = true;

        /// <summary>The pause press while flight is switched off (the ship destroyed and rebuilding), so pause still works
        /// then. Reads the input source with no time step, so nothing it integrates moves.</summary>
        public bool ReadPausePress() =>
            inputSource != null && inputSource.isActiveAndEnabled && inputSource.ReadInput(0f).PausePressed;

        /// <summary>Stages the complete actor state during entry. After admission presentation can no
        /// longer reposition the ship through this API. Input and weapon authority are never reset here.</summary>
        public void StageEntry(ArenaFlightState entryState)
        {
            if (!EntryHeld) return;
            BoostState boost = state.Boost;
            state = entryState;
            state.Boost = boost;
            transform.SetPositionAndRotation(state.Position, state.Attitude);
        }

        internal void ReleaseEntry() => EntryHeld = false;

        /// <summary>Whether <see cref="PredictPosition"/> models the ship's motion honestly enough for collision warnings.
        /// Rails only: the arena's own edge and floor behavior is not a scenery prediction.</summary>
        public bool CanPredict => !EntryHeld && !RailReleased;

        /// <summary>Where the ship would be after <paramref name="seconds"/> with this frame's input held: steps the pure
        /// rail model on a copy of the state.</summary>
        public Vector3 PredictPosition(float seconds)
        {
            if (!CanPredict || seconds <= 0f) return transform.position;
            ArenaFlightState predicted = state;
            Vector2 stick = ApplyOptions(CurrentInput.Steering);
            const float step = 0.05f;
            for (float t = 0f; t < seconds - 1e-4f; t += step)
                RailFlightModel.Step(ref predicted, stick, CurrentInput.Twist, Throttle, tuning, RailHeading,
                    Mathf.Min(step, seconds - t));
            return predicted.Position;
        }

        private Vector2 ApplyOptions(Vector2 stick)
        {
            if (pushToDive) stick.y = -stick.y;
            if (GameSettings.InvertVertical) stick.y = -stick.y;
            stick.x *= GameSettings.SteeringSensitivity;
            stick.y *= GameSettings.SteeringSensitivity;
            return stick;
        }

        private void Update() => Step(Time.deltaTime);

        private void Step(float deltaTime)
        {
            CurrentInput = !InputLocked && inputSource != null && inputSource.isActiveAndEnabled
                ? inputSource.ReadInput(deltaTime) : default;
            InputSampleFrame = Time.frameCount;
            Throttle = ArenaFlightModel.SnapCruise(CurrentInput.Throttle, tuning.cruiseSnap);
            // Held entry and pause disarm boost: a lever parked forward never fires on hand-over or resume.
            if (EntryHeld || deltaTime <= 0f) ThrottleBoost.Step(ref state.Boost, Throttle, tuning.boost, 0f);
            if (EntryHeld) return;

            Vector2 stick = ApplyOptions(CurrentInput.Steering);
            bool wasBoosting = state.Boost.Active;
            Fly(stick, deltaTime);
            // A spent burst returns a latched (keyboard) throttle to normal full, out of the boost gate.
            if (wasBoosting && !state.Boost.Active && Throttle > tuning.boost.gate
                && inputSource.LimitThrottle(ThrottleBoost.RetractSetpoint(tuning.boost, tuning.cruiseSnap)))
                ThrottleBoost.Retracted(ref state.Boost);
            transform.SetPositionAndRotation(state.Position, state.Attitude);
        }

        private void Fly(Vector2 stick, float deltaTime)
        {
            if (RailReleased)
            {
                ArenaFlightModel.Fly(ref state, stick, CurrentInput.Twist, Throttle, tuning, arena.Limits, deltaTime);
                return;
            }
            Vector3 from = state.Position;
            RailReleased = RailFlightModel.FlyToRelease(ref state, stick, CurrentInput.Twist, Throttle, tuning,
                RailHeading, railEndZ, arena.Limits, deltaTime, out Vector3 railEnd);
            RailFlown?.Invoke(from, railEnd);
        }

        private float SpeedAt(float throttle) =>
            FlightMovement.TargetSpeed(throttle, tuning.cruiseSpeed, tuning.throttleMultipliers);
    }
}
