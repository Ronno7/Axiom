using System.Collections.Generic;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using NUnit.Framework;
using UnityEngine;
using Move = GeometricFlight.Combat.ProgramTactics.Move;

namespace GeometricFlight.Tests
{
    /// <summary>The Programs' dogfighting: aim that settles, defending after a reaction time, no stalemates, no camping
    /// the pilot's tail, passes that break away, and no more than two hunting the pilot.</summary>
    public sealed class ProgramTacticsTests
    {
        private static readonly ArenaLimits Arena = new ArenaLimits(Vector3.zero, 5000f, -1000f, 1000f);
        private GameObject self;

        [SetUp]
        public void MakeTheJet() => self = new GameObject("Tactics test jet") { hideFlags = HideFlags.DontSave };

        [TearDown]
        public void RemoveTheJet() => Object.DestroyImmediate(self);

        private static ArenaFlightState Flying(Vector3 position, float speed = 30f) =>
            new ArenaFlightState { Position = position, Attitude = Quaternion.identity, Speed = speed };

        /// <summary>Thinks for <paramref name="seconds"/> with the jet still, the quarry where given, the contacts as
        /// given; returns the move it ends on and the first time it took <paramref name="watchFor"/>.</summary>
        private Move Fly(ProgramTactics tactics, float seconds, Vector3 quarry, Vector3 quarryVelocity, bool atPilot,
            List<JetContact> contacts, Move watchFor, out float firstAt)
        {
            firstAt = -1f;
            ArenaFlightState me = Flying(Vector3.zero);
            for (float t = 0f; t <= seconds; t += 0.05f)
            {
                Vector3 lead = (quarry - me.Position).normalized;
                tactics.Plan(t, me, self.transform, quarry, quarryVelocity, atPilot, lead, contacts, Arena);
                if (firstAt < 0f && tactics.Current == watchFor) firstAt = t;
            }
            return tactics.Current;
        }

        [Test]
        public void ItsShotsStartWideAndCloseToItsMissOverItsWarmUp()
        {
            PilotSkill rookie = PilotSkill.Rookie;
            Assert.That(ProgramTactics.MissAt(rookie, 0f), Is.EqualTo(ProgramTactics.FirstMiss).Within(1e-4f));
            Assert.That(ProgramTactics.MissAt(rookie, rookie.AimWarmup), Is.EqualTo(rookie.Miss).Within(1e-4f));
            Assert.That(ProgramTactics.MissAt(rookie, 99f), Is.EqualTo(rookie.Miss).Within(1e-4f));
            Assert.That(ProgramTactics.FirstMiss, Is.GreaterThan(3f), "a first burst passes wide of a 2.4 m jet");
            Assert.That(PilotSkill.Ace.Miss, Is.LessThan(PilotSkill.Veteran.Miss));
            Assert.That(PilotSkill.Veteran.Miss, Is.LessThan(PilotSkill.Rookie.Miss));
            Assert.That(ProgramTactics.LeadShare(PilotSkill.Ace, 0f), Is.Zero, "no lead on first sight");
            Assert.That(ProgramTactics.LeadShare(PilotSkill.Ace, PilotSkill.Ace.AimWarmup), Is.EqualTo(1f));
            Assert.That(PilotSkill.Ace.Reaction, Is.LessThan(PilotSkill.Rookie.Reaction));
        }

        [Test]
        public void ItsGunPointsItsMissAwayFromTheQuarryAtAnyRange()
        {
            PilotSkill veteran = PilotSkill.Veteran;
            ArenaFlightState me = Flying(Vector3.zero);
            var none = new List<JetContact>();
            foreach (float range in new[] { 200f, 80f })
            {
                var tactics = new ProgramTactics(veteran, 6);
                var quarry = new Vector3(0f, 0f, range);
                TacticalSteer steer = tactics.Plan(0f, me, self.transform, quarry, Vector3.forward * 30f, true, Vector3.forward,
                    none, Arena);
                Assert.That(MissOf(steer.Gun, range), Is.EqualTo(ProgramTactics.FirstMiss).Within(0.05f), "first sight, " + range);
                for (float t = 0.05f; t <= veteran.AimWarmup + 0.1f; t += 0.05f)
                    steer = tactics.Plan(t, me, self.transform, quarry, Vector3.forward * 30f, true, Vector3.forward, none,
                        Arena);
                Assert.That(MissOf(steer.Gun, range), Is.EqualTo(veteran.Miss).Within(0.05f), "settled, " + range);
                Assert.That(steer.MayFire, "on its quarry's tail it fires");
            }
        }

        [Test]
        public void ItWarnsWhileLiningUpOnThePilotAndMostThroughItsGlowAndBurst()
        {
            Assert.That(ProgramPilot.ThreatLevel(true, false, true, 0f, 500f, 220f), Is.EqualTo(1f), "glowing or firing");
            Assert.That(ProgramPilot.ThreatLevel(true, false, false, 0.4f, 300f, 220f), Is.EqualTo(0.5f),
                "its nose on the pilot inside 330 m");
            Assert.That(ProgramPilot.ThreatLevel(true, false, false, 0.4f, 400f, 220f), Is.Zero, "not yet in range");
            Assert.That(ProgramPilot.ThreatLevel(true, false, false, 0f, 100f, 220f), Is.Zero, "its nose elsewhere");
            Assert.That(ProgramPilot.ThreatLevel(false, false, true, 1f, 100f, 220f), Is.Zero, "hunting a Program");
            Assert.That(ProgramPilot.ThreatLevel(true, true, true, 1f, 100f, 220f), Is.Zero, "holding its fire");
        }

        /// <summary>Metres a gun pointed this way passes from a quarry straight ahead at this range.</summary>
        private static float MissOf(Vector3 gun, float range) =>
            Mathf.Tan(Vector3.Angle(gun, Vector3.forward) * Mathf.Deg2Rad) * range;

        [Test]
        public void AThreatIsAJetWithItsNoseOnYouCloseEnough()
        {
            var contacts = new List<JetContact>
            {
                new JetContact(null, new Vector3(0f, 0f, -200f), Vector3.forward, Vector3.forward * 40f, false),
                new JetContact(null, new Vector3(300f, 0f, 0f), Vector3.forward, Vector3.forward * 40f, false),
            };
            Assert.That(ProgramTactics.Threat(Vector3.zero, self.transform, contacts, out float nose), Is.EqualTo(0));
            Assert.That(nose, Is.LessThan(1f));
            contacts[0] = new JetContact(null, new Vector3(0f, 0f, -500f), Vector3.forward, Vector3.forward * 40f, false);
            Assert.That(ProgramTactics.Threat(Vector3.zero, self.transform, contacts, out _), Is.EqualTo(-1), "too far to count");
        }

        [Test]
        public void APursuerCloseBehindMakesItBrakeAfterItsReactionTime()
        {
            var tactics = new ProgramTactics(PilotSkill.Veteran, 1);
            var contacts = new List<JetContact>
            {
                new JetContact(null, new Vector3(0f, 0f, -80f), Vector3.forward, Vector3.forward * 60f, false),
            };
            Fly(tactics, 1f, new Vector3(0f, 0f, 600f), Vector3.forward * 30f, false, contacts, Move.Brake, out float at);
            Assert.That(at, Is.GreaterThanOrEqualTo(PilotSkill.Veteran.Reaction), "not before it could have seen it");
            Assert.That(at, Is.LessThan(1f));
        }

        [Test]
        public void AGunLineFromTheSideMakesItJink()
        {
            var tactics = new ProgramTactics(PilotSkill.Rookie, 2);
            var contacts = new List<JetContact>
            {
                new JetContact(null, new Vector3(200f, 0f, 0f), Vector3.left, Vector3.left * 40f, false),
            };
            Fly(tactics, 1.5f, new Vector3(0f, 0f, 600f), Vector3.forward * 30f, false, contacts, Move.Evade, out float at);
            Assert.That(at, Is.GreaterThan(0f), "it evades");
        }

        [Test]
        public void InARibbonBattleAGunLineIsNoThreat()
        {
            var tactics = new ProgramTactics(PilotSkill.Rookie, 2) { RibbonsOnly = true };
            var contacts = new List<JetContact>
            {
                new JetContact(null, new Vector3(200f, 0f, 0f), Vector3.left, Vector3.left * 40f, false),
                new JetContact(null, new Vector3(0f, 0f, -60f), Vector3.forward, Vector3.forward * 40f, false),
            };
            Move end = Fly(tactics, 2f, new Vector3(0f, 0f, 600f), Vector3.forward * 30f, false, contacts, Move.Evade,
                out float jinked);
            Assert.That(jinked, Is.LessThan(0f), "no jink: nobody carries a gun");
            Assert.That(end, Is.Not.EqualTo(Move.Brake), "and no brake for a jet behind; its ribbon answers that");
        }

        [Test]
        public void InARibbonBattleItCrossesTheQuarrysPathJustAheadOfIt()
        {
            var tactics = new ProgramTactics(PilotSkill.Veteran, 3) { RibbonsOnly = true };
            Vector3 quarry = new Vector3(0f, 0f, 300f), crossing = Vector3.right * 40f;
            const float speed = 60f;
            TacticalSteer steer = tactics.Plan(0f, Flying(Vector3.zero, speed), self.transform, quarry, crossing, true,
                Vector3.forward, new List<JetContact>(), Arena);
            Assert.That(tactics.Current, Is.EqualTo(Move.Attack));
            // Where its line meets the quarry's path (z 300), and who gets there first.
            Vector3 meets = steer.Aim * (quarry.z / steer.Aim.z);
            float mine = meets.magnitude / speed, theirs = meets.x / crossing.x;
            Assert.That(theirs - mine, Is.InRange(0.3f, 1.5f), "it crosses first, a moment ahead of the quarry");
            Assert.That(ProgramTactics.Intercept(quarry, crossing, 30f), Is.NaN, "too slow to meet a faster quarry");
            Vector3 chase = ProgramTactics.CutAcross(quarry, crossing, 30f, Vector3.forward);
            Assert.That(Vector3.Angle(chase, quarry + crossing * ProgramTactics.CutAhead), Is.LessThan(0.5f),
                "then it heads along its path");
            Assert.That(ProgramTactics.CutAcross(Vector3.zero, Vector3.zero, 30f, Vector3.up), Is.EqualTo(Vector3.up),
                "on top of a still quarry it holds its nose");
        }

        [Test]
        public void InARibbonBattleACutCountsAsAHitAndKeepsTheAttackGoing()
        {
            Vector3 path = Vector3.forward * 40f;
            Assert.That(ProgramTactics.CutMade(new Vector3(8f, 0f, 40f), path), "just ahead, across its line");
            Assert.That(ProgramTactics.CutMade(new Vector3(8f, 0f, -40f), path), Is.False, "behind it");
            Assert.That(ProgramTactics.CutMade(new Vector3(40f, 0f, 40f), path), Is.False, "wide of its line");

            // Six seconds of cutting ahead of a quarry: no gun ever hits, yet it doesn't break off.
            var tactics = new ProgramTactics(PilotSkill.Rookie, 4) { RibbonsOnly = true };
            Fly(tactics, 8f, new Vector3(5f, 0f, -50f), path, false, new List<JetContact>(), Move.Extend, out float broke);
            Assert.That(broke, Is.LessThan(0f), "its cuts keep the attack's clock fresh");
        }

        [Test]
        public void AfterABreakItHoldsOffForItsRestBeforeBreakingAgain()
        {
            PilotSkill veteran = PilotSkill.Veteran;
            var tactics = new ProgramTactics(veteran, 7);
            var contacts = new List<JetContact>
            {
                new JetContact(null, new Vector3(200f, 0f, 0f), Vector3.left, Vector3.left * 40f, false),
            };
            ArenaFlightState me = Flying(Vector3.zero);
            var quarry = new Vector3(0f, 0f, 600f);
            var starts = new List<float>();
            var ends = new List<float>();
            bool evading = false;
            for (float t = 0f; t <= 16f; t += 0.05f)
            {
                tactics.Plan(t, me, self.transform, quarry, Vector3.forward * 30f, false, Vector3.forward, contacts, Arena);
                bool now = tactics.Current == Move.Evade;
                if (now && !evading) starts.Add(t);
                if (!now && evading) ends.Add(t);
                evading = now;
            }
            Assert.That(starts.Count, Is.GreaterThanOrEqualTo(2), "it breaks, and later breaks again");
            Assert.That(starts[1] - ends[0], Is.GreaterThanOrEqualTo(veteran.DefendRest),
                "back in view for its rest in between");
            Assert.That(PilotSkill.Ace.DefendRest, Is.LessThan(PilotSkill.Rookie.DefendRest));
            Assert.That(PilotSkill.Ace.MissileSense, Is.GreaterThan(PilotSkill.Rookie.MissileSense));
        }

        [Test]
        public void ANewQuarryStartsItsAimWideAgain()
        {
            var tactics = new ProgramTactics(PilotSkill.Veteran, 8);
            Fly(tactics, 3f, new Vector3(0f, 0f, 200f), Vector3.forward * 30f, false, new List<JetContact>(), Move.Extend,
                out _);
            Assert.That(tactics.Tracking, Is.GreaterThan(2f), "settled on the first");
            tactics.NewQuarry();
            Assert.That(tactics.Tracking, Is.Zero);
            Assert.That(ProgramTactics.MissAt(tactics.Skill, tactics.Tracking), Is.EqualTo(ProgramTactics.FirstMiss));
        }

        [Test]
        public void SixSecondsWithoutAHitBreaksTheStalemateAndTheNextAttackGetsItsOwnTime()
        {
            var tactics = new ProgramTactics(PilotSkill.Veteran, 3);
            Fly(tactics, 7f, new Vector3(0f, 0f, 300f), Vector3.forward * 30f, false, new List<JetContact>(), Move.Extend,
                out float at);
            Assert.That(at, Is.EqualTo(ProgramTactics.NoHitLimit).Within(0.3f), "on another Program's tail, six seconds");
        }

        [Test]
        public void ItLeavesThePilotsTailAfterItsTailLimit()
        {
            var tactics = new ProgramTactics(PilotSkill.Ace, 4);
            Fly(tactics, 6f, new Vector3(0f, 0f, 300f), Vector3.forward * 30f, true, new List<JetContact>(), Move.Extend,
                out float at);
            Assert.That(at, Is.EqualTo(PilotSkill.Ace.TailLimit).Within(0.3f), "an ace gives the pilot four seconds");
        }

        [Test]
        public void HeadOnItHoldsCourseThroughThePassThenBreaksAway()
        {
            var tactics = new ProgramTactics(PilotSkill.Veteran, 5);
            Fly(tactics, 0.3f, new Vector3(0f, 0f, 140f), Vector3.back * 40f, false, new List<JetContact>(), Move.Pass,
                out float passAt);
            Assert.That(passAt, Is.GreaterThanOrEqualTo(0f), "head on and close: the pass");
            Fly(tactics, 3f, new Vector3(0f, 0f, 140f), Vector3.back * 40f, false, new List<JetContact>(), Move.Extend,
                out float breakAt);
            Assert.That(breakAt, Is.GreaterThan(0f), "then it breaks away");
        }

        [Test]
        public void NoMoreThanTwoHuntThePilotTheFarthestLookElsewhere()
        {
            // Spread round the pilot, so each would rather hunt the pilot than another Program.
            var hunters = new List<Vector3>
            {
                new Vector3(100f, 0f, 0f), new Vector3(0f, 0f, 120f), new Vector3(-140f, 0f, 0f), new Vector3(0f, 0f, -160f),
            };
            Assert.That(FreeForAllMatch.Quarries(hunters, Vector3.zero, 99), Is.All.EqualTo(-1), "uncapped, all four would");
            int[] picks = FreeForAllMatch.Quarries(hunters, Vector3.zero, FreeForAllMatch.PilotHunters);
            int onPilot = 0;
            foreach (int pick in picks) if (pick == -1) onPilot++;
            Assert.That(onPilot, Is.EqualTo(2));
            Assert.That(picks[0], Is.EqualTo(-1));
            Assert.That(picks[1], Is.EqualTo(-1), "the two nearest keep the pilot");
            Assert.That(picks[2], Is.GreaterThanOrEqualTo(0), "the farther two hunt a Program instead");
            Assert.That(picks[3], Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void SomeoneAlwaysHuntsThePilot()
        {
            // Two pairs fighting far from the pilot, each nearer its partner than the pilot.
            var hunters = new List<Vector3>
            {
                new Vector3(1000f, 0f, 0f), new Vector3(1030f, 0f, 0f), new Vector3(-900f, 0f, 0f), new Vector3(-930f, 0f, 0f),
            };
            int[] picks = FreeForAllMatch.Quarries(hunters, Vector3.zero, FreeForAllMatch.PilotHunters);
            Assert.That(picks[2], Is.EqualTo(-1), "the one nearest the pilot turns to it");
            Assert.That(picks[0], Is.EqualTo(1), "the rest keep fighting each other");
            Assert.That(picks[1], Is.EqualTo(0));
            Assert.That(picks[3], Is.EqualTo(2));
            Assert.That(FreeForAllMatch.Quarries(hunters, null, FreeForAllMatch.PilotHunters), Has.None.EqualTo(-1),
                "nobody hunts a pilot whose ship is down");
            picks = FreeForAllMatch.Quarries(hunters, Vector3.zero, FreeForAllMatch.PilotHunters, new[] { -2, -2, 3, -2 });
            Assert.That(picks[2], Is.EqualTo(3), "the nearest is mid-attack and sees it through");
            Assert.That(picks[3], Is.EqualTo(-1), "so the nearest free one turns to the pilot");
        }

        [Test]
        public void AProgramMidAttackKeepsItsQuarryAndItsPlaceOnThePilot()
        {
            // The first is mid-attack on the second, though the pilot is nearer.
            var pair = new List<Vector3> { new Vector3(100f, 0f, 0f), new Vector3(0f, 0f, 120f) };
            int[] picks = FreeForAllMatch.Quarries(pair, Vector3.zero, FreeForAllMatch.PilotHunters, new[] { 1, -2 });
            Assert.That(picks[0], Is.EqualTo(1), "it sees its attack through");
            Assert.That(picks[1], Is.EqualTo(-1));
            Assert.That(FreeForAllMatch.Quarries(pair, null, FreeForAllMatch.PilotHunters, new[] { -1, -2 })[0], Is.EqualTo(1),
                "an attack on a pilot whose ship is down ends");

            // All three would hunt the pilot; the farthest is mid-attack on it, so a free one gives way instead.
            var three = new List<Vector3> { new Vector3(100f, 0f, 0f), new Vector3(0f, 0f, 120f), new Vector3(-140f, 0f, 0f) };
            picks = FreeForAllMatch.Quarries(three, Vector3.zero, FreeForAllMatch.PilotHunters, new[] { -2, -2, -1 });
            Assert.That(picks[2], Is.EqualTo(-1), "mid-attack, it keeps its place");
            Assert.That(picks[0], Is.EqualTo(-1), "the nearer free one keeps the other place");
            Assert.That(picks[1], Is.EqualTo(0), "the farther free one hunts a Program");
        }
    }
}
