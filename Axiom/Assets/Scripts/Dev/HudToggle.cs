#if UNITY_EDITOR || DEVELOPMENT_BUILD
using GeometricFlight.Core;
using GeometricFlight.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// F2 hides the HUD in flight for a clean view: the instruments, weapons panel, markers and guidance, and the
    /// screen's frame (its corners and status line). The title, the entry, pause and the results still show, so a menu
    /// is never hidden, and the choice holds across a retry. It installs itself in the Editor and in Development builds.
    /// </summary>
    public sealed class HudToggle : MonoBehaviour
    {
        /// <summary>The HUD is switched off for flight.</summary>
        public static bool Hidden { get; private set; }

        private LevelFlow flow;
        private UIDocument hud, frame;
        private bool applied;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(HudToggle));
            DontDestroyOnLoad(go);
            go.AddComponent<HudToggle>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        private void Start() => FindParts();
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindParts();

        private void FindParts()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            LevelUi level = FindAnyObjectByType<LevelUi>();
            MainMenu menu = FindAnyObjectByType<MainMenu>();
            hud = level != null ? level.GetComponent<UIDocument>() : null;
            frame = menu != null ? menu.GetComponent<UIDocument>() : null;
            applied = false;
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.f2Key.wasPressedThisFrame) Hidden = !Hidden;
            bool hide = Hidden && flow != null && flow.State == RunState.Playing && !flow.EntryHeld;
            if (hide == applied) return;
            Show(hud, !hide);
            Show(frame, !hide);
            applied = hide;
        }

        private static void Show(UIDocument document, bool show)
        {
            VisualElement root = document != null ? document.rootVisualElement : null;
            if (root != null)
                root.style.display = show ? new StyleEnum<DisplayStyle>(StyleKeyword.Null)
                    : new StyleEnum<DisplayStyle>(DisplayStyle.None);
        }
    }
}
#endif
