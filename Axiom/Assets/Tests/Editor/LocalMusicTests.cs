using GeometricFlight.Core;
using GeometricFlight.Presentation;
using NUnit.Framework;
using Step = GeometricFlight.Core.ArenaLessons.Step;
using Moment = GeometricFlight.Presentation.LocalMusic.Moment;

namespace GeometricFlight.Tests
{
    /// <summary>Which music the run calls for.</summary>
    public sealed class LocalMusicTests
    {
        [Test]
        public void TheMusicFollowsTheRunFromTitleToResults()
        {
            Assert.That(LocalMusic.MomentOf(RunState.Playing, true, Step.Waiting, 0), Is.EqualTo(Moment.Title));
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.Waiting, 0), Is.EqualTo(Moment.Rail),
                "the entry and the rail");
            Assert.That(LocalMusic.MomentOf(RunState.Paused, false, Step.Waiting, 0), Is.EqualTo(Moment.Rail),
                "a pause keeps the music");
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.FreeFlight, 0), Is.EqualTo(Moment.Climb));
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.Endless, 0), Is.EqualTo(Moment.Climb),
                "the arena mode climbs before its first round");
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.Endless, 3), Is.EqualTo(Moment.Arena));
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.FreeForAll, 0), Is.EqualTo(Moment.Climb),
                "FREE FOR ALL climbs before its match too");
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.FreeForAll, 1), Is.EqualTo(Moment.Arena));
            Assert.That(LocalMusic.MomentOf(RunState.Playing, false, Step.LockSingle, 0), Is.EqualTo(Moment.Arena),
                "the tutorial's lessons");
            Assert.That(LocalMusic.MomentOf(RunState.Failed, false, Step.Endless, 3), Is.EqualTo(Moment.Results));
            Assert.That(LocalMusic.MomentOf(RunState.Completed, false, Step.Done, 0), Is.EqualTo(Moment.Results));
        }

        [Test]
        public void ACrossfadeKeepsTheWholePowerAllTheWayThrough()
        {
            for (float share = 0f; share <= 1f; share += 0.125f)
            {
                float incoming = LocalMusic.EqualPower(share), outgoing = LocalMusic.EqualPower(1f - share);
                Assert.That(incoming * incoming + outgoing * outgoing, Is.EqualTo(1f).Within(1e-4f), "at " + share);
            }
            Assert.That(LocalMusic.EqualPower(0f), Is.EqualTo(0f).Within(1e-6f));
            Assert.That(LocalMusic.EqualPower(1f), Is.EqualTo(1f).Within(1e-6f));
        }
    }
}
