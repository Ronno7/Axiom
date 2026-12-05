using System.Collections.Generic;
using GeometricFlight.Core;
using GeometricFlight.Presentation;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    /// <summary>The arena modes' boards, FREE FOR ALL's choice of quarry, and the patrol's lap.</summary>
    public sealed class ArenaBoardTests
    {
        private readonly Dictionary<string, string> saved = new Dictionary<string, string>();

        [SetUp]
        public void KeepThePlayersBoards()
        {
            foreach (ArenaBoard board in new[] { ArenaBoard.Waves, ArenaBoard.FreeForAll, ArenaBoard.RibbonBattle })
            {
                saved[board.Key] = PlayerPrefs.HasKey(board.Key) ? PlayerPrefs.GetString(board.Key) : null;
                PlayerPrefs.DeleteKey(board.Key);
            }
        }

        [TearDown]
        public void PutThePlayersBoardsBack()
        {
            foreach (KeyValuePair<string, string> board in saved)
                if (board.Value == null) PlayerPrefs.DeleteKey(board.Key);
                else PlayerPrefs.SetString(board.Key, board.Value);
        }

        private static ArenaBoard.Entry Run(int round, int kills = 10, float time = 300f, int losses = 0) =>
            new ArenaBoard.Entry(ArenaBoard.Unnamed, round, kills, time, losses);

        [Test]
        public void WavesRankByRoundThenKillsThenTheShorterTime()
        {
            ArenaBoard waves = ArenaBoard.Waves;
            Assert.That(waves.Beats(Run(5), Run(4, 99, 10f)), "a later round beats any kills or time");
            Assert.That(waves.Beats(Run(5, 12), Run(5, 11, 10f)), "in the same round, more kills");
            Assert.That(waves.Beats(Run(5, 12, 200f), Run(5, 12, 201f)), "then the shorter time");
            Assert.That(waves.Beats(Run(5), Run(5)), Is.False, "a tie doesn't beat");
        }

        [Test]
        public void FreeForAllRanksByKillsThenTheFewerShipsLost()
        {
            ArenaBoard ffa = ArenaBoard.FreeForAll;
            Assert.That(ffa.Beats(Run(1, 9, 180f, 5), Run(1, 8, 180f, 0)), "more kills, whatever was lost");
            Assert.That(ffa.Beats(Run(1, 8, 180f, 1), Run(1, 8, 180f, 2)), "then fewer ships lost");
            Assert.That(ffa.Add(Run(1, 0)), Is.EqualTo(-1), "no kill never makes the board");
            Assert.That(ffa.Add(Run(1, 3)), Is.EqualTo(0));
            Assert.That(ArenaBoard.Waves.Load(), Is.Empty, "each mode keeps its own board");
            Assert.That(ArenaBoard.Of(RunMode.ArenaMode.FreeForAll), Is.SameAs(ffa));
        }

        [Test]
        public void RibbonBattleKeepsItsOwnBoardRankedLikeFreeForAll()
        {
            ArenaBoard ribbons = ArenaBoard.RibbonBattle;
            Assert.That(ArenaBoard.Of(RunMode.ArenaMode.RibbonBattle), Is.SameAs(ribbons));
            Assert.That(ribbons.Key, Is.Not.EqualTo(ArenaBoard.FreeForAll.Key));
            Assert.That(ribbons.Beats(Run(1, 4, 180f, 3), Run(1, 3, 180f, 0)), "more kills, whatever was lost");
            Assert.That(ribbons.Beats(Run(1, 4, 180f, 1), Run(1, 4, 180f, 2)), "then fewer ships lost");
            Assert.That(ribbons.Add(Run(1, 0)), Is.EqualTo(-1), "no kill never makes the board");
            Assert.That(ribbons.Add(Run(1, 2)), Is.EqualTo(0));
            Assert.That(ArenaBoard.FreeForAll.Load(), Is.Empty, "not on FREE FOR ALL's");
            Assert.That(RunMode.Name(RunMode.ArenaMode.RibbonBattle), Is.EqualTo("RIBBON BATTLE"));
        }

        [Test]
        public void ARunThatMakesTheBoardIsSavedAtItsPlaceAndNamedLater()
        {
            ArenaBoard waves = ArenaBoard.Waves;
            Assert.That(waves.Add(Run(3)), Is.EqualTo(0));
            Assert.That(waves.Add(Run(5)), Is.EqualTo(0), "the better run goes above");
            Assert.That(waves.Add(Run(3)), Is.EqualTo(2), "a tie goes below the run already there");
            waves.Name(0, "RYN");
            var board = waves.Load();
            Assert.That(board.Count, Is.EqualTo(3));
            Assert.That(board[0].Initials, Is.EqualTo("RYN"));
            Assert.That(board[0].Round, Is.EqualTo(5));
            Assert.That(board[1].Initials, Is.EqualTo(ArenaBoard.Unnamed), "unnamed until initials are entered");
        }

        [Test]
        public void AFullBoardKeepsTheTenBestAndTurnsAwayAWorseRun()
        {
            ArenaBoard waves = ArenaBoard.Waves;
            for (int round = 1; round <= ArenaBoard.Size; round++) waves.Add(Run(round + 1));
            Assert.That(waves.Add(Run(1)), Is.EqualTo(-1), "worse than the tenth");
            Assert.That(waves.Add(Run(0)), Is.EqualTo(-1), "no round reached never makes it");
            Assert.That(waves.Add(Run(20)), Is.EqualTo(0));
            var board = waves.Load();
            Assert.That(board.Count, Is.EqualTo(ArenaBoard.Size));
            Assert.That(board[ArenaBoard.Size - 1].Round, Is.EqualTo(3), "the old tenth fell off");
        }

        [Test]
        public void ADamagedBoardStartsOver()
        {
            PlayerPrefs.SetString(ArenaBoard.Waves.Key, "not a board");
            Assert.That(ArenaBoard.Waves.Load(), Is.Empty);
            Assert.That(ArenaBoard.Waves.Add(Run(2)), Is.EqualTo(0));
        }

        [Test]
        public void InitialsTurnWrapAndConfirmOnTheLastLetter()
        {
            var field = new InitialsField(4);
            string confirmed = null;
            field.Confirmed += text => confirmed = text;
            field.Turn(-1); // A back round to Z
            field.Next();
            field.Turn(2);
            field.Previous();
            Assert.That(field.Cell, Is.Zero);
            field.Next();
            field.Next();
            Assert.That(confirmed, Is.Null, "two letters set, one to go");
            field.Turn(1);
            field.Next();
            Assert.That(confirmed, Is.EqualTo("ZCB"));
            Assert.That(field.Done);
            field.Turn(1);
            Assert.That(field.Text, Is.EqualTo("ZCB"), "confirmed initials don't change");
        }

        [Test]
        public void WavesBringProgramJetsEveryOtherRoundFromTheThird()
        {
            int[] expected = { 0, 0, 0, 1, 0, 2, 0, 3, 0, 3 }; // rounds 0 to 9
            for (int round = 0; round < expected.Length; round++)
                Assert.That(ProgramWing.For(round), Is.EqualTo(expected[round]), "round " + round);
            Assert.That(ProgramWing.SkillFor(3, 0).Name, Is.EqualTo("Rookie"));
            Assert.That(ProgramWing.SkillFor(5, 1).Name, Is.EqualTo("Veteran"));
            Assert.That(ProgramWing.SkillFor(7, 0).Name, Is.EqualTo("Ace"), "an ace leads");
            Assert.That(ProgramWing.SkillFor(7, 2).Name, Is.EqualTo("Veteran"));
        }

        [Test]
        public void AProgramHuntsTheNearestShipThePilotCountingNearer()
        {
            var others = new List<Vector3> { new Vector3(0f, 0f, 100f), new Vector3(0f, 0f, 60f) };
            Assert.That(FreeForAllMatch.Quarry(Vector3.zero, null, others), Is.EqualTo(1), "the nearer Program");
            Assert.That(FreeForAllMatch.Quarry(Vector3.zero, new Vector3(0f, 0f, 80f), others), Is.EqualTo(-1),
                "the pilot at 80 m counts as 56 m, nearer than the Program at 60");
            Assert.That(FreeForAllMatch.Quarry(Vector3.zero, new Vector3(0f, 0f, 90f), others), Is.EqualTo(1));
            Assert.That(FreeForAllMatch.Quarry(Vector3.zero, null, new List<Vector3>()), Is.EqualTo(-2), "no one to hunt");
        }

        [Test]
        public void ThePatrolFliesALevelLapBankedIntoTheTurn()
        {
            var centre = new Vector3(0f, 0f, 1000f);
            Pose start = OrbitPatrol.At(centre, 500f, 300f, 100f, 10f, true, 0f, 0f);
            Assert.That(Vector3.Distance(start.position, new Vector3(0f, 300f, 1500f)), Is.LessThan(0.01f), "due north, at its height");
            Pose quarter = OrbitPatrol.At(centre, 500f, 300f, 100f, 10f, true, 0f, 25f);
            Assert.That(Vector3.Distance(quarter.position, new Vector3(500f, 300f, 1000f)), Is.LessThan(0.01f),
                "clockwise from above: a quarter lap later it's due east");
            Vector3 right = start.rotation * Vector3.right;
            Assert.That(right.y, Is.LessThan(0f), "its right wing dips into a clockwise turn");
            Assert.That(Vector3.Dot(start.rotation * Vector3.forward, Vector3.right), Is.GreaterThan(0.95f), "nose along the lap");
        }
    }
}
