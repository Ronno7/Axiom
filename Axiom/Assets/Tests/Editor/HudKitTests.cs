using GeometricFlight.Player;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The HUD kit's rules, the target view and the reworked aiming.</summary>
    public sealed class HudKitTests
    {
        [Test]
        public void AftMeansWithinTwentyDegreesOfTheTail()
        {
            Assert.That(HudRules.Aft(Vector3.forward, new Vector3(-18f, 11f, -70f)), "the pursuer in the mockup");
            Assert.That(HudRules.Aft(Vector3.forward, new Vector3(40f, 0f, -70f)), Is.False, "30 degrees off the tail");
            Assert.That(HudRules.Aft(Vector3.forward, Vector3.forward * 50f), Is.False, "ahead");
        }

        [Test]
        public void AftHoldsUntilTheTargetIsClearlyOff()
        {
            var target = new Vector3(Mathf.Tan(23f * Mathf.Deg2Rad) * 70f, 0f, -70f); // 23 degrees off the tail
            Assert.That(HudRules.Aft(Vector3.forward, target), Is.False, "not yet astern");
            Assert.That(HudRules.Aft(Vector3.forward, target, wasAft: true), "already astern: it stays");
        }

        [Test]
        public void TheGunCrossSitsAtTheTargetsDistance()
        {
            Assert.That(HudRules.CrossDepth(90f), Is.EqualTo(90f), "on the firing line where the target is");
            Assert.That(HudRules.CrossDepth(10f), Is.EqualTo(HudRules.CrossNear), "never right on the nose");
            Assert.That(HudRules.CrossDepth(900f), Is.EqualTo(HudRules.CrossFar), "never past the guns' reach");
            Assert.That(HudRules.CrossDepth(-50f), Is.EqualTo(HudRules.CrossIdle), "a target behind: the usual depth");
        }

        [Test]
        public void TheRadarIsHeadingUpAndGivesNearThingsRoom()
        {
            Vector2 behind = HudRules.RadarPoint(new Vector3(0f, 0f, -70f), Vector3.forward, out bool beyond);
            Assert.That(beyond, Is.False);
            Assert.That(behind.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(behind.y, Is.LessThan(0f), "behind you is below the centre");
            Assert.That(-behind.y, Is.GreaterThan(70f / HudRules.RadarReach), "near things get more room than a linear scale");
            Vector2 right = HudRules.RadarPoint(new Vector3(0f, 0f, 50f), Vector3.right, out _);
            Assert.That(right.x, Is.LessThan(0f), "heading east, something north is to your left");
            HudRules.RadarPoint(new Vector3(400f, 0f, 0f), Vector3.forward, out bool far);
            Assert.That(far, "beyond reach it goes to the rim");
        }

        [Test]
        public void TheRadarStaysLevelWhileTheJetClimbs()
        {
            Vector3 climbing = new Vector3(0f, 0.8f, 0.6f);
            Vector2 ahead = HudRules.RadarPoint(new Vector3(0f, 30f, 60f), climbing, out _);
            Assert.That(ahead.x, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(ahead.y, Is.GreaterThan(0f), "still straight ahead on the disc");
        }

        [Test]
        public void AnIdleRunReturnsToTheTitleButTheTitleAndThePauseWait()
        {
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(false, false, false, true, 46f), Is.True, "results left alone");
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(false, false, false, false, 60f), Is.False, "a minute in flight is fine");
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(false, false, false, false, 91f), Is.True, "but not a minute and a half");
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(true, false, false, true, 999f), Is.False, "the title is already home");
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(false, true, false, false, 999f), Is.False, "nor during the entry");
            Assert.That(GeometricFlight.Core.IdleReturn.ShouldReturn(false, false, true, true, 999f), Is.False, "a paused run waits");
        }

        [Test]
        public void ThePressSwitchesTheTargetViewOnAndOff()
        {
            Assert.That(ChaseCamera.TargetViewOn(false, true, true, -1f, 0.8f), Is.True, "a press switches it on");
            Assert.That(ChaseCamera.TargetViewOn(true, false, true, -1f, 0.8f), Is.True, "it stays on without holding");
            Assert.That(ChaseCamera.TargetViewOn(true, true, true, -1f, 0.8f), Is.False, "another press switches it off");
            Assert.That(ChaseCamera.TargetViewOn(true, false, false, -1f, 0.8f), Is.False, "off on the rail or when the ship is down");
        }

        [Test]
        public void TheTargetViewLetsGoABeatAfterItsTargetDerezzes()
        {
            Assert.That(ChaseCamera.TargetViewOn(true, false, true, 0.3f, 0.8f), Is.True, "holding on the derez");
            Assert.That(ChaseCamera.TargetViewOn(true, false, true, 0.8f, 0.8f), Is.False, "then back to the chase view");
        }

        [Test]
        public void AnOffScreenMarkSitsOnTheEdgeInItsDirection()
        {
            var area = new Rect(0f, 0f, 100f, 50f);
            Assert.That(HudRules.EdgePoint(area, Vector2.right), Is.EqualTo(new Vector2(100f, 25f)));
            Assert.That(HudRules.EdgePoint(area, Vector2.up), Is.EqualTo(new Vector2(50f, 50f)), "screen y runs down");
            Vector2 corner = HudRules.EdgePoint(area, new Vector2(1f, 1f).normalized);
            Assert.That(corner.x, Is.EqualTo(75f).Within(1e-3f));
            Assert.That(corner.y, Is.EqualTo(50f).Within(1e-3f));
        }

        [Test]
        public void TheTargetViewTurnsAtALimitedRateAndKeepsItsSide()
        {
            Vector3 start = ChaseCamera.TrackDirection(Vector3.zero, Vector3.zero, new Vector3(0f, 0f, -70f), 10f);
            Assert.That(start, Is.EqualTo(Vector3.forward), "it starts straight on the line from the target through the ship");
            // The target flashes overhead to ahead: the wanted direction flips; the view may turn only 10 degrees.
            Vector3 next = ChaseCamera.TrackDirection(start, Vector3.zero, new Vector3(0f, 2f, 70f), 10f);
            Assert.That(Vector3.Angle(start, next), Is.EqualTo(10f).Within(0.01f));
        }

        [Test]
        public void TheTargetViewFramesTheShipInFrontOfTheTarget()
        {
            Vector3 ship = Vector3.zero, target = new Vector3(0f, 0f, -70f);
            Vector3 direction = ChaseCamera.TrackDirection(Vector3.zero, ship, target, 10f);
            ChaseCamera.TargetViewPose(ship, target, direction, 24f, 8f, out Vector3 position, out Quaternion rotation);
            Vector3 shipSeen = Quaternion.Inverse(rotation) * (ship - position);
            Vector3 targetSeen = Quaternion.Inverse(rotation) * (target - position);
            Assert.That(shipSeen.z, Is.GreaterThan(0f), "the ship is in view");
            Assert.That(targetSeen.z, Is.GreaterThan(shipSeen.z), "the target beyond it");
            Assert.That(shipSeen.y / shipSeen.z, Is.LessThan(targetSeen.y / targetSeen.z), "the ship low in frame, the target above");
        }
    }
}
