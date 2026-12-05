using GeometricFlight.Core;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;

namespace GeometricFlight.Tests
{
    public sealed class ArenaBoardTests
    {
        private string savedBoard;

        [SetUp]
        public void KeepThePlayersBoard()
        {
            savedBoard = PlayerPrefs.HasKey(ArenaBoard.Key) ? PlayerPrefs.GetString(ArenaBoard.Key) : null;
            PlayerPrefs.DeleteKey(ArenaBoard.Key);
        }

        [TearDown]
        public void PutThePlayersBoardBack()
        {
            if (savedBoard == null) PlayerPrefs.DeleteKey(ArenaBoard.Key);
            else PlayerPrefs.SetString(ArenaBoard.Key, savedBoard);
        }

        private static ArenaBoard.Entry Run(int round, int kills = 10, float time = 300f) =>
            new ArenaBoard.Entry(ArenaBoard.Unnamed, round, kills, time);

        [Test]
        public void RunsRankByRoundThenKillsThenTheShorterTime()
        {
            Assert.That(ArenaBoard.Beats(Run(5), Run(4, 99, 10f)), "a later round beats any kills or time");
            Assert.That(ArenaBoard.Beats(Run(5, 12), Run(5, 11, 10f)), "in the same round, more kills");
            Assert.That(ArenaBoard.Beats(Run(5, 12, 200f), Run(5, 12, 201f)), "then the shorter time");
            Assert.That(ArenaBoard.Beats(Run(5), Run(5)), Is.False, "a tie doesn't beat");
        }

        [Test]
        public void ARunThatMakesTheBoardIsSavedAtItsPlaceAndNamedLater()
        {
            Assert.That(ArenaBoard.Add(Run(3)), Is.EqualTo(0));
            Assert.That(ArenaBoard.Add(Run(5)), Is.EqualTo(0), "the better run goes above");
            Assert.That(ArenaBoard.Add(Run(3)), Is.EqualTo(2), "a tie goes below the run already there");
            ArenaBoard.Name(0, "RYN");
            var board = ArenaBoard.Load();
            Assert.That(board.Count, Is.EqualTo(3));
            Assert.That(board[0].Initials, Is.EqualTo("RYN"));
            Assert.That(board[0].Round, Is.EqualTo(5));
            Assert.That(board[1].Initials, Is.EqualTo(ArenaBoard.Unnamed), "unnamed until initials are entered");
        }

        [Test]
        public void AFullBoardKeepsTheTenBestAndTurnsAwayAWorseRun()
        {
            for (int round = 1; round <= ArenaBoard.Size; round++) ArenaBoard.Add(Run(round + 1));
            Assert.That(ArenaBoard.Add(Run(1)), Is.EqualTo(-1), "worse than the tenth");
            Assert.That(ArenaBoard.Add(Run(0)), Is.EqualTo(-1), "no round reached never makes it");
            Assert.That(ArenaBoard.Add(Run(20)), Is.EqualTo(0));
            var board = ArenaBoard.Load();
            Assert.That(board.Count, Is.EqualTo(ArenaBoard.Size));
            Assert.That(board[ArenaBoard.Size - 1].Round, Is.EqualTo(3), "the old tenth fell off");
        }

        [Test]
        public void ADamagedBoardStartsOver()
        {
            PlayerPrefs.SetString(ArenaBoard.Key, "not a board");
            Assert.That(ArenaBoard.Load(), Is.Empty);
            Assert.That(ArenaBoard.Add(Run(2)), Is.EqualTo(0));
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
    }
}
