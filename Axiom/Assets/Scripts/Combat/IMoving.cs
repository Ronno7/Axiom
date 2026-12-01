using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>Something that flies under its own power and can say how fast, so the gun's auto aim can lead it.</summary>
    public interface IMoving
    {
        /// <summary>World velocity, metres per second.</summary>
        Vector3 Velocity { get; }
    }
}
