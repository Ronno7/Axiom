namespace GeometricFlight.Core
{
    /// <summary>
    /// What the title's choice starts: the tutorial (PLAY), or the arena (ARENA): straight from the entry into the
    /// stadium for endless rounds of the lessons' waves, scored by the round reached. Kept across the scene's reloads;
    /// each button sets it.
    /// </summary>
    public static class RunMode
    {
        /// <summary>The PlayerPrefs key of the best arena round on this machine.</summary>
        public const string BestArenaKey = "axiom.bestArenaRound";

        /// <summary>The run is the arena, not the tutorial.</summary>
        public static bool Arena { get; set; }

        /// <summary>The arena round this run has reached (0 before the first).</summary>
        public static int ArenaRound { get; set; }
    }
}
