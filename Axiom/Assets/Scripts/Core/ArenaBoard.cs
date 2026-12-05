using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The arena mode's board on this machine: the ten best runs, ranked by the round reached, then the kills, then the
    /// shorter time. A run that makes the board is saved the moment it ends, as <see cref="Unnamed"/> until the pilot
    /// enters initials, so a pilot who walks away still keeps the place.
    /// </summary>
    public static class ArenaBoard
    {
        /// <summary>The PlayerPrefs key the board is kept under.</summary>
        public const string Key = "axiom.arenaBoard";
        public const int Size = 10;
        public const string Unnamed = "---";

        [Serializable]
        public struct Entry
        {
            public string Initials;
            public int Round;
            public int Kills;
            public float Time;

            public Entry(string initials, int round, int kills, float time)
            {
                Initials = initials;
                Round = round;
                Kills = kills;
                Time = time;
            }
        }

        [Serializable]
        private sealed class Saved
        {
            public List<Entry> Entries = new List<Entry>();
        }

        /// <summary>The board, best first.</summary>
        public static List<Entry> Load()
        {
            string json = PlayerPrefs.GetString(Key, "");
            if (string.IsNullOrEmpty(json)) return new List<Entry>();
            try
            {
                return JsonUtility.FromJson<Saved>(json)?.Entries ?? new List<Entry>();
            }
            catch (ArgumentException)
            {
                return new List<Entry>(); // a damaged board starts over rather than stopping the results
            }
        }

        /// <summary><paramref name="a"/> ranks above <paramref name="b"/>.</summary>
        public static bool Beats(in Entry a, in Entry b) =>
            a.Round != b.Round ? a.Round > b.Round : a.Kills != b.Kills ? a.Kills > b.Kills : a.Time < b.Time;

        /// <summary>Where <paramref name="run"/> would sit (0 is first), or -1 if it doesn't make the board: no round
        /// reached, or a full board it doesn't beat. A tie sits below the run already there.</summary>
        public static int PlaceOf(IReadOnlyList<Entry> board, in Entry run)
        {
            if (run.Round < 1) return -1;
            int place = 0;
            while (place < board.Count && !Beats(run, board[place])) place++;
            return place < Size ? place : -1;
        }

        /// <summary>Saves <paramref name="run"/> if it makes the board; returns its place, or -1.</summary>
        public static int Add(in Entry run)
        {
            List<Entry> board = Load();
            int place = PlaceOf(board, run);
            if (place < 0) return -1;
            board.Insert(place, run);
            if (board.Count > Size) board.RemoveRange(Size, board.Count - Size);
            Save(board);
            return place;
        }

        /// <summary>Puts <paramref name="initials"/> on the run at <paramref name="place"/>.</summary>
        public static void Name(int place, string initials)
        {
            List<Entry> board = Load();
            if (place < 0 || place >= board.Count) return;
            Entry entry = board[place];
            entry.Initials = initials;
            board[place] = entry;
            Save(board);
        }

        private static void Save(List<Entry> board)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Saved { Entries = board }));
            PlayerPrefs.Save();
        }
    }
}
