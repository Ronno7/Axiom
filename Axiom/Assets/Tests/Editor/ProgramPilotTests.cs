using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Player;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class ProgramPilotTests
    {
        private const float Dt = 1f / 60f;
        /// <summary>Big enough that no chase here meets the edge.</summary>
        private static readonly ArenaLimits Open = new ArenaLimits(Vector3.zero, 5000f, 2f, 1000f);

        private static PursuitRules Rules => new PursuitRules
        {
            KeepDistance = 70f, CloseFight = 120f, ShotSpeed = 70f, Clearance = 12f, FloorMargin = 25f,
        };

        private static PilotControls Steer(Vector3 aim, float distance = 300f, float lastRoll = 0f, float closure = 0f,
            float speedEdge = 0f) =>
            ProgramPilot.Steer(Quaternion.identity, aim.normalized, distance, closure, speedEdge, 70f, 120f, lastRoll);

        [Test]
        public void ATargetOffTheRightWingRollsRightFirst()
        {
            PilotControls c = Steer(Vector3.right);
            Assert.That(c.Stick.x, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(c.Stick.y, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void ATargetAboveTheNosePullsWithoutRolling()
        {
            PilotControls c = Steer(new Vector3(0f, 1f, 1f));
            Assert.That(c.Stick.y, Is.EqualTo(1f).Within(1e-4f));
            Assert.That(c.Stick.x, Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void ATargetNearlyDeadAheadIsTrimmedWithTwistNotRoll()
        {
            PilotControls c = Steer(new Vector3(0.03f, 0.01f, 1f));
            Assert.That(c.Stick.x, Is.EqualTo(0f));
            Assert.That(c.Twist, Is.GreaterThan(0.2f));
            Assert.That(c.Stick.y, Is.GreaterThan(0f));
        }

        [Test]
        public void FarOffTheNoseItHoldsTheDetentAndBrakesOnlyForASlowerTargetCloseIn()
        {
            Assert.That(Steer(Vector3.right, 300f, speedEdge: 10f).Throttle, Is.EqualTo(0f), "Far: the fastest turn.");
            Assert.That(Steer(Vector3.right, 80f).Throttle, Is.EqualTo(0f), "Close, same speed: still the fastest turn.");
            Assert.That(Steer(Vector3.right, 80f, speedEdge: 10f).Throttle, Is.EqualTo(-1f), "The target braked: so does it.");
        }

        [Test]
        public void LinedUpItClosesHardThenEasesOffBeforeItOverruns()
        {
            Assert.That(Steer(Vector3.forward, 400f).Throttle, Is.EqualTo(1f));
            Assert.That(Steer(Vector3.forward, 30f).Throttle, Is.LessThan(0f));
            Assert.That(Steer(Vector3.forward, 90f, closure: 20f).Throttle, Is.LessThan(0f), "Closing fast near the gap.");
        }

        [Test]
        public void ARollPastTheCanopyKeepsTheDirectionItHad()
        {
            var behindBelow = new Vector3(0.01f, -0.3f, -1f);
            Assert.That(Steer(behindBelow, lastRoll: -1f).Stick.x, Is.LessThan(0f));
            Assert.That(Steer(behindBelow, lastRoll: 1f).Stick.x, Is.GreaterThan(0f));
        }

        [Test]
        public void APathThroughAPostBendsAwayAndAClearPathIsLeftAlone()
        {
            var posts = new List<Post> { new Post(Vector3.zero, 6f, 180f) };
            var position = new Vector3(0f, 50f, -50f); // under two seconds from the post at 30 m/s
            var velocity = new Vector3(0f, 0f, 30f);
            Vector3 bent = ProgramPilot.AvoidPosts(Vector3.forward, position, velocity, posts, 12f);
            Assert.That(Mathf.Abs(bent.x), Is.GreaterThan(0.3f));

            var aside = new List<Post> { new Post(new Vector3(100f, 0f, 0f), 6f, 180f) };
            Assert.That(ProgramPilot.AvoidPosts(Vector3.forward, position, velocity, aside, 12f), Is.EqualTo(Vector3.forward));
        }

        [Test]
        public void APostIsIgnoredFromAboveItsTop()
        {
            var posts = new List<Post> { new Post(Vector3.zero, 6f, 180f) };
            Vector3 aim = ProgramPilot.AvoidPosts(Vector3.forward, new Vector3(0f, 250f, -100f), new Vector3(0f, 0f, 30f),
                posts, 12f);
            Assert.That(aim, Is.EqualTo(Vector3.forward));
        }

        [Test]
        public void NearTheFloorTheAimLifts()
        {
            var arena = new ArenaLimits(Vector3.zero, 720f, 2f, 420f);
            Vector3 aim = ProgramPilot.KeepOffFloor(new Vector3(0f, -0.5f, 1f).normalized, 12f, -10f, arena, 25f);
            Assert.That(aim.y, Is.GreaterThan(0f));
            Assert.That(ProgramPilot.KeepOffFloor(Vector3.forward, 200f, 0f, arena, 25f), Is.EqualTo(Vector3.forward));
        }

        /// <summary>Flies the pilot with the real flight model against a target that flies a fixed program.</summary>
        private static float Chase(ArenaFlightTuning t, ArenaFlightState pilot, ArenaFlightState target, Vector2 targetStick,
            float targetThrottle, float seconds, out ArenaFlightState pilotEnd, out ArenaFlightState targetEnd,
            IReadOnlyList<Post> posts = null, float clearanceSeen = float.MaxValue)
        {
            float lastRoll = 0f;
            float nearestPost = float.MaxValue;
            for (int i = 0; i < Mathf.RoundToInt(seconds / Dt); i++)
            {
                PilotControls c = ProgramPilot.Decide(pilot, t, target.Position, target.Forward * target.Speed, Rules, Open,
                    posts, Vector3.zero, lastRoll);
                lastRoll = c.Stick.x;
                ArenaFlightModel.Fly(ref pilot, c.Stick, c.Twist, c.Throttle, t, Open, Dt);
                ArenaFlightModel.Fly(ref target, targetStick, 0f, targetThrottle, t, Open, Dt);
                if (posts != null)
                    foreach (Post post in posts)
                    {
                        var flat = new Vector2(pilot.Position.x - post.Foot.x, pilot.Position.z - post.Foot.z);
                        if (pilot.Position.y < post.Foot.y + post.Height) nearestPost = Mathf.Min(nearestPost, flat.magnitude - post.Radius);
                    }
            }
            pilotEnd = pilot;
            targetEnd = target;
            return nearestPost;
        }

        [Test]
        public void FlyingTheSameLawItRunsDownAFleeingTarget()
        {
            var t = new ArenaFlightTuning();
            var target = new ArenaFlightState { Position = new Vector3(0f, 200f, 300f), Speed = t.cruiseSpeed };
            var pilot = new ArenaFlightState
            {
                Position = new Vector3(60f, 200f, 0f), Speed = t.cruiseSpeed, Boost = BoostState.Full,
            };
            Chase(t, pilot, target, Vector2.zero, 0f, 25f, out ArenaFlightState p, out ArenaFlightState q);
            Vector3 offset = q.Position - p.Position;
            Assert.That(offset.magnitude, Is.LessThan(130f), "It should have closed from 306 m.");
            Assert.That(Vector3.Angle(p.Forward, offset), Is.LessThan(15f), "It should be lined up behind.");
        }

        [Test]
        public void ItComesRoundOntoATargetBehindIt()
        {
            var t = new ArenaFlightTuning();
            var target = new ArenaFlightState
            {
                Position = new Vector3(0f, 200f, -200f), Attitude = Quaternion.Euler(0f, 180f, 0f), Speed = t.cruiseSpeed,
            };
            var pilot = new ArenaFlightState { Position = new Vector3(0f, 200f, 0f), Speed = t.cruiseSpeed, Boost = BoostState.Full };
            Chase(t, pilot, target, Vector2.zero, 0f, 12f, out ArenaFlightState p, out ArenaFlightState q);
            Assert.That(Vector3.Angle(p.Forward, q.Position - p.Position), Is.LessThan(20f));
        }

        /// <summary>Gun solutions in the last ten of twenty seconds against a target banked 90° and pulling
        /// <paramref name="pull"/> at the detent.</summary>
        private static float SolutionSeconds(float pull)
        {
            var t = new ArenaFlightTuning();
            var target = new ArenaFlightState
            {
                Position = new Vector3(0f, 200f, 150f), Attitude = Quaternion.Euler(0f, 0f, -90f), Speed = t.cruiseSpeed,
            };
            var pilot = new ArenaFlightState { Position = new Vector3(0f, 200f, 0f), Speed = t.cruiseSpeed, Boost = BoostState.Full };
            float lastRoll = 0f, seconds = 0f;
            int steps = Mathf.RoundToInt(20f / Dt);
            for (int i = 0; i < steps; i++)
            {
                PilotControls c = ProgramPilot.Decide(pilot, t, target.Position, target.Forward * target.Speed, Rules, Open,
                    null, Vector3.zero, lastRoll);
                lastRoll = c.Stick.x;
                ArenaFlightModel.Fly(ref pilot, c.Stick, c.Twist, c.Throttle, t, Open, Dt);
                ArenaFlightModel.Fly(ref target, new Vector2(0f, pull), 0f, 0f, t, Open, Dt);
                if (i < steps / 2) continue;
                Vector3 offset = target.Position - pilot.Position;
                Vector3 lead = ProgramPilot.Lead(offset, target.Forward * target.Speed - pilot.Forward * pilot.Speed, 70f);
                if (offset.magnitude < 220f && Vector3.Angle(pilot.Forward, lead) < 3f) seconds += Dt;
            }
            return seconds;
        }

        [Test]
        public void ATargetTurningAtHalfRateGetsShotAndOneAtTheFullRateDoesNot()
        {
            Assert.That(SolutionSeconds(0.5f), Is.GreaterThan(5f), "Turning less than you can loses.");
            Assert.That(SolutionSeconds(1f), Is.LessThan(1f), "The same jet can't gun a full detent turn: technique has to.");
        }

        [Test]
        public void ItStaysWithATargetCirclingAtTheDetent()
        {
            // The target banks 90° and pulls at the detent: a steady flat circle, the tightest pointing turn there is.
            var t = new ArenaFlightTuning();
            var target = new ArenaFlightState
            {
                Position = new Vector3(0f, 200f, 150f), Attitude = Quaternion.Euler(0f, 0f, -90f), Speed = t.cruiseSpeed,
            };
            var pilot = new ArenaFlightState { Position = new Vector3(0f, 200f, 0f), Speed = t.cruiseSpeed, Boost = BoostState.Full };
            float lastRoll = 0f, farthest = 0f;
            int steps = Mathf.RoundToInt(20f / Dt), watched = 0, onTarget = 0;
            for (int i = 0; i < steps; i++)
            {
                PilotControls c = ProgramPilot.Decide(pilot, t, target.Position, target.Forward * target.Speed, Rules, Open,
                    null, Vector3.zero, lastRoll);
                lastRoll = c.Stick.x;
                ArenaFlightModel.Fly(ref pilot, c.Stick, c.Twist, c.Throttle, t, Open, Dt);
                ArenaFlightModel.Fly(ref target, new Vector2(0f, 1f), 0f, 0f, t, Open, Dt);
                if (i < steps / 2) continue;
                Vector3 offset = target.Position - pilot.Position;
                farthest = Mathf.Max(farthest, offset.magnitude);
                watched++;
                if (Vector3.Angle(pilot.Forward, offset) < 60f) onTarget++;
            }
            Assert.That(farthest, Is.LessThan(200f), "It stays in the fight.");
            Assert.That(onTarget, Is.GreaterThan(watched / 2), "Same jet, same law: its nose stays on the circle.");
        }

        [Test]
        public void ChasingPastAPostItKeepsItsClearance()
        {
            var t = new ArenaFlightTuning();
            var posts = new List<Post> { new Post(new Vector3(0f, 0f, 150f), 6f, 400f) };
            // The target flies straight past the post's right side; the pilot's direct line runs through the post.
            var target = new ArenaFlightState { Position = new Vector3(20f, 150f, 260f), Speed = t.cruiseSpeed };
            var pilot = new ArenaFlightState { Position = new Vector3(-5f, 150f, 0f), Speed = t.cruiseSpeed, Boost = BoostState.Full };
            float nearest = Chase(t, pilot, target, Vector2.zero, 0f, 15f, out _, out _, posts);
            Assert.That(nearest, Is.GreaterThan(2f), "It never touches the post.");
        }
    }
}
