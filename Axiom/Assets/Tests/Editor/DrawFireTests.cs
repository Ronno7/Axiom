using GeometricFlight.Combat;
using UnityEngine;
using NUnit.Framework;

namespace GeometricFlight.Tests
{
    public sealed class DrawFireTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Track 1.5 s, commit 0.6 s, eight shots over 0.5 s, cool 1.5 s: the mastery test's turret.</summary>
        private static DrawFireClock Clock() => new DrawFireClock(1.5f, 0.6f, 8, 0.5f, 1.5f);

        private static int Run(DrawFireClock clock, float seconds, bool seen)
        {
            int shots = 0;
            int steps = (int)System.Math.Round(seconds / Dt);
            for (int i = 0; i < steps; i++) shots += clock.Step(Dt, seen);
            return shots;
        }

        [Test]
        public void TrackingASeenTargetLongEnoughCommits()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.4f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Tracking));
            Run(clock, 0.2f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Committed));
        }

        [Test]
        public void LosingSightBeforeTheCommitStartsOver()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.2f, true);
            clock.Step(Dt, false);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Searching));
            Run(clock, 1.2f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Tracking), "The second look has to last the full time.");
        }

        [Test]
        public void TheBurstWaitsForTheCommitDelayThenFiresEvenUnseen()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.55f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Committed));
            Assert.That(Run(clock, 0.5f, false), Is.EqualTo(0), "Nothing before the delay is up.");
            Assert.That(Run(clock, 1f, false), Is.EqualTo(8), "Hiding after the commit doesn't stop it.");
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Cooling));
        }

        [Test]
        public void TheBurstSpreadsItsShotsOverItsLength()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.55f, true);
            Run(clock, 0.62f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Firing));
            int soFar = Run(clock, 0.25f, true);
            Assert.That(soFar, Is.InRange(2, 5), "About half the burst by half its length.");
        }

        [Test]
        public void AfterCoolingItSearchesAgain()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.55f + 0.6f + 0.6f, true);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Cooling));
            Run(clock, 1.6f, false);
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Searching));
        }

        /// <summary>The closest a shot fired along the aim after the delay passes a target that holds its velocity.</summary>
        private static float Miss(Vector3 velocityDuringDelay, Vector3 velocityAfter)
        {
            var muzzle = new Vector3(0f, 5f, 0f);
            var start = new Vector3(-60f, 60f, 200f);
            var crossing = new Vector3(30f, 0f, 0f);
            const float shotSpeed = 90f, delay = 0.6f;
            Vector3 direction = (DrawFireTurret.AimPoint(start, crossing, muzzle, shotSpeed, delay) - muzzle).normalized;
            Vector3 target = start + velocityDuringDelay * delay;
            Vector3 shot = muzzle;
            float closest = float.MaxValue;
            for (int i = 0; i < 600; i++)
            {
                shot += direction * shotSpeed * Dt;
                target += velocityAfter * Dt;
                closest = UnityEngine.Mathf.Min(closest, Vector3.Distance(shot, target));
            }
            return closest;
        }

        [Test]
        public void AJetHoldingItsCourseThroughTheCommitIsHitAndOneThatTurnsIsMissed()
        {
            var crossing = new Vector3(30f, 0f, 0f);
            Assert.That(Miss(crossing, crossing), Is.LessThan(1f), "Holding course through the commit is fatal.");
            var climbing = new Vector3(21f, 21f, 0f);
            Assert.That(Miss(climbing, climbing), Is.GreaterThan(5f), "Changing velocity at the commit escapes.");
        }

        [Test]
        public void ResetGoesBackToSearching()
        {
            DrawFireClock clock = Clock();
            Run(clock, 1.6f, true);
            clock.Reset();
            Assert.That(clock.Phase, Is.EqualTo(DrawFirePhase.Searching));
        }
    }
}
