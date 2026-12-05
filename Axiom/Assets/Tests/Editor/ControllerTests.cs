using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using GeometricFlight.Combat;
using GeometricFlight.Input;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class ControllerTests
    {
        // ---------- Finding the cockpit ----------

        [Test]
        public void OnlyArduinoBoardsAreProbed()
        {
            Assert.That(ControllerLink.IsArduino("VID_2341&PID_0043"), "a genuine Uno");
            Assert.That(ControllerLink.IsArduino("vid_2a03&pid_0043"), "arduino.org's");
            Assert.That(ControllerLink.IsArduino("VID_2341&PID_8036&MI_00"), "a Leonardo's serial interface");
            Assert.That(ControllerLink.IsArduino("VID_1A86&PID_7523"), Is.False, "a CH340 bridge, as printers use");
            Assert.That(ControllerLink.IsArduino("VID_0403&PID_6001"), Is.False, "an FTDI bridge");
            Assert.That(ControllerLink.IsArduino(null), Is.False);
        }

        // ---------- Protocol ----------

        [Test]
        public void ParsesValidPacketIncludingCarriageReturn()
        {
            string line = ControllerProtocol.Frame("AX,1023,0,245,1,0,512,0,0,0,0") + "\r";
            Assert.That(ControllerProtocol.TryParse(line, out ControllerPacket p), Is.True);
            Assert.That(p.StickX, Is.EqualTo(1023));
            Assert.That(p.StickY, Is.EqualTo(0));
            Assert.That(p.ThrottleRaw, Is.EqualTo(245));
            Assert.That(p.Fire, Is.True);
            Assert.That(p.Menu, Is.False);
        }

        [TestCase(0)]
        [TestCase(1023)]
        public void ParsesTheFadersWholeRange(int raw)
        {
            Assert.That(ControllerProtocol.TryParse(ControllerProtocol.Frame($"AX,512,512,{raw},0,0,512,0,0,0,0"),
                out ControllerPacket p), Is.True);
            Assert.That(p.ThrottleRaw, Is.EqualTo(raw));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void ParsesEveryFieldOfThePacket(int held)
        {
            Assert.That(ControllerProtocol.TryParse(ControllerProtocol.Frame($"AX,700,300,180,1,1,1023,1,0,{held},{1 - held}"),
                out ControllerPacket p), Is.True);
            Assert.That(p.StickX, Is.EqualTo(700));
            Assert.That(p.StickY, Is.EqualTo(300));
            Assert.That(p.ThrottleRaw, Is.EqualTo(180));
            Assert.That(p.Fire && p.Menu && p.Emp, Is.True);
            Assert.That(p.Twist, Is.EqualTo(1023));
            Assert.That(p.Armed, Is.False);
            Assert.That(p.LockHeld, Is.EqualTo(held == 1));
            Assert.That(p.RibbonHeld, Is.EqualTo(held == 0));
        }

        [TestCase("")]
        [TestCase("AX,512,512,200,0,0")]            // no checksum
        [TestCase("AX,512,512,200,0,0*00")]         // wrong checksum
        [TestCase("AX,512,512,20")]                 // truncated mid-line
        [TestCase("garbage \u0001\u0002")]
        public void RejectsMalformedLines(string line)
        {
            Assert.That(ControllerProtocol.TryParse(line, out _), Is.False);
        }

        [TestCase("AX,2000,512,200,0,0,512,0,0,0,0")] // axis out of range
        [TestCase("AX,512,512,-1,0,0,512,0,0,0,0")]   // the sonar's "no echo": the fader always reads
        [TestCase("AX,512,512,1024,0,0,512,0,0,0,0")] // throttle out of range
        [TestCase("AX,512,512,200,2,0,512,0,0,0,0")]  // button not 0/1
        [TestCase("AX,512,512,200,0")]                // missing field
        [TestCase("AX,512,512,200,0,0")]              // the retired kit packet
        [TestCase("AX,512,512,200,0,0,512,0,0")]      // the cockpit packet before LOCK
        [TestCase("AX,512,512,200,0,0,512,0,0,0")]    // the cockpit packet before RIBBON
        [TestCase("AX,512,512,200,0,0,1024,0,0,0,0")] // twist out of range
        [TestCase("AX,512,512,200,0,0,512,0,2,0,0")]  // arm not 0/1
        [TestCase("AX,512,512,200,0,0,512,0,0,2,0")]  // LOCK not 0/1
        [TestCase("AX,512,512,200,0,0,512,0,0,-1,0")]
        [TestCase("AX,512,512,200,0,0,512,0,0,0,2")]  // RIBBON not 0/1
        [TestCase("AX,512,512,200,0,0,512,0,0,0,")]   // truncated RIBBON
        [TestCase("AX,512,512,200,0,0,512,0,0,1,0,0")] // unexpected extra field
        [TestCase("BZ,440,100")]                    // wrong message type
        public void RejectsValidlyFramedButInvalidContent(string body)
        {
            Assert.That(ControllerProtocol.TryParse(ControllerProtocol.Frame(body), out _), Is.False);
        }

        [Test]
        public void ToneCommandIsFramed()
        {
            string command = ControllerProtocol.FormatTone(440, 120);
            Assert.That(command, Does.StartWith("BZ,440,120*"));
            Assert.That(command.Substring(command.Length - 2),
                Is.EqualTo(ControllerProtocol.Checksum("BZ,440,120").ToString("X2")));
        }

        [Test]
        public void ANoteFigureIsOneFramedCommandOfUpToFourNotes()
        {
            Assert.That(ControllerProtocol.FormatNotes((2093, 45), (3136, 110)),
                Is.EqualTo(ControllerProtocol.Frame("BZ,2093,45,3136,110")));
            Assert.That(ControllerProtocol.NotesBody((1, 1), (2, 2), (3, 3), (4, 4), (5, 5)), Is.EqualTo("BZ,1,1,2,2,3,3,4,4"),
                "the firmware takes four notes");
            Assert.That(ControllerProtocol.FormatTone(440, 120), Is.EqualTo(ControllerProtocol.FormatNotes((440, 120))));
        }

        [Test]
        public void EveryCockpitSoundFitsTheFirmware()
        {
            foreach (var figure in new[] { CockpitSounds.WaveIncoming, CockpitSounds.WaveCleared, CockpitSounds.ShieldHit,
                         CockpitSounds.ShieldGone, CockpitSounds.SlowZone, CockpitSounds.FastZone, CockpitSounds.Armed,
                         CockpitSounds.Safe, CockpitSounds.Refused, CockpitSounds.MissileAway, CockpitSounds.EmpBlast,
                         CockpitSounds.ThrottleLost, CockpitSounds.PaintStep(19), CockpitSounds.LockWarning,
                         CockpitSounds.MissileInbound, CockpitSounds.Kill })
            {
                Assert.That(figure.Length, Is.InRange(1, 4), "up to four notes");
                foreach (var (hz, ms) in figure)
                {
                    Assert.That(hz == 1 || (hz >= 1000 && hz <= 3200), "a rest or a note in the buzzer's loud band: " + hz);
                    Assert.That(ms, Is.InRange(1, 2000));
                }
            }
        }

        [Test]
        public void TheMissileAlarmBeatsFasterOnceTheMissileIsAway()
        {
            Assert.That(GeometricFlight.Presentation.MissileAlarm.Beat(MissileThreat.None), Is.Zero, "silent with no threat");
            Assert.That(GeometricFlight.Presentation.MissileAlarm.Beat(MissileThreat.Locked), Is.GreaterThan(0f));
            Assert.That(GeometricFlight.Presentation.MissileAlarm.Beat(MissileThreat.Launched),
                Is.LessThan(GeometricFlight.Presentation.MissileAlarm.Beat(MissileThreat.Locked)), "the missile is the urgent one");
        }

        [Test]
        public void ATapOnMenuPausesAndAHoldLooks()
        {
            Assert.That(MenuButton.Tapped(false, true, 0.15f), Is.True, "a tap pauses on release");
            Assert.That(MenuButton.Tapped(true, true, 0.15f), Is.False, "not while still held");
            Assert.That(MenuButton.Tapped(false, true, 0.6f), Is.False, "a hold never pauses");
            Assert.That(MenuButton.Looking(true, 0.1f), Is.False, "a tap doesn't look");
            Assert.That(MenuButton.Looking(true, MenuButton.HoldSeconds), Is.True, "a hold looks");
            Assert.That(MenuButton.Looking(false, 2f), Is.False, "released, it stops");
        }

        [Test]
        public void TheSkimRibbonStandsAheadOnTheWayToTheMiddle()
        {
            GeometricFlight.Core.RibbonLesson.SkimLine(new Vector3(600f, 124f, 0f), Vector3.zero, 1000f,
                out Vector3 near, out Vector3 ahead, out float length);
            Assert.That(ahead.x, Is.EqualTo(-1f).Within(1e-4f), "toward the centre");
            Assert.That(near.x, Is.EqualTo(540f).Within(1e-3f), "its near end just ahead");
            Assert.That(near.y, Is.InRange(25f, 60f), "at a flying height, even from high up");
            Assert.That(near.x - length, Is.GreaterThan(-1000f + 100f), "clear of the far wall");
            Assert.That(length, Is.GreaterThan(400f), "long enough to skim");
        }

        [Test]
        public void TheSkimLineTurnsOrSwapsSidesToKeepClearOfTheCourt()
        {
            var near = new Vector3(20000f, 500f, 20000f); // far from the scene's own pieces
            int scenery = LayerMask.GetMask("Default");
            var blocks = new List<GameObject>();
            GameObject Block(Vector3 centre, Vector3 size)
            {
                var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.hideFlags = HideFlags.DontSave;
                block.transform.position = near + centre;
                block.transform.localScale = size;
                blocks.Add(block);
                Physics.SyncTransforms();
                return block;
            }
            try
            {
                Assert.That(GeometricFlight.Core.RibbonLesson.ClearSkim(near, Vector3.forward, 400f, scenery,
                    out Vector3 ahead, out Vector3 right), "open floor");
                Assert.That(ahead, Is.EqualTo(Vector3.forward), "straight for the centre");
                Assert.That(right.x, Is.GreaterThan(0.99f), "ribbon on the right");

                Block(new Vector3(11f, 0f, 200f), new Vector3(12f, 20f, 20f)); // a shoulder in the lane and the ribbon
                Assert.That(GeometricFlight.Core.RibbonLesson.ClearSkim(near, Vector3.forward, 400f, scenery,
                    out ahead, out right));
                Assert.That(ahead, Is.EqualTo(Vector3.forward), "still straight...");
                Assert.That(right.x, Is.LessThan(-0.99f), "...with the ribbon on the left, clear of it");

                Block(new Vector3(0f, 0f, 200f), new Vector3(100f, 50f, 5f)); // a wall across the straight way
                Assert.That(GeometricFlight.Core.RibbonLesson.ClearSkim(near, Vector3.forward, 400f, scenery,
                    out ahead, out right));
                Assert.That(Vector3.Angle(ahead, Vector3.forward), Is.EqualTo(20f).Within(0.01f), "turned round the wall");

                Block(new Vector3(0f, 0f, 30f), new Vector3(400f, 50f, 5f)); // nothing clears this
                Assert.That(GeometricFlight.Core.RibbonLesson.ClearSkim(near, Vector3.forward, 400f, scenery,
                    out ahead, out right), Is.False);
                Assert.That(ahead, Is.EqualTo(Vector3.forward), "then the straight way, as before");
            }
            finally
            {
                foreach (GameObject block in blocks) Object.DestroyImmediate(block);
                Physics.SyncTransforms();
            }
        }

        [Test]
        public void TheArenaLightRevealsOnceAndBeatsOnAClear()
        {
            Assert.That(GeometricFlight.Core.ArenaLessons.Reveal(-1f), Is.Zero, "dark before release");
            Assert.That(GeometricFlight.Core.ArenaLessons.Reveal(GeometricFlight.Core.ArenaLessons.RevealSeconds * 0.5f), Is.InRange(0.3f, 0.7f));
            Assert.That(GeometricFlight.Core.ArenaLessons.Reveal(99f), Is.EqualTo(1f), "then it stays lit");
            Assert.That(GeometricFlight.Core.ArenaLessons.Beat(0f), Is.EqualTo(1f), "a clear lands at full");
            Assert.That(GeometricFlight.Core.ArenaLessons.Beat(GeometricFlight.Core.ArenaLessons.BeatSeconds), Is.Zero, "and fades");
            Assert.That(GeometricFlight.Core.ArenaLessons.Beat(-1f), Is.Zero);
        }

        [Test]
        public void RumbleCommandIsFramedAndClamped()
        {
            Assert.That(ControllerProtocol.FormatRumble(120, 0), Is.EqualTo(ControllerProtocol.Frame("RM,120,0")));
            Assert.That(ControllerProtocol.FormatRumble(400, 5000), Is.EqualTo(ControllerProtocol.Frame("RM,255,2000")));
        }

        [Test]
        public void IdleCommandIsFramed()
        {
            Assert.That(ControllerProtocol.FormatIdle(false), Is.EqualTo(ControllerProtocol.Frame("AT,0")));
            Assert.That(ControllerProtocol.FormatIdle(true), Is.EqualTo(ControllerProtocol.Frame("AT,1")));
        }

        [Test]
        public void LampCommandIsFramed()
        {
            Assert.That(ControllerProtocol.FormatLamp(ControllerProtocol.Lamp.Blink),
                Is.EqualTo(ControllerProtocol.Frame("LA,2")));
        }

        // ---------- Calibration and filtering ----------

        [Test]
        public void StickCentersWithDeadzoneAndReachesFullDeflection()
        {
            var c = new ControllerCalibration { stickCenterX = 500, stickCenterY = 530 };
            Assert.That(c.NormalizeStick(510, 520), Is.EqualTo(Vector2.zero));
            Assert.That(c.NormalizeStick(1023, 530).x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(c.NormalizeStick(0, 530).x, Is.EqualTo(-1f).Within(0.001f));
            c.invertStickY = true;
            Assert.That(c.NormalizeStick(500, 1023).y, Is.EqualTo(-1f).Within(0.001f));
        }

        [TestCase(40, 990)]
        [TestCase(990, 40)]
        public void ThrottleMapsCalibratedRangeInEitherDirection(int min, int max)
        {
            var c = new ControllerCalibration { throttleMin = min, throttleMax = max };
            Assert.That(c.ThrottleFromRaw(min), Is.EqualTo(-1f).Within(0.001f));
            Assert.That(c.ThrottleFromRaw(max), Is.EqualTo(1f).Within(0.001f));
            Assert.That(c.ThrottleFromRaw(515), Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void DefaultCalibrationPutsCruiseInTheMiddleOfTheFader()
        {
            var c = new ControllerCalibration();
            Assert.That(c.ThrottleFromRaw(0), Is.EqualTo(-1f).Within(0.001f));
            Assert.That(c.ThrottleFromRaw(511.5f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(c.ThrottleFromRaw(1023), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void SingleSpikeIsRejectedByMedian()
        {
            var c = new ControllerCalibration();
            var f = new ThrottleFilter { SmoothingTime = 0.001f };
            foreach (int raw in new[] { 500, 500, 1000, 500 }) f.Update(0.02f, true, raw, c);
            Assert.That(f.Filtered, Is.EqualTo(500f).Within(1f));
        }

        [Test]
        public void ReadsBothEndsOfTheFader()
        {
            var c = new ControllerCalibration();
            var f = new ThrottleFilter { SmoothingTime = 0.001f };
            for (int i = 0; i < 5; i++) f.Update(0.02f, true, 0, c);
            Assert.That(f.Setpoint, Is.EqualTo(-1f).Within(0.01f), "0 is a reading, not a missing one");
            for (int i = 0; i < 5; i++) f.Update(0.02f, true, 1023, c);
            Assert.That(f.Setpoint, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void PacketGapsHoldThenEaseToCruise()
        {
            var c = new ControllerCalibration();
            var f = new ThrottleFilter { SmoothingTime = 0.001f };
            for (int i = 0; i < 5; i++) f.Update(0.02f, true, 1023, c);  // full throttle
            Assert.That(f.Setpoint, Is.EqualTo(1f).Within(0.01f));
            for (int i = 0; i < 20; i++) f.Update(0.02f, false, 0, c);    // 0.4 s without packets: held
            Assert.That(f.SignalLost, Is.False);
            Assert.That(f.Setpoint, Is.EqualTo(1f).Within(0.01f));
            for (int i = 0; i < 100; i++) f.Update(0.02f, false, 0, c);   // lost: eases to cruise
            Assert.That(f.SignalLost, Is.True);
            Assert.That(f.Setpoint, Is.EqualTo(0f).Within(0.01f));
            f.Update(0.02f, true, 0, c);                                   // recovers immediately
            Assert.That(f.SignalLost, Is.False);
            Assert.That(f.Setpoint, Is.EqualTo(-1f).Within(0.01f));
        }

        // ---------- The cruise tick ----------

        [Test]
        public void CruiseTicksOnceEachTimeTheLeverComesIntoTheNotch()
        {
            const float notch = 0.08f;
            bool armed = false;
            Assert.That(GeometricFlight.UI.CockpitFeel.CruiseClick(ref armed, 0f, notch), Is.False,
                "no tick for a lever that starts at cruise");
            int ticks = 0;
            foreach (float lever in new[] { 0.5f, 0.3f, 0.05f, 0f, -0.04f, 0.06f })
                if (GeometricFlight.UI.CockpitFeel.CruiseClick(ref armed, lever, notch)) ticks++;
            Assert.That(ticks, Is.EqualTo(1), "one tick on the way in, none while it stays");
            foreach (float lever in new[] { -0.6f, -0.07f })
                if (GeometricFlight.UI.CockpitFeel.CruiseClick(ref armed, lever, notch)) ticks++;
            Assert.That(ticks, Is.EqualTo(2), "from the slow side too");
        }

        [Test]
        public void ALeverRestingOnTheNotchEdgeDoesNotChatter()
        {
            const float notch = 0.08f;
            bool armed = false;
            int ticks = 0;
            GeometricFlight.UI.CockpitFeel.CruiseClick(ref armed, 0.4f, notch);
            foreach (float lever in new[] { 0.079f, 0.081f, 0.079f, 0.09f, 0.078f, 0.1f, 0.075f })
                if (GeometricFlight.UI.CockpitFeel.CruiseClick(ref armed, lever, notch)) ticks++;
            Assert.That(ticks, Is.EqualTo(1));
        }

        // ---------- Merging with the keyboard ----------

        [Test]
        public void KeyboardPassesThroughWithoutController()
        {
            var keys = new FlightInput(Vector2.right, 0.5f, true, false);
            FlightInput merged = FlightInputMerge.Merge(keys, default);
            Assert.That(merged.Steering, Is.EqualTo(Vector2.right));
            Assert.That(merged.Throttle, Is.EqualTo(0.5f));
        }

        [Test]
        public void ControllerDrivesUnlessSteeringKeysHeld()
        {
            var controller = new ControllerState(true, Vector2.up, -0.8f, true, false, true);
            FlightInput idleKeys = FlightInputMerge.Merge(new FlightInput(Vector2.zero, 1f, true, false), controller);
            Assert.That(idleKeys.Steering, Is.EqualTo(Vector2.up));
            Assert.That(idleKeys.Throttle, Is.EqualTo(-0.8f).Within(0.0001f));
            Assert.That(idleKeys.FireHeld, Is.True, "fire from either device");
            Assert.That(idleKeys.PausePressed, Is.True, "stick button pauses");
            FlightInput heldKeys = FlightInputMerge.Merge(new FlightInput(Vector2.left, 0f, false, false), controller);
            Assert.That(heldKeys.Steering, Is.EqualTo(Vector2.left));
        }

        [Test]
        public void HardwareThrottleLossKeepsFilteredSetpointInsteadOfSwitchingToStaleKeys()
        {
            var keys = new FlightInput(Vector2.zero, 1f, false, false);
            var controller = new ControllerState(true, Vector2.up, 0.3f, false, false, false);
            FlightInput result = FlightInputMerge.Merge(keys, controller);
            Assert.That(result.Throttle, Is.EqualTo(0.3f), "ThrottleFilter owns the existing ease back to cruise.");
        }

        [Test]
        public void WithoutACockpitEveryKeyboardControlPassesThrough()
        {
            var keys = new FlightInput(Vector2.left, -0.4f, true, true, twist: -0.2f,
                lockHeld: true, empHeld: true);
            FlightInput result = FlightInputMerge.Merge(keys, default);
            Assert.That(result.Throttle, Is.EqualTo(-0.4f));
            Assert.That(result.Steering, Is.EqualTo(Vector2.left));
            Assert.That(result.Twist, Is.EqualTo(-0.2f));
            Assert.That(result.FireHeld && result.LockHeld && result.EmpHeld && result.PausePressed, Is.True);
        }

        // ---------- Link (background thread, simulated device) ----------

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        [TestCase(false, false)]
        public void LockRemainsHeldUntilBothInputsRelease(bool keyboardHeld, bool controllerHeld)
        {
            var keys = new FlightInput(Vector2.zero, 0f, false, false, lockHeld: keyboardHeld);
            var controller = new ControllerState(true, Vector2.zero, 0f, true, false, false,
                lockHeld: controllerHeld);
            Assert.That(FlightInputMerge.Merge(keys, controller).LockHeld, Is.EqualTo(keyboardHeld || controllerHeld));
        }

        [Test]
        public void LostHardwareLockCancelsEvenWhenKeyboardRemainsHeld()
        {
            var keys = new FlightInput(Vector2.right, 0.5f, true, false, lockHeld: true);
            var lost = new ControllerState(false, Vector2.zero, 0f, false, false, false, lockCancelled: true);
            FlightInput result = FlightInputMerge.Merge(keys, lost);
            Assert.That(result.LockCancelled, Is.True);
            Assert.That(result.LockHeld && result.FireHeld, Is.True);
            Assert.That(result.Steering, Is.EqualTo(Vector2.right));
            Assert.That(result.Throttle, Is.EqualTo(0.5f));
        }

        [TestCase(false, true)]
        [TestCase(true, false)]
        [TestCase(false, false)]
        public void TheCockpitsRibbonButtonLaysARibbonLikeTheKeys(bool keyboardHeld, bool controllerHeld)
        {
            var keys = new FlightInput(Vector2.zero, 0f, false, false, ribbonHeld: keyboardHeld);
            var controller = new ControllerState(true, Vector2.zero, 0f, true, false, false, ribbonHeld: controllerHeld);
            Assert.That(FlightInputMerge.Merge(keys, controller).RibbonHeld, Is.EqualTo(keyboardHeld || controllerHeld));
        }

        [Test]
        public void SimulatorEmitsCockpitRibbonPressAndRelease()
        {
            var simulator = new SimulatedLineTransport();
            simulator.SetRibbon(true);
            Assert.That(ControllerProtocol.TryParse(simulator.ReadLine(), out ControllerPacket held), Is.True);
            Assert.That(held.RibbonHeld && !held.LockHeld, Is.True);
            simulator.SetRibbon(false);
            Assert.That(ControllerProtocol.TryParse(simulator.ReadLine(), out ControllerPacket released), Is.True);
            Assert.That(released.RibbonHeld, Is.False);
        }

        [Test]
        public void SimulatorEmitsCockpitLockPressAndRelease()
        {
            var simulator = new SimulatedLineTransport();
            simulator.SetLock(true);
            Assert.That(ControllerProtocol.TryParse(simulator.ReadLine(), out ControllerPacket held), Is.True);
            Assert.That(held.LockHeld, Is.True);
            simulator.SetLock(false);
            Assert.That(ControllerProtocol.TryParse(simulator.ReadLine(), out ControllerPacket released), Is.True);
            Assert.That(released.LockHeld, Is.False);
        }

        [Test]
        public void LinkConnectsReadsRejectsGarbageAndReconnectsAfterUnplug()
        {
            var sim = new SimulatedLineTransport();
            var link = new ControllerLink(() => new ILineTransport[] { sim }) { SilenceSeconds = 0.3f, RetrySeconds = 0.1f };
            try
            {
                link.Start();
                Assert.That(WaitFor(() => link.Snapshot().State == LinkState.Connected), Is.True, "connects");

                sim.Set(1023, 0, 700, true);
                Assert.That(WaitFor(() => link.Snapshot().Packet.Fire), Is.True, "reads fresh values");

                long rejected = link.Snapshot().RejectedCount;
                sim.Inject("AX,512,512,2");
                Assert.That(WaitFor(() => link.Snapshot().RejectedCount > rejected), Is.True, "rejects a torn packet");
                Assert.That(link.Snapshot().State, Is.EqualTo(LinkState.Connected), "stays connected");

                link.Send(ControllerProtocol.FormatTone(440, 100));
                Assert.That(WaitFor(() => sim.SentLines().Length > 0), Is.True, "sends commands");

                sim.SetUnplugged(true);
                Assert.That(WaitFor(() => link.Snapshot().State == LinkState.Searching), Is.True, "detects unplug");
                sim.SetUnplugged(false);
                Assert.That(WaitFor(() => link.Snapshot().State == LinkState.Connected), Is.True, "reconnects");
            }
            finally
            {
                link.Dispose();
            }
            Assert.That(link.Snapshot().State, Is.EqualTo(LinkState.Stopped), "closes cleanly");
        }

        [Test]
        public void BusyPortIsReportedAndOtherPortsAreTried()
        {
            var sim = new SimulatedLineTransport();
            var link = new ControllerLink(() => new ILineTransport[] { new BusyTransport(), sim }) { RetrySeconds = 0.1f };
            try
            {
                link.Start();
                Assert.That(WaitFor(() => link.Snapshot().State == LinkState.Connected), Is.True);
                Assert.That(link.Snapshot().PortName, Is.EqualTo("Simulator"));
            }
            finally
            {
                link.Dispose();
            }

            var busyOnly = new ControllerLink(() => new ILineTransport[] { new BusyTransport() }) { RetrySeconds = 0.1f };
            try
            {
                busyOnly.Start();
                Assert.That(WaitFor(() => busyOnly.Snapshot().LastError != null), Is.True);
                Assert.That(busyOnly.Snapshot().LastError, Does.Contain("in use"));
                Assert.That(busyOnly.Snapshot().State, Is.EqualTo(LinkState.Searching));
            }
            finally
            {
                busyOnly.Dispose();
            }
        }

        private static bool WaitFor(System.Func<bool> condition, float seconds = 3f)
        {
            var clock = Stopwatch.StartNew();
            while (clock.Elapsed.TotalSeconds < seconds)
            {
                if (condition()) return true;
                Thread.Sleep(10);
            }
            return condition();
        }

        private sealed class BusyTransport : ILineTransport
        {
            public string Name => "COM9";
            public bool Open(out string error) { error = "COM9 is in use by another program"; return false; }
            public string ReadLine() => null;
            public void WriteLine(string line) { }
            public void Dispose() { }
        }
    }
}
