using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>The game's spoken lines (the ship's computer, the stadium's announcer). A source that should be heard
    /// over the music registers here, and the music dips while one of them plays.</summary>
    public static class Voices
    {
        private static readonly List<AudioSource> sources = new List<AudioSource>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => sources.Clear();

        public static void Add(AudioSource source)
        {
            if (source != null && !sources.Contains(source)) sources.Add(source);
        }

        /// <summary>A registered voice is playing.</summary>
        public static bool Speaking
        {
            get
            {
                sources.RemoveAll(source => source == null);
                foreach (AudioSource source in sources)
                    if (source.isPlaying) return true;
                return false;
            }
        }
    }
}
