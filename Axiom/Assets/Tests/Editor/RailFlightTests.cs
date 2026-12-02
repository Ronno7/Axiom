using GeometricFlight.Player;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class RailFlightTests
    {
        private const float Dt = 1f / 60f;
        private static readonly ArenaLimits DistantLimits =
            new ArenaLimits(Vector3.zero, 1e9f, -1e9f, 1e9f);

        /// <summary>The turn law alone, with no turn inertia, for the cone's geometry.</summary>
        private static ArenaFlightTuning Instant() =>
            new ArenaFlightTuning { turnBuild = 0f, turnSettle = 0f, rollSettle = 0f };

        private static ArenaFlightState Start(Quaternion? attitude = null) => new ArenaFlightState
        {
            Speed = 30f, Position = new Vector3(0f, 100f, 0f), Attitude = attitude ?? Quaternion.identity,
        };

        [Test]
        public void UnconstrainedNoseLedMatchesExistingHandlingAndIntegratedAcceleration()
        {
            var tuning = new ArenaFlightTuning();
            ArenaFlightState actual = Start();
            actual.Speed = 44f; // Reaches the 45 m/s target partway through this coarse frame.
            ArenaFlightState expected = actual;
            Vector3 before = actual.Position;
            var stick = new Vector2(0.1f, 0.1f);
            ArenaFlightModel.Fly(ref expected, stick, 0.1f, 1f, tuning, DistantLimits, 0.2f);
            Vector3 velocity = RailFlightModel.Step(ref actual, stick, 0.1f, 1f, tuning,
                45f, 0.2f);
            Assert.That(actual.Position, Is.EqualTo(expected.Position));
            Assert.That(Quaternion.Angle(actual.Attitude, expected.Attitude), Is.LessThan(0.01f));
            Assert.That(actual.Speed, Is.EqualTo(expected.Speed));
            Assert.That(velocity, Is.EqualTo((actual.Position - before) / 0.2f));
        }

        [TestCase(0.016666667f)]
        [TestCase(0.033333333f)]
        [TestCase(0.1f)]
        public void SustainedOutwardCommandsRespectConeAndKeepForwardProgress(float dt)
        {
            var tuning = new ArenaFlightTuning();
            ArenaFlightState state = Start();
            for (int i = 0; i < Mathf.RoundToInt(8f / dt); i++)
            {
                Vector3 velocity = RailFlightModel.Step(ref state, new Vector2(0.35f, 1f), 0.4f, 1f,
                    tuning, 45f, dt);
                Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.LessThanOrEqualTo(45.02f));
                Assert.That(velocity.z, Is.GreaterThan(0f));
                Assert.That(state.Returning, Is.False, "No arena return assistance belongs in the rail law.");
            }
        }

        [Test]
        public void SlowingDownWidensTheHeadingLimitSoTurnsGetTighter()
        {
            var tuning = new ArenaFlightTuning();
            var heading = new RailHeading(45f, 70f);
            Assert.That(heading.At(tuning.cruiseSpeed, tuning), Is.EqualTo(45f).Within(1e-4f));
            Assert.That(heading.At(tuning.cruiseSpeed * 1.5f, tuning), Is.EqualTo(45f).Within(1e-4f), "faster keeps it");
            Assert.That(heading.At(tuning.cruiseSpeed * tuning.throttleMultipliers.x, tuning), Is.EqualTo(70f).Within(1e-4f));

            float widest = 0f;
            ArenaFlightState state = Start();
            for (int i = 0; i < 360; i++) // 6 s at the slowest throttle, the nose held hard over
            {
                Vector3 velocity = RailFlightModel.Step(ref state, new Vector2(0f, 1f), 0f, -1f, tuning, heading, Dt);
                widest = Mathf.Max(widest, Vector3.Angle(state.Forward, Vector3.forward));
                Assert.That(velocity.z, Is.GreaterThan(0f), "always forward");
            }
            Assert.That(widest, Is.GreaterThan(60f), "slow, the nose turns well past the cruise limit");
            Assert.That(widest, Is.LessThanOrEqualTo(70.05f));
        }

        [Test]
        public void RollAtTheConeEdgeRemainsAFullRollAndNeutralDoesNotRecenter()
        {
            ArenaFlightTuning tuning = Instant();
            tuning.rollRate = 180f;
            Quaternion initial = Quaternion.Euler(0f, 45f, 0f);
            ArenaFlightState state = Start(initial);
            Vector3 nose = state.Forward;
            for (int i = 0; i < 120; i++)
                RailFlightModel.Step(ref state, Vector2.right, 0f, 0f, tuning, 45f, Dt);
            Assert.That(Quaternion.Angle(state.Attitude, initial), Is.LessThan(0.1f));
            Assert.That(Vector3.Angle(state.Forward, nose), Is.LessThan(0.03f));
            Quaternion beforeNeutral = state.Attitude;
            for (int i = 0; i < 60; i++)
                RailFlightModel.Step(ref state, Vector2.zero, 0f, 0f, tuning, 45f, Dt);
            Assert.That(Quaternion.Angle(state.Attitude, beforeNeutral), Is.LessThan(0.03f));
        }

        [Test]
        public void TangentialPitchAtSideOfConeStillMovesTheNose()
        {
            ArenaFlightState state = Start(Quaternion.Euler(0f, 45f, 0f));
            RailFlightModel.Step(ref state, Vector2.up, 0f, 0f, Instant(),
                45f, 0.1f);
            Assert.That(state.Forward.y, Is.GreaterThan(0.1f), "Rejecting a whole rotation would freeze this allowed motion.");
            Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.EqualTo(45f).Within(0.02f));
        }

        [Test]
        public void InwardSteeringLeavesTheLimitImmediately()
        {
            ArenaFlightState state = Start(Quaternion.Euler(-45f, 0f, 0f));
            RailFlightModel.Step(ref state, Vector2.down, 0f, 0f, Instant(),
                45f, 0.1f);
            Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.EqualTo(35f).Within(0.02f));
        }

        [Test]
        public void TurnHeldIntoTheLimitReversesAtOnce()
        {
            // With turn inertia, a pull held against the limit must not leave stored spin that pins the nose there
            // after the stick asks it back: the limit absorbs it.
            var tuning = new ArenaFlightTuning { turnBuild = 0.06f, turnSettle = 0.24f, rollSettle = 0.10f };
            ArenaFlightState state = Start(Quaternion.Euler(-45f, 0f, 0f));
            for (int i = 0; i < 60; i++) RailFlightModel.Step(ref state, Vector2.up, 0f, 0f, tuning, 45f, Dt);
            Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.EqualTo(45f).Within(0.02f));
            Assert.That(state.Spin.x, Is.EqualTo(0f).Within(0.01f), "no pitch left pushing outward");
            for (int i = 0; i < 6; i++) RailFlightModel.Step(ref state, Vector2.down, 0f, 0f, tuning, 45f, Dt);
            Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.LessThan(42f), "the push answers in 0.1 s");
        }

        [Test]
        public void TheLimitKeepsRollAndTravelAlongIt()
        {
            var spin = new Vector3(-90f, 30f, 120f);
            Quaternion level = Quaternion.Euler(-45f, 0f, 0f);
            // Nose 45° up: up is outward, so the nose-up pitch goes and the yaw along the limit and the roll stay.
            Vector3 outward = Vector3.up * Mathf.Cos(45f * Mathf.Deg2Rad) - Vector3.forward * Mathf.Sin(45f * Mathf.Deg2Rad);
            Vector3 kept = RailFlightModel.WithoutOutwardTurn(spin, level, outward);
            Assert.That(kept.x, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(kept.y, Is.EqualTo(30f).Within(1e-3f));
            Assert.That(kept.z, Is.EqualTo(120f));
            Vector3 inward = new Vector3(60f, 0f, 0f);
            Assert.That(RailFlightModel.WithoutOutwardTurn(inward, level, outward), Is.EqualTo(inward));
        }

        [Test]
        public void InvertedPitchUsesLocalAxesAndDoesNotLevel()
        {
            ArenaFlightState state = Start(Quaternion.Euler(0f, 0f, 180f));
            RailFlightModel.Step(ref state, Vector2.up, 0f, 0f, Instant(),
                45f, 0.1f);
            Assert.That(state.Forward.y, Is.LessThan(-0.1f));
            Assert.That((state.Attitude * Vector3.up).y, Is.LessThan(-0.9f));
        }

        [Test]
        public void InvalidImportedHeadingIsNotSnappedIntoTheCone()
        {
            Quaternion initial = Quaternion.Euler(-65f, 0f, 20f);
            ArenaFlightState state = Start(initial);
            RailFlightModel.Step(ref state, Vector2.zero, 0f, 0f, new ArenaFlightTuning(),
                45f, Dt);
            Assert.That(Quaternion.Angle(state.Attitude, initial), Is.LessThan(0.02f));
        }

        [Test]
        public void CoarseHalfLoopRequestStillProducesAForwardHeading()
        {
            ArenaFlightState state = Start();
            Vector3 velocity = RailFlightModel.Step(ref state, Vector2.up, 0f, 0f, new ArenaFlightTuning(),
                45f, 1.8f);
            Assert.That(Vector3.Angle(state.Forward, Vector3.forward), Is.EqualTo(45f).Within(0.02f));
            Assert.That(velocity.z, Is.GreaterThan(0f));
            Assert.That(float.IsNaN(state.Attitude.w), Is.False);
        }

        [Test]
        public void NonPositiveTimeDoesNotMutateAnyState()
        {
            ArenaFlightState state = Start(Quaternion.Euler(10f, 20f, 30f));
            state.Returning = true;
            state.Stalled = true;
            ArenaFlightState before = state;
            foreach (float dt in new[] { 0f, -0.1f })
            {
                Vector3 velocity = RailFlightModel.Step(ref state, Vector2.one, 1f, 1f,
                    new ArenaFlightTuning(), 45f, dt);
                Assert.That(state, Is.EqualTo(before));
                Assert.That(velocity, Is.EqualTo(Vector3.zero));
            }
        }
    }
}
