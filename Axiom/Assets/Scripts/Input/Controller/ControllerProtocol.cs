using System.Globalization;
using System.Text;
using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>One raw sample from the cockpit; calibration happens in ControllerCalibration.</summary>
    public readonly struct ControllerPacket
    {
        /// <summary>Stick and twist axes, raw 0–1023.</summary>
        public readonly int StickX, StickY, Twist;
        /// <summary>The throttle fader's position, raw 0–1023.</summary>
        public readonly int ThrottleRaw;
        public readonly bool Fire, Menu, Emp, Armed, LockHeld, RibbonHeld;

        public ControllerPacket(int stickX, int stickY, int throttleRaw, bool fire = false, bool menu = false,
            int twist = 512, bool emp = false, bool armed = false, bool lockHeld = false, bool ribbonHeld = false)
        {
            StickX = stickX;
            StickY = stickY;
            ThrottleRaw = throttleRaw;
            Fire = fire;
            Menu = menu;
            Twist = twist;
            Emp = emp;
            Armed = armed;
            LockHeld = lockHeld;
            RibbonHeld = ribbonHeld;
        }
    }

    /// <summary>
    /// Serial protocol (Arduino/README.md). ASCII lines ending in newline, 115200 baud, with an
    /// NMEA-style checksum: XOR of every character before '*', written as two hex digits.
    ///   cockpit → PC, ~50 Hz:  AX,&lt;x 0-1023&gt;,&lt;y 0-1023&gt;,&lt;throttle 0-1023&gt;,&lt;fire 0/1&gt;,&lt;menu 0/1&gt;,
    ///                          &lt;twist 0-1023&gt;,&lt;emp 0/1&gt;,&lt;arm 0/1&gt;,&lt;lock 0/1&gt;,&lt;ribbon 0/1&gt;*HH
    ///   PC → cockpit:          BZ,&lt;hz&gt;,&lt;ms&gt;*HH   (buzzer tone)
    ///   PC → cockpit:          LT,&lt;row 0/1&gt;,&lt;text&gt;*HH   (one LCD row, see FormatLcdRow)
    ///   PC → cockpit:          RM,&lt;level 0-255&gt;,&lt;ms&gt;*HH   (rumble, see FormatRumble)
    ///   PC → cockpit:          LA,&lt;0 off | 1 on | 2 blink&gt;*HH   (EMP dome lamp)
    ///   PC → cockpit:          LI,&lt;16 colour codes&gt;*HH   (the panel's lights, see FormatLights)
    /// Anything that fails the checksum, field count, or range checks is rejected.
    /// </summary>
    public static class ControllerProtocol
    {
        public const int BaudRate = 115200;

        public static bool TryParse(string line, out ControllerPacket packet)
        {
            packet = default;
            if (string.IsNullOrEmpty(line)) return false;
            line = line.Trim();
            int star = line.LastIndexOf('*');
            if (star < 0 || star != line.Length - 3) return false;

            string body = line.Substring(0, star);
            if (!byte.TryParse(line.Substring(star + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture,
                    out byte expected) || Checksum(body) != expected)
                return false;

            string[] f = body.Split(',');
            if (f.Length != 11 || f[0] != "AX") return false;
            if (!TryInt(f[1], 0, 1023, out int x) || !TryInt(f[2], 0, 1023, out int y)
                || !TryInt(f[3], 0, 1023, out int throttle)
                || !TryInt(f[4], 0, 1, out int fire) || !TryInt(f[5], 0, 1, out int menu)
                || !TryInt(f[6], 0, 1023, out int twist) || !TryInt(f[7], 0, 1, out int emp)
                || !TryInt(f[8], 0, 1, out int arm) || !TryInt(f[9], 0, 1, out int missileLock)
                || !TryInt(f[10], 0, 1, out int ribbon))
                return false;
            packet = new ControllerPacket(x, y, throttle, fire == 1, menu == 1, twist, emp == 1, arm == 1, missileLock == 1,
                ribbon == 1);
            return true;
        }

        public static string FormatTone(int hz, int milliseconds) =>
            Frame(string.Format(CultureInfo.InvariantCulture, "BZ,{0},{1}", hz, milliseconds));

        /// <summary>The buzzer's volume, 0 to 100 % (60 is the firmware's tuned voice, 0 silent).</summary>
        public static string FormatVolume(int percent) =>
            Frame(string.Format(CultureInfo.InvariantCulture, "BV,{0}", Mathf.Clamp(percent, 0, 100)));

        /// <summary>A buzzer figure: up to four notes the firmware plays back to back (a hz of 1 rests).</summary>
        public static string FormatNotes(params (int hz, int ms)[] notes) => Frame(NotesBody(notes));

        /// <summary>The figure's command without its checksum (what a log line starts with).</summary>
        public static string NotesBody(params (int hz, int ms)[] notes)
        {
            var body = new StringBuilder("BZ");
            for (int i = 0; i < notes.Length && i < 4; i++)
                body.Append(',').Append(notes[i].hz.ToString(CultureInfo.InvariantCulture))
                    .Append(',').Append(Mathf.Clamp(notes[i].ms, 1, 2000).ToString(CultureInfo.InvariantCulture));
            return body.ToString();
        }

        /// <summary>Cockpit rumble, level 0–255. milliseconds = 0 sets the steady level, which the
        /// firmware drops 1.5 s after the last one, so resend it while it should keep running.
        /// milliseconds &gt; 0 is a pulse on top of the steady level (up to 2000 ms).</summary>
        public static string FormatRumble(int level, int milliseconds) =>
            Frame(string.Format(CultureInfo.InvariantCulture, "RM,{0},{1}",
                Mathf.Clamp(level, 0, 255), Mathf.Clamp(milliseconds, 0, 2000)));

        public enum Lamp { Off = 0, On = 1, Blink = 2 }

        /// <summary>Cockpit EMP dome lamp. The firmware keeps it lit on standby.</summary>
        public static string FormatLamp(Lamp mode) =>
            Frame(string.Format(CultureInfo.InvariantCulture, "LA,{0}", (int)mode));

        /// <summary>The cockpit isn't flying: it plays its own idle lights until the next panel frame, and with
        /// <paramref name="ownScreen"/> draws its own LCD screen too (no game screen is showing one). Resent like
        /// the rumble, so a closed game hands the cockpit back.</summary>
        public static string FormatIdle(bool ownScreen) =>
            Frame(string.Format(CultureInfo.InvariantCulture, "AT,{0}", ownScreen ? 1 : 0));

        /// <summary>The panel's light string, in wiring order: the throttle bar (1 to 8, front to back), the LINK, SLOW,
        /// FAST, PROX and EMP windows (9 to 13) and the shield (14 to 16).</summary>
        public const int PanelLights = 16;

        /// <summary>The colour codes a panel light takes: off, then the palette's Cyan (a normal state), Light (the
        /// throttle's marker) and Ember (danger).</summary>
        public const char LightOff = '.', LightCyan = 'C', LightLight = 'L', LightEmber = 'E', LightRed = 'R';

        /// <summary>Every panel light at once, one colour code each. Unknown codes go dark; a short frame is padded.</summary>
        public static string FormatLights(string codes)
        {
            var body = new StringBuilder("LI,", 3 + PanelLights);
            for (int i = 0; i < PanelLights; i++)
            {
                char c = codes != null && i < codes.Length ? codes[i] : LightOff;
                bool known = c == LightCyan || c == LightLight || c == LightEmber || c == LightRed;
                body.Append(known ? c : LightOff);
            }
            return Frame(body.ToString());
        }

        /// <summary>One LCD row. Glyphs (LcdGlyph) are sent as backslash escapes; other characters
        /// outside printable ASCII become '?'. Trailing spaces are dropped: the firmware pads the row.</summary>
        public static string FormatLcdRow(int row, string cells)
        {
            var body = new StringBuilder("LT,").Append(row == 0 ? '0' : '1').Append(',');
            string text = LcdGlyph.Fit(cells).TrimEnd(' ');
            foreach (char c in text)
            {
                if (c <= LcdGlyph.Target) body.Append('\\').Append((char)('0' + c));
                else if (c == LcdGlyph.Right) body.Append("\\>");
                else if (c == LcdGlyph.Left) body.Append("\\<");
                else if (c == LcdGlyph.Full) body.Append("\\#");
                else if (c == '\\') body.Append("\\\\");
                else body.Append(c >= ' ' && c <= '~' ? c : '?');
            }
            return Frame(body.ToString());
        }

        /// <summary>Appends '*' and the checksum to a message body.</summary>
        public static string Frame(string body) =>
            body + "*" + Checksum(body).ToString("X2", CultureInfo.InvariantCulture);

        public static byte Checksum(string body)
        {
            byte checksum = 0;
            foreach (char c in body) checksum ^= (byte)c;
            return checksum;
        }

        private static bool TryInt(string s, int min, int max, out int value) =>
            int.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out value)
            && value >= min && value <= max;
    }
}
