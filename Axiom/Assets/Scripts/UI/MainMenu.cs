using GeometricFlight.Input;
using UnityEngine;
using UnityEngine.UIElements;

namespace GeometricFlight.UI
{
    /// <summary>Title screen: Play, Options, Help, Quit. Esc (UI cancel) returns from sub-screens.</summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenu : MonoBehaviour
    {
        /// <summary>PLAY was pressed; the entry takes it from here.</summary>
        public event System.Action PlayRequested;
        public bool Suspended { get; set; }
        [Tooltip("The 3D title, rendered by the MenuTitle camera on the Title layer.")]
        [SerializeField] private RenderTexture titleTexture;

        private static readonly string LcdTitle =
            LcdGlyph.Center($"{LcdGlyph.Target} A X I O M {LcdGlyph.Target}");

        private VisualElement root;
        private VisualElement titlePanel;
        private VisualElement helpPanel;
        private OptionsPanel options;
        private CalibrationPanel calibration;
        private Button playButton;
        private Button helpBack;

        private void OnEnable()
        {
            Time.timeScale = 1f;
            root = GetComponent<UIDocument>().rootVisualElement;
            titlePanel = root.Q("title-panel");
            helpPanel = root.Q("help-panel");
            options = new OptionsPanel(root.Q("options-panel"), ShowTitle, ShowCalibration);
            calibration = new CalibrationPanel(root.Q("calibration-panel"), ShowOptions);
            playButton = root.Q<Button>("play-button");
            helpBack = root.Q<Button>("help-back");
            if (titleTexture != null)
                root.Q("game-title").style.backgroundImage = Background.FromRenderTexture(titleTexture);

            playButton.clicked += RequestPlay;
            root.Q<Button>("options-button").clicked += () => { if (!Suspended) ShowOptions(); };
            root.Q<Button>("help-button").clicked += () => { if (!Suspended) UiScreens.ShowOnly(helpPanel, helpBack, Panels); };
            root.Q<Button>("quit-button").clicked += () => { if (!Suspended) UiScreens.QuitGame(); };
            helpBack.clicked += ShowTitle;
            root.RegisterCallback<NavigationCancelEvent>(_ => Back());
            ShowTitle();
        }

        private VisualElement[] Panels => new[] { titlePanel, options.Root, helpPanel, calibration.Root };

        /// <summary>PLAY, as the button presses it (the dev flight range presses it too).</summary>
        public void RequestPlay()
        {
            if (!Suspended) PlayRequested?.Invoke();
        }

        // The LCD mirrors the selected item; calibration replaces it while open.
        private void Update()
        {
            if (Suspended) return;
            // A click on empty space (or the window losing focus) leaves the title with nothing focused, and the
            // cockpit's FIRE and a pad's A press only the focused button: PLAY takes the focus back.
            if (titlePanel.resolvedStyle.display == DisplayStyle.Flex && root.focusController?.focusedElement == null)
                playButton.Focus();
            string focused = UiScreens.FocusedLabel(root);
            // On the LCD only: a cockpit left ARMED by the last pilot would skip the arming lesson, so ask for SAFE.
            ControllerState cockpit = ControllerService.Instance.State;
            bool armed = cockpit.Connected && cockpit.Armed;
            string bottom = armed ? $"{LcdGlyph.Right} ARM TO SAFE" : focused == null ? ""
                : focused == "PLAY" ? $"{LcdGlyph.Right} PLAY [FIRE]" : $"{LcdGlyph.Right} {focused}";
            ControllerService.Instance.Display.Show(LcdTitle, bottom);
            calibration.Tick();
        }

        private void ShowOptions()
        {
            options.Refresh();
            UiScreens.ShowOnly(options.Root, options.FirstFocus, Panels);
        }

        private void ShowCalibration()
        {
            calibration.Open();
            UiScreens.ShowOnly(calibration.Root, calibration.FirstFocus, Panels);
        }

        private void ShowTitle() => UiScreens.ShowOnly(titlePanel, playButton, Panels);

        private void Back()
        {
            if (Suspended) return;
            if (calibration.IsOpen) calibration.Cancel();
            else if (options.Root.resolvedStyle.display == DisplayStyle.Flex) options.Close();
            else if (helpPanel.resolvedStyle.display == DisplayStyle.Flex) ShowTitle();
        }
    }
}
