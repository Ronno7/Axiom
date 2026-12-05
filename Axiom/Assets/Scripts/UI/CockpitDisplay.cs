using System.Collections.Generic;
using System.Text;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.UI
{
    /// <summary>
    /// The controller LCD during a level: an instrument panel on the player's hands that complements
    /// the HUD. Top row: speed bar and speed, with the recommended band inside a throttle zone. Bottom
    /// row: shield, targets and time, replaced by zone guidance, the control a lesson asks for (HOLD LOCK), a hit, a
    /// proximity warning or a lost throttle when those matter. Pause mirrors the selected menu item; results page
    /// through the run's stats.
    /// </summary>
    public sealed class CockpitDisplay
    {
        private const int BarCells = 10;
        private const float PageSeconds = 2f;

        private readonly LevelFlow flow;
        private readonly ShipFlight flight;
        private int lastShield;
        private float hitUntil;
        private List<string> resultPages;

        /// <summary>The initials being entered on the results' board, shown in place of the run's pages.</summary>
        public InitialsField Initials { get; set; }

        public CockpitDisplay(LevelFlow flow, ShipFlight flight)
        {
            this.flow = flow;
            this.flight = flight;
            lastShield = flow.ShieldRemaining;
        }

        /// <param name="band">Recommended band as fractions of the speed bar; ignored outside a zone.</param>
        /// <param name="guidance">+1 raise, -1 lower, 0 hold (inside a zone).</param>
        /// <param name="focused">The selected menu item, mirrored while paused.</param>
        /// <param name="prompt">The panel control the lesson's card asks for, in the panel's words, or null.</param>
        public void Show(ThrottleZone zone, Vector2 band, int guidance, ProximityAlarm proximity, string focused,
            string prompt)
        {
            float now = Time.unscaledTime;
            if (flow.ShieldRemaining < lastShield) hitUntil = now + 1.2f;
            lastShield = flow.ShieldRemaining;
            bool blink = now % 0.5f < 0.25f;

            string top, bottom;
            switch (flow.State)
            {
                case RunState.Paused:
                    top = LcdGlyph.Center(flow.PauseReason == PauseReason.ControllerLost ? "RECONNECTED" : "PAUSED");
                    bottom = focused == null ? "" : $"{LcdGlyph.Right} {focused}";
                    break;
                case RunState.Completed:
                case RunState.Failed:
                    if (Initials != null)
                    {
                        top = LcdGlyph.Center($"NEW RECORD #{Initials.Place}");
                        bottom = LcdGlyph.Spread("INITIALS", $"{Initials.Shown(0)}{Initials.Shown(1)}{Initials.Shown(2)}");
                        break;
                    }
                    bool completed = flow.Results.Completed;
                    top = completed ? $"{LcdGlyph.Target}LEVEL COMPLETE{LcdGlyph.Target}" : LcdGlyph.Center("SHIP DESTROYED");
                    resultPages ??= ResultPages(flow.Results);
                    bottom = resultPages[(int)(now / PageSeconds) % resultPages.Count];
                    break;
                default:
                    IShipRecovery recovery = flow.Recovery;
                    if (recovery != null && recovery.Active)
                    {
                        // SIGNAL LOST over the crash, then the rebuild's progress until control returns.
                        top = LcdGlyph.Center(recovery.SignalLost ? "SIGNAL LOST" : "REBUILDING");
                        bottom = recovery.SignalLost ? "" : LcdGlyph.Bar(recovery.BuildProgress, LcdGlyph.Columns);
                        break;
                    }
                    float speedFraction = ThrottleGauge.SpeedFraction(flight, flight.CurrentSpeed);
                    int speed = Mathf.RoundToInt(flight.CurrentSpeed);
                    top = (zone == null ? LcdGlyph.Bar(speedFraction, BarCells) : LcdGlyph.Bar(speedFraction, BarCells, band.x, band.y))
                        + $" {speed,2}M/S";
                    bottom = Status(zone, guidance, proximity, prompt, blink, now);
                    break;
            }
            ControllerService.Instance.Display.Show(top, bottom);
        }

        private string Status(ThrottleZone zone, int guidance, ProximityAlarm proximity, string prompt, bool blink,
            float now)
        {
            ControllerState controller = ControllerService.Instance.State;
            if (controller.Connected && !controller.ThrottleValid)
                return LcdGlyph.Center(now % 1f < 0.5f ? "THROTTLE LOST" : "HOLDING CRUISE");
            if (proximity.Active)
                return LcdGlyph.Center(proximity.Pulse ? "! PROXIMITY !" : "");
            if (now < hitUntil && blink)
                return LcdGlyph.Center($"SHIELD HIT {flow.ShieldRemaining}/{flow.ShieldMax}");
            if (prompt != null) return LcdGlyph.Center(prompt);
            if (zone == null && RunMode.FreeForAll)
                return LcdGlyph.Spread($"KILLS {flow.TargetsDestroyed}", UiScreens.FormatTime(flow.ElapsedTime));
            if (zone == null && RunMode.Arena) // the shield is on the panel's lights; the round fits beside the time
                return LcdGlyph.Spread($"ROUND {Mathf.Max(1, RunMode.ArenaRound)}", UiScreens.FormatTime(flow.ElapsedTime));
            if (zone == null)
                return LcdGlyph.Spread($"{Shields()} {LcdGlyph.Target}{flow.TargetsDestroyed}/{flow.TargetsTotal}",
                    UiScreens.FormatTime(flow.ElapsedTime));

            string kind = zone.Type == ThrottleZone.Kind.Slow ? "SLOW" : "FAST";
            if (guidance == 0) return LcdGlyph.Spread(kind, $"{LcdGlyph.Target} HOLD {LcdGlyph.Target}");
            char arrow = guidance < 0 ? LcdGlyph.Left : LcdGlyph.Right;
            string arrows = blink ? new string(arrow, 2) : "  ";
            return LcdGlyph.Spread(kind, arrows + (guidance < 0 ? " LOWER" : " RAISE"));
        }

        private string Shields() => Shields(flow.ShieldRemaining, flow.ShieldMax);

        private static string Shields(int remaining, int max)
        {
            var shields = new StringBuilder(max);
            for (int i = 0; i < max; i++)
                shields.Append(i < remaining ? LcdGlyph.ShieldUp : LcdGlyph.ShieldDown);
            return shields.ToString();
        }

        // The numbers captured when the run ended (the results screen shows the same ones), so the pages are
        // built once.
        private List<string> ResultPages(in RunResults results)
        {
            var pages = new List<string>();
            if (RunMode.FreeForAll) pages.Add(LcdGlyph.Spread("KILLS", results.TargetsDestroyed.ToString()));
            else if (RunMode.Arena) pages.Add(LcdGlyph.Spread("ROUND", RunMode.ArenaRound.ToString()));
            pages.Add(LcdGlyph.Spread("TIME", UiScreens.FormatTime(results.Time)));
            pages.Add(LcdGlyph.Spread("TARGETS", RunMode.Arena ? results.TargetsDestroyed.ToString()
                : $"{results.TargetsDestroyed}/{results.TargetsTotal}"));
            pages.Add(LcdGlyph.Spread("ACCURACY",
                results.ShotsFired == 0 ? "-" : $"{Mathf.RoundToInt(results.Accuracy * 100f)}%"));
            pages.Add(LcdGlyph.Spread("SHIELD", Shields(results.ShieldRemaining, results.ShieldMax)));
            return pages;
        }
    }
}
