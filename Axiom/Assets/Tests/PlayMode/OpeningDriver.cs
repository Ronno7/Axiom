using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Dev;
using GeometricFlight.Input;
using GeometricFlight.Player;
using GeometricFlight.Presentation;
using GeometricFlight.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace GeometricFlight.Tests
{
    /// <summary>Plays the real Opening scene through the simulated cockpit: finds its parts, reads and presses its UI,
    /// and flies its lessons. Tests jump along the course, so the hull stays off after the entry; real collisions are
    /// left to a person flying it. Every wait goes through <see cref="Wait"/> or <see cref="Until"/>, so
    /// <see cref="Tick"/> runs each frame.</summary>
    internal sealed class OpeningDriver
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly string HitTone = ControllerProtocol.NotesBody(CockpitSounds.ShieldHit);

        private static readonly FieldInfo FlightState = typeof(ShipFlight).GetField("state", Private);
        private static readonly FieldInfo StepStarted = typeof(ArenaLessons).GetField("stepStarted", Private);
        private static readonly FieldInfo Checkpoints = typeof(TutorialCourse).GetField("checkpoints", Private);
        private static readonly FieldInfo Objective = typeof(GuidanceDisplay).GetField("objective", Private);

        private readonly string captureFolder;
        private bool acquireCaptured;
        private Action restoreSettings;
        private Keyboard keyboard;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior realBackground;
        private InputSettings.EditorInputBehaviorInPlayMode realEditorInput;
        private ShipHull hull;
        private MainMenu menu;

        public OpeningDriver(string displayName)
        {
            captureFolder = Path.Combine(Application.dataPath, "..", "Temp", "Captures", "OpeningRun", displayName);
        }

        public LevelFlow Flow { get; private set; }
        public OpeningEntry Entry { get; private set; }
        public ShipFlight Flight { get; private set; }
        public ShipShield Shield { get; private set; }
        public LockOnWeapon Missiles { get; private set; }
        public EmpWeapon Emp { get; private set; }
        public PlayerWeapon Gun { get; private set; }
        public MasterArmInput Authority { get; private set; }
        public ArenaLessons Lessons { get; private set; }
        public TutorialCourse Course { get; private set; }
        public LevelUi Ui { get; private set; }
        public WeaponsDisplay Weapons { get; private set; }
        public SimulatedLineTransport Cockpit { get; private set; }
        public List<string> Warnings { get; } = new List<string>();
        /// <summary>Keeps the nose on the current wave's nearest live target.</summary>
        public bool ChaseWave { get; set; }

        private VisualElement HudRoot => Ui.GetComponent<UIDocument>().rootVisualElement;
        private VisualElement MenuRoot => menu.GetComponent<UIDocument>().rootVisualElement;

        public float FirstCheckpointZ => ((TutorialCourse.Checkpoint[])Checkpoints.GetValue(Course))[0].z;
        public int HitTones => Tones(HitTone);
        /// <summary>How many times the cockpit has been sent this buzzer line.</summary>
        public int Tones(string tone) => Cockpit.SentLines().Count(line => line.StartsWith(tone));

        /// <summary>The guidance panel's line as the player reads it.</summary>
        public string Header
        {
            get
            {
                VisualElement line = HudRoot.Q("guidance-address");
                if (line == null || line.resolvedStyle.display == DisplayStyle.None) return "";
                return string.Join(" ", line.Query<Label>().ToList().Select(l => l.text).Where(t => !string.IsNullOrEmpty(t)));
            }
        }

        /// <summary>Starts from the title screen with a fresh simulated cockpit. No real port opens, and the
        /// player's saved settings come back in <see cref="Close"/>.</summary>
        public IEnumerator Load(bool crt)
        {
            Application.runInBackground = true;
            Application.logMessageReceived += RecordWarning;
            bool wasCrt = GameSettings.ArcadeMode, wasReduced = GameSettings.ReducedEntryAnimation;
            bool wasInverted = GameSettings.InvertVertical;
            float wasBuzzer = GameSettings.BuzzerVolume;
            bool wasCockpit = GameSettings.CockpitEnabled;
            // A test's run can reach the results, which keep the best time: the player's own record comes back.
            bool hadBest = PlayerPrefs.HasKey(RunMenus.BestKey);
            float best = PlayerPrefs.GetFloat(RunMenus.BestKey, 0f);
            restoreSettings = () =>
            {
                if (hadBest) PlayerPrefs.SetFloat(RunMenus.BestKey, best);
                else PlayerPrefs.DeleteKey(RunMenus.BestKey);
                GameSettings.ArcadeMode = wasCrt;
                GameSettings.ReducedEntryAnimation = wasReduced;
                GameSettings.InvertVertical = wasInverted;
                GameSettings.BuzzerVolume = wasBuzzer;
                GameSettings.CockpitEnabled = wasCockpit;
                GameSettings.Save();
            };
            DevCheats.Suspended = true; // A developer's saved god mode would hide the hits these tests count.
            GameSettings.CockpitEnabled = false;
            GameSettings.ArcadeMode = crt;
            GameSettings.ReducedEntryAnimation = false;
            GameSettings.BuzzerVolume = GameSettings.DefaultBuzzerVolume;

            ControllerService.Instance.UseSimulator(true);
            Cockpit = ControllerService.Instance.Simulator;
            Hands();
            Cockpit.SetArmed(false);
            Cockpit.SetLock(false);
            Cockpit.SetEmp(false);

            SceneManager.LoadScene("Opening");
            yield return SceneReady(null);
            yield return Until("the simulated cockpit connects", () => ControllerService.Instance.State.Connected, 5f);
        }

        public void Close()
        {
            Application.logMessageReceived -= RecordWarning;
            restoreSettings?.Invoke();
            DevCheats.Suspended = false;
            if (keyboard == null && pad == null) return;
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            if (pad != null) InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = realBackground;
            InputSystem.settings.editorInputBehaviorInPlayMode = realEditorInput;
        }

        /// <summary>Follows a button that reloads the scene.</summary>
        public IEnumerator Reloaded() => SceneReady(Flow);

        private IEnumerator SceneReady(LevelFlow previous)
        {
            yield return null;
            yield return Until("the scene loads", () =>
            {
                var loaded = UnityEngine.Object.FindAnyObjectByType<LevelFlow>();
                return loaded != null && loaded != previous;
            }, 15f);
            yield return Wait(1f); // The menu panels lay out; the entry refuses PLAY before they do.
            FindParts();
        }

        private void FindParts()
        {
            Flow = UnityEngine.Object.FindAnyObjectByType<LevelFlow>();
            Entry = UnityEngine.Object.FindAnyObjectByType<OpeningEntry>();
            Flight = UnityEngine.Object.FindAnyObjectByType<ShipFlight>();
            Lessons = UnityEngine.Object.FindAnyObjectByType<ArenaLessons>();
            Course = UnityEngine.Object.FindAnyObjectByType<TutorialCourse>();
            Ui = UnityEngine.Object.FindAnyObjectByType<LevelUi>();
            menu = UnityEngine.Object.FindAnyObjectByType<MainMenu>();
            Weapons = UnityEngine.Object.FindAnyObjectByType<WeaponsDisplay>();
            Shield = Flight.GetComponent<ShipShield>();
            hull = Flight.GetComponent<ShipHull>();
            Missiles = Flight.GetComponent<LockOnWeapon>();
            Emp = Flight.GetComponent<EmpWeapon>();
            Gun = Flight.GetComponent<PlayerWeapon>();
            Authority = Flight.GetComponent<MasterArmInput>();
        }

        private void RecordWarning(string message, string stackTrace, LogType type)
        {
            if (type == LogType.Warning) Warnings.Add(message);
        }

        public IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                Tick();
                yield return null;
            }
        }

        public IEnumerator Until(string what, Func<bool> condition, float timeout)
        {
            float end = Time.realtimeSinceStartup + timeout;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > end) Assert.Fail($"Timed out waiting for {what}. {Status}");
                Tick();
                yield return null;
            }
        }

        private string Status => Flow == null ? "No scene yet."
            : $"Step {Lessons.Current}, state {Flow.State}, line '{Header}'; entry held {Flow.EntryHeld}, started "
              + $"{Flow.EntryStarted}; cockpit connected {ControllerService.Instance.State.Connected}, FIRE "
              + $"{ControllerService.Instance.State.Fire}; menu focus "
              + $"'{(MenuRoot.focusController?.focusedElement as VisualElement)?.name}' (trail {focusTrail}).";

        private string focusTrail = "", lastFocus;

        private void Tick()
        {
            if (Flow == null) return;
            string focus = (MenuRoot.focusController?.focusedElement as VisualElement)?.name ?? "none";
            if (focus != lastFocus)
            {
                focusTrail += $" {Time.realtimeSinceStartup:0.00}:{focus}";
                lastFocus = focus;
            }
            if (hull.enabled && !Flow.EntryHeld) hull.enabled = false;
            // Someone switching windows during a run mustn't stop it. LosingFocusPauses checks this directly.
            if (Flow.State == RunState.Paused && Flow.PauseReason == PauseReason.FocusLost) Flow.Resume();
            Vector3 position = Flight.transform.position;
            Assert.That(float.IsNaN(position.x + position.y + position.z), Is.False, "the ship's position stays valid");
            if (ChaseWave && Flight.enabled && Flow.State == RunState.Playing)
            {
                ShootableTarget target = NearestLive();
                if (target != null) Steer(target.transform.position);
            }
        }

        /// <summary>The quickest way from the title screen to the rail: the reduced entry. PLAY is pressed with the
        /// simulated cockpit's FIRE, so the cockpit flies the run; <paramref name="cockpit"/> false presses it as a
        /// pad or the keyboard would, and the run is flown as if no cockpit were plugged in.</summary>
        public IEnumerator ReachControl(bool cockpit = true)
        {
            GameSettings.ReducedEntryAnimation = true;
            yield return Wait(0.5f); // The waiting entry picks the option up.
            if (cockpit) yield return PressPlayOnCockpit();
            else ClickMenu("play-button");
            yield return Until("control arrives", () => !Flow.EntryHeld, 5f);
            yield return Wait(0.3f);
        }

        public bool HudShows(string name) => IsShown(HudRoot.Q(name));
        public bool MenuShows(string name) => IsShown(MenuRoot.Q(name));
        public string HudText(string name) => HudRoot.Q<Label>(name).text;
        public T HudFind<T>() where T : VisualElement => HudRoot.Q<T>();
        public Toggle HudToggle(string name) => HudRoot.Q<Toggle>(name);
        public Toggle MenuToggle(string name) => MenuRoot.Q<Toggle>(name);
        public void ClickHud(string name) => Click(HudRoot.Q(name));

        /// <summary>As a click on empty space does: the title's focused button lets go of its focus.</summary>
        public void BlurMenu() => (MenuRoot.focusController?.focusedElement as VisualElement)?.Blur();
        public void ClickMenu(string name) => Click(MenuRoot.Q(name));

        private static bool IsShown(VisualElement element)
        {
            for (VisualElement e = element; e != null; e = e.hierarchy.parent)
                if (e.resolvedStyle.display == DisplayStyle.None) return false;
            return element != null;
        }

        private static void Click(VisualElement button)
        {
            using (NavigationSubmitEvent submit = NavigationSubmitEvent.GetPooled())
            {
                submit.target = button;
                button.SendEvent(submit);
            }
        }

        /// <summary>Saves a picture of this frame for a visual check. The picture is taken as the frame ends, so this
        /// waits it out, and whatever the test does next isn't in it.</summary>
        public IEnumerator Capture(string name)
        {
            Directory.CreateDirectory(captureFolder);
            ScreenCapture.CaptureScreenshot(Path.Combine(captureFolder, name + ".png"));
            yield return null;
        }

        /// <summary>Stick centred, throttle a sixth above cruise (as the sonar's 200 mm was), with the given buttons
        /// held.</summary>
        /// <summary>A picture from a second camera, without the HUD: from <paramref name="from"/> looking at
        /// <paramref name="at"/>, for what the chase camera faces away from.</summary>
        public IEnumerator CaptureView(string name, Vector3 from, Vector3 at)
        {
            var target = new RenderTexture(1920, 1080, 24);
            var view = new GameObject("Test view").AddComponent<Camera>();
            view.CopyFrom(Camera.main);
            view.targetTexture = target;
            view.transform.SetPositionAndRotation(from, Quaternion.LookRotation(at - from));
            yield return new WaitForEndOfFrame();
            RenderTexture.active = target;
            var picture = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            picture.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            RenderTexture.active = null;
            Directory.CreateDirectory(captureFolder);
            File.WriteAllBytes(Path.Combine(captureFolder, name + ".png"), picture.EncodeToPNG());
            UnityEngine.Object.Destroy(picture);
            UnityEngine.Object.Destroy(view.gameObject);
            target.Release();
            UnityEngine.Object.Destroy(target);
        }

        public void Hands(bool fire = false, bool menuButton = false) => Cockpit.Set(512, 512, 597, fire, menuButton);

        /// <summary>FIRE on the cockpit while the title's PLAY has focus, held until the game reads it.</summary>
        public IEnumerator PressPlayOnCockpit()
        {
            Hands(fire: true);
            yield return Until("the cockpit's FIRE to press PLAY", () => ControllerService.Instance.FliesRun, 3f);
            Hands();
        }

        public void SetKey(Key? key)
        {
            if (keyboard == null)
            {
                LetVirtualInputThrough();
                keyboard = InputSystem.AddDevice<Keyboard>("Test keyboard");
            }
            InputSystem.QueueStateEvent(keyboard, key.HasValue ? new KeyboardState(key.Value) : new KeyboardState());
        }

        /// <summary>Presses a key on a virtual keyboard inside the engine, so nothing reaches the rest of the PC.</summary>
        public IEnumerator PressKey(Key key)
        {
            SetKey(key);
            yield return Wait(0.1f);
            SetKey(null);
            yield return Wait(0.1f);
        }

        /// <summary>Presses a button on a virtual gamepad inside the engine.</summary>
        public IEnumerator PressPad(GamepadButton button)
        {
            InputSystem.QueueStateEvent(Pad(), new GamepadState().WithButton(button));
            yield return Wait(0.1f);
            InputSystem.QueueStateEvent(Pad(), new GamepadState());
            yield return Wait(0.1f);
        }

        private Gamepad Pad()
        {
            if (pad != null) return pad;
            LetVirtualInputThrough();
            return pad = InputSystem.AddDevice<Gamepad>("Test gamepad");
        }

        /// <summary>Lets the virtual devices through while the Editor is out of focus; <see cref="Close"/> undoes it.</summary>
        private void LetVirtualInputThrough()
        {
            if (keyboard != null || pad != null) return;
            InputSettings settings = InputSystem.settings;
            realBackground = settings.backgroundBehavior;
            realEditorInput = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        }

        public IEnumerator PressMenu()
        {
            Hands(menuButton: true);
            yield return Wait(0.15f);
            Hands();
            yield return Wait(0.2f);
        }

        public IEnumerator PressEmp()
        {
            Cockpit.SetEmp(true);
            yield return Wait(0.15f);
            Cockpit.SetEmp(false);
        }

        public IEnumerator Rebuilt() =>
            Until("the ship to be rebuilt", () => !Course.Rebuilding && Flight.enabled, 5f);

        public IEnumerator WaveArrives(string what) => Until(what, () =>
        {
            ArenaEncounter wave = Lessons.CurrentWave;
            return wave != null && wave.State != null && wave.State.Phase == ArenaWavePhase.Combat;
        }, 15f);

        /// <summary>What the guidance flag points at, or null.</summary>
        public Transform Flagged => Objective.GetValue(UnityEngine.Object.FindAnyObjectByType<GuidanceDisplay>()) as Transform;

        /// <summary>Ends the current step's timed wait.</summary>
        public void SkipStepWait() => StepStarted.SetValue(Lessons, Time.time - 500f);

        public void Jump(float z) => Flight.Respawn(new Vector3(0f, 16f, z));

        public ShootableTarget NearestLive()
        {
            ArenaEncounter wave = Lessons.CurrentWave;
            if (wave == null) return null;
            Vector3 from = Flight.transform.position;
            ShootableTarget best = null;
            foreach (ShootableTarget target in wave.Live)
            {
                if (target == null || target.IsDestroyed) continue;
                if (best == null || (target.transform.position - from).sqrMagnitude
                    < (best.transform.position - from).sqrMagnitude) best = target;
            }
            return best;
        }

        /// <summary>Flies at each live target in turn holding LOCK until all are painted, then releases to launch.</summary>
        public IEnumerator PaintAndLaunch()
        {
            bool holding = false;
            float heldAt = 0f;
            yield return Until("painting and launching", () =>
            {
                ArenaEncounter wave = Lessons.CurrentWave;
                if (wave == null) return true;
                ShootableTarget[] alive = wave.Live.Where(t => t != null && !t.IsDestroyed).ToArray();
                if (alive.Length == 0) return false;
                ShootableTarget unpainted = alive.FirstOrDefault(t => !Missiles.State.Locks.Contains(t.GetInstanceID()));
                ShootableTarget aim = unpainted != null ? unpainted : NearestLive();
                Steer(aim.transform.position);
                if (!holding && Vector3.Distance(aim.transform.position, Flight.transform.position) < 600f)
                {
                    holding = true;
                    heldAt = Time.time;
                    Cockpit.SetLock(true);
                }
                if (holding && !acquireCaptured && Missiles.State.Progress > 0.15f && Missiles.State.Progress < 0.5f)
                {
                    acquireCaptured = true; // the acquire label at low progress, where it once faded out
                    Directory.CreateDirectory(captureFolder);
                    ScreenCapture.CaptureScreenshot(Path.Combine(captureFolder, "lock-acquiring.png"));
                }
                if (!holding || Missiles.State.Locks.Count < alive.Length || Time.time - heldAt <= 1f) return false;
                Cockpit.SetLock(false);
                return true;
            }, 25f);
        }

        private void Steer(Vector3 point)
        {
            var state = (ArenaFlightState)FlightState.GetValue(Flight);
            Vector3 to = point - state.Position;
            if (to.sqrMagnitude > 1f)
                state.Attitude = Quaternion.RotateTowards(state.Attitude,
                    Quaternion.LookRotation(to.normalized, Vector3.up), 80f * Time.deltaTime);
            state.Speed = 40f;
            FlightState.SetValue(Flight, state);
        }
    }
}
