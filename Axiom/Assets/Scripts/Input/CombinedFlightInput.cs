using GeometricFlight.Core;
using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>The ship's input: the keyboard and a gamepad always work; the cockpit joins in when it flies the run
    /// (<see cref="ControllerService.FliesRun"/>). The flight reads this source, and it reads each device exactly once
    /// per frame.</summary>
    [DisallowMultipleComponent]
    public sealed class CombinedFlightInput : FlightInputSource
    {
        [SerializeField] private KeyboardFlightInput keyboard;
        [Tooltip("An Xbox-style gamepad, flown alongside the keyboard.")]
        [SerializeField] private GamepadFlightInput gamepad;

        /// <summary>True while the cockpit flies the run (its lever is the throttle).</summary>
        public bool UsingController { get; private set; }

        /// <summary>The gamepad, rather than the keyboard, was the last one used; prompts name its buttons.</summary>
        public static bool GamepadInUse { get; private set; }

        public override FlightInput ReadInput(float deltaTime)
        {
            // The pad first: its triggers move the keyboard's latched throttle in this same read.
            FlightInput pad = gamepad != null && gamepad.isActiveAndEnabled ? gamepad.ReadInput(deltaTime) : default;
            if (keyboard != null && gamepad != null && gamepad.isActiveAndEnabled)
                keyboard.AddThrottleChange(gamepad.ThrottleChange);
            FlightInput keys = keyboard != null && keyboard.isActiveAndEnabled ? keyboard.ReadInput(deltaTime) : default;
            if (gamepad != null && gamepad.Actuated) GamepadInUse = true;
            else if (keyboard != null && keyboard.Actuated) GamepadInUse = false;
            ControllerState controller = ControllerService.Instance.Flight;
            UsingController = controller.Connected;
            FlightInput local = FlightInputMerge.Local(keys, pad);
            return FlightInputMerge.Merge(local, controller);
        }

        /// <summary>Only the latched throttle (keys and triggers) can be moved; a connected lever stays where it is.</summary>
        public override bool LimitThrottle(float setpoint) =>
            keyboard != null && !UsingController && keyboard.LimitThrottle(setpoint);
    }

    public static class FlightInputMerge
    {
        /// <summary>The keyboard and a gamepad together: the keyboard steers (and twists) while its keys are held,
        /// otherwise the pad does; the throttle is the one latched setting both move (carried by the keyboard's
        /// snapshot); weapons, the ribbon, the target view and pause come from either.</summary>
        public static FlightInput Local(FlightInput keyboard, FlightInput pad)
        {
            Vector2 steering = keyboard.Steering.sqrMagnitude > 0.0001f ? keyboard.Steering : pad.Steering;
            float twist = Mathf.Abs(keyboard.Twist) > 0.0001f ? keyboard.Twist : pad.Twist;
            return new FlightInput(steering, keyboard.Throttle,
                keyboard.FireHeld || pad.FireHeld, keyboard.PausePressed || pad.PausePressed, twist,
                keyboard.LockHeld || pad.LockHeld, keyboard.LockCancelled || pad.LockCancelled,
                keyboard.EmpHeld || pad.EmpHeld, keyboard.RibbonHeld || pad.RibbonHeld,
                keyboard.TargetViewHeld || pad.TargetViewHeld);
        }

        /// <summary>Without a controller, keyboard input passes through. With one: its stick (and twist)
        /// steers unless a steering (or twist) key is held, its lever is the throttle, and weapons, the ribbon and
        /// pause come from either device. The cockpit looks with MENU held; the local target view button passes through.
        /// The lever keeps its filtered ease to cruise on sensor loss; it never switches to a stale keyboard
        /// setpoint.</summary>
        public static FlightInput Merge(FlightInput keyboard, ControllerState controller)
        {
            if (!controller.Connected)
                return new FlightInput(keyboard.Steering, keyboard.Throttle, keyboard.FireHeld,
                    keyboard.PausePressed, keyboard.Twist, keyboard.LockHeld,
                    keyboard.LockCancelled || controller.LockCancelled, keyboard.EmpHeld, keyboard.RibbonHeld,
                    keyboard.TargetViewHeld);
            Vector2 steering = keyboard.Steering.sqrMagnitude > 0.0001f ? keyboard.Steering : controller.Stick;
            float twist = Mathf.Abs(keyboard.Twist) > 0.0001f ? keyboard.Twist : controller.Twist;
            return new FlightInput(steering, controller.Throttle,
                keyboard.FireHeld || controller.Fire, keyboard.PausePressed || controller.MenuPressed,
                twist, keyboard.LockHeld || controller.LockHeld,
                keyboard.LockCancelled || controller.LockCancelled, keyboard.EmpHeld || controller.EmpHeld,
                keyboard.RibbonHeld || controller.RibbonHeld, keyboard.TargetViewHeld, controller.MenuLook);
        }
    }
}
