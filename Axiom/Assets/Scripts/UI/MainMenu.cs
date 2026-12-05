using GeometricFlight.Core;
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
        private VisualElement titleBoard, titleBoardList;
        private OptionsPanel options;
        private Button playButton;
        private Button helpBack;

        private void OnEnable()
        {
            Time.timeScale = 1f;
            root = GetComponent<UIDocument>().rootVisualElement;
            titlePanel = root.Q("title-panel");
            helpPanel = root.Q("help-panel");
            titleBoard = root.Q("title-board");
            titleBoardList = root.Q("title-board-list");
            options = new OptionsPanel(root.Q("options-panel"), ShowTitle);
            playButton = root.Q<Button>("play-button");
            helpBack = root.Q<Button>("help-back");
            if (titleTexture != null)
                root.Q("game-title").style.backgroundImage = Background.FromRenderTexture(titleTexture);

            playButton.clicked += RequestPlay;
            root.Q<Button>("arena-button").clicked += RequestArena;
            root.Q<Button>("options-button").clicked += () => { if (!Suspended) ShowOptions(); };
            root.Q<Button>("help-button").clicked += () => { if (!Suspended) ShowPanel(helpPanel, helpBack); };
            root.Q<Button>("quit-button").clicked += () => { if (!Suspended) UiScreens.QuitGame(); };
            helpBack.clicked += ShowTitle;
            root.RegisterCallback<NavigationCancelEvent>(_ => Back());
            ShowTitle();
        }

        private VisualElement[] Panels => new[] { titlePanel, options.Root, helpPanel };

        /// <summary>PLAY, as the button presses it (the dev flight range presses it too): the tutorial.</summary>
        public void RequestPlay() => Request(false);

        /// <summary>ARENA: the entry, then straight into the stadium for endless rounds.</summary>
        public void RequestArena() => Request(true);

        private void Request(bool arena)
        {
            if (Suspended) return;
            RunMode.Arena = arena;
            PlayRequested?.Invoke();
        }

        // The LCD mirrors the selected item.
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
                : focused == "PLAY" || focused == "ARENA" ? $"{LcdGlyph.Right} {focused} [FIRE]" : $"{LcdGlyph.Right} {focused}";
            ControllerService.Instance.Display.Show(LcdTitle, bottom);
        }

        private void ShowOptions()
        {
            options.Refresh();
            ShowPanel(options.Root, options.FirstFocus);
        }

        private void ShowTitle() => ShowPanel(titlePanel, playButton);

        /// <summary>One of the title's panels; the arena's board shows beside the title once it has a run.</summary>
        private void ShowPanel(VisualElement panel, VisualElement focus)
        {
            UiScreens.ShowOnly(panel, focus, Panels);
            var board = panel == titlePanel ? ArenaBoard.Load() : null;
            bool shown = board != null && board.Count > 0;
            titleBoard.style.display = shown ? DisplayStyle.Flex : DisplayStyle.None;
            if (shown) BoardView.Fill(titleBoardList, board);
        }

        private void Back()
        {
            if (Suspended) return;
            if (options.Root.resolvedStyle.display == DisplayStyle.Flex) options.Close();
            else if (helpPanel.resolvedStyle.display == DisplayStyle.Flex) ShowTitle();
        }
    }
}
