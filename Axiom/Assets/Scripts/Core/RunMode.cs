namespace GeometricFlight.Core
{
    /// <summary>
    /// What the title's choice starts: the tutorial (PLAY), or an arena mode (ARENA, then the mode): straight from the
    /// entry and the climb into the stadium. Kept across the scene's reloads; each button sets it.
    /// </summary>
    public static class RunMode
    {
        /// <summary>The arena's modes: WAVES, rounds of the lessons' waves until the ship is lost; FREE FOR ALL, the pilot
        /// and six Programs, every ship for itself, for three minutes.</summary>
        public enum ArenaMode { Waves, FreeForAll }

        /// <summary>The PlayerPrefs key of the best WAVES round on this machine.</summary>
        public const string BestArenaKey = "axiom.bestArenaRound";

        /// <summary>The run is an arena mode, not the tutorial.</summary>
        public static bool Arena { get; set; }

        /// <summary>Which arena mode, when <see cref="Arena"/>.</summary>
        public static ArenaMode Mode { get; set; }

        /// <summary>The run is FREE FOR ALL.</summary>
        public static bool FreeForAll => Arena && Mode == ArenaMode.FreeForAll;

        /// <summary>The WAVES round this run has reached (0 before the first; FREE FOR ALL's match counts as 1).</summary>
        public static int ArenaRound { get; set; }

        /// <summary>The ships FREE FOR ALL's pilot has lost this run.</summary>
        public static int ArenaLosses { get; set; }

        /// <summary>FLY AGAIN was pressed on an arena run's results: the reloaded title starts the same mode at once,
        /// flown by the cockpit if <see cref="AgainOnCockpit"/>.</summary>
        public static bool FlyAgain { get; set; }
        public static bool AgainOnCockpit { get; set; }
    }
}
