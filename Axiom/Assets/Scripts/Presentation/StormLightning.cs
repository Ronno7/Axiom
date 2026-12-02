using System;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Lightning in the clouds over the city, in a pattern rather than at random: every so often a strike, each one of a
    /// few fixed bursts of two or three pulses. Its brightness, 0 to 1, goes to every shader as <c>_StormFlash</c> (the
    /// haze lifts toward pale light by it; a roof, a cloud deck or a skyline can brighten by it too), and each strike
    /// says when its thunder would be heard, for a sound to follow. Runs once the jet has left the rail, so the tutorial's
    /// passage stays calm.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StormLightning : MonoBehaviour
    {
        public static readonly int FlashId = Shader.PropertyToID("_StormFlash");

        /// <summary>One pulse of a burst: when it starts after the strike, how long it holds, how bright.</summary>
        private readonly struct Pulse
        {
            public readonly float Start, Hold, Peak;
            public Pulse(float start, float hold, float peak) { Start = start; Hold = hold; Peak = peak; }
        }

        // The patterns: a double, a long flicker, a triple. Each pulse fades over Tail seconds once it ends.
        private static readonly Pulse[][] Bursts =
        {
            new[] { new Pulse(0f, 0.06f, 1f), new Pulse(0.13f, 0.08f, 0.8f) },
            new[] { new Pulse(0f, 0.05f, 0.7f), new Pulse(0.07f, 0.05f, 1f), new Pulse(0.14f, 0.18f, 0.85f) },
            new[] { new Pulse(0f, 0.05f, 0.9f), new Pulse(0.11f, 0.05f, 0.7f), new Pulse(0.26f, 0.07f, 1f) },
        };
        private const float Tail = 0.35f;

        [Tooltip("Seconds between strikes, from and to.")]
        [SerializeField] private Vector2 interval = new Vector2(9f, 16f);
        [Tooltip("Seconds from a strike to its thunder, from and to (the storm's distance).")]
        [SerializeField] private Vector2 thunderDelay = new Vector2(1.5f, 3f);
        [SerializeField] private int seed = 7;
        [SerializeField, Range(0f, 1f)] private float strength = 1f;

        private System.Random random;
        private ShipFlight ship;
        private float nextStrike = -1f, struckAt = -1f;
        private int burst;

        /// <summary>A strike: seconds until its thunder would be heard.</summary>
        public event Action<float> Thunder;

        /// <summary>The flash right now, 0 to 1.</summary>
        public float Flash { get; private set; }

        private void OnEnable() => random = new System.Random(seed);

        private void OnDisable() => Shader.SetGlobalFloat(FlashId, Flash = 0f);

        private void Update()
        {
            if (ship == null) ship = FindAnyObjectByType<ShipFlight>();
            if (ship == null || !ship.RailReleased)
            {
                nextStrike = -1f;
                if (Flash != 0f) Shader.SetGlobalFloat(FlashId, Flash = 0f);
                return;
            }
            float now = Time.time;
            if (nextStrike < 0f) nextStrike = now + Range(interval) * 0.5f; // the first comes a little sooner
            if (now >= nextStrike)
            {
                struckAt = now;
                burst = random.Next(Bursts.Length);
                nextStrike = now + Range(interval);
                Thunder?.Invoke(Range(thunderDelay));
            }
            Flash = struckAt < 0f ? 0f : Brightness(burst, now - struckAt) * strength;
            Shader.SetGlobalFloat(FlashId, Flash);
        }

        /// <summary>Burst <paramref name="pattern"/>'s brightness <paramref name="t"/> seconds after its strike: each pulse
        /// holds its peak, then fades over the tail; the brightest pulse at the moment counts.</summary>
        public static float Brightness(int pattern, float t)
        {
            if (t < 0f) return 0f;
            float bright = 0f;
            foreach (Pulse pulse in Bursts[Mathf.Clamp(pattern, 0, Bursts.Length - 1)])
            {
                float since = t - pulse.Start;
                if (since < 0f) continue;
                float level = since <= pulse.Hold ? 1f : 1f - Mathf.Clamp01((since - pulse.Hold) / Tail);
                bright = Mathf.Max(bright, pulse.Peak * level * level);
            }
            return bright;
        }

        public static int Patterns => Bursts.Length;

        private float Range(Vector2 span) => Mathf.Lerp(span.x, span.y, (float)random.NextDouble());
    }
}
