using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The stadium's public address: a voice apart from the ship's, calling the match. It hears the lessons (a contender
    /// arriving, a sector cleared, the final round, the match won) and the ship's crashes. Calls never talk over each
    /// other: one that comes while another is still speaking waits for its words to end, then plays over its hall tail.
    /// It lives on the stadium, so switching the stadium off silences it too.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public sealed class StadiumAnnouncer : MonoBehaviour
    {
        [SerializeField] private ArenaLessons lessons;
        [SerializeField] private LevelFlow flow;
        [SerializeField] private AudioClip arrival, clear, finalRound, complete, down;
        [Tooltip("The hall after the last word in every clip, seconds: the next call may start over it.")]
        [SerializeField, Min(0f)] private float hallTail = 2f;

        private AudioSource source;
        private AudioClip waiting;
        private float speakingUntil;
        private bool arrived, wasDown;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            Voices.Add(source);
        }

        private void OnEnable()
        {
            if (lessons == null) return;
            lessons.StepBegan += OnStep;
            lessons.WaveCleared += OnCleared;
        }

        private void OnDisable()
        {
            if (lessons == null) return;
            lessons.StepBegan -= OnStep;
            lessons.WaveCleared -= OnCleared;
        }

        private void OnStep(ArenaLessons.Step step)
        {
            if (step == ArenaLessons.Step.FreeFlight && !arrived)
            {
                arrived = true;
                Call(arrival);
            }
            else if (step == ArenaLessons.Step.Encounter) Call(finalRound);
            else if (step == ArenaLessons.Step.Ending) Call(complete);
        }

        private void OnCleared() => Call(clear);

        private void Update()
        {
            IShipRecovery recovery = flow != null ? flow.Recovery : null;
            bool isDown = recovery != null && recovery.Active && recovery.SignalLost;
            if (isDown && !wasDown && lessons != null && lessons.Active) Call(down);
            wasDown = isDown;
            if (waiting != null && Time.time >= speakingUntil) Speak(waiting);
        }

        private void Call(AudioClip clip)
        {
            if (clip == null) return;
            if (Time.time < speakingUntil) waiting = clip; // the newest waiting call wins
            else Speak(clip);
        }

        private void Speak(AudioClip clip)
        {
            waiting = null;
            source.PlayOneShot(clip);
            speakingUntil = Time.time + Mathf.Max(0f, clip.length - hallTail);
        }
    }
}
