using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>One device-independent input snapshot. Throttle is a signed setpoint:
    /// -1 is minimum, 0 is cruise, +1 is maximum. Twist is the stick's rotation axis, -1 (anticlockwise)
    /// to +1 (clockwise). Pause is a press edge; fire is held. Look turns the view, never the ship.</summary>
    public readonly struct FlightInput
    {
        public readonly Vector2 Steering;
        public readonly float Throttle;
        public readonly bool FireHeld;
        public readonly bool PausePressed;
        public readonly float Twist;
        public readonly bool LockHeld;
        public readonly bool EmpHeld;
        /// <summary>Cancel a painted volley when its input device is lost; this is not a release.</summary>
        public readonly bool LockCancelled;
        /// <summary>Free look: where to turn the view around the ship, -1…+1 on each axis (right and up positive).</summary>
        public readonly Vector2 Look;
        /// <summary>Lays the ship's light ribbon while held.</summary>
        public readonly bool RibbonHeld;
        /// <summary>Holds the target camera: the view swings to frame the jet and its target.</summary>
        public readonly bool TargetViewHeld;

        public FlightInput(Vector2 steering, float throttle, bool fireHeld, bool pausePressed, float twist = 0f,
            bool lockHeld = false, bool lockCancelled = false, bool empHeld = false, Vector2 look = default,
            bool ribbonHeld = false, bool targetViewHeld = false)
        {
            RibbonHeld = ribbonHeld;
            TargetViewHeld = targetViewHeld;
            LockHeld = lockHeld;
            EmpHeld = empHeld;
            LockCancelled = lockCancelled;
            Twist = Mathf.Clamp(twist, -1f, 1f);
            Steering = Vector2.ClampMagnitude(steering, 1f);
            Throttle = Mathf.Clamp(throttle, -1f, 1f);
            FireHeld = fireHeld;
            PausePressed = pausePressed;
            Look = Vector2.ClampMagnitude(look, 1f);
        }
    }

    /// <summary>Read once per frame. Delta time allows a keyboard to adjust a latched
    /// throttle; an absolute hardware adapter can supply its calibrated setpoint directly.</summary>
    public abstract class FlightInputSource : MonoBehaviour
    {
        public abstract FlightInput ReadInput(float deltaTime);

        /// <summary>Moves a latched throttle back to at most <paramref name="setpoint"/>. Returns false when the
        /// throttle is a physical lever the game can't move.</summary>
        public virtual bool LimitThrottle(float setpoint) => false;
    }
}
