using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Presentation;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace GeometricFlight.Tests
{
    /// <summary>Plays the real opening in each display mode, each test from the title screen. Pictures of key moments go
    /// to Temp/Captures/OpeningRun for a visual check.</summary>
    [TestFixture(Display.Normal)]
    [TestFixture(Display.Crt)]
    [Timeout(300000)]
    public sealed class OpeningRunTests
    {
        public enum Display { Normal, Crt }

        /// <summary>Just short of the rail's end, where the ship is released into the arena.</summary>
        private const float NearTheRailEnd = 5900f;
        /// <summary>Inside the stadium, with over a kilometre of open floor ahead.</summary>
        private const float OpenFloor = 6700f;
        private static readonly string WaveArrivalTone = ControllerProtocol.NotesBody(CockpitSounds.WaveIncoming),
            WaveClearedTone = ControllerProtocol.NotesBody(CockpitSounds.WaveCleared);
        private static readonly string ArmedTone = ControllerProtocol.NotesBody(CockpitSounds.Armed),
            RefusedTone = ControllerProtocol.NotesBody(CockpitSounds.Refused);

        private readonly Display display;
        private OpeningDriver game;

        public OpeningRunTests(Display display) => this.display = display;

        [UnitySetUp]
        public IEnumerator LoadTheOpening()
        {
            game = new OpeningDriver(display.ToString());
            yield return game.Load(display == Display.Crt);
        }

        [UnityTearDown]
        public IEnumerator RestoreTheSettings()
        {
            game.Close();
            yield return null;
            Assert.That(game.Warnings, Is.Empty, "the console stays free of warnings");
        }

        [UnityTest]
        public IEnumerator PlayStartsAnEntryThatPausesAndHandsOverControl()
        {
            game.ClickMenu("play-button");
            yield return game.Until("the entry to reach 3 s", () => game.Entry.Elapsed > 3f, 8f);
            game.Flow.Pause();
            yield return game.Wait(0.4f);
            Assert.That(game.HudShows("pause-panel"), "the pause panel shows");
            Assert.That(Time.timeScale, Is.Zero, "time stops");
            Assert.That(game.HudShows("weapons-panel"), Is.False, "the weapons panel stands down under the menu");
            yield return game.Capture("entry-paused");
            float frozen = game.Entry.Elapsed;
            yield return game.Wait(1f);
            Assert.That(game.Entry.Elapsed, Is.EqualTo(frozen), "the entry clock stops");

            game.Flow.Resume();
            yield return game.Until("control to arrive", () => !game.Flow.EntryHeld, 15f);
            yield return game.Wait(0.3f);
            Assert.That(game.Ui.EntryReady, "the HUD is ready at control");
            Assert.That(game.HudShows("weapons-panel"), "the weapons panel is on");
            Assert.That(game.MenuShows("title-panel"), Is.False, "the title is gone");
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing));
            Assert.That(game.Flow.ElapsedTime, Is.GreaterThan(0f), "run time counts");
            yield return game.Capture("control");
        }

        [UnityTest]
        public IEnumerator TheReducedEntryReachesTheSameReadyHud()
        {
            yield return game.ReachControl();
            Assert.That(game.Ui.EntryReady, "the HUD is ready at control");
            Assert.That(game.HudShows("weapons-panel"), "the weapons panel is on");
            Assert.That(game.MenuShows("title-panel"), Is.False, "the title is gone");
            yield return game.Capture("reduced-control");
        }

        [UnityTest]
        public IEnumerator TheMenuGlidesTheViewOverAStillGridAndTheRunStartsFromThere()
        {
            MenuBackdrop backdrop = Object.FindAnyObjectByType<MenuBackdrop>();
            Transform view = Camera.main.transform;
            float startZ = view.position.z;
            Vector3 framing = backdrop.transform.position - view.position;
            yield return game.Wait(1f);
            Assert.That(view.position.z - startZ, Is.InRange(3f, 7f), "the view flies forward at about 5 m/s");
            Assert.That(Vector3.Distance(backdrop.transform.position - view.position, framing), Is.LessThan(1e-3f),
                "the constructs fly with it");

            float glided = backdrop.Travelled;
            game.ClickMenu("play-button");
            yield return game.Until("control to arrive", () => !game.Flow.EntryHeld, 15f);
            Assert.That(game.Flight.transform.position.z - glided, Is.InRange(-1f, 20f),
                "control comes where the glide left off: the course start, moved along by the glide");
        }

        [UnityTest]
        public IEnumerator FiringWhileSafeExplainsItselfAndFiresNothing()
        {
            yield return game.ReachControl();
            Assert.That(game.Authority.Armed, Is.False, "the run starts SAFE");
            int refusals = game.Tones(RefusedTone);
            game.Hands(fire: true);
            yield return game.Wait(0.3f);
            Assert.That(game.Header, Does.Contain("SAFE").Or.Contain("ARM"));
            Assert.That(game.Gun.ShotsFired, Is.Zero);
            Assert.That(game.Tones(RefusedTone), Is.GreaterThan(refusals), "a refused press sounds on the cockpit");
            yield return game.Capture("safe-refused");
        }

        [UnityTest]
        public IEnumerator ACheckpointIsQuietAndAHitSoundsTheTone()
        {
            yield return game.ReachControl();
            int tones = game.HitTones;
            game.Jump(game.FirstCheckpointZ + 5f);
            yield return game.Wait(0.6f);
            Assert.That(game.Course.CheckpointsReached, Is.GreaterThanOrEqualTo(1), "the checkpoint registers");
            Assert.That(game.HitTones, Is.EqualTo(tones), "a checkpoint isn't a hit");
            yield return game.Capture("checkpoint");

            game.Shield.ApplyHit();
            Assert.That(game.Shield.State.Current, Is.EqualTo(2), "one hit costs one segment");
            yield return game.Wait(0.1f);
            Assert.That(game.HitTones, Is.GreaterThan(tones), "the hit tone sounds");
            yield return game.Capture("hit");
        }

        [UnityTest]
        public IEnumerator DestroyedOnTheRailRebuildsAtTheCheckpoint()
        {
            yield return game.ReachControl();
            game.Jump(game.FirstCheckpointZ + 5f);
            yield return game.Wait(0.6f);
            float retryZ = game.Course.RetryZ;
            game.Shield.ApplyHit();
            yield return game.Wait(1.4f);
            game.Shield.ApplyHit();
            yield return game.Wait(1.4f);
            game.Shield.ApplyHit();
            Assert.That(game.Course.Rebuilding, "the third hit starts a rebuild");
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing), "the run goes on");
            yield return game.Wait(0.3f);
            Assert.That(game.Flight.enabled, Is.False, "the ship is gone while destroyed");
            Assert.That(game.Header, Does.Contain("SIGNAL"));
            Assert.That(game.Flow.Recovery.SignalLost, "the camera holds the crash until the cut");
            yield return game.Capture("signal-lost");

            game.Flow.Pause();
            yield return game.Wait(2.5f);
            Assert.That(game.Course.Rebuilding, "the rebuild waits during a pause");
            Assert.That(game.Flow.Recovery.SignalLost, "a pause holds the sequence where it was");
            game.Flow.Resume();
            yield return game.Until("the cut to the checkpoint", () => !game.Flow.Recovery.SignalLost, 2f);
            yield return game.Wait(0.4f);
            Assert.That(game.Flight.enabled, Is.False, "the ship stands still while it is rebuilt");
            Assert.That(game.Flight.transform.position.z, Is.EqualTo(retryZ).Within(30f), "rebuilt at the checkpoint");
            Assert.That(game.Flow.Recovery.BuildProgress, Is.GreaterThan(0f).And.LessThan(1f), "the hull is building");
            Assert.That(game.Header, Does.Not.Contain("SIGNAL"), "SIGNAL LOST clears at the cut");
            yield return game.Capture("rebuilding");

            game.Flow.Pause();
            float progress = game.Flow.Recovery.BuildProgress;
            int segments = game.Shield.State.Current;
            yield return game.Wait(1f);
            Assert.That(game.Flow.Recovery.BuildProgress, Is.EqualTo(progress), "a pause mid build holds the hull");
            Assert.That(game.Shield.State.Current, Is.EqualTo(segments), "and the shield gauge");
            game.Flow.Resume();
            yield return game.Rebuilt();
            yield return game.Wait(0.2f);
            Assert.That(game.Shield.State.Current, Is.EqualTo(3), "the shield is full");
            Assert.That(game.Shield.State.IsProtected, "control starts with hit protection");
            Assert.That(game.Flight.transform.position.z, Is.EqualTo(retryZ).Within(30f), "rebuilt at the checkpoint");
            Assert.That(game.Flight.InputLocked, Is.False, "input is back");
            yield return game.Capture("rebuilt");

            game.Shield.Destroy();
            Assert.That(game.Course.Rebuilding, "a lethal hit starts a rebuild");
            yield return game.Rebuilt();
        }

        [UnityTest]
        public IEnumerator TheRebuildReadsNoSpeedWhileTheShipStandsStill()
        {
            yield return game.ReachControl();
            game.Shield.Destroy();
            yield return game.Wait(ShipRebuild.CutSeconds + 0.5f);
            Assert.That(game.Course.Rebuilding && !game.Flight.enabled, "mid build, the hull standing still");
            Assert.That(game.HudText("throttle-speed"), Is.EqualTo("SPEED 0 M/S"), "no cruise speed while it stands still");
            yield return game.Capture("rebuild-speed");
            yield return game.Rebuilt();
            yield return game.Wait(0.2f);
            Assert.That(game.HudText("throttle-speed"), Does.Not.StartWith("SPEED 0 "), "control returns at speed");
        }

        [UnityTest]
        public IEnumerator AHitBlinksTheExhaustWithTheHull()
        {
            yield return game.ReachControl();
            var shieldDisplay = Object.FindFirstObjectByType<ShieldDisplay>();
            var hull = (Renderer[])typeof(ShieldDisplay).GetField("blinkRenderers",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).GetValue(shieldDisplay);
            Renderer jet = game.Flight.GetComponentInChildren<ThrustDisplay>().GetComponent<Renderer>();
            Assert.That(hull.Length > 0 && !jet.forceRenderingOff, "the hull and the exhaust are showing");
            var emitter = game.Flight.GetComponentInChildren<RibbonEmitterDisplay>();
            Assert.That(emitter, Is.Not.Null, "the physical ribbon seam is fitted to the aircraft");
            Assert.That(hull, Does.Contain(emitter.GetComponent<Renderer>()), "the seam blinks with the hull");
            var center = System.Array.Find(hull, part => part.name == "Shield_Segment_1");
            var second = System.Array.Find(hull, part => part.name == "Shield_Segment_2");
            var third = System.Array.Find(hull, part => part.name == "Shield_Segment_3");
            Material charged = center.sharedMaterial;

            game.Shield.ApplyHit();
            Material spent = third.sharedMaterial;
            Assert.That(spent, Is.Not.EqualTo(charged));
            Assert.That(second.sharedMaterial, Is.EqualTo(charged), "only the third plate goes dark");
            int hidden = 0, apart = 0;
            for (int frame = 0; frame < 120 && game.Shield.State.IsProtected; frame++)
            {
                yield return new WaitForEndOfFrame();
                if (!hull[0].enabled) hidden++;
                if (hull[0].enabled != !jet.forceRenderingOff) apart++;
            }
            Assert.That(hidden, Is.GreaterThan(0), "the hull blinks after a hit");
            Assert.That(apart, Is.Zero, "the exhaust blinks with it, frame for frame");
            yield return game.Until("protection to end", () => !game.Shield.State.IsProtected, 5f);
            yield return game.Wait(0.1f);
            Assert.That(hull[0].enabled && !jet.forceRenderingOff, "both show again once protection ends");
            Assert.That(game.Shield.ApplyHit(), Is.True);
            Material low = center.sharedMaterial;
            Color32 expected = AxiomPalette.MaterialColor(low, "_BaseColor", AxiomPalette.Ember);
            Assert.That((Color32)low.GetColor("_BaseColor"), Is.EqualTo(expected));
            Assert.That(second.sharedMaterial, Is.EqualTo(spent));
            Assert.That(third.sharedMaterial, Is.EqualTo(spent));
            game.Shield.Restore();
            Assert.That(center.sharedMaterial, Is.EqualTo(charged));
            Assert.That(third.sharedMaterial, Is.EqualTo(charged));
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [UnityTest]
        public IEnumerator ThePlayerLaysRibbonFromTheLitKeelSeam()
        {
            yield return game.ReachControl();
            var seam = game.Flight.GetComponentInChildren<RibbonEmitterDisplay>().GetComponent<Renderer>();
            Material standby = seam.sharedMaterial;
            yield return game.Capture("jet-rail-standby");
            var range = GeometricFlight.Dev.MasteryTest.Begin(game.Flow, game.Flight, game.Course, game.Lessons);
            Assert.That(range, Is.Not.Null);
            yield return game.Until("the range to start", () => range.Ready, 5f);
            yield return game.Wait(1f);
            var ribbon = Ribbon.All.Single(r => r.Jet == game.Flight.transform);
            var model = game.Flight.GetComponentsInChildren<Transform>(true);
            var upper = model.Single(t => t.name == "Ribbon_Seam_Upper");
            var bend = model.Single(t => t.name == "Ribbon_Seam_Bend");
            var lower = model.Single(t => t.name == "Ribbon_Seam_Lower");
            game.SetKey(Key.F);
            yield return game.Until("the player to lay two ribbon sections", () => ribbon.Samples.Count >= 2, 3f);
            yield return new WaitForEndOfFrame();
            RibbonSample live = ribbon.Samples[ribbon.Samples.Count - 1];
            Assert.That(Vector3.Distance(live.High, upper.position), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(live.Bend, bend.position), Is.LessThan(0.01f));
            Assert.That(Vector3.Distance(live.Low, lower.position), Is.LessThan(0.01f));
            Assert.That(seam.sharedMaterial, Is.Not.EqualTo(standby));
            Vector3 socketSpan = upper.position - lower.position;
            Vector3 up = game.Flight.transform.up;
            float settledSpan = (socketSpan + up * (Vector3.Dot(socketSpan, up) * 0.18f)).magnitude;
            yield return game.Until("the first section to clear the emitter",
                () => ribbon.Samples[ribbon.Samples.Count - 1].Distance >= RibbonRules.SettleDistance, 2f);
            yield return new WaitForEndOfFrame();
            RibbonSample laid = ribbon.Samples[0];
            Assert.That((laid.High - laid.Low).magnitude, Is.EqualTo(settledSpan).Within(0.003f));
            Assert.That(laid.HalfWidth.magnitude, Is.EqualTo(live.HalfWidth.magnitude).Within(0.001f));
            yield return game.Wait(0.35f);
            yield return game.Capture("jet-arena-deploying");
            game.Cockpit.Set(920, 230, 597, false, false);
            yield return game.Wait(0.9f);
            yield return game.Capture("jet-arena-turn");
            game.SetKey(null);
            yield return game.Until("the emitter to go dark", () => seam.sharedMaterial == standby, 2f);
            Assert.That(ribbon.Samples.Count, Is.GreaterThan(1), "the laid wall stays behind after release");
            game.Hands();
            game.Shield.Refill(1);
            var shieldGauge = game.Ui.GetComponent<UIDocument>().rootVisualElement.Q("shield");
            yield return game.Until("the HUD to show the last shield cell",
                () => shieldGauge.ClassListContains("shield--low"), 2f);
            // Capture the settled cells after the HUD's loss flash has faded.
            yield return game.Wait(0.5f);
            yield return new WaitForEndOfFrame();
            yield return game.Capture("jet-arena-last-cell");
        }
#endif

        [UnityTest]
        public IEnumerator FlyingThroughARingScoresItOnceAndARetryForgetsIt()
        {
            yield return game.ReachControl();
            Assert.That(game.HudText("hud-rings"), Is.EqualTo("RINGS 0/17"));
            Transform ring = GameObject.Find("Tutorial hoop 01").transform;
            yield return FlyThrough(ring);
            Assert.That(game.HudText("hud-rings"), Is.EqualTo("RINGS 1/17"));
            yield return game.Capture("ring-scored");
            yield return FlyThrough(ring);
            Assert.That(game.HudText("hud-rings"), Is.EqualTo("RINGS 1/17"), "a ring scores once");

            game.Shield.Destroy();
            yield return game.Rebuilt();
            yield return game.Wait(0.2f);
            Assert.That(game.HudText("hud-rings"), Is.EqualTo("RINGS 0/17"), "a retry forgets rings since the checkpoint");
        }

        private IEnumerator FlyThrough(Transform ring)
        {
            game.Flight.Respawn(ring.position + Vector3.back * 6f);
            yield return game.Until("the ship to pass the ring", () => game.Flight.transform.position.z > ring.position.z + 1f, 3f);
            yield return game.Wait(0.2f);
        }

        [UnityTest]
        public IEnumerator UnpluggingPausesAndTheArmingSurvivesTheReconnect()
        {
            yield return game.ReachControl();
            int arming = game.Tones(ArmedTone);
            game.Cockpit.SetArmed(true);
            yield return game.Wait(0.3f);
            Assert.That(game.Authority.Armed, "the switch arms");
            Assert.That(game.Tones(ArmedTone), Is.GreaterThan(arming), "arming answers on the cockpit");

            game.Cockpit.SetUnplugged(true);
            yield return game.Until("unplugging to pause", () => game.Flow.State == RunState.Paused, 4f);
            yield return game.Wait(0.3f);
            Assert.That(game.Flow.PauseReason, Is.EqualTo(PauseReason.ControllerLost));
            Assert.That(game.HudText("pause-notice"), Does.Contain("disconnected"));
            Assert.That(game.Authority.Armed, "arming survives on the keyboard");
            yield return game.Capture("disconnected");

            game.Cockpit.SetUnplugged(false);
            yield return game.Until("replugging to reconnect", () => ControllerService.Instance.State.Connected, 8f);
            yield return game.Wait(0.3f);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Paused), "it waits for the player");
            Assert.That(game.HudText("pause-notice"), Does.Contain("reconnected"));
            yield return game.Capture("reconnected");

            game.Flow.Resume();
            yield return game.Wait(0.3f);
            Assert.That(game.HudShows("pause-notice"), Is.False, "the notice clears");
            Assert.That(game.Authority.Armed, "still armed");
        }

        [UnityTest]
        public IEnumerator TArmsOnlyWithoutACockpitConnected()
        {
            yield return game.ReachControl();
            yield return game.PressKey(Key.T);
            Assert.That(game.Authority.Armed, Is.False, "the switch owns MASTER ARM while the cockpit is connected");

            game.Cockpit.SetUnplugged(true);
            yield return game.Until("the cockpit to drop", () => !ControllerService.Instance.State.Connected, 4f);
            yield return game.PressKey(Key.T);
            Assert.That(game.Authority.Armed, "T arms on the keyboard");
            yield return game.PressKey(Key.T);
            Assert.That(game.Authority.Armed, Is.False, "T makes safe");
        }

        [UnityTest]
        public IEnumerator AClickOnEmptySpaceLeavesPlayReadyForTheCockpit()
        {
            yield return game.Wait(0.3f);
            game.BlurMenu();
            yield return null;
            yield return game.ReachControl(); // the cockpit's FIRE presses PLAY
            Assert.That(ControllerService.Instance.FliesRun, "the cockpit flies the run");
        }

        [UnityTest]
        public IEnumerator AStartFromTheKeyboardFliesAsIfNoCockpitWerePluggedIn()
        {
            yield return game.ReachControl(cockpit: false);
            Assert.That(ControllerService.Instance.State.Connected, "the cockpit is still plugged in");
            Assert.That(ControllerService.Instance.FliesRun, Is.False, "but the keyboard pressed PLAY");
            Assert.That(TutorialCaptions.Current, Is.Not.EqualTo(TutorialCaptions.Controls.Cockpit),
                "the prompts name keys or pad buttons");

            game.Cockpit.Set(512, 512, 1023, false); // the lever at full
            yield return game.Wait(0.6f);
            Assert.That(game.Flight.Throttle, Is.LessThan(0.2f), "the cockpit's lever doesn't move the throttle");
            yield return game.PressKey(Key.T);
            Assert.That(game.Authority.Armed, "T arms with a cockpit plugged in");

            game.Cockpit.SetUnplugged(true);
            yield return game.Until("the cockpit to drop", () => !ControllerService.Instance.State.Connected, 4f);
            yield return game.Wait(0.3f);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing), "losing a cockpit nobody flies doesn't pause");
            Assert.That(game.Authority.Armed, "and the weapons stay armed");
            Assert.That(game.Cockpit.SentLines().Any(line => line.StartsWith("AT,1")),
                "the idle cockpit was handed its own lights and screen");
        }

        [UnityTest]
        public IEnumerator LosingFocusPauses()
        {
            yield return game.ReachControl();
            game.Flow.SendMessage("OnApplicationFocus", false);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Paused));
            Assert.That(game.Flow.PauseReason, Is.EqualTo(PauseReason.FocusLost));
        }

        [UnityTest]
        public IEnumerator ThePauseInputStepsOutOfSubmenusThenResumes()
        {
            yield return game.ReachControl();
            yield return game.PressMenu();
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Paused), "MENU pauses");

            game.ClickHud("pause-help-button");
            yield return game.Wait(0.3f);
            Assert.That(game.HudShows("help-panel"), "help opens");
            yield return game.Capture("pause-help");
            yield return game.PressMenu();
            AssertPausedOn("pause-panel", "help-panel");

            game.ClickHud("pause-help-button");
            yield return game.Wait(0.3f);
            game.ClickHud("help-back");
            yield return game.Wait(0.3f);
            AssertPausedOn("pause-panel", "help-panel");

            game.ClickHud("pause-options-button");
            yield return game.Wait(0.3f);
            Assert.That(game.HudShows("options-panel"), "options opens");
            yield return game.PressMenu();
            AssertPausedOn("pause-panel", "options-panel");

            game.ClickHud("pause-options-button");
            yield return game.Wait(0.3f);
            game.ClickHud("options-back");
            yield return game.Wait(0.3f);
            AssertPausedOn("pause-panel", "options-panel");
            yield return game.Capture("pause");

            yield return game.PressMenu();
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing), "MENU resumes from the pause panel");
            Assert.That(game.HudShows("pause-panel"), Is.False);

            game.Flow.Pause();
            yield return game.Wait(0.3f);
            game.ClickHud("resume-button");
            yield return game.Wait(0.3f);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing), "the resume button resumes");
        }

        [UnityTest]
        public IEnumerator EscAndBEachTakeOneStepBack()
        {
            yield return game.ReachControl();
            yield return game.PressKey(Key.Escape);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Paused), "Esc pauses, and stays paused");

            game.ClickHud("pause-help-button");
            yield return game.Wait(0.3f);
            yield return game.PressKey(Key.Escape);
            AssertPausedOn("pause-panel", "help-panel"); // Esc is the pause key and a UI cancel: still one step

            game.ClickHud("pause-options-button");
            yield return game.Wait(0.3f);
            yield return game.PressPad(GamepadButton.East);
            AssertPausedOn("pause-panel", "options-panel");

            yield return game.PressPad(GamepadButton.East);
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Playing), "B on the pause panel resumes");
            Assert.That(game.HudShows("pause-panel"), Is.False);
        }

        private void AssertPausedOn(string shown, string left)
        {
            Assert.That(game.Flow.State, Is.EqualTo(RunState.Paused), $"still paused leaving {left}");
            Assert.That(game.HudShows(shown), $"{shown} shows");
            Assert.That(game.HudShows(left), Is.False, $"{left} is gone");
        }

        [UnityTest]
        public IEnumerator PauseOptionsShowAChangeMadeOnTheTitleScreen()
        {
            Toggle onTitle = game.MenuToggle("invert-vertical");
            onTitle.value = !onTitle.value;
            yield return game.ReachControl();
            game.Flow.Pause();
            yield return game.Wait(0.3f);
            game.ClickHud("pause-options-button");
            yield return game.Wait(0.3f);
            Assert.That(game.HudToggle("invert-vertical").value, Is.EqualTo(GameSettings.InvertVertical));
        }

        [UnityTest]
        public IEnumerator TheCrtOptionChangesLiveFromThePauseMenu()
        {
            yield return game.ReachControl();
            game.Flow.Pause();
            yield return game.Wait(0.3f);
            game.ClickHud("pause-options-button");
            yield return game.Wait(0.3f);
            Toggle crt = game.HudToggle("arcade-mode");
            bool before = GameSettings.ArcadeMode;
            Assert.That(crt.value, Is.EqualTo(before), "the toggle shows the setting");
            crt.value = !before;
            yield return game.Wait(0.5f);
            Assert.That(GameSettings.ArcadeMode, Is.Not.EqualTo(before));
            yield return game.Capture("options-crt-flipped");
        }

        [UnityTest]
        public IEnumerator MainMenuFromPauseInFlightReturnsToACleanTitleScreen()
        {
            yield return game.ReachControl();
            game.Flow.Pause();
            yield return game.Wait(0.3f);
            game.ClickHud("pause-menu-button");
            yield return game.Reloaded();
            AssertCleanTitleScreen();
        }

        [UnityTest]
        public IEnumerator RestartInThePauseMenuStartsTheSameRunAgain()
        {
            yield return game.ReachControl();
            Assert.That(RunMode.Arena, Is.False, "the tutorial");
            game.Flow.Pause();
            yield return game.Wait(0.3f);
            Assert.That(game.HudShows("pause-restart-button"), "RESTART in the pause menu");
            yield return game.Capture("pause-restart");
            game.ClickHud("pause-restart-button");
            yield return game.Reloaded();
            yield return game.Until("the run to start again without the title", () => game.Flow.EntryStarted, 5f);
            Assert.That(RunMode.Arena, Is.False, "the tutorial again, not an arena run");
            Assert.That(RunMode.FlyAgain, Is.False, "the request is used once");
        }

        [UnityTest]
        public IEnumerator LeavingMidEntryReturnsToACleanTitleScreen()
        {
            game.ClickMenu("play-button");
            yield return game.Until("the entry to reach 2 s", () => game.Entry.Elapsed > 2f, 6f);
            game.Flow.Pause();
            yield return game.Wait(0.3f);
            game.ClickHud("pause-menu-button");
            yield return game.Reloaded();
            AssertCleanTitleScreen();
        }

        private void AssertCleanTitleScreen()
        {
            Assert.That(Time.timeScale, Is.EqualTo(1f), "time runs");
            Assert.That(game.MenuShows("title-panel"), "the title shows");
            Assert.That(game.Flow.EntryHeld && !game.Flow.EntryStarted, "the entry waits for PLAY");
        }

        /// <summary>The whole arena, with a death at each kind of step, on to the results and back to the title.</summary>
        [UnityTest]
        public IEnumerator TheArenaTeachesEachWeaponThroughToTheResults()
        {
            yield return game.ReachControl();
            game.Cockpit.SetArmed(true);
            yield return game.Wait(0.3f);
            yield return FreeFlight();
            yield return LockLessons();
            yield return EmpLesson();
            yield return BreatherAndFinalWave();
            yield return Results();
        }

        /// <summary>The missile lesson: a Program behind locks on (MISSILE steady on the panel and the HUD), then fires.
        /// A missile that meets no ribbon strikes, and the Program fires again; the next, met by a held ribbon, derezzes in
        /// it. Its Program is then the target, and shooting it down ends the step.</summary>
        [UnityTest]
        public IEnumerator AHeldRibbonDerezzesAProgramsMissile()
        {
            yield return ToTheMissileLesson();
            Transform jet = game.Flight.transform;
            yield return game.Until("a Program's lock", () => ProgramMissiles.Threat(jet) == MissileThreat.Locked, 8f);
            yield return game.Wait(0.2f);
            Assert.That(game.HudShows("hud-missile"), "the HUD warns of the lock");
            Assert.That(PanelLights()[CockpitLights.Missile], Is.EqualTo(ControllerProtocol.LightRed),
                "the panel's MISSILE light holds, in red");
            yield return game.Capture("missile-lock");

            ProgramMissiles launcher = Object.FindAnyObjectByType<ProgramMissiles>();
            int shield = game.Shield.State.Current;
            yield return game.Until("its missile", () => launcher.InFlight != null, 6f);
            HomingMissile first = launcher.InFlight;
            yield return game.Until("the MISSILE card", () => game.Header.Contains("MISSILE"), 3f); // after any announcement
            yield return game.Capture("missile-launch");
            yield return game.Until("the first missile to end", () => !first.gameObject.activeSelf, 12f);
            Assert.That(first.Ended, Is.EqualTo(MissileEnd.Struck), "no ribbon: it strikes");
            Assert.That(game.Shield.State.Current, Is.EqualTo(shield - 1), "one cell");
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.RibbonMissile), "and it fires again");

            game.Cockpit.SetRibbon(true);
            yield return game.Until("the next missile", () => launcher.InFlight != null, 14f);
            HomingMissile second = launcher.InFlight;
            shield = game.Shield.State.Current;
            Vector3 meeting = Vector3.zero;
            yield return game.Until("it to near the ribbon", () => !second.gameObject.activeSelf
                || Ribbon.All.Any(r => r.Nearest(second.transform.position, null, out meeting) < 30f), 10f);
            if (second.gameObject.activeSelf)
            {
                Vector3 across = Vector3.Cross(second.transform.forward, Vector3.up).normalized;
                yield return game.CaptureView("missile-closing", second.transform.position + across * 25f + Vector3.up * 6f,
                    Vector3.Lerp(second.transform.position, meeting, 0.5f));
            }
            yield return game.Until("the second missile to end", () => !second.gameObject.activeSelf, 12f);
            game.Cockpit.SetRibbon(false);
            Assert.That(second.Ended, Is.EqualTo(MissileEnd.Ribbon), "a held ribbon takes it");
            Assert.That(game.Shield.State.Current, Is.EqualTo(shield), "unharmed");
            yield return game.Until("its Program to be the target", () => game.Header.Contains("SHOOT IT DOWN"), 4f);
            yield return game.Capture("missile-derezzed");

            launcher.GetComponent<ShootableTarget>().ApplyHit(999);
            yield return game.Until("the breather", () => game.Lessons.Current == ArenaLessons.Step.Breather, 3f);
        }

        /// <summary>A first-timer who runs out of shield in the missile lesson: the jet is rebuilt in the same step, the
        /// old Program and its missile are gone, and a fresh Program locks on again.</summary>
        [UnityTest]
        public IEnumerator ALostShipStartsTheMissileLessonOver()
        {
            yield return ToTheMissileLesson();
            Transform jet = game.Flight.transform;
            yield return game.Until("its missile", () => Object.FindAnyObjectByType<ProgramMissiles>()?.InFlight != null, 14f);
            ProgramMissiles first = Object.FindAnyObjectByType<ProgramMissiles>();
            HomingMissile missile = first.InFlight;

            game.Shield.Destroy();
            Assert.That(game.Course.Rebuilding, "a lethal hit starts a rebuild");
            yield return game.Rebuilt();
            yield return game.Wait(0.2f);
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.RibbonMissile), "the step is kept");
            Assert.That(first == null, "the old Program is gone");
            Assert.That(missile == null || !missile.gameObject.activeInHierarchy, "and its missile with it");
            Assert.That(game.Shield.State.Current, Is.EqualTo(game.Shield.State.Max), "the shield is full again");
            yield return game.Until("a fresh Program's lock", () => ProgramMissiles.Threat(jet) == MissileThreat.Locked, 10f);
            Assert.That(game.HudShows("hud-missile"), "the HUD warns of the lock again");
        }

        /// <summary>Through the rail to the arena, then skipped to the missile lesson with a long straight run ahead.</summary>
        private IEnumerator ToTheMissileLesson()
        {
            yield return game.ReachControl();
            game.Cockpit.SetArmed(true);
            yield return game.Wait(0.3f);
            game.Jump(NearTheRailEnd);
            yield return game.Until("the rail to release the ship", () => game.Lessons.Current == ArenaLessons.Step.FreeFlight, 10f);
            while (game.Lessons.Current < ArenaLessons.Step.RibbonDuel) game.Lessons.SkipStep();
            game.Flight.Respawn(new Vector3(0f, 60f, OpenFloor)); // a long straight run toward the far wall
            yield return game.Wait(0.2f);
            game.Lessons.SkipStep();
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.RibbonMissile));
        }

        /// <summary>The sixteen colour codes the panel was last sent.</summary>
        private string PanelLights()
        {
            string line = game.Cockpit.SentLines().LastOrDefault(l => l.StartsWith("LI,"));
            Assert.That(line, Is.Not.Null, "the panel was sent its lights");
            return line.Substring(3, ControllerProtocol.PanelLights);
        }

        private IEnumerator FreeFlight()
        {
            game.Jump(NearTheRailEnd);
            yield return game.Until("the rail to release the ship", () => game.Lessons.Current == ArenaLessons.Step.FreeFlight, 10f);
            RailSeal seal = Object.FindAnyObjectByType<RailSeal>();
            yield return game.Until("the seal to close behind the ship", () => seal.Sealed, 5f);
            yield return game.Wait(0.3f);
            Assert.That(game.HudShows("hud-rings"), Is.False, "the rings readout goes");
            Assert.That(game.HudText("hud-targets"), Does.Contain("/13"), "the target count starts over");
            yield return game.Capture("arena-start");

            yield return game.Wait(1f);
            game.Shield.Destroy();
            Assert.That(game.Course.Rebuilding, "a free flight death starts a rebuild");
            yield return game.Rebuilt();
            yield return game.Wait(0.3f);
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.FreeFlight));
            Assert.That(game.Missiles.State.Ammo, Is.Zero, "no missiles before their lesson");
            game.SkipStepWait();
        }

        /// <summary>ARENA on the title: the entry, then straight into the stadium for rounds. Clearing a round brings the
        /// next; losing the ship ends the run on results that name the round reached.</summary>
        [UnityTest]
        public IEnumerator TheArenaModeRunsRoundsUntilTheShipIsLost()
        {
            int savedBest = PlayerPrefs.GetInt(RunMode.BestArenaKey, 0);
            string key = ArenaBoard.Waves.Key;
            string savedBoard = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            PlayerPrefs.DeleteKey(key);
            try
            {
                GameSettings.ReducedEntryAnimation = true;
                yield return game.Wait(0.5f);
                game.ClickMenu("arena-button");
                yield return game.Wait(0.2f);
                Assert.That(game.MenuShows("arena-panel"), "ARENA opens its modes");
                game.ClickMenu("waves-button");
                Assert.That(RunMode.Arena && RunMode.Mode == RunMode.ArenaMode.Waves, "WAVES chooses the waves");
                yield return game.Until("the arena", () => game.Lessons.Current == ArenaLessons.Step.Endless, 25f);
                Assert.That(RunMode.ArenaRound, Is.Zero, "the entrance's route comes before the first round");
                game.SkipStepWait(); // the route's time is up, as if flown
                yield return game.Until("round 1", () => RunMode.ArenaRound == 1, 6f);
                yield return game.Until("round 1's targets, up out of the floor", () =>
                {
                    List<ShootableTarget> up = ArenaTargets();
                    return up.Count > 0 && up.All(t => !t.BelowFloor);
                }, 20f);
                Assert.That(game.Course.Rebuilding, Is.False);
                Assert.That(ArenaTargets().All(t => t.GetComponent<EnemyTurret>() != null),
                    "WAVES' LOCK targets are turrets that fire back");
                foreach (ShootableTarget target in ArenaTargets()) target.ApplyHit(999);
                yield return game.Until("round 2", () => RunMode.ArenaRound == 2, 12f);
                Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.Endless), "the rounds go on");
                yield return game.Until("round 2's drones", () => ArenaTargets().Count > 0, 20f);
                foreach (ShootableTarget target in ArenaTargets()) target.ApplyHit(999);
                yield return game.Until("round 3", () => RunMode.ArenaRound == 3, 12f);
                yield return game.Until("round 3's machinery", () => ArenaTargets().Count > 0, 20f);
                List<ProgramPilot> jets = Object.FindObjectsByType<ProgramPilot>(FindObjectsSortMode.None)
                    .Where(p => p.name.StartsWith("Wing")).ToList();
                Assert.That(jets.Count, Is.EqualTo(1), "a Program jet joins round 3");
                Assert.That(jets[0].Tactics, Is.Not.Null, "and dogfights");
                foreach (ShootableTarget target in ArenaTargets()) target.ApplyHit(999);
                yield return game.Wait(2f);
                Assert.That(RunMode.ArenaRound, Is.EqualTo(3), "the round waits for its Program");
                jets[0].GetComponent<ShootableTarget>().ApplyHit(999);
                yield return game.Until("round 4", () => RunMode.ArenaRound == 4, 12f);

                game.Shield.Destroy();
                yield return game.Until("the run to end", () => game.Flow.State == RunState.Failed, 5f);
                Assert.That(game.Course.Rebuilding, Is.False, "a lost ship isn't rebuilt in the arena mode");
                yield return game.Until("the results", () => game.HudShows("results-panel"), 8f);
                Assert.That(game.HudText("results-title"), Is.EqualTo("ROUND 4"));
                Assert.That(game.HudText("result-targets"), Does.Not.Contain("/"), "just the kills: the skipped rail isn't counted");
                Assert.That(game.HudShows("results-board"), "the arena's board beside the results");
                var initials = game.HudFind<InitialsField>();
                Assert.That(initials, Is.Not.Null, "a run that makes the board takes the pilot's initials");
                Assert.That(ArenaBoard.Waves.Load()[initials.Place - 1].Round, Is.EqualTo(4), "saved the moment the run ended");
                yield return game.Capture("arena-results");
                initials.Turn(1);
                initials.Next();
                initials.Next();
                initials.Next();
                Assert.That(ArenaBoard.Waves.Load()[initials.Place - 1].Initials, Is.EqualTo("BAA"));
                Assert.That(game.HudShows("board-prompt"), Is.False, "named: the buttons come back");

                Assert.That(game.HudShows("again-button"), "the next pilot's turn is offered");
                game.ClickHud("again-button");
                yield return game.Reloaded();
                yield return game.Until("the arena to start again without the title", () => game.Flow.EntryStarted, 5f);
                Assert.That(RunMode.Arena, "it's the arena again");
                Assert.That(RunMode.FlyAgain, Is.False, "the request is used once");
            }
            finally
            {
                RunMode.FlyAgain = false;
                if (savedBoard == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, savedBoard);
                PlayerPrefs.SetInt(RunMode.BestArenaKey, savedBest);
                RunMode.Arena = false;
            }
        }

        [UnityTest]
        public IEnumerator FreeForAllIsEveryShipForItselfAndOnlyThePilotsKillsCount()
        {
            string key = ArenaBoard.FreeForAll.Key;
            string savedBoard = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            PlayerPrefs.DeleteKey(key);
            try
            {
                GameSettings.ReducedEntryAnimation = true;
                yield return game.Wait(0.5f);
                game.ClickMenu("arena-button");
                yield return game.Wait(0.2f);
                game.ClickMenu("ffa-button");
                Assert.That(RunMode.Match && RunMode.Mode == RunMode.ArenaMode.FreeForAll, "FREE FOR ALL chosen");
                yield return game.Until("the ship to build in the stadium", () => game.Course.Rebuilding, 8f);
                Assert.That(game.Flight.transform.position.z, Is.GreaterThan(5000f), "in the stadium, not on the rail");
                Assert.That(game.Flight.enabled, Is.False, "it builds standing still");
                yield return game.Until("the fly in", () => game.Flight.enabled, TutorialCourse.ArrivalSeconds + 1f);
                yield return game.Until("control", () => !game.Course.Rebuilding, TutorialCourse.FlyInSeconds + 1f);
                Assert.That(game.Flight.InputLocked, Is.False, "the controls are handed over");
                yield return game.Until("free for all", () => game.Lessons.Current == ArenaLessons.Step.FreeForAll, 25f);
                Assert.That(game.Lessons.Match.Running, Is.False, "the climb comes first");
                game.Lessons.SkipStep(); // the climb's time is up
                yield return game.Until("the match", () => game.Lessons.Match.Running, 5f);
                FreeForAllMatch match = game.Lessons.Match;
                Assert.That(match.Pilots.Count(p => p != null), Is.EqualTo(FreeForAllMatch.Programs), "six Programs");

                ShootableTarget mine = match.Pilots[0].GetComponent<ShootableTarget>();
                mine.LastHitByPlayer = true;
                mine.ApplyHit(999);
                ShootableTarget theirs = match.Pilots[1].GetComponent<ShootableTarget>();
                theirs.LastHitByPlayer = false;
                theirs.ApplyHit(999);
                Assert.That(match.Kills, Is.EqualTo(1), "a Program's kill is nobody's");
                Assert.That(game.Flow.TargetsDestroyed, Is.EqualTo(1));
                yield return game.Until("the fallen to be rebuilt", () => match.Pilots[0] != null && match.Pilots[1] != null,
                    FreeForAllMatch.RebuildSeconds + 2f);

                game.Lessons.SkipStep(); // the clock runs out
                yield return game.Until("the results", () => game.HudShows("results-panel"), 8f);
                Assert.That(game.HudText("results-title"), Is.EqualTo("FREE FOR ALL"));
                Assert.That(ArenaBoard.FreeForAll.Load()[0].Kills, Is.EqualTo(1), "on FREE FOR ALL's own board");
                yield return game.Capture("ffa-results");
            }
            finally
            {
                if (savedBoard == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, savedBoard);
                RunMode.Arena = false;
                RunMode.Mode = RunMode.ArenaMode.Waves;
            }
        }

        [UnityTest]
        public IEnumerator RibbonBattleIsTheMatchWithRibbonsTheOnlyWeapon()
        {
            string key = ArenaBoard.RibbonBattle.Key;
            string savedBoard = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;
            PlayerPrefs.DeleteKey(key);
            try
            {
                GameSettings.ReducedEntryAnimation = true;
                yield return game.Wait(0.5f);
                game.ClickMenu("arena-button");
                yield return game.Wait(0.2f);
                Assert.That(game.MenuShows("ribbon-button"), "the third arena mode");
                yield return game.Capture("arena-modes");
                game.ClickMenu("ribbon-button");
                Assert.That(RunMode.RibbonsOnly && RunMode.Match, "RIBBON BATTLE chosen");
                yield return game.Until("the match's climb", () => game.Lessons.Current == ArenaLessons.Step.FreeForAll, 25f);
                game.Lessons.SkipStep();
                yield return game.Until("the match", () => game.Lessons.Match.Running, 5f);
                FreeForAllMatch match = game.Lessons.Match;
                Assert.That(match.Pilots.Count(p => p != null), Is.EqualTo(FreeForAllMatch.Programs), "six Programs");
                Assert.That(match.Pilots.All(p => p == null || !p.HasGun), "no Program carries a gun");
                Assert.That(Object.FindAnyObjectByType<PlayerRibbon>().Issued, "the pilot's ribbon is issued");
                Assert.That(Object.FindAnyObjectByType<MasterArmInput>().WeaponsAvailable, Is.False,
                    "the gun, LOCK and EMP hold");
                Assert.That(game.HudText("arm-label"), Is.EqualTo("RIBBONS ONLY"));
                Assert.That(game.HudShows("store-gun"), Is.False, "no gun on the stores page");

                bool laid = false;
                yield return game.Until("a Program to lay its ribbon",
                    () => laid |= match.Pilots.Any(p => p != null && p.OwnRibbon != null && p.OwnRibbon.Laying), 20f);
                yield return game.Wait(1.5f);
                yield return game.Capture("ribbon-battle");

                ShootableTarget mine = match.Pilots.First(p => p != null).GetComponent<ShootableTarget>();
                mine.LastHitByPlayer = true; // the pilot's ribbon
                mine.ApplyHit(999);
                Assert.That(match.Kills, Is.EqualTo(1));
                game.Lessons.SkipStep(); // the clock runs out
                yield return game.Until("the results", () => game.HudShows("results-panel"), 8f);
                Assert.That(game.HudText("results-title"), Is.EqualTo("RIBBON BATTLE"));
                Assert.That(ArenaBoard.RibbonBattle.Load()[0].Kills, Is.EqualTo(1), "on RIBBON BATTLE's own board");
                yield return game.Capture("ribbon-battle-results");
            }
            finally
            {
                if (savedBoard == null) PlayerPrefs.DeleteKey(key);
                else PlayerPrefs.SetString(key, savedBoard);
                RunMode.Arena = false;
                RunMode.Mode = RunMode.ArenaMode.Waves;
            }
        }

        private static List<ShootableTarget> ArenaTargets()
        {
            var live = new List<ShootableTarget>();
            foreach (ArenaEncounter wave in Object.FindObjectsByType<ArenaEncounter>(FindObjectsSortMode.None))
                foreach (ShootableTarget target in wave.Live)
                    if (target != null && !target.IsDestroyed && target.isActiveAndEnabled) live.Add(target);
            return live;
        }

        private IEnumerator LockLessons()
        {
            yield return game.Until("the LOCK step", () => game.Lessons.Current == ArenaLessons.Step.LockSingle, 3f);
            yield return game.WaveArrives("the LOCK target");
            Assert.That(game.Missiles.State.Ammo, Is.EqualTo(4), "missiles are issued");
            yield return game.Capture("lock-arrived");

            yield return game.Wait(3f); // MISSILES ONLINE has the panel first.
            game.NearestLive().ApplyHit(999);
            yield return game.Wait(0.4f);
            Assert.That(game.Header, Does.Contain("USE MISSILES"), "a gun kill asks for missiles");
            Assert.That(game.HudText("hud-targets"), Does.StartWith("TARGETS 0/"), "a gun kill doesn't count");
            yield return game.Capture("use-missiles");
            yield return game.WaveArrives("the target to come back");
            yield return game.PaintAndLaunch();

            yield return game.Until("the LOCK pair", () => game.Lessons.Current == ArenaLessons.Step.LockPair, 12f);
            yield return game.WaveArrives("the pair");
            IReadOnlyList<ShootableTarget> pair = game.Lessons.CurrentWave.Live;
            Assert.That(pair.All(t => t.BelowFloor), "the pair arrives inside the floor");
            Assert.That(game.Flagged, Is.Not.Null, "the arrival is flagged");
            Assert.That(pair.Any(t => t.transform == game.Flagged), Is.False,
                "the flag holds on the arrival point while the pair is in the floor");
            yield return game.Until("the pair to come up", () => pair.All(t => !t.BelowFloor), 4f);
            yield return null;
            Assert.That(pair.Select(t => t.transform), Has.Member(game.Flagged), "then the flag moves onto a target");
            game.Shield.Destroy();
            Assert.That(game.Course.Rebuilding, "a mid wave death starts a rebuild");
            Assert.That(game.Lessons.CurrentWave.Live.Count, Is.Zero, "the wave stands down");
            yield return game.Rebuilt();
            yield return game.Wait(0.2f);
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.LockPair), "the step is kept");
            Assert.That(game.Missiles.State.Ammo, Is.EqualTo(4), "the bank is restocked");
            yield return game.WaveArrives("the pair to return");
            yield return game.PaintAndLaunch();
        }

        private IEnumerator EmpLesson()
        {
            yield return game.Until("the EMP step", () => game.Lessons.Current == ArenaLessons.Step.EmpGroup, 12f);
            yield return game.WaveArrives("the drones");
            Assert.That(game.Emp.State.Ready, "the EMP is issued");

            yield return game.PressEmp();
            Assert.That(game.Emp.Pulsing || !game.Emp.State.Ready, "a wasted pulse fires");
            yield return game.Until("the pulse to end", () => !game.Emp.Pulsing, 6f);
            yield return game.Wait(0.4f);
            Assert.That(game.Header, Does.Contain("RETRY"), "a retry is offered");
            yield return game.Capture("emp-retry-offer");
            yield return game.PressEmp();
            yield return game.Wait(0.3f);
            Assert.That(game.Emp.State.Ready, "the retry recharges");
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.EmpGroup), "the retry keeps the step");

            yield return game.WaveArrives("the drones to return");
            game.ChaseWave = true;
            yield return game.Until("the line to ask for the pulse", () => game.Header.StartsWith("PRESS"), 25f);
            yield return game.Capture("press-emp");
            yield return game.PressEmp();
            yield return game.Until("the crest to light the world's surfaces",
                () => Shader.GetGlobalFloat("_EmpWaveStrength") > 0.5f, 2f);
            yield return game.Wait(0.5f);
            yield return game.Capture("emp-pulse");
            yield return game.Until("the pulse to end", () => !game.Emp.Pulsing, 6f);
            yield return game.Wait(0.1f);
            Assert.That(Shader.GetGlobalFloat("_EmpWaveStrength"), Is.Zero, "the surfaces go dark once the pulse is over");
            yield return game.Until("the ribbon lesson", () => game.Lessons.Current >= ArenaLessons.Step.RibbonLay, 15f);
            game.ChaseWave = false;
            yield return game.Capture("ribbon-lesson");
            while (game.Lessons.Current < ArenaLessons.Step.Breather) game.Lessons.SkipStep(); // its own run is flown by hand
            yield return game.Wait(0.1f);
        }

        private IEnumerator BreatherAndFinalWave()
        {
            Assert.That(game.Shield.State.Current, Is.EqualTo(3), "the breather restores the shield");
            Assert.That(game.Missiles.State.Ammo, Is.EqualTo(4), "the breather restores the bank");
            game.Shield.Destroy();
            yield return game.Rebuilt();
            yield return game.Wait(0.1f);
            Assert.That(game.Emp.State.Ready, "a rebuild restocks the EMP");
            Assert.That(game.Lessons.Current, Is.EqualTo(ArenaLessons.Step.Breather), "still the breather");
            int arrivals = game.Tones(WaveArrivalTone);
            game.SkipStepWait();

            yield return game.Until("the final wave", () => game.Lessons.Current == ArenaLessons.Step.Encounter, 3f);
            yield return game.WaveArrives("the final wave to arrive");
            Assert.That(game.Tones(WaveArrivalTone), Is.GreaterThan(arrivals), "the arrival sounds on the cockpit");
            game.Shield.Destroy();
            yield return game.Rebuilt();
            yield return game.WaveArrives("the final wave to return");
            int clears = game.Tones(WaveClearedTone);
            foreach (ShootableTarget target in new List<ShootableTarget>(game.Lessons.CurrentWave.Live))
                if (target != null) target.ApplyHit(999);
            // As when a shot lands before the lessons' Update: they stop the cleared wave within the same frame.
            game.Lessons.SendMessage("Update");
            yield return game.Until("the ending", () => game.Lessons.Current == ArenaLessons.Step.Ending, 4f);
            yield return game.Wait(0.3f);
            Assert.That(game.Tones(WaveClearedTone), Is.GreaterThan(clears), "the clear sounds on the cockpit");
            Assert.That(game.Header, Does.Contain("TRAINING"));
            yield return game.Capture("ending");
        }

        private IEnumerator Results()
        {
            game.Flow.Pause();
            yield return game.Wait(1f);
            game.Flow.Resume();
            // In the stadium the match ends when the jet flies out through the open exit gate.
            GateOfLife gate = Object.FindAnyObjectByType<GateOfLife>();
            if (gate != null && gate.isActiveAndEnabled)
            {
                yield return game.Until("the exit gate to open", () => gate.IsOpen, 8f);
                yield return game.Wait(3.2f); // the door clears the opening
                game.Flight.Respawn(gate.transform.TransformPoint(0f, 0f, 10f));
                yield return null;
                yield return null;
                Assert.That(gate.InOpening && !gate.Passed, "the jet is in the opening");
                Assert.That(game.Flagged, Is.Null, "the flag no longer points back at the gate behind it");
                game.Flight.Respawn(gate.Beyond);
            }
            yield return game.Until("the results", () => game.Flow.State == RunState.Completed, 8f);
            yield return game.Wait(1.2f);
            Assert.That(game.HudShows("results-panel"), "the results show");
            Assert.That(game.HudShows("guidance-flag"), Is.False, "the gate's mark leaves with the gate behind you");
            // The closing announcement holds the line for a few seconds; once it passes, nothing is left asking for the gate.
            yield return game.Until("the closing announcement to pass", () => !game.Header.Contains("TRAINING"), 6f);
            Assert.That(game.Header, Does.Not.Contain("GATE"), "and so does its instruction");
            Assert.That(game.HudShows("hud"), Is.False, "the HUD is hidden");
            Assert.That(game.HudText("results-title"), Does.Contain("TRAINING"));
            Assert.That(game.Flow.Results.TargetsTotal, Is.EqualTo(23), "the rail's targets and the arena's");
            yield return game.Capture("results");

            game.ClickHud("results-menu-button");
            yield return game.Reloaded();
            AssertCleanTitleScreen();
            yield return game.Capture("title-after-results");
        }
    }
}
