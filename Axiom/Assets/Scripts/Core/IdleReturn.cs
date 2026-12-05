using GeometricFlight.Input;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Core
{
    /// <summary>
    /// Returns a run nobody is touching to the title, so the next pilot at a live demo always meets it: 45 s on the
    /// results screen, 90 s in flight. A paused run waits for its pilot. Any key, button, stick or cockpit control counts as a touch; the title and
    /// the entry never time out. Installs itself, in every build.
    /// </summary>
    public sealed class IdleReturn : MonoBehaviour
    {
        public const float IdleOnScreens = 45f, IdleInFlight = 90f;

        private LevelFlow flow;
        private ControllerState lastCockpit;
        private System.IDisposable anyButton;
        private float lastTouch;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(IdleReturn));
            DontDestroyOnLoad(go);
            go.AddComponent<IdleReturn>();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            anyButton = InputSystem.onAnyButtonPress.Call(_ => Touched());
            Find();
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
            anyButton?.Dispose();
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Find();

        private void Find()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            Touched();
        }

        private void Touched() => lastTouch = Time.unscaledTime;

        /// <summary>Whether a run idle for <paramref name="idleFor"/> seconds goes back to the title: on the results screen
        /// or in flight; never from the title, during the entry or while paused.</summary>
        public static bool ShouldReturn(bool onTitle, bool inEntry, bool paused, bool onScreen, float idleFor) =>
            !onTitle && !inEntry && !paused && idleFor > (onScreen ? IdleOnScreens : IdleInFlight);

        private void Update()
        {
            if (flow == null) return;
            WatchSticks();
            bool onTitle = flow.EntryHeld && !flow.EntryStarted, inEntry = flow.EntryHeld && flow.EntryStarted;
            bool paused = flow.State == RunState.Paused;
            if (!ShouldReturn(onTitle, inEntry, paused, flow.State != RunState.Playing, Time.unscaledTime - lastTouch)) return;
            Touched();
            flow.ExitToMenu();
        }

        /// <summary>Sticks and the cockpit count as touches too; buttons and keys are caught by the input system.</summary>
        private void WatchSticks()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && (pad.leftStick.ReadValue().sqrMagnitude > 0.04f || pad.rightStick.ReadValue().sqrMagnitude > 0.04f))
                Touched();
            ControllerService cockpit = ControllerService.Current;
            if (cockpit == null) return;
            ControllerState s = cockpit.State;
            if (s.Connected && ((s.Stick - lastCockpit.Stick).sqrMagnitude > 0.0025f || Mathf.Abs(s.Throttle - lastCockpit.Throttle) > 0.02f
                    || s.Fire != lastCockpit.Fire || s.LockHeld != lastCockpit.LockHeld || s.EmpHeld != lastCockpit.EmpHeld
                    || s.Armed != lastCockpit.Armed || s.RibbonHeld != lastCockpit.RibbonHeld || s.MenuPressed))
                Touched();
            lastCockpit = s;
        }
    }
}
