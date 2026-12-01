using GeometricFlight.Input;

namespace GeometricFlight.Core
{
    /// <summary>Names the right control in a guidance line for the keyboard, a gamepad or the cockpit: {fire}, {arm},
    /// {lower}, {raise}, {boost}, {lock}, {emp}, {ribbon}. Each control comes out in brackets ("[LEFT SHIFT]"), which the guidance
    /// panel draws as a key chip.</summary>
    public static class TutorialCaptions
    {
        public enum Controls { Keyboard, Gamepad, Cockpit }

        /// <summary>What the player is flying with: the cockpit while connected, else the keyboard or pad last used.</summary>
        public static Controls Current => ControllerService.Instance.State.Connected ? Controls.Cockpit
            : CombinedFlightInput.GamepadInUse ? Controls.Gamepad : Controls.Keyboard;

        public static string Resolve(string line) =>
            Resolve(line, Current, GameSettings.KeyboardThrottleWithController);

        public static string Resolve(string line, Controls controls, bool keyboardThrottleWithCockpit)
        {
            if (string.IsNullOrEmpty(line)) return line;
            bool pad = controls == Controls.Gamepad, keys = controls == Controls.Keyboard;
            bool keyThrottle = keys || (controls == Controls.Cockpit && keyboardThrottleWithCockpit);
            return line.Replace("{fire}", pad ? "[A]" : keys ? "[SPACE]" : "[FIRE]")
                .Replace("{lower}", pad ? "[LT]" : keyThrottle ? "[Q]" : "THROTTLE BACK")
                .Replace("{raise}", pad ? "[RT]" : keyThrottle ? "[E]" : "THROTTLE FORWARD")
                .Replace("{boost}", pad ? "HOLD [RT]" : keyThrottle ? "HOLD [E]" : "TO THE FINAL STOP")
                .Replace("{arm}", pad ? "[VIEW]" : keys ? "[T]" : "[MASTER ARM]")
                .Replace("{lock}", pad ? "[B]" : keys ? "[LEFT SHIFT]" : "[LOCK]")
                .Replace("{emp}", pad ? "[Y]" : keys ? "[R]" : "[EMP]")
                .Replace("{ribbon}", pad ? "[X]" : keys ? "[F]" : "[RIBBON]");
        }

        /// <summary>The panel control a guidance line asks for, in the words printed on the cockpit, for its LCD:
        /// FLIP MASTER ARM, HOLD LOCK, RELEASE LOCK, PRESS EMP, HOLD RIBBON or HOLD FIRE. Null for a line without
        /// one; the throttle's lines are left to the LCD's own zone guidance and speed bar.</summary>
        public static string PanelPrompt(string line)
        {
            if (string.IsNullOrEmpty(line)) return null;
            if (line.Contains("{arm}")) return "FLIP MASTER ARM";
            if (line.Contains("{lock}")) return line.Contains("RELEASE {lock}") ? "RELEASE LOCK" : "HOLD LOCK";
            if (line.Contains("{emp}")) return "PRESS EMP";
            if (line.Contains("{ribbon}")) return "HOLD RIBBON";
            if (line.Contains("{fire}")) return "HOLD FIRE";
            return null;
        }
    }
}
