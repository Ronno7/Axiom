using GeometricFlight.Input;

namespace GeometricFlight.Core
{
    /// <summary>Names the right control in a guidance line for the keyboard, a gamepad or the cockpit: {fire}, {arm},
    /// {lower}, {raise}, {boost}, {lock}, {emp}, {ribbon}. Each control comes out in brackets ("[LEFT SHIFT]"), which the guidance
    /// panel draws as a key chip. On the cockpit the fader is the throttle itself, so SLOW DOWN and SPEED UP stand alone.</summary>
    public static class TutorialCaptions
    {
        public enum Controls { Keyboard, Gamepad, Cockpit }

        /// <summary>What the player is flying with: the cockpit while it flies the run, else the keyboard or pad last
        /// used.</summary>
        public static Controls Current => ControllerService.Instance.Flight.Connected ? Controls.Cockpit
            : CombinedFlightInput.GamepadInUse ? Controls.Gamepad : Controls.Keyboard;

        public static string Resolve(string line) => Resolve(line, Current);

        public static string Resolve(string line, Controls controls)
        {
            if (string.IsNullOrEmpty(line)) return line;
            bool pad = controls == Controls.Gamepad, keys = controls == Controls.Keyboard;
            string resolved = line.Replace("{fire}", pad ? "[A]" : keys ? "[SPACE]" : "[FIRE]")
                .Replace("{lower}", pad ? "[LT]" : keys ? "[Q]" : "")
                .Replace("{raise}", pad ? "[RT]" : keys ? "[E]" : "")
                .Replace("{boost}", pad ? "HOLD [RT]" : keys ? "HOLD [E]" : "TO THE FINAL STOP")
                .Replace("{arm}", pad ? "[VIEW]" : keys ? "[T]" : "[MASTER ARM]")
                .Replace("{lock}", pad ? "[B]" : keys ? "[LEFT SHIFT]" : "[LOCK]")
                .Replace("{emp}", pad ? "[Y]" : keys ? "[R]" : "[EMP]")
                .Replace("{ribbon}", pad ? "[X]" : keys ? "[F]" : "[RIBBON]");
            while (resolved.Contains("  ")) resolved = resolved.Replace("  ", " ");
            return resolved.Trim();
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
