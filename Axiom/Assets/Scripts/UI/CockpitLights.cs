using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The cockpit's panel lights during a level, saying what the HUD says. The throttle bar beside the lever marks the
    /// speed in Light, on the same scale as the LCD's bar (cruise in the middle, so it sits beside the knob), with the
    /// recommended band in Cyan inside a throttle zone. LINK is lit while the game drives the panel; SLOW or FAST inside
    /// that zone; PROX flashes Ember with the HUD's proximity warning; EMP is lit while the EMP dome lamp is; the
    /// shield has a Cyan light per cell, the last one Ember like the HUD's. Without a cockpit the frame goes nowhere.
    /// </summary>
    public sealed class CockpitLights
    {
        public const int BarLights = 8, Link = 8, Slow = 9, Fast = 10, Prox = 11, Emp = 12, Shield = 13, ShieldLights = 3;
        private const float BlinkPeriod = 0.5f;

        private readonly LevelFlow flow;
        private readonly ShipFlight flight;

        public CockpitLights(LevelFlow flow, ShipFlight flight)
        {
            this.flow = flow;
            this.flight = flight;
        }

        /// <param name="band">The zone's recommended band as fractions of the bar; ignored outside a zone.</param>
        public void Show(ThrottleZone zone, Vector2 band, ProximityAlarm proximity)
        {
            ControllerService cockpit = ControllerService.Current;
            if (cockpit == null || !cockpit.State.Connected) return;
            ControllerProtocol.Lamp lamp = cockpit.EmpLamp;
            bool emp = lamp == ControllerProtocol.Lamp.On
                || lamp == ControllerProtocol.Lamp.Blink && Time.unscaledTime % BlinkPeriod < BlinkPeriod / 2f;
            cockpit.SetLights(Frame(ThrottleGauge.SpeedFraction(flight, flight.CurrentSpeed),
                zone != null ? zone.Type : (ThrottleZone.Kind?)null, band, proximity.Active && proximity.Pulse, emp,
                flow.ShieldRemaining, flow.ShieldMax));
        }

        /// <summary>One colour code per panel light, in wiring order (<see cref="ControllerProtocol.FormatLights"/>).</summary>
        /// <param name="speed">The speed as a fraction of the throttle bar (<see cref="ThrottleGauge"/>).</param>
        /// <param name="proximity">The proximity warning's pulse is on this frame.</param>
        public static string Frame(float speed, ThrottleZone.Kind? zone, Vector2 band, bool proximity, bool emp,
            int shield, int shieldMax)
        {
            var lights = new char[ControllerProtocol.PanelLights];
            for (int i = 0; i < lights.Length; i++) lights[i] = ControllerProtocol.LightOff;
            if (zone != null)
                for (int i = 0; i < BarLights; i++)
                    // The LCD's rule: a light touching the band only at its edge is outside.
                    if ((i + 1f) / BarLights > band.x + 1e-4f && (float)i / BarLights < band.y - 1e-4f)
                        lights[i] = ControllerProtocol.LightCyan;
            lights[Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(speed) * BarLights), 0, BarLights - 1)] =
                ControllerProtocol.LightLight;
            lights[Link] = ControllerProtocol.LightCyan;
            if (zone == ThrottleZone.Kind.Slow) lights[Slow] = ControllerProtocol.LightCyan;
            if (zone == ThrottleZone.Kind.Fast) lights[Fast] = ControllerProtocol.LightCyan;
            if (proximity) lights[Prox] = ControllerProtocol.LightEmber;
            if (emp) lights[Emp] = ControllerProtocol.LightCyan;
            for (int i = 0; i < Mathf.Min(shieldMax, ShieldLights) && i < shield; i++)
                lights[Shield + i] = shield == 1 ? ControllerProtocol.LightEmber : ControllerProtocol.LightCyan;
            return new string(lights);
        }
    }
}
