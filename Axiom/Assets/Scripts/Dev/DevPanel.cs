#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Linq;
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// A developer overlay for testing: <see cref="DevCheats"/> toggles, time scale, ship and course shortcuts, the
    /// <see cref="MasteryTest"/> and a live readout. F4 shows or hides it (F2 hides the HUD, F3 shows diagnostics and F1 is free). It installs itself in the
    /// Editor and in Development builds,
    /// so the scene carries nothing, and a release build doesn't contain it. While any cheat or time scale is on, a line in
    /// the top right corner says so, except during a film render.
    /// </summary>
    [DefaultExecutionOrder(50)] // After the weapons and flight have spent this frame, so refills land the same frame.
    public sealed class DevPanel : MonoBehaviour
    {
        private const float Width = 330f;
        private static readonly float[] TimeScales = { 0.1f, 0.25f, 0.5f, 1f, 2f, 4f };

        /// <summary>Turn inertia to compare in flight: build, pitch and yaw settle, roll settle, in seconds
        /// (<see cref="ArenaFlightTuning"/>). Off is the instant law. Changes last until Play Mode stops.</summary>
        private static readonly InertiaPreset[] InertiaPresets =
        {
            new InertiaPreset("Off", 0f, 0f, 0f),
            new InertiaPreset("Light", 0.06f, 0.12f, 0.06f),
            new InertiaPreset("Medium", 0.06f, 0.24f, 0.10f),
            new InertiaPreset("Heavy", 0.06f, 0.36f, 0.14f),
        };

        private readonly struct InertiaPreset
        {
            public readonly string Name;
            public readonly float Build, Settle, Roll;

            public InertiaPreset(string name, float build, float settle, float roll)
            {
                Name = name;
                Build = build;
                Settle = settle;
                Roll = roll;
            }

            public bool Matches(ArenaFlightTuning t) => Mathf.Approximately(t.turnBuild, Build)
                && Mathf.Approximately(t.turnSettle, Settle) && Mathf.Approximately(t.rollSettle, Roll);

            public void Apply(ArenaFlightTuning t)
            {
                t.turnBuild = Build;
                t.turnSettle = Settle;
                t.rollSettle = Roll;
            }
        }

        private LevelFlow flow;
        private ShipFlight flight;
        private ShipShield shield;
        private PlayerWeapon gun;
        private LockOnWeapon missiles;
        private EmpWeapon emp;
        private TutorialCourse course;
        private ArenaLessons lessons;
        private ChaseCamera chase;

        /// <summary>Arena camera framings to try: metres behind the ship, metres above it. 7.5 was the rail's.</summary>
        private static readonly Vector2[] CameraFramings =
            { new Vector2(7.5f, 2f), new Vector2(12f, 3.5f), new Vector2(17f, 4.5f), new Vector2(24f, 5f) };

        /// <summary>Auto aim windows to try, degrees either side of the firing line. 6 is the scene's.</summary>
        private static readonly float[] AutoAimCones = { 1.5f, 3f, 4.5f, 6f };

        private bool open;
        private float timeScale = 1f;
        /// <summary>The scene's own turn inertia, so the corner can say when a preset differs from it.</summary>
        private InertiaPreset sceneInertia;
        private Rect window = new Rect(16f, 16f, Width, 0f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(DevPanel));
            DontDestroyOnLoad(go);
            go.AddComponent<DevPanel>();
        }

        private void OnEnable() => SceneManager.sceneLoaded += OnSceneLoaded;
        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;
        private void Start() => FindParts();
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => FindParts();

        private void FindParts()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            flight = FindAnyObjectByType<ShipFlight>();
            if (flight != null)
                sceneInertia = new InertiaPreset("Scene", flight.Tuning.turnBuild, flight.Tuning.turnSettle,
                    flight.Tuning.rollSettle);
            shield = flight != null ? flight.GetComponent<ShipShield>() : null;
            gun = flight != null ? flight.GetComponent<PlayerWeapon>() : null;
            missiles = flight != null ? flight.GetComponent<LockOnWeapon>() : null;
            emp = flight != null ? flight.GetComponent<EmpWeapon>() : null;
            course = FindAnyObjectByType<TutorialCourse>();
            lessons = FindAnyObjectByType<ArenaLessons>();
            chase = FindAnyObjectByType<ChaseCamera>();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.f4Key.wasPressedThisFrame) open = !open;

            // Pause stops time and resume sets it back to 1, so the chosen scale is reapplied whenever time runs.
            if (Time.timeScale > 0f && !Mathf.Approximately(Time.timeScale, timeScale)) Time.timeScale = timeScale;

            if (DevCheats.InfiniteMissiles && missiles != null && missiles.State != null
                && missiles.State.Ammo < missiles.State.Capacity) missiles.State.Refill();
            if (DevCheats.InfiniteEmp && emp != null && !emp.Pulsing && !emp.State.Ready && !emp.State.Offline)
                emp.ResetCharge();
            if (DevCheats.InfiniteBoost && flight != null && flight.Boost == BoostStatus.Charging) flight.RefillBoost();
        }

        private void OnGUI()
        {
            float screenWidth = DevGui.Scale();
            if (open) window = GUILayout.Window(GetInstanceID(), window, DrawWindow, "AXIOM DEV   F4",
                GUILayout.Width(Width));
            else if (!UiClock.FollowGameTime) DrawCorner(screenWidth);
        }

        private void DrawCorner(float screenWidth)
        {
            string text = Summary();
            if (text.Length == 0) return;
            GUI.Label(new Rect(screenWidth - 416f, 8f, 400f, 24f), "DEV  " + text + "   F4", DevGui.Corner);
        }

        private string Summary()
        {
            var parts = new System.Collections.Generic.List<string>();
            if (DevCheats.GodMode) parts.Add("GOD");
            if (DevCheats.InfiniteMissiles) parts.Add("∞ MSL");
            if (DevCheats.InfiniteEmp) parts.Add("∞ EMP");
            if (DevCheats.InfiniteBoost) parts.Add("∞ BOOST");
            if (!Mathf.Approximately(timeScale, 1f)) parts.Add("×" + timeScale);
            if (flight != null && !sceneInertia.Matches(flight.Tuning)) parts.Add("INERTIA " + InertiaName().ToUpper());
            if (MasteryTest.Current != null) parts.Add("MASTERY TEST");
            return string.Join(" · ", parts);
        }

        private string InertiaName()
        {
            foreach (InertiaPreset preset in InertiaPresets)
                if (preset.Matches(flight.Tuning)) return preset.Name;
            return "custom";
        }

        private void DrawWindow(int id)
        {
            GUILayout.Label("CHEATS", DevGui.Header);
            DevCheats.GodMode = GUILayout.Toggle(DevCheats.GodMode, " God mode");
            DevCheats.InfiniteMissiles = GUILayout.Toggle(DevCheats.InfiniteMissiles, " Infinite missiles");
            DevCheats.InfiniteEmp = GUILayout.Toggle(DevCheats.InfiniteEmp, " Infinite EMP");
            DevCheats.InfiniteBoost = GUILayout.Toggle(DevCheats.InfiniteBoost, " Infinite boost");

            GUILayout.Label("TIME SCALE", DevGui.Header);
            GUILayout.BeginHorizontal();
            foreach (float t in TimeScales)
                if (GUILayout.Toggle(Mathf.Approximately(timeScale, t), t.ToString("0.##"), GUI.skin.button)
                    && !Mathf.Approximately(timeScale, t)) SetTimeScale(t);
            GUILayout.EndHorizontal();

            GUILayout.Label("TURN INERTIA", DevGui.Header);
            GUILayout.BeginHorizontal();
            GUI.enabled = flight != null;
            foreach (InertiaPreset preset in InertiaPresets)
            {
                bool on = flight != null && preset.Matches(flight.Tuning);
                if (GUILayout.Toggle(on, preset.Name, GUI.skin.button) && !on) preset.Apply(flight.Tuning);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            bool flying = flow != null && flight != null && flow.State == RunState.Playing && !flow.EntryHeld;
            GUILayout.Label("SHIP", DevGui.Header);
            GUILayout.BeginHorizontal();
            GUI.enabled = shield != null;
            if (GUILayout.Button("Restore shield")) shield.Restore();
            GUI.enabled = flying && shield != null && shield.TakesHits;
            if (GUILayout.Button("Self-destruct")) SelfDestruct();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUI.enabled = missiles != null && emp != null && (missiles.State.Unloaded || emp.State.Offline);
            if (GUILayout.Button("Issue all weapons")) IssueWeapons();
            GUI.enabled = ShootableTarget.Active.Count > 0;
            if (GUILayout.Button("Destroy targets")) DestroyTargets();
            GUILayout.EndHorizontal();

            GUILayout.Label("COURSE", DevGui.Header);
            bool onRail = flying && !flight.RailReleased;
            GUILayout.BeginHorizontal();
            GUI.enabled = onRail && course != null;
            if (GUILayout.Button("Next checkpoint")) course.SkipToNextCheckpoint();
            if (GUILayout.Button("Skip to arena")) course.SkipToArena();
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            GUI.enabled = flying && lessons != null && lessons.Active && lessons.Current < ArenaLessons.Step.Ending;
            if (GUILayout.Button("Skip arena step")) lessons.SkipStep();
            GUI.enabled = flying;
            if (GUILayout.Button("Complete run")) flow.Complete();
            GUI.enabled = flow != null;
            if (GUILayout.Button("Retry")) flow.Retry();
            GUILayout.EndHorizontal();
            GUI.enabled = true;

            if (chase != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Arena camera", GUILayout.Width(96f));
                foreach (Vector2 framing in CameraFramings)
                    if (GUILayout.Toggle(Mathf.Approximately(chase.ArenaDistance, framing.x), framing.x + " m", GUI.skin.button)
                        && !Mathf.Approximately(chase.ArenaDistance, framing.x)) chase.SetArenaFraming(framing.x, framing.y);
                GUILayout.EndHorizontal();
            }
            if (gun != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label("Auto aim", GUILayout.Width(96f));
                foreach (float cone in AutoAimCones)
                    if (GUILayout.Toggle(Mathf.Approximately(gun.AimAssistCone, cone), cone + "°", GUI.skin.button)
                        && !Mathf.Approximately(gun.AimAssistCone, cone)) gun.AimAssistCone = cone;
                GUILayout.EndHorizontal();
            }

            GUILayout.Label("MASTERY TEST", DevGui.Header);
            MasteryTest test = MasteryTest.Current;
            if (test == null)
            {
                GUI.enabled = MasteryTest.CanBegin(flow, flight, course, lessons);
                if (GUILayout.Button("Fly the mastery test (from the rail)")) MasteryTest.Begin(flow, flight, course, lessons);
            }
            else
            {
                GUILayout.BeginHorizontal();
                GUI.enabled = test.Ready;
                if (GUILayout.Button("Repeat pass   F5")) test.Repeat();
                if (GUILayout.Button("Mirror   F6")) test.Mirror();
                GUILayout.EndHorizontal();
                GUI.enabled = true;
                GUILayout.BeginHorizontal();
                GUILayout.Label("Ribbon lasts", GUILayout.Width(96f));
                foreach (float seconds in MasteryTest.RibbonLengthChoices)
                    if (GUILayout.Toggle(Mathf.Approximately(test.RibbonLifetime, seconds), seconds + " s", GUI.skin.button)
                        && !Mathf.Approximately(test.RibbonLifetime, seconds)) test.RibbonLifetime = seconds;
                GUILayout.EndHorizontal();
                GUILayout.Label(test.Readout(), DevGui.Readout);
            }
            GUI.enabled = true;

            GUILayout.Label("READOUT", DevGui.Header);
            GUILayout.Label(Readout(), DevGui.Readout);
            if (GUILayout.Button("Clear all cheats")) { DevCheats.ClearAll(); SetTimeScale(1f); }
            GUI.DragWindow();
        }

        private string Readout()
        {
            if (flow == null || flight == null) return "No run in this scene";
            string state = flow.EntryHeld ? "Entry" : flow.State.ToString();
            string where = !flight.RailReleased ? $"Rail, checkpoint {course?.CheckpointsReached ?? 0}"
                : lessons != null && lessons.Active ? $"Arena, {lessons.Current}" : "Arena";
            Vector3 p = flight.transform.position;
            return $"{flow.ElapsedTime:0.0} s   {state}\n" +
                   $"{where}\n" +
                   $"Position {p.x:0} {p.y:0} {p.z:0}   {flight.CurrentSpeed:0} m/s\n" +
                   $"Shield {flow.ShieldRemaining}/{flow.ShieldMax}   Boost {flight.Boost}\n" +
                   $"Missiles {Missiles()}   EMP {Emp()}\n" +
                   $"Targets {flow.TargetsDestroyed}/{flow.TargetsTotal}   Hits {gun?.Hits ?? 0}/{gun?.ShotsFired ?? 0}";
        }

        private string Missiles()
        {
            if (missiles == null || missiles.State == null) return "none";
            return missiles.State.Unloaded ? "not issued" : $"{missiles.State.Ammo}/{missiles.State.Capacity}";
        }

        private string Emp()
        {
            if (emp == null) return "none";
            return emp.State.Offline ? "not issued" : emp.Pulsing ? "pulsing" : emp.State.Ready ? "ready" : "spent";
        }

        private void SetTimeScale(float value)
        {
            timeScale = value;
            if (Time.timeScale > 0f) Time.timeScale = value;
        }

        /// <summary>Destroys the ship even in god mode, to test failure and checkpoint retries.</summary>
        private void SelfDestruct()
        {
            bool wasSuspended = DevCheats.Suspended;
            DevCheats.Suspended = true;
            shield.Destroy();
            DevCheats.Suspended = wasSuspended;
        }

        /// <summary>Issues the missiles and EMP early, as the arena's lessons would. Those lessons then skip announcing them.</summary>
        private void IssueWeapons()
        {
            if (missiles.State.Unloaded) missiles.ResetBank();
            if (emp.State.Offline) emp.ResetCharge();
        }

        private static void DestroyTargets()
        {
            // Destruction removes targets from the registry, so work from a copy.
            foreach (ShootableTarget target in ShootableTarget.Active.ToArray())
                if (target != null && !target.IsDestroyed) target.ApplyHit(target.RemainingHitPoints);
        }
    }
}
#endif
