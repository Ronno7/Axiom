using System;
using System.Collections.Generic;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>Binds an OptionsPanel.uxml instance to GameSettings. Changes apply immediately and are saved when the
    /// panel closes. The title and pause menus each have a panel, so call <see cref="Refresh"/> when showing one.</summary>
    public sealed class OptionsPanel
    {
        public VisualElement Root { get; }
        public VisualElement FirstFocus => sensitivity;

        /// <summary>The line under the settings for each one, shown while it is selected.</summary>
        public static readonly (string Name, string Line)[] Hints =
        {
            ("steering-sensitivity", "How fast the ship turns for the same push of the stick."),
            ("invert-vertical", "Pull back to dive and push forward to climb."),
            ("cockpit-controller", "Looks for the cockpit on USB. A PC it has connected to before starts with this on."),
            ("controller-buzzer", "The cockpit's buzzer. Everything it says also shows on screen; 0% turns it off."),
            ("music-volume", "The music's level."),
            ("arcade-mode", "An old arcade monitor's look: scanlines, glow and a curved screen. Off for a flat, sharp picture."),
            ("screen-shake", "The view jolts on hits, kills and the EMP."),
            ("screen-flashes", "The screen's edge flashes on a hit, and tears when one shield cell is left."),
            ("reduced-entry", "Skips the build sequence and starts in the finished passage."),
            ("options-back", ""),
        };

        private readonly Label hint;
        private readonly Slider sensitivity;
        private readonly Action back;
        private readonly List<Action> refreshes = new List<Action>();

        public OptionsPanel(VisualElement root, Action back)
        {
            Root = root;
            this.back = back;

            sensitivity = root.Q<Slider>("steering-sensitivity");
            sensitivity.lowValue = GameSettings.MinSteeringSensitivity;
            sensitivity.highValue = GameSettings.MaxSteeringSensitivity;
            sensitivity.RegisterValueChangedCallback(e =>
            {
                // Snap to 5% steps so keyboard adjustment lands on round values.
                float snapped = Mathf.Round(e.newValue * 20f) / 20f;
                GameSettings.SteeringSensitivity = snapped;
                sensitivity.SetValueWithoutNotify(snapped);
                ShowSensitivity(snapped);
            });
            UiScreens.MarkFocusWithin(sensitivity);
            refreshes.Add(() =>
            {
                sensitivity.SetValueWithoutNotify(GameSettings.SteeringSensitivity);
                ShowSensitivity(GameSettings.SteeringSensitivity);
            });

            Bind("invert-vertical", () => GameSettings.InvertVertical, v => GameSettings.InvertVertical = v);
            Bind("cockpit-controller", () => GameSettings.CockpitEnabled, v =>
            {
                GameSettings.CockpitEnabled = v;
                ControllerService.Instance.RefreshLink();
            });
            BindLevel(root.Q<Slider>("controller-buzzer"), "Buzzer volume", () => GameSettings.BuzzerVolume, v =>
            {
                GameSettings.BuzzerVolume = v;
                ControllerService.Instance.SendBuzzerVolume();
                ControllerService.Instance.PreviewBuzzer();
            });
            Bind("arcade-mode", () => GameSettings.ArcadeMode, v => GameSettings.ArcadeMode = v);
            Bind("screen-shake", () => GameSettings.ScreenShake, v => GameSettings.ScreenShake = v);
            Bind("screen-flashes", () => GameSettings.ScreenFlashes, v => GameSettings.ScreenFlashes = v);
            Bind("reduced-entry", () => GameSettings.ReducedEntryAnimation, v => GameSettings.ReducedEntryAnimation = v);
            Slider music = root.Q<Slider>("music-volume");
            // Music only plays from a local folder beside the game; without one there is nothing to set.
            music.style.display = LocalMusic.Available ? DisplayStyle.Flex : DisplayStyle.None;
            root.Q("options-sound").style.display = music.style.display;
            BindLevel(music, "Music volume", () => GameSettings.MusicVolume, v => GameSettings.MusicVolume = v);
            hint = root.Q<Label>("options-hint");
            foreach (var (name, line) in Hints)
            {
                VisualElement field = root.Q(name);
                field?.RegisterCallback<FocusInEvent>(_ => hint.text = line);
            }
            Refresh();

            root.Q<Button>("options-back").clicked += Close;
        }

        /// <summary>Shows the current settings.</summary>
        public void Refresh()
        {
            if (hint != null) hint.text = Hints[0].Line;
            foreach (Action refresh in refreshes) refresh();
        }

        /// <summary>Saves and returns to the previous screen (Back button or Esc).</summary>
        public void Close()
        {
            GameSettings.Save();
            back();
        }

        private void Bind(string name, Func<bool> get, Action<bool> set)
        {
            Toggle toggle = Root.Q<Toggle>(name);
            toggle.RegisterValueChangedCallback(e => set(e.newValue));
            UiScreens.MarkFocusWithin(toggle);
            refreshes.Add(() => toggle.SetValueWithoutNotify(get()));
        }

        /// <summary>A 0 to 100% slider in 5% steps, its label showing the level.</summary>
        private void BindLevel(Slider slider, string label, Func<float> get, Action<float> set)
        {
            void Show(float value) => slider.label = $"{label}  {Mathf.RoundToInt(value * 100f)}%";
            slider.lowValue = 0f;
            slider.highValue = 1f;
            slider.RegisterValueChangedCallback(e =>
            {
                float snapped = Mathf.Round(e.newValue * 20f) / 20f;
                set(snapped);
                slider.SetValueWithoutNotify(snapped);
                Show(snapped);
            });
            UiScreens.MarkFocusWithin(slider);
            refreshes.Add(() =>
            {
                slider.SetValueWithoutNotify(get());
                Show(get());
            });
        }

        private void ShowSensitivity(float value) =>
            sensitivity.label = $"Steering sensitivity  {Mathf.RoundToInt(value * 100f)}%";
    }
}
