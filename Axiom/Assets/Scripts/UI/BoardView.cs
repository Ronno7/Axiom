using System.Collections.Generic;
using GeometricFlight.Core;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>Draws an arena mode's board into a list: a header, then a row per place. WAVES shows the round, kills and
    /// time; FREE FOR ALL the kills and ships lost. The pilot's own row is lit, and holds the initials field while
    /// they're entered. The results and the ARENA screen draw the same board.</summary>
    public static class BoardView
    {
        public static void Fill(VisualElement list, IReadOnlyList<ArenaBoard.Entry> board, RunMode.ArenaMode mode,
            int lit = -1, InitialsField field = null)
        {
            bool waves = mode == RunMode.ArenaMode.Waves;
            list.Clear();
            list.Add(waves ? Row("", "PILOT", "ROUND", "KILLS", "TIME", "board-row--header")
                : Row("", "PILOT", "KILLS", "LOST", "", "board-row--header"));
            for (int i = 0; i < board.Count; i++)
            {
                ArenaBoard.Entry entry = board[i];
                string modifier = i == lit ? "board-row--lit" : null;
                VisualElement row = waves
                    ? Row((i + 1).ToString(), entry.Initials, entry.Round.ToString(), entry.Kills.ToString(),
                        UiScreens.FormatTime(entry.Time), modifier)
                    : Row((i + 1).ToString(), entry.Initials, entry.Kills.ToString(), entry.Losses.ToString(), "", modifier);
                if (i == lit && field != null)
                {
                    field.AddToClassList("board-pilot");
                    row.RemoveAt(1);
                    row.Insert(1, field);
                }
                list.Add(row);
            }
        }

        private static VisualElement Row(string place, string pilot, string third, string fourth, string fifth,
            string modifier)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.AddToClassList("board-row");
            if (modifier != null) row.AddToClassList(modifier);
            row.Add(Cell(place, "board-place"));
            row.Add(Cell(pilot, "board-pilot"));
            row.Add(Cell(third, "board-round"));
            row.Add(Cell(fourth, "board-kills"));
            row.Add(Cell(fifth, "board-time"));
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
