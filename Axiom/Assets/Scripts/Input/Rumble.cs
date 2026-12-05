using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GeometricFlight.Input
{
    /// <summary>
    /// The game's rumble vocabulary: one pattern per event, felt the same on the cockpit's motor (0 to 255) and an Xbox
    /// pad's two motors (low: heavy, high: light). Success is short and on the light motor, and only a kill is a double
    /// pulse; a hit is heavier and longer, so "stop" never feels like "go". The pad rumbles only while it's the device in
    /// use, never while the game is paused, and each event also has a sound or a mark, so nothing lives in rumble alone.
    /// </summary>
    public static class Rumble
    {
        public enum Event { SightClose, LockComplete, Kill, ShieldHit, LastShieldCell, Armed, CruiseNotch, BoostStart, Emp, Crash,
            RingPass, MissileLocked, MissileInbound, MissileTick, ShotHit, EmpCharge }

        public readonly struct Pattern
        {
            public readonly int Cockpit, Milliseconds;
            public readonly float Low, High;
            /// <summary>Two pulses with a gap the length of one; the kill's alone.</summary>
            public readonly bool Double;

            public Pattern(int cockpit, int milliseconds, float low, float high, bool twice = false)
            {
                Cockpit = cockpit;
                Milliseconds = milliseconds;
                Low = low;
                High = high;
                Double = twice;
            }

            /// <summary>How long it runs, both pulses and the gap included.</summary>
            public int Length => Double ? Milliseconds * 3 + Gap : Milliseconds;
        }

        /// <summary>The extra silence between a double pattern's pulses, on top of one pulse's length.</summary>
        public const int Gap = 20;

        /// <summary>The cockpit's coin motor barely turns below about 60% and needs time to spin up, and it now sits on the
        /// back wall: each level maps onto its working range and every pulse lasts long enough to be felt.</summary>
        public const int MotorFloor = 150, MotorMinMs = 70;

        /// <summary>A pattern's cockpit level on the motor's working range: 0 stays off, 1 starts at the floor, 255 is full.</summary>
        public static int CockpitLevel(int level) =>
            level <= 0 ? 0 : Mathf.RoundToInt(Mathf.Lerp(MotorFloor, 255f, Mathf.Clamp01(level / 255f)));

        private static void PulseCockpit(Pattern pattern) =>
            ControllerService.Current?.PulseRumble(CockpitLevel(pattern.Cockpit), Mathf.Max(pattern.Milliseconds, MotorMinMs));

        // The pad's values follow the common split of a heavy low motor and a light high one; no published standard
        // exists, so they and the cockpit's are starting points to tune on the hardware.
        public static readonly IReadOnlyDictionary<Event, Pattern> Patterns = new Dictionary<Event, Pattern>
        {
            [Event.SightClose] = new Pattern(80, 40, 0f, 0.3f),
            [Event.LockComplete] = new Pattern(100, 60, 0f, 0.4f),
            [Event.Kill] = new Pattern(130, 40, 0f, 0.5f, twice: true),
            [Event.ShieldHit] = new Pattern(150, 150, 0.55f, 0.3f),
            [Event.LastShieldCell] = new Pattern(255, 250, 0.8f, 0.3f),
            [Event.Armed] = new Pattern(200, 100, 0.5f, 0f),
            [Event.CruiseNotch] = new Pattern(200, 40, 0f, 0.25f),
            [Event.BoostStart] = new Pattern(255, 220, 0.4f, 0f),
            [Event.Emp] = new Pattern(255, 1100, 0.9f, 0.5f),
            [Event.EmpCharge] = new Pattern(150, 400, 0.3f, 0f), // building under the charge, before the blast
            [Event.Crash] = new Pattern(255, 300, 1f, 0.6f),
            [Event.RingPass] = new Pattern(80, 30, 0f, 0.2f), // the lightest: a tick as a ring is scored
            [Event.MissileLocked] = new Pattern(140, 90, 0.2f, 0.3f), // a Program has started its lock
            [Event.MissileInbound] = new Pattern(220, 200, 0.6f, 0.4f), // its missile is in the air
            [Event.MissileTick] = new Pattern(160, 60, 0.35f, 0.2f), // while it homes, every other beat
            [Event.ShotHit] = new Pattern(60, 40, 0f, 0.15f), // a shot landing: a light tick, success
        };

        private static Pattern running;
        private static float runningUntil = float.NegativeInfinity;
        private static int heldLevel;
        private static float heldSentAt = float.NegativeInfinity;
        private static Vector2 heldPad;
        private static float heldPadAt = float.NegativeInfinity;

        /// <summary>The cockpit motor's steady level is resent this often; the firmware drops it 1.5 s after the last.</summary>
        public const float HoldKeepAlive = 1f;

        /// <summary>The steady layer under the patterns, 0 to 1: the body of a burst, a surge or the gun. Set it every
        /// frame it should run, 0 to stop. The cockpit's motor holds the level; a pad in use feels it on the heavy motor
        /// whenever no pattern is playing.</summary>
        public static void Hold(float amount)
        {
            amount = Mathf.Clamp01(amount);
            int level = CockpitLevel(Mathf.RoundToInt(amount * 255f));
            float now = Time.unscaledTime;
            if (level != heldLevel || (level > 0 && now - heldSentAt >= HoldKeepAlive))
            {
                ControllerService.Current?.HoldRumble(level);
                heldLevel = level;
                heldSentAt = now;
            }
            Gamepad pad = CombinedFlightInput.GamepadInUse ? Gamepad.current : null;
            var motors = new Vector2(amount * 0.35f, amount * 0.1f);
            // After a pattern the pad's motors were stopped: set the layer again even if it hasn't changed.
            if (pad == null || now < runningUntil || (motors == heldPad && heldPadAt >= runningUntil)) return;
            pad.SetMotorSpeeds(motors.x, motors.y);
            heldPad = motors;
            heldPadAt = now;
        }

        /// <summary>Plays <paramref name="e"/> on the cockpit, if one is connected, and the pad, if it's in use. It
        /// replaces a pattern still running unless that one is stronger: the kills an EMP causes can't cut its rumble.</summary>
        public static void Play(Event e)
        {
            Pattern pattern = Patterns[e];
            float now = Time.unscaledTime;
            if (now < runningUntil && pattern.Cockpit < running.Cockpit) return;
            running = pattern;
            runningUntil = now + pattern.Length / 1000f;
            PulseCockpit(pattern);
            Gamepad pad = CombinedFlightInput.GamepadInUse ? Gamepad.current : null;
            if (pad != null || pattern.Double) RumbleClock.Start(pattern, pad);
        }

        /// <summary>The pad's motors <paramref name="elapsed"/> ms into a pattern: on for each pulse, off between and after.</summary>
        public static Vector2 PadMotors(Pattern pattern, float elapsed)
        {
            bool first = elapsed >= 0f && elapsed < pattern.Milliseconds;
            float second = pattern.Milliseconds * 2 + Gap;
            bool on = first || pattern.Double && elapsed >= second && elapsed < second + pattern.Milliseconds;
            return on ? new Vector2(pattern.Low, pattern.High) : Vector2.zero;
        }

        /// <summary>Times the pad's pulses and the cockpit's second kill pulse. It lives with the scene, so leaving the
        /// level always stops the pad.</summary>
        private sealed class RumbleClock : MonoBehaviour
        {
            private static RumbleClock instance;
            private Pattern pattern;
            private Gamepad pad;
            private float startedAt = -1f;
            private bool secondSent;

            public static void Start(Pattern pattern, Gamepad pad)
            {
                if (instance == null)
                {
                    // In the scene, not kept: unloading the level destroys it, and OnDisable stops the pad.
                    var host = new GameObject("Rumble") { hideFlags = HideFlags.HideInHierarchy };
                    instance = host.AddComponent<RumbleClock>();
                }
                if (instance.pad != null && instance.pad != pad) instance.pad.SetMotorSpeeds(0f, 0f);
                instance.pattern = pattern;
                instance.pad = pad;
                instance.startedAt = Time.unscaledTime;
                instance.secondSent = false;
                instance.Update();
            }

            private void Update()
            {
                if (startedAt < 0f) return;
                float elapsed = (Time.unscaledTime - startedAt) * 1000f;
                if (pattern.Double && !secondSent && elapsed >= pattern.Milliseconds * 2 + Gap)
                {
                    secondSent = true;
                    PulseCockpit(pattern);
                }
                Vector2 motors = Time.timeScale > 0f ? PadMotors(pattern, elapsed) : Vector2.zero;
                pad?.SetMotorSpeeds(motors.x, motors.y);
                if (elapsed >= pattern.Length || Time.timeScale <= 0f) Stop();
            }

            private void Stop()
            {
                pad?.SetMotorSpeeds(0f, 0f);
                pad = null;
                startedAt = -1f;
            }

            private void OnDisable() => Stop();

            private void OnDestroy()
            {
                if (instance == this) instance = null;
            }
        }
    }
}
