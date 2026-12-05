using GeometricFlight.Core;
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
        /// <summary>The best completed time on this machine, for the end card.</summary>
        public const string BestKey = "axiom.bestTime";
        private readonly Button resumeButton, nextButton, resultsMenuButton, helpBack;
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
            bestRow = root.Q("best-row");
            resultsTitle = root.Q<Label>("results-title");
            options = new OptionsPanel(root.Q("options-panel"), ShowPause);
            resumeButton = root.Q<Button>("resume-button");
            nextButton = root.Q<Button>("next-button");
            helpBack = root.Q<Button>("help-back");
            resultsMenuButton = root.Q<Button>("results-menu-button");

            resumeButton.clicked += flow.Resume;
            root.Q<Button>("pause-options-button").clicked += ShowOptions;
            root.Q<Button>("pause-help-button").clicked += () => ShowOverlay(helpPanel, helpBack);
            root.Q<Button>("pause-menu-button").clicked += flow.ExitToMenu;
            helpBack.clicked += ShowPause;
            nextButton.clicked += flow.Continue;
            resultsMenuButton.clicked += flow.ExitToMenu;

            flow.StateChanged += OnStateChanged;
            flow.LeaveSubmenu = LeaveSubmenu;
            root.RegisterCallback<NavigationCancelEvent>(OnCancel);
            ShowOverlay(null, null);
        }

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

        private void ShowPause() => ShowOverlay(pausePanel, resumeButton);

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
            resultsTitle.text = RunMode.Arena ? "ROUND " + RunMode.ArenaRound : completed ? flow.CompletedTitle : "SHIP DESTROYED";
            SetStat("result-time", UiScreens.FormatTime(results.Time));
            // The arena mode has no fixed total (the rail it skips isn't counted): just the kills.
            SetStat("result-targets", RunMode.Arena ? results.TargetsDestroyed.ToString()
                : $"{results.TargetsDestroyed} / {results.TargetsTotal}");
            SetStat("result-accuracy", results.ShotsFired == 0 ? "-" : $"{Mathf.RoundToInt(results.Accuracy * 100f)}%");
            SetStat("result-shield", $"{results.ShieldRemaining} / {results.ShieldMax}");
            if (RunMode.Arena) ShowBestRound();
            else ShowBestTime(completed, results.Time);
            bool canContinue = completed && flow.HasNextLevel;
            nextButton.style.display = canContinue ? DisplayStyle.Flex : DisplayStyle.None;
            hud.style.display = DisplayStyle.None;
            // The last completed level (or a finished tutorial) offers the menu first, not a replay.
            ShowOverlay(resultsPanel, canContinue ? nextButton : resultsMenuButton);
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
