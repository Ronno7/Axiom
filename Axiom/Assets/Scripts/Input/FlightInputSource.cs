using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>One device-independent input snapshot. Throttle is a signed setpoint:
    /// -1 is minimum, 0 is cruise, +1 is maximum. Twist is the stick's rotation axis, -1 (anticlockwise)
    /// to +1 (clockwise). Pause is a press edge; fire is held.</summary>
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
        /// <summary>Lays the ship's light ribbon while held.</summary>
        public readonly bool RibbonHeld;
        /// <summary>The target view button is down: each press swings the view to frame the jet and its target, or back.</summary>
        public readonly bool TargetViewHeld;
        /// <summary>The look is held (the cockpit's MENU held): the view frames the target, or looks back, until released.</summary>
        public readonly bool LookHeld;

        public FlightInput(Vector2 steering, float throttle, bool fireHeld, bool pausePressed, float twist = 0f,
            bool lockHeld = false, bool lockCancelled = false, bool empHeld = false, bool ribbonHeld = false,
            bool targetViewHeld = false, bool lookHeld = false)
        {
            LookHeld = lookHeld;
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
