using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// An arena mode's board on this machine: its ten best runs. WAVES ranks by the round reached, then the kills, then
    /// the shorter time; FREE FOR ALL and RIBBON BATTLE by kills, then the fewer ships lost. A run that makes the board is saved the moment
    /// it ends, as <see cref="Unnamed"/> until the pilot enters initials, so a pilot who walks away keeps the place.
    /// </summary>
    public sealed class ArenaBoard
    {
        public const int Size = 10;
        public const string Unnamed = "---";

        public static readonly ArenaBoard Waves = new ArenaBoard("axiom.arenaBoard", ByRound, run => run.Round >= 1);
        public static readonly ArenaBoard FreeForAll =
            new ArenaBoard("axiom.arenaBoard.freeForAll", ByKills, run => run.Kills >= 1);

        public static readonly ArenaBoard RibbonBattle =
            new ArenaBoard("axiom.arenaBoard.ribbonBattle", ByKills, run => run.Kills >= 1);

        /// <summary>The board of <paramref name="mode"/>.</summary>
        public static ArenaBoard Of(RunMode.ArenaMode mode) =>
            mode == RunMode.ArenaMode.FreeForAll ? FreeForAll : mode == RunMode.ArenaMode.RibbonBattle ? RibbonBattle : Waves;

        [Serializable]
        public struct Entry
        {
            public string Initials;
            public int Round;
            public int Kills;
            public float Time;
            public int Losses;

            public Entry(string initials, int round, int kills, float time, int losses = 0)
            {
                Initials = initials;
                Round = round;
                Kills = kills;
                Time = time;
                Losses = losses;
            }
        }

        [Serializable]
        private sealed class Saved
        {
            public List<Entry> Entries = new List<Entry>();
        }

        /// <summary>The PlayerPrefs key the board is kept under.</summary>
        public string Key { get; }

        private readonly Func<Entry, Entry, bool> beats;
        private readonly Predicate<Entry> counts;

        private ArenaBoard(string key, Func<Entry, Entry, bool> beats, Predicate<Entry> counts)
        {
            Key = key;
            this.beats = beats;
            this.counts = counts;
        }

        /// <summary>WAVES: a later round, then more kills, then the shorter time.</summary>
        public static bool ByRound(Entry a, Entry b) =>
            a.Round != b.Round ? a.Round > b.Round : a.Kills != b.Kills ? a.Kills > b.Kills : a.Time < b.Time;

        /// <summary>FREE FOR ALL: more kills, then fewer ships lost.</summary>
        public static bool ByKills(Entry a, Entry b) => a.Kills != b.Kills ? a.Kills > b.Kills : a.Losses < b.Losses;

        /// <summary><paramref name="a"/> ranks above <paramref name="b"/> on this board.</summary>
        public bool Beats(in Entry a, in Entry b) => beats(a, b);

        /// <summary>The board, best first.</summary>
        public List<Entry> Load()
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

        /// <summary>Where <paramref name="run"/> would sit (0 is first), or -1 if it doesn't make the board: nothing to
        /// rank (no round reached, no kill), or a full board it doesn't beat. A tie sits below the run already there.</summary>
        public int PlaceOf(IReadOnlyList<Entry> board, in Entry run)
        {
            if (!counts(run)) return -1;
            int place = 0;
            while (place < board.Count && !Beats(run, board[place])) place++;
            return place < Size ? place : -1;
        }

        /// <summary>Saves <paramref name="run"/> if it makes the board; returns its place, or -1.</summary>
        public int Add(in Entry run)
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
        public void Name(int place, string initials)
        {
            List<Entry> board = Load();
            if (place < 0 || place >= board.Count) return;
            Entry entry = board[place];
            entry.Initials = initials;
            board[place] = entry;
            Save(board);
        }

        private void Save(List<Entry> board)
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(new Saved { Entries = board }));
            PlayerPrefs.Save();
        }
    }
}
