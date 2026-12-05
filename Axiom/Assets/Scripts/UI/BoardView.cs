using System.Collections.Generic;
using GeometricFlight.Core;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>Draws the arena board into a list: a header, then a row per place (place, pilot, round, kills, time).
    /// The pilot's own row is lit, and holds the initials field while they're entered. The results and the title
    /// draw the same board.</summary>
    public static class BoardView
    {
        public static void Fill(VisualElement list, IReadOnlyList<ArenaBoard.Entry> board, int lit = -1,
            InitialsField field = null)
        {
            list.Clear();
            list.Add(Row("", "PILOT", "ROUND", "KILLS", "TIME", "board-row--header"));
            for (int i = 0; i < board.Count; i++)
            {
                ArenaBoard.Entry entry = board[i];
                VisualElement row = Row((i + 1).ToString(), entry.Initials, entry.Round.ToString(),
                    entry.Kills.ToString(), UiScreens.FormatTime(entry.Time), i == lit ? "board-row--lit" : null);
                if (i == lit && field != null)
                {
                    field.AddToClassList("board-pilot");
                    row.RemoveAt(1);
                    row.Insert(1, field);
                }
                list.Add(row);
            }
        }

        private static VisualElement Row(string place, string pilot, string round, string kills, string time,
            string modifier)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("board-row");
            if (modifier != null) row.AddToClassList(modifier);
            row.Add(Cell(place, "board-place"));
            row.Add(Cell(pilot, "board-pilot"));
            row.Add(Cell(round, "board-round"));
            row.Add(Cell(kills, "board-kills"));
            row.Add(Cell(time, "board-time"));
            return row;
        }

        private static Label Cell(string text, string column)
        {
            var label = new Label(text) { pickingMode = PickingMode.Ignore };
            label.AddToClassList("board-cell");
            label.AddToClassList(column);
            return label;
        }
    }
}
