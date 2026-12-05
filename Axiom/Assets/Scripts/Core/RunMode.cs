namespace GeometricFlight.Core
{
    /// <summary>
    /// What the title's choice starts: the tutorial (PLAY), or an arena mode (ARENA, then the mode): straight from the
    /// entry and the climb into the stadium. Kept across the scene's reloads; each button sets it.
    /// </summary>
    public static class RunMode
    {
        /// <summary>The arena's modes: WAVES, rounds of the lessons' waves until the ship is lost; FREE FOR ALL, the pilot
        /// and six Programs, every ship for itself, for three minutes; RIBBON BATTLE, the same match with ribbons the only
        /// weapon.</summary>
        public enum ArenaMode { Waves, FreeForAll, RibbonBattle }

        /// <summary>A mode's name as the screens show it.</summary>
        public static string Name(ArenaMode mode) =>
            mode == ArenaMode.FreeForAll ? "FREE FOR ALL" : mode == ArenaMode.RibbonBattle ? "RIBBON BATTLE" : "WAVES";

        /// <summary>The PlayerPrefs key of the best WAVES round on this machine.</summary>
        public const string BestArenaKey = "axiom.bestArenaRound";

        /// <summary>The run is an arena mode, not the tutorial.</summary>
        public static bool Arena { get; set; }

        /// <summary>Which arena mode, when <see cref="Arena"/>.</summary>
        public static ArenaMode Mode { get; set; }

        /// <summary>The run is a match against six Programs: FREE FOR ALL or RIBBON BATTLE.</summary>
        public static bool Match => Arena && Mode != ArenaMode.Waves;

        /// <summary>The run is RIBBON BATTLE: ribbons are the only weapon, the pilot's and the Programs'.</summary>
        public static bool RibbonsOnly => Arena && Mode == ArenaMode.RibbonBattle;

        /// <summary>The WAVES round this run has reached (0 before the first; FREE FOR ALL's match counts as 1).</summary>
        public static int ArenaRound { get; set; }

        /// <summary>The ships FREE FOR ALL's pilot has lost this run.</summary>
        public static int ArenaLosses { get; set; }

        /// <summary>FLY AGAIN (an arena run's results) or RESTART (the pause menu) was pressed: the reloaded title starts
        /// the same kind of run at once, flown by the cockpit if <see cref="AgainOnCockpit"/>.</summary>
        public static bool FlyAgain { get; set; }
        public static bool AgainOnCockpit { get; set; }
    }
}
