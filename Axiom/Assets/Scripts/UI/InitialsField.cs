using System;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>
    /// Three letters entered the arcade way, the same on every device: up and down turn the current letter, right or
    /// a press (FIRE, A, Enter) moves to the next, left goes back, and a press on the last letter confirms. The
    /// cockpit's stick and FIRE arrive as the same navigation events as the keys (<see cref="CockpitMenuNavigation"/>).
    /// </summary>
    public sealed class InitialsField : VisualElement
    {
        public const int Length = 3;
        private const string Letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        private const long BlinkMs = 280;

        private readonly char[] letters = { 'A', 'A', 'A' };
        private readonly Label[] cells = new Label[Length];
        private bool lit = true;

        /// <summary>The initials, once the last letter is pressed.</summary>
        public event Action<string> Confirmed;

        /// <summary>The letter being set, 0 to 2.</summary>
        public int Cell { get; private set; }
        public bool Done { get; private set; }
        public string Text => new string(letters);
        /// <summary>The place on the board these initials name, 1 first (shown on the cockpit's LCD).</summary>
        public int Place { get; }

        public InitialsField(int place)
        {
            Place = place;
            focusable = true;
            AddToClassList("initials");
            for (int i = 0; i < Length; i++)
            {
                cells[i] = new Label();
                cells[i].AddToClassList("initials__cell");
                Add(cells[i]);
            }
            RegisterCallback<NavigationMoveEvent>(OnMove);
            RegisterCallback<NavigationSubmitEvent>(OnSubmit);
            schedule.Execute(() =>
            {
                lit = !lit;
                Refresh();
            }).Every(BlinkMs).Until(() => Done);
            Refresh();
        }

        /// <summary>The letter at <paramref name="cell"/> as the LCD shows it: the current one blinks.</summary>
        public char Shown(int cell) => !Done && cell == Cell && !lit ? '_' : letters[cell];

        /// <summary>Turns the current letter by <paramref name="steps"/>, Z wrapping to A.</summary>
        public void Turn(int steps)
        {
            if (Done) return;
            int index = Letters.IndexOf(letters[Cell]);
            letters[Cell] = Letters[((index + steps) % Letters.Length + Letters.Length) % Letters.Length];
            lit = true;
            Refresh();
        }

        /// <summary>On to the next letter; past the last, the initials are confirmed.</summary>
        public void Next()
        {
            if (Done) return;
            if (Cell < Length - 1) Cell++;
            else Done = true;
            lit = true;
            Refresh();
            if (Done) Confirmed?.Invoke(Text);
        }

        public void Previous()
        {
            if (Done || Cell == 0) return;
            Cell--;
            lit = true;
            Refresh();
        }

        private void OnMove(NavigationMoveEvent e)
        {
            switch (e.direction)
            {
                case NavigationMoveEvent.Direction.Up: Turn(1); break;
                case NavigationMoveEvent.Direction.Down: Turn(-1); break;
                case NavigationMoveEvent.Direction.Left: Previous(); break;
                case NavigationMoveEvent.Direction.Right: if (Cell < Length - 1) Next(); break;
                default: return;
            }
            // The letters keep the focus: a move turns a letter, never steps to a button.
            focusController?.IgnoreEvent(e);
            e.StopPropagation();
        }

        private void OnSubmit(NavigationSubmitEvent e)
        {
            Next();
            e.StopPropagation();
        }

        private void Refresh()
        {
            for (int i = 0; i < Length; i++)
            {
                cells[i].text = letters[i].ToString();
                bool current = !Done && i == Cell;
                cells[i].EnableInClassList("initials__cell--current", current);
                cells[i].EnableInClassList("initials__cell--dim", current && !lit);
            }
        }
    }
}
