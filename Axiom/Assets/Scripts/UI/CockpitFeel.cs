using GeometricFlight.Input;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// Rumble standing in for the notches a fader doesn't have: a short tick when the lever settles into cruise, and a
    /// buzz when a burst fires (<see cref="Rumble"/>), on the cockpit and a pad in use.
    /// </summary>
    public sealed class CockpitFeel
    {
        /// <summary>How far past the cruise notch the lever must go before the next tick, so a lever resting on the
        /// notch's edge doesn't chatter.</summary>
        public const float Rearm = 0.03f;

        /// <summary>The steady rumble's levels, 0 to 1: a burst, a full surge, the gun firing.</summary>
        public const float BurstBody = 0.5f, SurgeBody = 0.45f, GunBody = 0.2f;

        private readonly ShipFlight flight;
        private readonly MasterArmInput arm;
        private bool cruiseArmed;
        private bool wasBursting;

        public CockpitFeel(ShipFlight flight)
        {
            this.flight = flight;
            arm = flight.GetComponent<MasterArmInput>();
        }

        /// <summary>The steady body under the patterns: the strongest of a burst, a surge and the gun.</summary>
        public static float Body(bool bursting, float surge, bool firing) =>
            Mathf.Max(bursting ? BurstBody : 0f, SurgeBody * Mathf.Clamp01(surge), firing ? GunBody : 0f);

        /// <param name="flying">The run is playing and the player has the ship.</param>
        public void Tick(bool flying)
        {
            bool bursting = flight.Boost == BoostStatus.Active;
            if (flying)
            {
                if (CruiseClick(ref cruiseArmed, flight.CurrentInput.Throttle, flight.Tuning.cruiseSnap))
                    Rumble.Play(Rumble.Event.CruiseNotch);
                if (bursting && !wasBursting) Rumble.Play(Rumble.Event.BoostStart);
                bool firing = flight.CurrentInput.FireHeld && arm != null && arm.Armed && arm.WeaponsAvailable;
                Rumble.Hold(Body(bursting, flight.SurgeLevel, firing));
            }
            else
            {
                cruiseArmed = false;
                Rumble.Hold(0f);
            }
            wasBursting = bursting;
        }

        /// <summary>True once each time the lever (raw, -1…+1) comes into the cruise notch from clearly outside it.</summary>
        public static bool CruiseClick(ref bool armed, float lever, float notch)
        {
            float magnitude = Mathf.Abs(lever);
            if (magnitude > notch + Rearm) armed = true;
            else if (magnitude <= notch && armed)
            {
                armed = false;
                return true;
            }
            return false;
        }
    }
}
