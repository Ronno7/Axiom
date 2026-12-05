using System;
using GeometricFlight.Core;
using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>The cockpit's calibrated state for the current frame.</summary>
    /// <summary>The cockpit's MENU button: a tap (released within <see cref="HoldSeconds"/>) pauses; held longer, it looks.
    /// The pause comes on release, so a hold never pauses.</summary>
    public static class MenuButton
    {
        public const float HoldSeconds = 0.3f;

        /// <summary>Released this frame after a press shorter than a hold.</summary>
        public static bool Tapped(bool down, bool wasDown, float heldFor) => !down && wasDown && heldFor < HoldSeconds;

        /// <summary>Held for a hold or longer.</summary>
        public static bool Looking(bool down, float heldFor) => down && heldFor >= HoldSeconds;
    }

    public readonly struct ControllerState
    {
        public readonly bool Connected;
        public readonly Vector2 Stick;
        /// <summary>Throttle setpoint, -1 (minimum) to +1 (maximum). Eases to 0 if its readings stop.</summary>
        public readonly float Throttle;
        public readonly bool ThrottleValid;
        public readonly bool Fire;
        /// <summary>MENU press edge (used as pause).</summary>
        public readonly bool MenuPressed;
        /// <summary>MENU held past a tap: the view looks at the target, or back over the tail, until it's let go.</summary>
        public readonly bool MenuLook;
        /// <summary>Stick twist, -1 to +1.</summary>
        public readonly float Twist;
        public readonly bool LockHeld, EmpHeld, RibbonHeld;
        /// <summary>The MASTER ARM switch's physical position.</summary>
        public readonly bool Armed;
        /// <summary>One frame when a held hardware LOCK is lost with the link or packet capability.</summary>
        public readonly bool LockCancelled;

        public ControllerState(bool connected, Vector2 stick, float throttle, bool throttleValid, bool fire,
            bool menuPressed, float twist = 0f, bool lockHeld = false, bool lockCancelled = false,
            bool empHeld = false, bool armed = false, bool ribbonHeld = false, bool menuLook = false)
        {
            MenuLook = menuLook;
            RibbonHeld = ribbonHeld;
            Twist = twist;
            Connected = connected;
            Stick = stick;
            Throttle = throttle;
            ThrottleValid = throttleValid;
            Fire = fire;
            MenuPressed = menuPressed;
            LockHeld = lockHeld;
            EmpHeld = empHeld;
            LockCancelled = lockCancelled;
            Armed = armed;
        }
    }

    /// <summary>
    /// One controller connection for the whole session: the serial port must outlive scene loads,
    /// and menus and levels share it, so this is the project's single persistent service.
    /// Created on first use. Converts raw packets to a calibrated ControllerState each frame on
    /// the main thread and raises Connected/Disconnected there.
    /// </summary>
    [DefaultExecutionOrder(-50)] // Before the flight reads input.
    [DisallowMultipleComponent]
    public sealed class ControllerService : MonoBehaviour
    {
        private const string PortKey = GameSettings.ControllerPortKey;
        private static ControllerService instance;

        public static ControllerService Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("ControllerService");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<ControllerService>();
                }
                return instance;
            }
        }

        /// <summary>The service if it exists; never creates one (safe during teardown).</summary>
        public static ControllerService Current => instance;

        public event Action Connected;
        public event Action Disconnected;
        public ControllerState State { get; private set; }

        /// <summary>The cockpit flies the current run: its FIRE pressed PLAY. A run started from a pad, the keyboard or
        /// the mouse is flown as if no cockpit were plugged in, and the cockpit stays dark and quiet through it; the
        /// menus answer the cockpit either way.</summary>
        public bool FliesRun { get; private set; }

        /// <summary>The cockpit as a run's flight sees it: <see cref="State"/> while it flies the run, unplugged
        /// otherwise.</summary>
        public ControllerState Flight => FliesRun ? State : default;

        /// <summary>A run begins: <paramref name="cockpit"/> when the cockpit's FIRE pressed PLAY.</summary>
        public void BeginRun(bool cockpit)
        {
            if (!cockpit) EndRun();
            FliesRun = cockpit;
        }

        /// <summary>Back on the title, nothing flies yet: the cockpit plays its own idle lights until the next PLAY
        /// chooses, and the next flight's first panel frame always goes out.</summary>
        public void EndRun()
        {
            FliesRun = false;
            idleSentAt = double.NegativeInfinity;
            lights = null;
            if (!State.Connected || link == null) return;
            link.Send(ControllerProtocol.FormatLamp(ControllerProtocol.Lamp.Off));
            empLamp = ControllerProtocol.Lamp.Off;
        }
        public LinkSnapshot Link { get; private set; }
        /// <summary>The cockpit calibrates itself (its firmware sends every axis as 0-1023 with the centre at 512), so
        /// the defaults hold.</summary>
        public ControllerCalibration Calibration { get; } = new ControllerCalibration();
        public ThrottleFilter Throttle { get; } = new ThrottleFilter();
        /// <summary>The controller's LCD. Screens call Display.Show every frame while they are active.</summary>
        public ControllerDisplay Display { get; } = new ControllerDisplay();
        /// <summary>Non-null while the simulated controller replaces serial ports.</summary>
        public SimulatedLineTransport Simulator { get; private set; }

        private ControllerLink link;
        private long lastPacketCount = -1;
        private bool wasConnected;
        private bool wasThrottleLost;
        private bool previousMenu;
        private float menuDownAt;
        private ControllerProtocol.Lamp? empLamp;
        private bool empNeedsRelease = true;
        private string lights;
        private float lightsSentAt;
        /// <summary>The light frame is sent again this often even unchanged, like the LCD's keepalive.</summary>
        private const float LightsKeepAlive = 1f;
        private const double IdleKeepAlive = 1.0;
        private double idleSentAt = double.NegativeInfinity;
        private bool idleOwnScreen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => instance = null;

        private void Awake()
        {
            if (instance != null && instance != this)
            {
                Destroy(gameObject);
                return;
            }
            instance = this;
            StartLink(null);
        }

        private void OnDestroy()
        {
            link?.Dispose();
            if (instance == this) instance = null;
        }

        private void OnApplicationQuit() => link?.Dispose();

        /// <summary>Swaps serial scanning for an in-memory simulated controller, or back (false).</summary>
        public void UseSimulator(bool enabled) => StartLink(enabled ? new SimulatedLineTransport() : null);

        /// <summary>Applies the Options setting: starts the serial search or closes the port.</summary>
        public void RefreshLink()
        {
            if (Simulator == null) StartLink(null);
        }

        /// <summary>Sends Options' buzzer volume (also on every connect, since the firmware starts at its own).</summary>
        public void SendBuzzerVolume()
        {
            if (State.Connected && link != null)
                link.Send(ControllerProtocol.FormatVolume(Mathf.RoundToInt(GameSettings.BuzzerVolume * 100f)));
        }

        /// <summary>A short note at the volume just chosen, for Options, whether or not the cockpit flies a run.</summary>
        public void PreviewBuzzer()
        {
            if (State.Connected && link != null && GameSettings.BuzzerEnabled)
                link.Send(ControllerProtocol.FormatNotes(CockpitSounds.Armed));
        }

        /// <summary>Buzzer tone, if the cockpit flies the run and the buzzer is enabled in Options.</summary>
        public void PlayTone(int hz, int milliseconds) => PlayNotes((hz, milliseconds));

        /// <summary>A buzzer figure (<see cref="CockpitSounds"/>), under the same conditions as a tone.</summary>
        public void PlayNotes(params (int hz, int ms)[] notes)
        {
            if (FliesRun && GameSettings.BuzzerEnabled && link != null) link.Send(ControllerProtocol.FormatNotes(notes));
        }

        public void SetEmpLamp(ControllerProtocol.Lamp mode)
        {
            if (!Flight.Connected || empLamp == mode) return;
            link?.Send(ControllerProtocol.FormatLamp(mode));
            empLamp = mode;
        }

        /// <summary>What the EMP dome lamp was last told, so the panel's EMP window can agree with it.</summary>
        public ControllerProtocol.Lamp EmpLamp => empLamp ?? ControllerProtocol.Lamp.Off;

        /// <summary>Every panel light (<see cref="ControllerProtocol.FormatLights"/>); sent when it changes and kept
        /// alive once a second.</summary>
        public void SetLights(string codes)
        {
            if (!State.Connected || link == null) return;
            float now = Time.unscaledTime;
            if (codes == lights && now - lightsSentAt < LightsKeepAlive) return;
            link.Send(ControllerProtocol.FormatLights(codes));
            lights = codes;
            lightsSentAt = now;
        }

        public void PulseRumble(int level, int milliseconds)
        {
            if (FliesRun) link?.Send(ControllerProtocol.FormatRumble(level, milliseconds));
        }

        /// <summary>The motor's steady level, 0 to stop (a pattern's pulse rides on top of it). The firmware drops it
        /// 1.5 s after the last one, so <see cref="Rumble.Hold"/> resends it.</summary>
        public void HoldRumble(int level)
        {
            if (FliesRun) link?.Send(ControllerProtocol.FormatRumble(level, 0));
        }

        private void StartLink(SimulatedLineTransport simulator)
        {
            link?.Dispose();
            link = null;
            Simulator = simulator;
            Throttle.Reset();
            lastPacketCount = -1;
            string preferredPort = PlayerPrefs.GetString(PortKey, "");
            if (simulator != null) link = new ControllerLink(() => new ILineTransport[] { simulator });
            else if (GameSettings.CockpitEnabled) link = new ControllerLink(() => ControllerLink.SerialCandidates(preferredPort));
            link?.Start();
        }

        private void Update()
        {
            LinkSnapshot snapshot = link != null ? link.Snapshot() : default;
            Link = snapshot;
            bool connected = snapshot.State == LinkState.Connected;
            bool fresh = connected && snapshot.PacketCount != lastPacketCount;
            lastPacketCount = snapshot.PacketCount;

            // Unscaled: menus run while gameplay time is paused.
            Throttle.Update(Time.unscaledDeltaTime, fresh, snapshot.Packet.ThrottleRaw, Calibration);

            ControllerPacket p = snapshot.Packet;
            if (!connected || !wasConnected) empNeedsRelease = true;
            if (connected && !p.Emp) empNeedsRelease = false;
            bool menu = connected && p.Menu;
            float now = Time.unscaledTime;
            if (menu && !previousMenu) menuDownAt = now;
            bool menuTap = MenuButton.Tapped(menu, previousMenu, now - menuDownAt);
            bool menuLook = MenuButton.Looking(menu, now - menuDownAt);
            bool lockCancelled = State.LockHeld && !connected;
            State = new ControllerState(connected,
                connected ? Calibration.NormalizeStick(p.StickX, p.StickY) : Vector2.zero,
                Throttle.Setpoint, connected && !Throttle.SignalLost, connected && p.Fire,
                menuTap,
                connected ? Calibration.NormalizeTwist(p.Twist) : 0f,
                connected && p.LockHeld, lockCancelled,
                connected && p.Emp && !empNeedsRelease,
                connected && p.Armed,
                connected && p.RibbonHeld, menuLook);
            previousMenu = menu;

            if (connected != wasConnected)
            {
                wasConnected = connected;
                empLamp = null;
                lights = null;
                idleSentAt = double.NegativeInfinity;
                if (connected)
                {
                    if (Simulator == null) PlayerPrefs.SetString(PortKey, snapshot.PortName);
                    Display.Invalidate();
                    Display.Flash(LcdGlyph.Center("LINK ESTABLISHED"), LcdGlyph.Center(snapshot.PortName),
                        Time.unscaledTimeAsDouble + 1.5);
                    SendBuzzerVolume();
                    Connected?.Invoke();
                }
                else Disconnected?.Invoke();
            }

            bool throttleLost = connected && Throttle.SignalLost;
            if (throttleLost && !wasThrottleLost) PlayNotes(CockpitSounds.ThrottleLost);
            wasThrottleLost = throttleLost;
        }

        // LateUpdate, so every screen has called Display.Show for this frame.
        private void LateUpdate()
        {
            if (!State.Connected) return;
            double now = Time.unscaledTimeAsDouble;
            string row = Display.Next(now);
            if (row != null) link.Send(row);
            if (!FliesRun) SendIdle(now);
        }

        /// <summary>While the cockpit isn't flying it plays its own idle lights, and draws its own LCD screen when no
        /// game screen shows one. Resent every IdleKeepAlive, and at once when the screen changes hands.</summary>
        private void SendIdle(double now)
        {
            bool ownScreen = !Display.ScreenActive;
            if (ownScreen == idleOwnScreen && now - idleSentAt < IdleKeepAlive) return;
            link.Send(ControllerProtocol.FormatIdle(ownScreen));
            idleOwnScreen = ownScreen;
            idleSentAt = now;
        }
    }
}
