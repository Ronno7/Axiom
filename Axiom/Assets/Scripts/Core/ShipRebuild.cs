using System;
using GeometricFlight.Combat;
using GeometricFlight.Input;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>The ship's way back after a crash, for what displays it (the cockpit LCD).</summary>
    public interface IShipRecovery
    {
        bool Active { get; }
        /// <summary>From the crash to the cut: the camera holds on the breakup.</summary>
        bool SignalLost { get; }
        /// <summary>0 at the cut, 1 when control returns.</summary>
        float BuildProgress { get; }
    }

    /// <summary>
    /// The death sequence every checkpoint retry shares: the camera holds the crash while the
    /// ship breaks up, one cut at <see cref="CutSeconds"/> takes the view to the retry point, the hull rebuilds standing
    /// still while the shield refills, and control returns at <see cref="ControlSeconds"/> with a fresh weapons press
    /// and hit protection. It runs on game time, so a pause holds it at any point. What a course restores around it
    /// (rings, captions, its current step) comes through the two callbacks given to <see cref="Begin"/>. An arena run's
    /// arrival (<see cref="Arrive"/>) is the same build with no crash before it: placed at once, built slower with the
    /// camera close, then the ship flies in at its slowest while the view eases out, and control follows.
    /// </summary>
    public sealed class ShipRebuild : IShipRecovery
    {
        public const float CutSeconds = 0.75f, ControlSeconds = 2.5f;

        private readonly LevelFlow flow;
        private readonly ShipFlight flight;
        private readonly ShipShield shield;
        private readonly PlayerWeapon weapon;
        private readonly MasterArmInput authority;
        private readonly ChaseCamera chase;
        private readonly EntryPresentation presentation;
        private readonly AudioSource sound;
        private float startedAt = -1f, cutAt = CutSeconds, controlAt = ControlSeconds, flyInAt = ControlSeconds;
        private bool arriving, flying;
        private bool placed;
        private Vector3 retryPoint;
        private Action atCut, atControl;

        public ShipRebuild(LevelFlow flow, ShipFlight flight, ShipShield shield, PlayerWeapon weapon,
            MasterArmInput authority, ChaseCamera chase, EntryPresentation presentation = null, AudioSource sound = null)
        {
            this.flow = flow;
            this.flight = flight;
            this.shield = shield;
            this.weapon = weapon;
            this.authority = authority;
            this.chase = chase;
            this.presentation = presentation;
            this.sound = sound;
        }

        public bool Active => startedAt >= 0f;
        public bool SignalLost => Active && !placed;
        public float BuildProgress => Active && placed ? Build(Time.time - startedAt) : 0f;

        private float Build(float elapsed) => Mathf.Clamp01((elapsed - cutAt) / Mathf.Max(0.01f, flyInAt - cutAt));

        /// <summary>The rebuild's progress at a time after the crash: 0 until the cut, 1 at control.</summary>
        public static float BuildAt(float elapsed) =>
            Mathf.Clamp01((elapsed - CutSeconds) / (ControlSeconds - CutSeconds));

        /// <summary>Shield segments shown at a point of the rebuild: they come back one at a time, the last at control.</summary>
        public static int SegmentsAt(float buildProgress, int max) =>
            Mathf.Clamp(Mathf.FloorToInt(buildProgress * max + 1e-4f), 0, max);

        /// <summary>At the crash, after the flow has destroyed the ship.</summary>
        /// <param name="retry">Where the ship is rebuilt.</param>
        /// <param name="onCut">At the cut, with the ship placed: what the course restores (rings, obstacles, stores).</param>
        /// <param name="onControl">When control returns (an arena step starting again).</param>
        public void Begin(Vector3 retry, Action onCut = null, Action onControl = null)
        {
            arriving = flying = false;
            cutAt = CutSeconds;
            controlAt = flyInAt = ControlSeconds;
            startedAt = Time.time;
            placed = false;
            retryPoint = retry;
            atCut = onCut;
            atControl = onControl;
            flight.InputLocked = true;
            weapon?.ClearProjectiles();
            if (chase != null) chase.Held = true;
            Rumble.Play(Rumble.Event.Crash);
            Play(PlaceholderSounds.ShipImpact);
        }

        /// <summary>A run's arrival: no crash and no hold. The ship is placed at <paramref name="at"/> now and builds
        /// standing still for <paramref name="buildSeconds"/>, the camera close; then it flies in at its slowest for
        /// <paramref name="flyInSeconds"/> while the view eases out, and control returns.</summary>
        public void Arrive(Vector3 at, float buildSeconds, float flyInSeconds, Action onControl = null)
        {
            arriving = true;
            flying = false;
            cutAt = 0f;
            flyInAt = Mathf.Max(0.5f, buildSeconds);
            controlAt = flyInAt + Mathf.Max(0f, flyInSeconds);
            startedAt = Time.time;
            placed = false;
            retryPoint = at;
            atCut = null;
            atControl = onControl;
            flight.InputLocked = true;
            weapon?.ClearProjectiles();
            Place();
            flight.enabled = false; // it builds standing still
            if (chase != null)
            {
                chase.Held = false; // the camera stays with it, close, as on the rail
                chase.CloseFraming = true;
                chase.ResetToTarget();
            }
        }

        /// <summary>The build is done: the ship flies in at its slowest and the view eases out to the arena framing.</summary>
        private void FlyIn()
        {
            flying = true;
            flight.enabled = true;
            ArenaFlightState state = flight.State;
            state.Speed = flight.MinSpeed;
            flight.StageEntry(state);
            if (chase != null) chase.CloseFraming = false;
        }

        /// <summary>Call every frame while <see cref="Active"/>.</summary>
        public void Update()
        {
            if (!Active) return;
            float elapsed = Time.time - startedAt;
            if (!placed && elapsed >= cutAt) Place();
            if (!placed) return;
            float build = Build(elapsed);
            presentation?.SampleRebuild(build);
            shield.Refill(SegmentsAt(build, shield.State.Max));
            if (arriving && !flying && elapsed >= flyInAt) FlyIn();
            if (elapsed >= controlAt) Restore();
        }

        private void Place()
        {
            placed = true;
            flight.Respawn(retryPoint);
            flow.ShowShipForRebuild();
            if (chase != null)
            {
                chase.Held = false;
                chase.ResetToTarget();
                chase.Held = true;
            }
            presentation?.BeginRebuild();
            atCut?.Invoke();
            Play(PlaceholderSounds.ShipBuild);
        }

        private void Restore()
        {
            startedAt = -1f;
            presentation?.EndRebuild();
            flow.SetShipDestroyed(false);
            shield.Restore(protect: true);
            weapon?.ClearProjectiles();
            authority?.RequireRelease();
            flight.InputLocked = false;
            if (chase != null)
            {
                chase.Held = false;
                chase.CloseFraming = false;
                if (!arriving) chase.ResetToTarget(); // an arrival's camera is already following, eased out
            }
            arriving = flying = false;
            Action control = atControl;
            atCut = atControl = null;
            control?.Invoke();
        }

        private void Play(AudioClip clip)
        {
            if (sound != null && clip != null) sound.PlayOneShot(clip);
        }
    }
}
