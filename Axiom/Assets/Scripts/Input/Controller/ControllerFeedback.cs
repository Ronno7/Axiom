using GeometricFlight.Combat;
using GeometricFlight.Core;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Input
{
    /// <summary>Buzzer and rumble cues for level events. Each pairs with an on-screen cue: a shield hit with the
    /// ship's blink and dark segment, a throttle zone with the gauge's band, a wave's arrival and clearing with
    /// its portals and the guidance panel, MASTER ARM and missile locks with the weapons panel, a ring scored with its
    /// flash (a light tick). The sensor-lost tone comes
    /// from ControllerService, paired with the HUD warning. Every tone is 200 Hz or higher, where the passive buzzer is
    /// clearly heard. Silent without a controller or when muted; the rumble also reaches a pad in use.</summary>
    [DisallowMultipleComponent]
    public sealed class ControllerFeedback : MonoBehaviour
    {
        [SerializeField] private ShipShield shield;
        [SerializeField] private ShipFlight flight;
        [Tooltip("Waves whose arrival and clearing sound on the cockpit.")]
        [SerializeField] private ArenaEncounter[] waves = new ArenaEncounter[0];

        private RailRings rings;
        private ThrottleZone[] zones;
        private ThrottleZone currentZone;
        private MasterArmInput authority;
        private LockOnWeapon missiles;
        private bool armKnown, wasArmed;
        private int lastLocks, lastFired, toneStep = -1;

        private void Awake()
        {
            zones = FindObjectsByType<ThrottleZone>(FindObjectsSortMode.None);
            authority = flight.GetComponent<MasterArmInput>();
            missiles = flight.GetComponent<LockOnWeapon>();
            rings = flight.GetComponent<RailRings>();
        }

        private void OnEnable()
        {
            if (shield != null) shield.Hit += OnShieldHit;
            if (rings != null) rings.Scored += OnRingScored;
        }

        private void OnDisable()
        {
            if (shield != null) shield.Hit -= OnShieldHit;
            if (rings != null) rings.Scored -= OnRingScored;
        }

        // Each wave builds its state in Awake, so the phases are followed from Start.
        private void Start()
        {
            foreach (ArenaEncounter wave in waves) if (wave.State != null) wave.State.PhaseChanged += SoundWavePhase;
        }

        private void OnDestroy()
        {
            foreach (ArenaEncounter wave in waves)
                if (wave != null && wave.State != null) wave.State.PhaseChanged -= SoundWavePhase;
        }

        private static void SoundWavePhase(ArenaWavePhase phase)
        {
            if (phase == ArenaWavePhase.Incoming) ControllerService.Instance.PlayTone(440, 180);
            else if (phase == ArenaWavePhase.Cleared) ControllerService.Instance.PlayTone(1320, 220);
        }

        private static void OnRingScored(int ring) => Rumble.Play(Rumble.Event.RingPass);

        // The crash has its own rumble when the ship breaks up (ShipRebuild).
        private void OnShieldHit(int remaining)
        {
            ControllerService.Instance.PlayTone(remaining == 0 ? 220 : 262, remaining == 0 ? 500 : 150);
            if (remaining > 0) Rumble.Play(remaining == 1 ? Rumble.Event.LastShieldCell : Rumble.Event.ShieldHit);
        }

        private void Update()
        {
            float z = flight.transform.position.z;
            ThrottleZone zone = null;
            foreach (ThrottleZone candidate in zones)
                if (candidate.Contains(z)) { zone = candidate; break; }
            if (zone == currentZone) return;
            currentZone = zone;
            if (zone != null) ControllerService.Instance.PlayTone(zone.Type == ThrottleZone.Kind.Slow ? 523 : 1047, 90);
        }

        private void LateUpdate() => SoundWeapons();

        /// <summary>Arming answers, a press while SAFE is refused aloud, and painting rises in pitch. Quiet until the
        /// entry hands the weapons over.</summary>
        private void SoundWeapons()
        {
            if (!authority.WeaponsAvailable)
            {
                armKnown = false;
                return;
            }
            ControllerService service = ControllerService.Instance;
            bool armed = authority.Armed;
            if (armKnown && armed != wasArmed)
            {
                service.PlayTone(armed ? 880 : 330, armed ? 160 : 90);
                if (armed) Rumble.Play(Rumble.Event.Armed);
            }
            armKnown = true;
            wasArmed = armed;
            if (authority.RefusedThisFrame) service.PlayTone(247, 70); // short, so it can't be taken for a hit
            MissileLockState state = missiles.State;
            int step = state.IsPainting ? state.Locks.Count * 4 + Mathf.FloorToInt(state.Progress * 3f) : -1;
            if (missiles.MissilesFired > lastFired) service.PlayTone(660, 120);
            else if (state.Locks.Count > lastLocks || step > toneStep)
                service.PlayTone(440 + Mathf.Max(0, step) * 35, 55);
            if (state.Locks.Count > lastLocks) Rumble.Play(Rumble.Event.LockComplete);
            toneStep = step;
            lastLocks = state.Locks.Count;
            lastFired = missiles.MissilesFired;
        }
    }
}
