using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The cockpit's panel lights during a level, saying what the HUD says. The throttle bar beside the lever marks the
    /// speed in Light, on the same scale as the LCD's bar (cruise in the middle, so it sits beside the knob), with the
    /// recommended band in Cyan inside a throttle zone. The warning lights: ARM is lit while MASTER ARM is armed; LOCK
    /// while you hold a missile lock; MISSILE is Ember, steady while a Program holds a lock on you and flashing fast
    /// while its missile homes on you; PROX flashes Ember with the HUD's proximity warning; EMP is lit while the EMP dome
    /// lamp is. The shield has a Cyan light per cell, the last one Ember like the HUD's. Without a cockpit the frame goes
    /// nowhere.
    /// </summary>
    public sealed class CockpitLights
    {
        public const int BarLights = 8, Arm = 8, Lock = 9, Missile = 10, Prox = 11, Emp = 12, Shield = 13, ShieldLights = 3;
        private const float BlinkPeriod = 0.5f, MissileFlash = 0.2f;

        /// <summary>The big moments the throttle bar marks with a flourish over its reading.</summary>
        public enum Flourish { None, Kill, Hit, Emp, Cleared, Surge }

        private static Flourish playing;
        private static float playedAt = float.NegativeInfinity;

        /// <summary>Starts <paramref name="flourish"/> on the throttle bar now (a newer one replaces one still running).</summary>
        /// <summary>The flourish running now, if any.</summary>
        public static bool Running => Time.unscaledTime - playedAt < Length(playing);

        public static void Play(Flourish flourish)
        {
            playing = flourish;
            playedAt = Time.unscaledTime;
        }

        /// <summary>How long each flourish runs, in seconds.</summary>
        public static float Length(Flourish flourish) => flourish == Flourish.Kill ? 0.3f : flourish == Flourish.Hit ? 0.2f
            : flourish == Flourish.Emp ? 0.7f : flourish == Flourish.Cleared ? 0.9f : flourish == Flourish.Surge ? 0.4f : 0f;

        /// <summary>Paints <paramref name="flourish"/>, <paramref name="t"/> seconds in, over the bar's eight lights;
        /// false once it has run its length.</summary>
        public static bool Overlay(char[] lights, Flourish flourish, float t)
        {
            float share = Length(flourish) > 0f ? t / Length(flourish) : 1f;
            if (flourish == Flourish.None || share < 0f || share >= 1f) return false;
            for (int i = 0; i < BarLights; i++)
            {
                float fromMiddle = Mathf.Abs(i - (BarLights - 1) * 0.5f) / (BarLights * 0.5f); // 0.06 in the middle to 0.94 at the ends
                switch (flourish)
                {
                    case Flourish.Kill: // a ring of Light bursting outward from the middle
                        if (Mathf.Abs(fromMiddle - share) < 0.2f) lights[i] = ControllerProtocol.LightLight;
                        break;
                    case Flourish.Hit: // the whole bar flashes Ember
                        lights[i] = ControllerProtocol.LightEmber;
                        break;
                    case Flourish.Emp: // Cyan fills from the middle, then drains from the ends
                        if (share < 0.5f ? fromMiddle < share * 2f : fromMiddle < (1f - share) * 2f) lights[i] = ControllerProtocol.LightCyan;
                        break;
                    case Flourish.Surge: // a fast Light streak up the bar, a Cyan tail, repeated while the surge runs
                        float streak = share * (BarLights + 2) - 1f;
                        if (Mathf.Abs(i - streak) < 0.5f) lights[i] = ControllerProtocol.LightLight;
                        else if (i < streak && streak - i < 2.5f) lights[i] = ControllerProtocol.LightCyan;
                        break;
                    case Flourish.Cleared: // a Cyan chase up the bar and back, a Light head leading
                        float head = Mathf.PingPong(share * 2f, 1f) * (BarLights - 1);
                        if (Mathf.Abs(i - head) < 0.5f) lights[i] = ControllerProtocol.LightLight;
                        else if (Mathf.Abs(i - head) < 1.5f) lights[i] = ControllerProtocol.LightCyan;
                        break;
                }
            }
            return true;
        }

        /// <summary>Seconds a returned shield cell's sweep takes along the shield lights.</summary>
        public const float RefillSeconds = 0.6f;

        /// <summary>A returned cell: a Light sweep runs along the shield's lit cells, <paramref name="t"/> seconds in,
        /// so the lights fill back on rather than just reappearing. False once it's over.</summary>
        public static bool RefillSweep(char[] lights, int shield, float t)
        {
            if (t < 0f || t >= RefillSeconds) return false;
            float head = t / RefillSeconds * ShieldLights;
            for (int i = 0; i < Mathf.Min(shield, ShieldLights); i++)
                lights[Shield + i] = i <= head ? ControllerProtocol.LightLight : ControllerProtocol.LightOff;
            return true;
        }

        private readonly LevelFlow flow;
        private readonly ShipFlight flight;
        private readonly MasterArmInput master;
        private readonly LockOnWeapon locks;
        private int lastShield = -1;
        private float refilledAt = float.NegativeInfinity;

        public CockpitLights(LevelFlow flow, ShipFlight flight)
        {
            this.flow = flow;
            this.flight = flight;
            master = flight.GetComponent<MasterArmInput>();
            locks = flight.GetComponent<LockOnWeapon>();
        }

        /// <param name="band">The zone's recommended band as fractions of the bar; ignored outside a zone.</param>
        public void Show(ThrottleZone zone, Vector2 band, ProximityAlarm proximity)
        {
            ControllerService cockpit = ControllerService.Current;
            if (cockpit == null || !cockpit.State.Connected) return;
            ControllerProtocol.Lamp lamp = cockpit.EmpLamp;
            float now = Time.unscaledTime;
            bool emp = lamp == ControllerProtocol.Lamp.On
                || lamp == ControllerProtocol.Lamp.Blink && now % BlinkPeriod < BlinkPeriod / 2f;
            string frame = Frame(ThrottleGauge.SpeedFraction(flight, flight.CurrentSpeed), zone != null ? band : (Vector2?)null,
                master != null && master.Armed, locks != null && locks.State.Locks.Count > 0,
                MissileLit(ProgramMissiles.Threat(flight.transform), now), proximity.Active && proximity.Pulse, emp,
                flow.ShieldRemaining, flow.ShieldMax);
            char[] lights = frame.ToCharArray();
            if (lastShield >= 0 && flow.ShieldRemaining > lastShield) refilledAt = now;
            lastShield = flow.ShieldRemaining;
            RefillSweep(lights, flow.ShieldRemaining, now - refilledAt);
            if (!Overlay(lights, playing, now - playedAt)) playing = Flourish.None;
            cockpit.SetLights(new string(lights));
        }

        /// <summary>The MISSILE light at <paramref name="now"/>: steady for a lock, flashing fast for a missile.</summary>
        public static bool MissileLit(MissileThreat threat, float now) => threat == MissileThreat.Locked
            || threat == MissileThreat.Launched && now % MissileFlash < MissileFlash / 2f;

        /// <summary>One colour code per panel light, in wiring order (<see cref="ControllerProtocol.FormatLights"/>).</summary>
        /// <param name="speed">The speed as a fraction of the throttle bar (<see cref="ThrottleGauge"/>).</param>
        /// <param name="band">A throttle zone's band as fractions of the bar, or null outside one.</param>
        /// <param name="missile">The MISSILE light is on this frame (<see cref="MissileLit"/>).</param>
        /// <param name="proximity">The proximity warning's pulse is on this frame.</param>
        public static string Frame(float speed, Vector2? band, bool armed, bool locked, bool missile, bool proximity,
            bool emp, int shield, int shieldMax)
        {
            var lights = new char[ControllerProtocol.PanelLights];
            for (int i = 0; i < lights.Length; i++) lights[i] = ControllerProtocol.LightOff;
            if (band is Vector2 zone)
                for (int i = 0; i < BarLights; i++)
                    // The LCD's rule: a light touching the band only at its edge is outside.
                    if ((i + 1f) / BarLights > zone.x + 1e-4f && (float)i / BarLights < zone.y - 1e-4f)
                        lights[i] = ControllerProtocol.LightCyan;
            lights[Mathf.Clamp(Mathf.FloorToInt(Mathf.Clamp01(speed) * BarLights), 0, BarLights - 1)] =
                ControllerProtocol.LightLight;
            if (armed) lights[Arm] = ControllerProtocol.LightCyan;
            if (locked) lights[Lock] = ControllerProtocol.LightEmber;
            if (missile) lights[Missile] = ControllerProtocol.LightRed;
            if (proximity) lights[Prox] = ControllerProtocol.LightEmber;
            if (emp) lights[Emp] = ControllerProtocol.LightCyan;
            for (int i = 0; i < Mathf.Min(shieldMax, ShieldLights) && i < shield; i++)
                lights[Shield + i] = shield == 1 ? ControllerProtocol.LightEmber : ControllerProtocol.LightCyan;
            return new string(lights);
        }
    }
}
