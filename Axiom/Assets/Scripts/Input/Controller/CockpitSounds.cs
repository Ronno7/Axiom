namespace GeometricFlight.Input
{
    /// <summary>
    /// The cockpit buzzer's sounds, as short figures of up to four notes (hz, ms) that the firmware plucks: each note
    /// starts full and decays, like a chip sound. They sit between C6 and G7 (about 1-3 kHz), where the small magnetic
    /// buzzer is loud; below 1.5 kHz it barely carries. Rising figures answer, falling ones warn, two tones alarm.
    /// </summary>
    public static class CockpitSounds
    {
        /// <summary>A wave arrives: a two-tone alert, E7 and B6 twice.</summary>
        public static readonly (int hz, int ms)[] WaveIncoming = { (2637, 70), (1976, 70), (2637, 70), (1976, 90) };

        /// <summary>A wave is cleared: a rising fanfare, G6 C7 E7 G7.</summary>
        public static readonly (int hz, int ms)[] WaveCleared = { (1568, 50), (2093, 50), (2637, 50), (3136, 140) };

        /// <summary>A shield cell is lost: D7 falling to A6.</summary>
        public static readonly (int hz, int ms)[] ShieldHit = { (2349, 50), (1760, 110) };

        /// <summary>The last cell is gone: a slow fall, G6 E6 C6.</summary>
        public static readonly (int hz, int ms)[] ShieldGone = { (1568, 110), (1319, 110), (1047, 280) };

        /// <summary>Entering a slow zone (E6) or a fast one (E7).</summary>
        public static readonly (int hz, int ms)[] SlowZone = { (1319, 90) }, FastZone = { (2637, 90) };

        /// <summary>MASTER ARM: C7 up to G7 when armed, G7 down to C7 when safe.</summary>
        public static readonly (int hz, int ms)[] Armed = { (2093, 45), (3136, 110) }, Safe = { (3136, 45), (2093, 70) };

        /// <summary>A trigger pressed while SAFE: two short, dull C6 blips, unlike a hit.</summary>
        public static readonly (int hz, int ms)[] Refused = { (1047, 35), (1, 30), (1047, 35) };

        /// <summary>A missile away: a quick run up, G6 C7 E7 G7.</summary>
        public static readonly (int hz, int ms)[] MissileAway = { (1568, 30), (2093, 30), (2637, 30), (3136, 60) };

        /// <summary>The EMP's blast: a fast fall, the rumble motor carrying the low end.</summary>
        public static readonly (int hz, int ms)[] EmpBlast = { (3136, 50), (2349, 50), (1568, 60), (1047, 320) };

        /// <summary>A target derezzed by your fire: G7 down to D7 and back up, bright and quick.</summary>
        public static readonly (int hz, int ms)[] Kill = { (3136, 40), (2349, 40), (3136, 110) };

        /// <summary>A Program building its lock on the ship: C7 then G7, a warble repeated slowly.</summary>
        public static readonly (int hz, int ms)[] LockWarning = { (2093, 70), (1, 30), (3136, 70) };

        /// <summary>A Program's missile homing on the ship: one sharp G7, repeated fast.</summary>
        public static readonly (int hz, int ms)[] MissileInbound = { (3136, 60) };

        /// <summary>The throttle lever's signal is lost: A6 falling to D6.</summary>
        public static readonly (int hz, int ms)[] ThrottleLost = { (1760, 120), (1175, 220) };

        /// <summary>Each step of painting a lock, climbing from E6 by about a semitone and a half a step.</summary>
        public static (int hz, int ms)[] PaintStep(int step) => new[] { (1319 + System.Math.Max(0, step) * 90, 55) };
    }
}
