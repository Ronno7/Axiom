using GeometricFlight.Combat;
using GeometricFlight.Input;
using GeometricFlight.Player;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class ArenaFlightTests
    {
        private const float Dt = 1f / 60f;
        private static readonly ArenaLimits Arena = new ArenaLimits(Vector3.zero, 160f, 2f, 100f);

        /// <summary>The turn law alone, with no turn inertia; inertia has its own tests below.</summary>
        private static ArenaFlightTuning Instant() =>
            new ArenaFlightTuning { turnBuild = 0f, turnSettle = 0f, rollSettle = 0f };

        private static ArenaFlightState Start(ArenaFlightTuning t, float altitude = 30f) =>
            new ArenaFlightState { Position = new Vector3(0f, altitude, 0f), Speed = t.cruiseSpeed };

        private static ArenaFlightState Fly(ArenaFlightTuning t, Vector2 stick, float twist, float throttle,
            float seconds, ArenaFlightState? from = null)
        {
            ArenaFlightState s = from ?? Start(t);
            int steps = Mathf.RoundToInt(seconds / Dt);
            for (int i = 0; i < steps; i++) ArenaFlightModel.Fly(ref s, stick, twist, throttle, t, Arena, Dt);
            return s;
        }

        [Test]
        public void CentredStickFliesStraightAtCruise()
        {
            var t = new ArenaFlightTuning();
            ArenaFlightState s = Fly(t, Vector2.zero, 0f, 0f, 2f);
            Assert.That(s.Position.x, Is.EqualTo(0f).Within(0.001f));
            Assert.That(s.Position.y, Is.EqualTo(30f).Within(0.001f));
            Assert.That(s.Position.z, Is.EqualTo(t.cruiseSpeed * 2f).Within(0.6f));
        }

        [Test]
        public void TurnIsFastestOnTheDetent()
        {
            var t = new ArenaFlightTuning();
            float Pulled(float throttle) => Vector3.Angle(Fly(t, Vector2.up, 0f, throttle, 0.5f).Forward, Vector3.forward);
            Assert.That(Pulled(0f), Is.GreaterThan(Pulled(-1f)));
            Assert.That(Pulled(0f), Is.GreaterThan(Pulled(1f)));
        }

        [Test]
        public void BrakeEndGivesTheSmallestCircle()
        {
            var t = new ArenaFlightTuning();
            float speedMin = t.cruiseSpeed * t.throttleMultipliers.x;
            float speedMax = t.cruiseSpeed * t.throttleMultipliers.y;
            float rMin = ArenaFlightModel.TurnRadius(speedMin, t.loopRate * t.turnAtThrottleEnds.x);
            float rCruise = ArenaFlightModel.TurnRadius(t.cruiseSpeed, t.loopRate);
            float rMax = ArenaFlightModel.TurnRadius(speedMax, t.loopRate * t.turnAtThrottleEnds.y);
            Assert.That(rMin, Is.LessThan(rCruise));
            Assert.That(rCruise, Is.LessThan(rMax));
        }

        [Test]
        public void TwistYawsWithoutBanking()
        {
            ArenaFlightTuning t = Instant();
            ArenaFlightState s = Fly(t, Vector2.zero, 1f, 0f, 1f);
            Assert.That(s.Bank, Is.EqualTo(0f).Within(0.001f));
            Assert.That(s.Yaw, Is.EqualTo(t.rudderRate).Within(1f));
        }

        [Test]
        public void ANewStateFacesForwardLevel()
        {
            var s = new ArenaFlightState();
            Assert.That(s.Attitude, Is.EqualTo(Quaternion.identity));
            Assert.That(s.Forward, Is.EqualTo(Vector3.forward));
            Assert.That(s.Yaw, Is.Zero);
            Assert.That(s.Pitch, Is.Zero);
            Assert.That(s.Bank, Is.Zero);
        }

        [Test]
        public void EdgeTurnsAShipBackBeforeTheWall()
        {
            var t = new ArenaFlightTuning();
            var s = new ArenaFlightState { Position = new Vector3(0f, 30f, 120f), Speed = t.cruiseSpeed };
            bool returned = false;
            float furthest = 0f;
            for (int i = 0; i < 60 * 15; i++)
            {
                ArenaFlightModel.Fly(ref s, Vector2.zero, 0f, 0f, t, Arena, Dt);
                returned |= s.Returning;
                furthest = Mathf.Max(furthest, new Vector2(s.Position.x, s.Position.z).magnitude);
            }
            Assert.That(returned, Is.True);
            Assert.That(furthest, Is.LessThan(Arena.Radius), "the auto-turn should act before the hard limit");
        }

        [Test]
        public void ZeroTimeChangesNothing()
        {
            var t = new ArenaFlightTuning();
            ArenaFlightState s = Start(t);
            ArenaFlightState before = s;
            ArenaFlightModel.Fly(ref s, Vector2.one, 1f, 1f, t, Arena, 0f);
            Assert.That(s, Is.EqualTo(before));
        }

        [Test]
        public void HeldBackFliesALoop()
        {
            ArenaFlightTuning t = Instant();
            t.gravity = 0f; // geometry only: no speed lost on the way up
            ArenaFlightState s = Start(t, 50f);
            ArenaFlightState half = Fly(t, Vector2.up, 0f, 0f, 180f / t.loopRate, s);
            Assert.That(Vector3.Dot(half.Attitude * Vector3.up, Vector3.up), Is.LessThan(-0.95f), "inverted at the top");
            Assert.That(half.Position.y, Is.GreaterThan(50f + 2f * ArenaFlightModel.TurnRadius(t.cruiseSpeed, t.loopRate) - 3f));
            ArenaFlightState full = Fly(t, Vector2.up, 0f, 0f, 180f / t.loopRate, half);
            Assert.That(Vector3.Angle(full.Forward, Vector3.forward), Is.LessThan(2f), "back to the starting heading");
            Assert.That(full.Position.y, Is.EqualTo(50f).Within(1.5f));
        }

        [Test]
        public void HeldRightFliesABarrelRoll()
        {
            ArenaFlightTuning t = Instant();
            ArenaFlightState s = Fly(t, Vector2.right, 0f, 0f, 360f / t.rollRate, Start(t, 50f));
            Assert.That(Quaternion.Angle(s.Attitude, Quaternion.identity), Is.LessThan(2f));
            Assert.That(s.Position.y, Is.EqualTo(50f).Within(0.01f), "a roll alone doesn't change height");
        }

        [Test]
        public void NeverLeavesTheArena()
        {
            var t = new ArenaFlightTuning();
            // Full throttle, looping, rolling and diving, with the twist fighting the return turn.
            foreach (Vector2 stick in new[] { Vector2.zero, Vector2.up, Vector2.down, new Vector2(1f, 0.4f), new Vector2(-0.2f, -1f) })
            {
                ArenaFlightState s = Start(t);
                for (int i = 0; i < 60 * 40; i++)
                {
                    ArenaFlightModel.Fly(ref s, stick, 1f, 1f, t, Arena, Dt);
                    var flat = new Vector2(s.Position.x, s.Position.z);
                    Assert.That(flat.magnitude, Is.LessThanOrEqualTo(Arena.Radius + 0.001f));
                    Assert.That(s.Position.y, Is.InRange(Arena.MinAltitude - 0.001f, Arena.Ceiling + 0.001f));
                }
            }
        }

        [Test]
        public void ClimbingBleedsSpeedIntoAStallAndTheNoseFalls()
        {
            var t = new ArenaFlightTuning { gravity = 15f };
            ArenaFlightState s = Start(t, 10f);
            s.Attitude = Quaternion.Euler(-80f, 0f, 0f);
            bool stalled = false;
            float slowest = s.Speed, lowestPitch = 90f;
            for (int i = 0; i < 60 * 6; i++)
            {
                ArenaFlightModel.Fly(ref s, Vector2.zero, 0f, 0f, t, Arena, Dt);
                stalled |= s.Stalled;
                slowest = Mathf.Min(slowest, s.Speed);
                lowestPitch = Mathf.Min(lowestPitch, s.Pitch);
            }
            Assert.That(stalled, Is.True);
            Assert.That(slowest, Is.LessThan(t.stallSpeed));
            Assert.That(lowestPitch, Is.LessThan(0f), "the nose should fall through the horizon");
            Assert.That(s.Speed, Is.GreaterThan(t.stallSpeed), "and speed come back");
        }

        [Test]
        public void DivingBuildsSpeedPastTheThrottleSetting()
        {
            var t = new ArenaFlightTuning { gravity = 15f };
            ArenaFlightState s = Start(t, 95f);
            s.Attitude = Quaternion.Euler(45f, 0f, 0f);
            s = Fly(t, Vector2.zero, 0f, 0f, 1.5f, s);
            Assert.That(s.Speed, Is.GreaterThan(t.cruiseSpeed + 10f));
        }

        [Test]
        public void LevelFlightHoldsTheThrottleSpeed()
        {
            var t = new ArenaFlightTuning { gravity = 15f };
            ArenaFlightState s = Fly(t, Vector2.zero, 0f, 0f, 3f, Start(t, 50f));
            Assert.That(s.Speed, Is.EqualTo(t.cruiseSpeed).Within(0.01f));
            Assert.That(s.Stalled, Is.False);
        }

        [Test]
        public void WithoutEnergyClimbsKeepSpeedAndNeverStall()
        {
            var t = new ArenaFlightTuning();
            ArenaFlightState s = Start(t, 10f);
            s.Attitude = Quaternion.Euler(-80f, 0f, 0f);
            s = Fly(t, Vector2.zero, 0f, 0f, 2f, s);
            Assert.That(s.Speed, Is.EqualTo(t.cruiseSpeed).Within(0.01f));
            Assert.That(s.Stalled, Is.False);
        }

        [Test]
        public void CruiseNotchSnapsTheMiddleAndKeepsTheEnds()
        {
            Assert.That(ArenaFlightModel.SnapCruise(0.05f, 0.08f), Is.EqualTo(0f));
            Assert.That(ArenaFlightModel.SnapCruise(-0.07f, 0.08f), Is.EqualTo(0f));
            Assert.That(ArenaFlightModel.SnapCruise(1f, 0.08f), Is.EqualTo(1f));
            Assert.That(ArenaFlightModel.SnapCruise(-1f, 0.08f), Is.EqualTo(-1f));
            Assert.That(ArenaFlightModel.SnapCruise(0.54f, 0.08f), Is.EqualTo(0.5f).Within(1e-5f));
        }

        [Test]
        public void ShapeKeepsSignAndEnds()
        {
            Assert.That(ArenaFlightModel.Shape(1f, 2f), Is.EqualTo(1f));
            Assert.That(ArenaFlightModel.Shape(-1f, 2f), Is.EqualTo(-1f));
            Assert.That(ArenaFlightModel.Shape(0.5f, 2f), Is.EqualTo(0.25f).Within(1e-5f));
            Assert.That(ArenaFlightModel.Shape(-0.5f, 2f), Is.EqualTo(-0.25f).Within(1e-5f));
        }

        [Test]
        public void ShotThroughPointPassesThroughIt()
        {
            var muzzle = new Vector3(1f, 0f, 0f);
            var point = new Vector3(10f, 5f, 60f);
            var ship = new Vector3(8f, 0f, 30f);
            Vector3 v = WeaponRules.ShotVelocityThrough(muzzle, point, 70f, ship);
            Vector3 toPoint = (point - muzzle).normalized;
            Assert.That(Vector3.Angle(v, toPoint), Is.LessThan(0.01f));
            Assert.That((v - ship).magnitude, Is.EqualTo(70f).Within(0.01f), "muzzle speed is unchanged");
        }

        [Test]
        public void ShotToMeetAMovingTargetArrivesWhereItWillBe()
        {
            var muzzle = new Vector3(0.75f, 0f, 1.1f);
            var target = new Vector3(20f, 8f, 120f);
            var targetVelocity = new Vector3(-30f, 5f, 40f);
            var ship = new Vector3(0f, 0f, 45f);
            Vector3 v = WeaponRules.ShotVelocityToMeet(muzzle, target, targetVelocity, 260f, ship);
            Assert.That((v - ship).magnitude, Is.EqualTo(260f).Within(0.01f), "muzzle speed is unchanged");
            float meet = WeaponRules.InterceptTime(target - muzzle, targetVelocity - ship, 260f);
            Vector3 shot = muzzle + v * meet, there = target + targetVelocity * meet;
            Assert.That((shot - there).magnitude, Is.LessThan(0.01f), "the shot and the target arrive together");
        }

        [Test]
        public void AssistKeepsItsTargetALittlePastTheCone()
        {
            var target = new Vector3(Mathf.Tan(4f * Mathf.Deg2Rad) * 100f, 0f, 100f); // 4 degrees off
            var candidates = new[] { target };
            Assert.That(WeaponRules.PickAssistTarget(Vector3.zero, Vector3.forward, candidates, 1, 3f, 170f), Is.EqualTo(-1),
                "4 degrees off isn't taken with a 3 degree cone");
            Assert.That(WeaponRules.KeepsAssist(Vector3.zero, Vector3.forward, target, 3f, 170f), Is.True,
                "but one already taken is kept to 4.5 degrees");
            var further = new Vector3(Mathf.Tan(5f * Mathf.Deg2Rad) * 100f, 0f, 100f);
            Assert.That(WeaponRules.KeepsAssist(Vector3.zero, Vector3.forward, further, 3f, 170f), Is.False, "and let go past it");
        }

        [Test]
        public void ShotToMeetAStillTargetPassesThroughIt()
        {
            var muzzle = new Vector3(1f, 0f, 0f);
            var point = new Vector3(10f, 5f, 60f);
            var ship = new Vector3(8f, 0f, 30f);
            Vector3 v = WeaponRules.ShotVelocityToMeet(muzzle, point, Vector3.zero, 70f, ship);
            Assert.That(Vector3.Angle(v, point - muzzle), Is.LessThan(0.01f));
        }

        [Test]
        public void ShotVelocityInheritsTheWholeShipVelocity()
        {
            var ship = new Vector3(10f, 0f, 20f);
            Vector3 v = WeaponRules.ShotVelocity(Vector3.zero, Vector3.forward * 25f, 70f, ship);
            Assert.That(v, Is.EqualTo(Vector3.forward * 70f + ship));
        }

        [Test]
        public void AssistPicksTheTargetNearestTheFiringLine()
        {
            var candidates = new[]
            {
                new Vector3(0f, 0f, -50f),  // behind
                new Vector3(6f, 0f, 50f),   // ~6.8 degrees off
                new Vector3(2f, 0f, 50f),   // ~2.3 degrees off
                new Vector3(1f, 0f, 500f),  // out of range
            };
            Assert.That(WeaponRules.PickAssistTarget(Vector3.zero, Vector3.forward, candidates, 4, 8f, 120f),
                Is.EqualTo(2));
            Assert.That(WeaponRules.PickAssistTarget(Vector3.zero, Vector3.forward, candidates, 4, 2f, 120f),
                Is.EqualTo(-1));
        }

        private static ArenaFlightTuning Inertia(float build, float settle, float roll) =>
            new ArenaFlightTuning { turnBuild = build, turnSettle = settle, rollSettle = roll };

        [Test]
        public void InertiaOffFollowsTheStickAtOnce()
        {
            float spin = 50f;
            Assert.That(ArenaFlightModel.Follow(ref spin, -80f, 0f, 0f, 0.1f), Is.EqualTo(-8f).Within(1e-5f));
            Assert.That(spin, Is.EqualTo(-80f));
        }

        [Test]
        public void LettingGoCarriesTheTurnForRateTimesSettle()
        {
            float spin = 100f, coast = 0f;
            for (int i = 0; i < 300; i++) coast += ArenaFlightModel.Follow(ref spin, 0f, 0.06f, 0.24f, Dt);
            Assert.That(coast, Is.EqualTo(24f).Within(0.05f));
            Assert.That(spin, Is.EqualTo(0f).Within(0.01f));
        }

        [Test]
        public void TurnInertiaDoesNotDependOnFrameRate()
        {
            // Build a pull, let go, then reverse hard: each segment is a whole number of steps at both rates.
            float Total(float dt, out float spin)
            {
                spin = 0f;
                float turned = 0f;
                foreach ((float command, float seconds) in new[] { (100f, 0.3f), (0f, 0.2f), (-100f, 0.5f) })
                    for (int i = 0; i < Mathf.RoundToInt(seconds / dt); i++)
                        turned += ArenaFlightModel.Follow(ref spin, command, 0.06f, 0.24f, dt);
                return turned;
            }
            float fine = Total(Dt, out float fineSpin);
            float coarse = Total(0.1f, out float coarseSpin);
            Assert.That(coarse, Is.EqualTo(fine).Within(0.01f));
            Assert.That(coarseSpin, Is.EqualTo(fineSpin).Within(0.01f));
        }

        [Test]
        public void ReleasedTurnIsPredictedAtTheWarningsStep()
        {
            // The proximity warnings step a copy of the state at 50 ms; a turn coasting after release must land
            // where the flown ship does.
            ArenaFlightTuning t = Inertia(0.06f, 0.24f, 0.10f);
            ArenaFlightState released = Fly(t, new Vector2(0.6f, 1f), 0f, 0f, 0.5f, Start(t));
            ArenaFlightState flown = released, predicted = released;
            for (int i = 0; i < 60; i++) ArenaFlightModel.Fly(ref flown, Vector2.zero, 0f, 0f, t, Arena, Dt);
            for (int i = 0; i < 20; i++) ArenaFlightModel.Fly(ref predicted, Vector2.zero, 0f, 0f, t, Arena, 0.05f);
            Assert.That(Vector3.Distance(predicted.Position, flown.Position), Is.LessThan(0.5f));
            Assert.That(Quaternion.Angle(predicted.Attitude, flown.Attitude), Is.LessThan(0.5f));
        }

        [Test]
        public void RollStopsSoonerThanAPull()
        {
            ArenaFlightTuning t = Inertia(0.06f, 0.24f, 0.10f);
            ArenaFlightState rolling = Fly(t, Vector2.right, 0f, 0f, 0.5f, Start(t, 50f));
            ArenaFlightState pulling = Fly(t, Vector2.up, 0f, 0f, 0.5f, Start(t, 50f));
            Quaternion rollAtRelease = rolling.Attitude, pullAtRelease = pulling.Attitude;
            rolling = Fly(t, Vector2.zero, 0f, 0f, 1f, rolling);
            pulling = Fly(t, Vector2.zero, 0f, 0f, 1f, pulling);
            Assert.That(Quaternion.Angle(rolling.Attitude, rollAtRelease), Is.EqualTo(t.rollRate * 0.10f).Within(1.5f));
            Assert.That(Quaternion.Angle(pulling.Attitude, pullAtRelease), Is.EqualTo(t.loopRate * 0.24f).Within(1.5f));
        }

        [Test]
        public void TwistUsesItsOwnCentreAndDeadzone()
        {
            var c = new ControllerCalibration { twistCenter = 500, twistDeadzone = 0.12f };
            Assert.That(c.NormalizeTwist(500), Is.EqualTo(0f));
            Assert.That(c.NormalizeTwist(540), Is.EqualTo(0f), "inside the deadzone");
            Assert.That(c.NormalizeTwist(1023), Is.EqualTo(1f).Within(1e-5f));
            Assert.That(c.NormalizeTwist(0), Is.EqualTo(-1f).Within(1e-5f));
            c.invertTwist = true;
            Assert.That(c.NormalizeTwist(1023), Is.EqualTo(-1f).Within(1e-5f));
        }
    }
}
