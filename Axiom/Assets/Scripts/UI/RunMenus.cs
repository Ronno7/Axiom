using GeometricFlight.Core;
using GeometricFlight.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>The menus over a run: pause with Options and Help, and the results. Observes LevelFlow and
    /// calls its public actions; owns no rules. A UI cancel (B on a pad, or Esc) steps back as the pause input does.</summary>
    public sealed class RunMenus
    {
        private readonly LevelFlow flow;
        private readonly VisualElement root, screen, hud, pausePanel, resultsPanel, helpPanel, bestRow;
        private readonly VisualElement resultsBoard, boardList, boardPrompt, boardHint, resultsButtons;
        private readonly Label resultsBoardTitle;
        private InitialsField initials;
        private readonly HelpPanel help;
        private readonly VisualElement pauseCard;
        /// <summary>The best completed time on this machine, for the end card.</summary>
        public const string BestKey = "axiom.bestTime";
        private readonly Button resumeButton, nextButton, resultsMenuButton, helpBack, againButton;
        private readonly Label resultsTitle;
        private readonly DamageFeedback damageFeedback;
        private readonly OptionsPanel options;
        private readonly float failedResultsDelay, completedResultsDelay;
        private VisualElement shownPanel;

        public RunMenus(VisualElement root, LevelFlow flow, DamageFeedback damageFeedback, float failedResultsDelay,
            float completedResultsDelay)
        {
            this.root = root;
            this.flow = flow;
            this.damageFeedback = damageFeedback;
            this.failedResultsDelay = failedResultsDelay;
            this.completedResultsDelay = completedResultsDelay;
            screen = root.Q("screen");
            hud = root.Q("hud");
            pausePanel = root.Q("pause-panel");
            resultsPanel = root.Q("results-panel");
            helpPanel = root.Q("help-panel");
            help = new HelpPanel(helpPanel);
            pauseCard = root.Q("pause-card");
            bestRow = root.Q("best-row");
            resultsBoard = root.Q("results-board");
            boardList = root.Q("board-list");
            boardPrompt = root.Q("board-prompt");
            boardHint = root.Q("board-hint");
            resultsBoardTitle = root.Q<Label>("results-board-title");
            resultsButtons = root.Q(className: "results-buttons");
            resultsTitle = root.Q<Label>("results-title");
            options = new OptionsPanel(root.Q("options-panel"), ShowPause);
            resumeButton = root.Q<Button>("resume-button");
            nextButton = root.Q<Button>("next-button");
            helpBack = root.Q<Button>("help-back");
            resultsMenuButton = root.Q<Button>("results-menu-button");
            againButton = root.Q<Button>("again-button");

            resumeButton.clicked += flow.Resume;
            root.Q<Button>("pause-options-button").clicked += ShowOptions;
            root.Q<Button>("pause-help-button").clicked += () => ShowOverlay(helpPanel, help.Open());
            root.Q<Button>("pause-menu-button").clicked += flow.ExitToMenu;
            helpBack.clicked += ShowPause;
            nextButton.clicked += flow.Continue;
            resultsMenuButton.clicked += flow.ExitToMenu;
            againButton.clicked += FlyAgain;

            flow.StateChanged += OnStateChanged;
            flow.LeaveSubmenu = LeaveSubmenu;
            root.RegisterCallback<NavigationCancelEvent>(OnCancel);
            ShowOverlay(null, null);
        }

        /// <summary>The initials being entered on the results' board, or null (the cockpit's LCD mirrors them).</summary>
        public InitialsField Entering => initials != null && !initials.Done ? initials : null;

        public void Detach()
        {
            flow.StateChanged -= OnStateChanged;
            flow.LeaveSubmenu = null;
            root.UnregisterCallback<NavigationCancelEvent>(OnCancel);
        }

        private void OnCancel(NavigationCancelEvent _) => flow.Back();

        private void ShowOptions()
        {
            options.Refresh();
            ShowOverlay(options.Root, options.FirstFocus);
        }

        private void OnStateChanged(RunState state)
        {
            switch (state)
            {
                case RunState.Playing:
                    ShowOverlay(null, null);
                    break;
                case RunState.Paused: ShowPause(); break;
                case RunState.Completed:
                    screen.schedule.Execute(ShowResults).ExecuteLater((long)(completedResultsDelay * 1000f));
                    break;
                case RunState.Failed:
                    screen.schedule.Execute(ShowResults).ExecuteLater((long)(failedResultsDelay * 1000f));
                    break;
            }
        }

        private void ShowPause()
        {
            ShowRunCard();
            ShowOverlay(pausePanel, resumeButton);
        }

        /// <summary>Where the run stands, beside the pause menu's buttons, in the results' terms.</summary>
        private void ShowRunCard()
        {
            if (pauseCard == null) return;
            RunResults run = flow.SoFar;
            pauseCard.Q<Label>("pause-time").text = UiScreens.FormatTime(run.Time);
            pauseCard.Q("pause-round-row").style.display = RunMode.Arena && !RunMode.FreeForAll ? DisplayStyle.Flex
                : DisplayStyle.None;
            pauseCard.Q<Label>("pause-round").text = Mathf.Max(1, RunMode.ArenaRound).ToString();
            pauseCard.Q<Label>("pause-targets").text = RunMode.Arena ? run.TargetsDestroyed.ToString()
                : $"{run.TargetsDestroyed} / {run.TargetsTotal}";
            pauseCard.Q<Label>("pause-shield").text = $"{run.ShieldRemaining} / {run.ShieldMax}";
            pauseCard.Q<Label>("pause-accuracy").text = run.ShotsFired == 0 ? "-"
                : $"{Mathf.RoundToInt(run.Accuracy * 100f)}%";
        }

        /// <summary>A step back leaves a submenu, as on the title screen.</summary>
        private bool LeaveSubmenu()
        {
            if (shownPanel == options.Root) options.Close();
            else if (shownPanel == helpPanel) ShowPause();
            else return false;
            return true;
        }

        private void ShowResults()
        {
            // The numbers captured when the run ended (the cockpit LCD shows the same ones).
            RunResults results = flow.Results;
            bool completed = results.Completed;
            resultsTitle.text = RunMode.FreeForAll ? "FREE FOR ALL" : RunMode.Arena ? "ROUND " + RunMode.ArenaRound
                : completed ? flow.CompletedTitle : "SHIP DESTROYED";
            SetStat("result-time", UiScreens.FormatTime(results.Time));
            // The arena mode has no fixed total (the rail it skips isn't counted): just the kills.
            SetStat("result-targets", RunMode.Arena ? results.TargetsDestroyed.ToString()
                : $"{results.TargetsDestroyed} / {results.TargetsTotal}");
            SetStat("result-accuracy", results.ShotsFired == 0 ? "-" : $"{Mathf.RoundToInt(results.Accuracy * 100f)}%");
            SetStat("result-shield", $"{results.ShieldRemaining} / {results.ShieldMax}");
            if (RunMode.FreeForAll) bestRow.style.display = DisplayStyle.None; // its board says it
            else if (RunMode.Arena) ShowBestRound();
            else ShowBestTime(completed, results.Time);
            bool canContinue = completed && flow.HasNextLevel;
            nextButton.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
            hud.style.display = DisplayStyle.None;
            resultsPanel.EnableInClassList("panel--wide", RunMode.Arena);
            againButton.style.display = RunMode.Arena ? DisplayStyle.Flex : DisplayStyle.None;
            resultsBoard.style.display = RunMode.Arena ? DisplayStyle.Flex : DisplayStyle.None;
            VisualElement naming = RunMode.Arena ? ShowBoard(results) : null;
            // The last completed level (or a finished tutorial) offers the menu first, not a replay; the arena mode
            // offers the next pilot's turn first.
            ShowOverlay(resultsPanel, naming ?? (canContinue ? nextButton : RunMode.Arena ? againButton : resultsMenuButton));
        }

        /// <summary>The arena's board beside the results. A run that makes it is saved now, and its row takes the
        /// pilot's initials before the buttons come back; returns the initials to focus, or null.</summary>
        private VisualElement ShowBoard(in RunResults results)
        {
            ArenaBoard board = ArenaBoard.Of(RunMode.Mode);
            RunMode.ArenaMode mode = RunMode.Mode;
            resultsBoardTitle.text = (mode == RunMode.ArenaMode.FreeForAll ? "FREE FOR ALL" : "WAVES") + " · TOP PILOTS";
            int place = board.Add(new ArenaBoard.Entry(ArenaBoard.Unnamed, RunMode.ArenaRound,
                results.TargetsDestroyed, results.Time, RunMode.ArenaLosses));
            initials = place >= 0 ? new InitialsField(place + 1) : null;
            boardPrompt.style.display = initials != null ? DisplayStyle.Flex : DisplayStyle.None;
            boardHint.style.display = boardPrompt.style.display;
            resultsButtons.style.display = initials != null ? DisplayStyle.None : DisplayStyle.Flex;
            BoardView.Fill(boardList, board.Load(), mode, place, initials);
            if (initials == null) return null;
            initials.Confirmed += name =>
            {
                board.Name(place, name);
                BoardView.Fill(boardList, board.Load(), mode, place);
                boardPrompt.style.display = DisplayStyle.None;
                boardHint.style.display = DisplayStyle.None;
                resultsButtons.style.display = DisplayStyle.Flex;
                againButton.schedule.Execute(againButton.Focus);
            };
            return initials;
        }

        /// <summary>The best completed time on this machine; a faster completed run is the new best.</summary>
        private void ShowBestTime(bool completed, float time)
        {
            float best = PlayerPrefs.GetFloat(BestKey, 0f);
            bool newBest = completed && (best <= 0f || time < best);
            if (newBest)
            {
                best = time;
                PlayerPrefs.SetFloat(BestKey, best);
                PlayerPrefs.Save();
            }
            if (bestRow == null) return;
            bestRow.style.display = best > 0f ? DisplayStyle.Flex : DisplayStyle.None;
            if (best > 0f) SetStat("result-best", UiScreens.FormatTime(best) + (newBest ? "  NEW" : ""));
        }

        /// <summary>The arena mode: the furthest round reached on this machine; a later one is the new best.</summary>
        private void ShowBestRound()
        {
            int round = RunMode.ArenaRound, best = PlayerPrefs.GetInt(RunMode.BestArenaKey, 0);
            bool newBest = round > best;
            if (newBest)
            {
                best = round;
                PlayerPrefs.SetInt(RunMode.BestArenaKey, best);
                PlayerPrefs.Save();
            }
            if (bestRow == null) return;
            bestRow.style.display = best > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            if (best > 0) SetStat("result-best", "ROUND " + best + (newBest ? "  NEW" : ""));
        }

        /// <summary>Another arena run at once, on the device that flew this one.</summary>
        private void FlyAgain()
        {
            RunMode.FlyAgain = true;
            RunMode.AgainOnCockpit = ControllerService.Current != null && ControllerService.Current.FliesRun;
            flow.ExitToMenu();
        }

        private void SetStat(string name, string value) => resultsPanel.Q<Label>(name).text = value;

        private void ShowOverlay(VisualElement panel, VisualElement focus)
        {
            if (panel != null) damageFeedback.ResetPulse();
            shownPanel = panel;
            screen.EnableInClassList("screen--dimmed", panel != null);
            UiScreens.ShowOnly(panel, focus, pausePanel, resultsPanel, options.Root, helpPanel);
        }
    }
}
