using System;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>A jet touched a ribbon: which ribbon (its <see cref="Ribbon.Jet"/> laid it), which jet it struck, and the
    /// point on the ribbon where it happened. Raised once per touch, so everything that shows it describes the same hit.</summary>
    public readonly struct RibbonStrike
    {
        public readonly Ribbon Ribbon;
        public readonly Transform Struck;
        public readonly Vector3 Point;

        public RibbonStrike(Ribbon ribbon, Transform struck, Vector3 point)
        {
            Ribbon = ribbon;
            Struck = struck;
            Point = point;
        }
    }

    /// <summary>A shot struck something: what it struck, the shot's direction of travel and where it landed. Raised just
    /// before the hit is applied, so whatever shows that hit can tell which way it came from.</summary>
    public readonly struct ShotStrike
    {
        public readonly Transform Struck;
        public readonly Vector3 Direction;
        public readonly Vector3 Point;

        public ShotStrike(Transform struck, Vector3 direction, Vector3 point)
        {
            Struck = struck;
            Direction = direction;
            Point = point;
        }
    }

    /// <summary>A shot stopped against anything, a target or a wall: where, flying which way, and whether it was hostile.</summary>
    public readonly struct ShotImpact
    {
        public readonly Vector3 Point;
        public readonly Vector3 Direction;
        public readonly bool Hostile;

        public ShotImpact(Vector3 point, Vector3 direction, bool hostile)
        {
            Point = point;
            Direction = direction;
            Hostile = hostile;
        }
    }

    /// <summary>The one feed of combat events for what shows them (the HUD kit's kill marks and sound, the rumble), so each reads
    /// the same event instead of subscribing to every source.</summary>
    public static class CombatEvents
    {
        public static event Action<RibbonStrike> RibbonStruck;
        public static event Action<ShotStrike> ShotStruck;
        /// <summary>Any shot stopping, damaging or not (the spark where it lands).</summary>
        public static event Action<ShotImpact> ShotLanded;
        /// <summary>Any target breaking, however it was destroyed.</summary>
        public static event Action<ShootableTarget> TargetBroke;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic()
        {
            RibbonStruck = null;
            ShotStruck = null;
            ShotLanded = null;
            TargetBroke = null;
        }

        internal static void Raise(RibbonStrike strike) => RibbonStruck?.Invoke(strike);
        internal static void Raise(ShotStrike strike) => ShotStruck?.Invoke(strike);
        internal static void Raise(ShotImpact impact) => ShotLanded?.Invoke(impact);
        internal static void Broke(ShootableTarget target) => TargetBroke?.Invoke(target);
    }
}
