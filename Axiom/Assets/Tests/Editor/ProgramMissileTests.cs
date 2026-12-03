using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>A Program's missile lock: it must hold the player in its cone for the whole lock time, and it reloads
    /// after each launch.</summary>
    public sealed class ProgramMissileTests
    {
        [Test]
        public void ALockFiresOnlyAfterTheWholeLockTimeInTheCone()
        {
            var clock = new LockOnClock(lockTime: 2f, reload: 6f);
            for (int i = 0; i < 19; i++) Assert.That(clock.Step(0.1f, true), Is.False);
            Assert.That(clock.Locking, Is.True, "the warning shows while it locks");
            Assert.That(clock.Step(0.1f, true), Is.True, "fires at two seconds");
            Assert.That(clock.Locking, Is.False);
        }

        [Test]
        public void LosingTheConeStartsTheLockOver()
        {
            var clock = new LockOnClock(2f, 6f);
            for (int i = 0; i < 15; i++) clock.Step(0.1f, true);
            Assert.That(clock.Step(0.1f, false), Is.False);
            Assert.That(clock.Locking, Is.False, "a break clears the lock");
            for (int i = 0; i < 19; i++) Assert.That(clock.Step(0.1f, true), Is.False, "the full time again");
            Assert.That(clock.Step(0.1f, true), Is.True);
        }

        [Test]
        public void AfterALaunchItReloadsBeforeLockingAgain()
        {
            var clock = new LockOnClock(1f, 3f);
            for (int i = 0; i < 9; i++) clock.Step(0.1f, true);
            Assert.That(clock.Step(0.1f, true), Is.True);
            for (int i = 0; i < 30; i++)
            {
                Assert.That(clock.Step(0.1f, true), Is.False, "reloading");
                Assert.That(clock.Locking, Is.False);
            }
            bool fired = false;
            for (int i = 0; i < 11 && !fired; i++) fired = clock.Step(0.1f, true);
            Assert.That(fired, Is.True, "locks and fires again once reloaded");
        }
    

        [Test]
        public void TheMissileLessonsProgramStartsBehindYouInsideTheArena()
        {
            var pilots = new ArenaLimits(new Vector3(0f, 0f, 7008f), 952f, 10f, 400f);
            Vector3 middle = new Vector3(0f, 60f, 7008f);
            Assert.That(Vector3.Distance(RibbonLesson.LauncherStart(middle, Vector3.forward, pilots), middle + Vector3.back * 300f),
                Is.LessThan(0.01f), "behind you, out in the open");

            Vector3 nearWall = new Vector3(0f, 60f, 7008f - 800f); // flying in from the south wall
            Vector3 start = RibbonLesson.LauncherStart(nearWall, Vector3.forward, pilots);
            Vector3 fromCentre = start - pilots.Center;
            fromCentre.y = 0f;
            Assert.That(fromCentre.magnitude, Is.LessThanOrEqualTo(952f - 120f), "never in the wall or past it");
        }
    }
}
