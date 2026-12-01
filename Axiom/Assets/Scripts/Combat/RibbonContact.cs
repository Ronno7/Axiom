using System;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>
    /// Checks one jet against every light ribbon after each frame's flight: crossing a ribbon, or ending the frame closer
    /// to one than the jet's own size, raises <see cref="Struck"/> and <see cref="CombatEvents.RibbonStruck"/> with the
    /// point on the ribbon (whoever owns the jet derezzes it). It also keeps the
    /// nearest ribbon and its distance, for the boost that skimming one charges. A jump of more than 100 m in a frame (a
    /// respawn) is never treated as flight.
    /// </summary>
    [DefaultExecutionOrder(20)] // after the ribbons have laid this frame's cross-sections
    [DisallowMultipleComponent]
    public sealed class RibbonContact : MonoBehaviour
    {
        private const float MaxStep = 100f;

        [Tooltip("How close to a ribbon the jet's centre may come, metres: about half its span.")]
        [SerializeField, Min(0.1f)] private float radius = 1.4f;

        private Vector3 last;
        private bool tracking;

        /// <summary>The jet touched this ribbon.</summary>
        public event Action<RibbonStrike> Struck;

        /// <summary>Off while the jet is down: nothing is checked and the track restarts.</summary>
        public bool Armed { get; set; } = true;
        /// <summary>How near a ribbon counts as touching it, metres (the ribbon lesson's Program reaches a little further).</summary>
        public float Radius { get => radius; set => radius = Mathf.Max(0.1f, value); }
        public float NearestDistance { get; private set; } = float.PositiveInfinity;
        public Ribbon NearestRibbon { get; private set; }

        private void LateUpdate()
        {
            Vector3 now = transform.position;
            NearestDistance = float.PositiveInfinity;
            NearestRibbon = null;
            if (!Armed)
            {
                tracking = false;
                return;
            }
            if (tracking && (now - last).sqrMagnitude < MaxStep * MaxStep)
            {
                foreach (Ribbon ribbon in Ribbon.All)
                {
                    if (!ribbon.Hits(last, now, radius, transform)) continue;
                    tracking = false;
                    ribbon.Nearest(now, null, out Vector3 point);
                    var strike = new RibbonStrike(ribbon, transform, point);
                    CombatEvents.Raise(strike); // first, so what shows a kill knows its cause before the derez
                    Struck?.Invoke(strike);
                    return;
                }
            }
            foreach (Ribbon ribbon in Ribbon.All)
            {
                float distance = ribbon.Nearest(now, transform, out _);
                if (distance >= NearestDistance) continue;
                NearestDistance = distance;
                NearestRibbon = ribbon;
            }
            last = now;
            tracking = true;
        }
    }
}
