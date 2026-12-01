#if UNITY_EDITOR || DEVELOPMENT_BUILD
using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using GeometricFlight.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// The flight range: the only object in the dev scene <c>Scenes/Dev/FlightRange</c> (Tools &gt; Axiom &gt; Fly the
    /// Flight Range). It loads the real Opening, presses PLAY, runs the entry fast and starts the
    /// <see cref="MasteryTest"/>, so a flight or HUD change can be flown seconds after pressing Play, in the real scene
    /// rather than a copy that drifts. A retry or a return to the menu starts the range again. Touches no saved
    /// setting.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DevRange : MonoBehaviour
    {
        private const string Level = "Opening";

        [Tooltip("How fast the entry runs before control, times normal.")]
        [SerializeField, Min(1f)] private float entrySpeed = 8f;

        private enum Step { Loading, Menu, Entry, Rail, Flying }

        private Step step;
        private float stepTime;
        private LevelFlow flow;
        private ShipFlight flight;
        private TutorialCourse course;
        private ArenaLessons lessons;
        private MainMenu menu;
        private OpeningEntry entry;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded += OnSceneLoaded;
            SceneManager.LoadScene(Level);
        }

        private void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name == Level) Next(Step.Loading);
        }

        private void Next(Step value)
        {
            step = value;
            stepTime = 0f;
        }

        private void Update()
        {
            stepTime += Time.unscaledDeltaTime;
            switch (step)
            {
                case Step.Loading:
                    flow = FindAnyObjectByType<LevelFlow>();
                    flight = FindAnyObjectByType<ShipFlight>();
                    course = FindAnyObjectByType<TutorialCourse>();
                    lessons = FindAnyObjectByType<ArenaLessons>();
                    menu = FindAnyObjectByType<MainMenu>();
                    entry = FindAnyObjectByType<OpeningEntry>();
                    if (flow != null && flight != null && menu != null) Next(Step.Menu);
                    break;
                case Step.Menu:
                    if (stepTime < 0.5f) break; // the menu settles first
                    menu.RequestPlay();
                    Next(Step.Entry);
                    break;
                case Step.Entry:
                    bool started = flow.EntryStarted || (entry != null && entry.Started);
                    if (flow.EntryHeld && !started)
                    {
                        if (stepTime > 1f) Next(Step.Menu); // PLAY wasn't taken yet: press again
                        break;
                    }
                    if (flow.EntryHeld)
                    {
                        if (flow.State == RunState.Playing) Time.timeScale = entrySpeed;
                        break;
                    }
                    Time.timeScale = 1f;
                    Next(Step.Rail);
                    break;
                case Step.Rail:
                    if (!MasteryTest.CanBegin(flow, flight, course, lessons))
                    {
                        if (stepTime > 10f) { Debug.LogWarning("Flight range: the mastery test couldn't begin.", this); Next(Step.Flying); }
                        break;
                    }
                    MasteryTest.Begin(flow, flight, course, lessons);
                    Next(Step.Flying);
                    break;
            }
        }

    }
}
#endif
