using GeometricFlight.Input;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The rumble vocabulary: success is short and light, a hit is heavy, only a kill pulses twice.</summary>
    public sealed class RumbleTests
    {
        private static readonly Rumble.Event[] Success =
            { Rumble.Event.SightClose, Rumble.Event.LockComplete, Rumble.Event.Kill, Rumble.Event.CruiseNotch,
              Rumble.Event.RingPass };
        private static readonly Rumble.Event[] Stop =
            { Rumble.Event.ShieldHit, Rumble.Event.LastShieldCell, Rumble.Event.Crash };

        [Test]
        public void SuccessIsLightAndNeverFeelsLikeAHit()
        {
            foreach (Rumble.Event go in Success)
            {
                Rumble.Pattern light = Rumble.Patterns[go];
                Assert.That(light.Low, Is.Zero, go + " stays off the heavy motor");
                foreach (Rumble.Event stop in Stop)
                {
                    Rumble.Pattern heavy = Rumble.Patterns[stop];
                    Assert.That(light.High, Is.LessThan(Mathf.Max(heavy.Low, heavy.High)), go + " is lighter on the pad than " + stop);
                    Assert.That(light.Milliseconds, Is.LessThan(heavy.Milliseconds), go + " is shorter than " + stop);
                }
            }
        }

        [Test]
        public void OnlyAKillPulsesTwice()
        {
            foreach (var entry in Rumble.Patterns)
                Assert.That(entry.Value.Double, Is.EqualTo(entry.Key == Rumble.Event.Kill), entry.Key.ToString());
        }

        [Test]
        public void EveryPatternFitsTheCockpitsRumbleCommand()
        {
            foreach (var entry in Rumble.Patterns)
            {
                Assert.That(entry.Value.Cockpit, Is.InRange(0, 255), entry.Key.ToString());
                Assert.That(entry.Value.Milliseconds, Is.InRange(1, 2000), entry.Key.ToString());
            }
        }

        [Test]
        public void TheKillsTwoPulsesHaveAGapBetweenThem()
        {
            Rumble.Pattern kill = Rumble.Patterns[Rumble.Event.Kill];
            Assert.That(Rumble.PadMotors(kill, 10f).y, Is.GreaterThan(0f), "first pulse");
            Assert.That(Rumble.PadMotors(kill, kill.Milliseconds + 30f), Is.EqualTo(Vector2.zero), "the gap");
            Assert.That(Rumble.PadMotors(kill, kill.Milliseconds * 2 + Rumble.Gap + 10f).y, Is.GreaterThan(0f), "second pulse");
            Assert.That(Rumble.PadMotors(kill, kill.Length + 1f), Is.EqualTo(Vector2.zero), "then still");
        }

        [Test]
        public void ASinglePulseStopsWhenItsTimeIsUp()
        {
            Rumble.Pattern hit = Rumble.Patterns[Rumble.Event.ShieldHit];
            Assert.That(Rumble.PadMotors(hit, 0f), Is.EqualTo(new Vector2(hit.Low, hit.High)));
            Assert.That(Rumble.PadMotors(hit, hit.Milliseconds), Is.EqualTo(Vector2.zero));
        }

        [Test]
        public void TheCockpitMotorFeelsEveryPatternInTheSameOrder()
        {
            Assert.That(Rumble.CockpitLevel(0), Is.Zero, "off stays off");
            Assert.That(Rumble.CockpitLevel(255), Is.EqualTo(255));
            int previous = 0;
            foreach (int level in new[] { 1, 80, 130, 200, 255 })
            {
                int felt = Rumble.CockpitLevel(level);
                Assert.That(felt, Is.GreaterThanOrEqualTo(Rumble.MotorFloor), "every pulse turns the motor");
                Assert.That(felt, Is.GreaterThanOrEqualTo(previous), "stronger stays stronger");
                previous = felt;
            }
        }
    }
}
