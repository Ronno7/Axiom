using GeometricFlight.Player;
using GeometricFlight.Presentation;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class TurnVapourTests
    {
        private const float Dt = 1f / 60f;
        private static readonly ArenaLimits Open = new ArenaLimits(Vector3.zero, 5000f, 2f, 1000f);

        private static float AtFullPull(float throttle) =>
            TurnVapour.Intensity(ArenaFlightModel.TurnMultiplier(throttle, new ArenaFlightTuning().turnAtThrottleEnds),
                TurnVapour.DefaultRange);

        [Test]
        public void AFullPullShowsVapourOnlyNearTheDetent()
        {
            Assert.That(AtFullPull(0f), Is.EqualTo(1f), "The detent turns fastest.");
            Assert.That(AtFullPull(-0.3f), Is.GreaterThan(0.5f));
            Assert.That(AtFullPull(-1f), Is.EqualTo(0f), "Idle turns the tightest circle, not the fastest.");
            Assert.That(AtFullPull(1f), Is.EqualTo(0f));
        }

        [Test]
        public void OnlyPullingCounts()
        {
            Assert.That(TurnVapour.Pull(new Vector3(-100f, 0f, 0f), 100f), Is.EqualTo(1f));
            Assert.That(TurnVapour.Pull(new Vector3(100f, 0f, 0f), 100f), Is.EqualTo(0f), "Pushing makes none.");
            Assert.That(TurnVapour.Pull(new Vector3(0f, 40f, 220f), 100f), Is.EqualTo(0f), "Nor do yaw and roll.");
        }

        private static float FlownPull(float throttle)
        {
            var t = new ArenaFlightTuning();
            var s = new ArenaFlightState { Position = new Vector3(0f, 300f, 0f), Speed = t.cruiseSpeed };
            for (int i = 0; i < 30; i++) ArenaFlightModel.Fly(ref s, new Vector2(0f, 1f), 0f, throttle, t, Open, Dt);
            return TurnVapour.Intensity(TurnVapour.Pull(s.Spin, t.loopRate), TurnVapour.DefaultRange);
        }

        [Test]
        public void AFlownPullWithLightInertiaMakesVapourAtTheDetentAndNoneAtIdle()
        {
            Assert.That(FlownPull(0f), Is.GreaterThan(0.9f));
            Assert.That(FlownPull(-1f), Is.EqualTo(0f));
        }
    }
}
