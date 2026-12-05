using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Input;
using GeometricFlight.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// The warning of a Program's missile, heard and felt as well as seen (the HUD's tag and the panel's MISSILE light):
    /// while a Program builds its lock, a slow two-tone beep in the game and on the cockpit's buzzer, with a light
    /// rumble as it starts; once its missile is in the air, a fast alarm with a rumble every other beat. Silent while
    /// paused. Installs itself, in every build.
    /// </summary>
    public sealed class MissileAlarm : MonoBehaviour
    {
        /// <summary>Seconds between beats: slow while locked on, fast while a missile homes.</summary>
        public const float LockedBeat = 0.6f, InboundBeat = 0.2f;

        private LevelFlow flow;
        private ShipFlight flight;
        private AudioSource sound;
        private MissileThreat last = MissileThreat.None;
        private float nextBeat;
        private int beats;

        /// <summary>The seconds between beats for <paramref name="threat"/>; 0 is silence.</summary>
        public static float Beat(MissileThreat threat) =>
            threat == MissileThreat.Launched ? InboundBeat : threat == MissileThreat.Locked ? LockedBeat : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(MissileAlarm));
            DontDestroyOnLoad(go);
            go.AddComponent<MissileAlarm>();
        }

        private void Awake()
        {
            sound = gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            sound.spatialBlend = 0f;
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += OnSceneLoaded;
            Find();
        }

        private void OnDisable() => SceneManager.sceneLoaded -= OnSceneLoaded;

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Find();

        private void Find()
        {
            flow = FindAnyObjectByType<LevelFlow>();
            flight = FindAnyObjectByType<ShipFlight>();
            last = MissileThreat.None;
        }

        private void Update()
        {
            bool playing = flow != null && flight != null && flow.State == RunState.Playing;
            MissileThreat threat = playing ? ProgramMissiles.Threat(flight.transform) : MissileThreat.None;
            float now = Time.time;
            if (threat != last)
            {
                if (threat == MissileThreat.Locked) Rumble.Play(Rumble.Event.MissileLocked);
                else if (threat == MissileThreat.Launched) Rumble.Play(Rumble.Event.MissileInbound);
                last = threat;
                nextBeat = now;
                beats = 0;
            }
            if (threat == MissileThreat.None || now < nextBeat) return;
            bool inbound = threat == MissileThreat.Launched;
            sound.PlayOneShot(inbound ? PlaceholderSounds.MissileInbound : PlaceholderSounds.LockWarning, inbound ? 0.5f : 0.4f);
            ControllerService.Current?.PlayNotes(inbound ? CockpitSounds.MissileInbound : CockpitSounds.LockWarning);
            if (inbound && beats > 0 && beats % 2 == 0) Rumble.Play(Rumble.Event.MissileTick);
            beats++;
            nextBeat = now + Beat(threat);
        }
    }
}
