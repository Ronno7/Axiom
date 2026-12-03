using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>A Program's lock, with no scene: holding its target in the cone for the lock time fires; losing it
    /// starts over; after a launch it waits for the reload before locking again.</summary>
    public sealed class LockOnClock
    {
        private readonly float lockTime, reload;
        private float held, waiting;

        public LockOnClock(float lockTime, float reload)
        {
            this.lockTime = Mathf.Max(0.01f, lockTime);
            this.reload = Mathf.Max(0f, reload);
        }

        /// <summary>It holds its target and is counting toward a launch.</summary>
        public bool Locking => held > 0f;
        public float Progress => Mathf.Clamp01(held / lockTime);

        /// <summary>Advances the clock; true when the missile leaves now.</summary>
        public bool Step(float deltaTime, bool inCone)
        {
            if (waiting > 0f)
            {
                waiting -= deltaTime;
                held = 0f;
                return false;
            }
            if (!inCone)
            {
                held = 0f;
                return false;
            }
            held += deltaTime;
            if (held < lockTime) return false;
            held = 0f;
            waiting = reload;
            return true;
        }

        public void Reset() => held = waiting = 0f;
    }

    /// <summary>What a jet's missile warning says: nothing, a Program holding a lock on it, or a missile homing on it.</summary>
    public enum MissileThreat { None, Locked, Launched }

    /// <summary>
    /// A Program's missiles, by the player's LOCK rules: it holds its quarry inside a cone ahead, within range and in
    /// clear sight, for the lock time, then fires one homing missile and reloads. One of its missiles flies at a time.
    /// Its lock and its missile in flight are what the quarry's warning reads (<see cref="Threat"/>). Holds while its
    /// pilot holds fire (the player's ship is down) or while <see cref="Hold"/> is set.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(ProgramPilot))]
    public sealed class ProgramMissiles : MonoBehaviour
    {
        private static readonly List<ProgramMissiles> all = new List<ProgramMissiles>();

        [SerializeField, Min(1f)] private float range = 600f;
        [SerializeField, Min(0f)] private float minimumRange = 90f;
        [Tooltip("Half-angle ahead of its nose the quarry must stay inside to be locked, degrees.")]
        [SerializeField, Range(1f, 45f)] private float lockCone = 20f;
        [SerializeField, Min(0.1f)] private float lockTime = 2f;
        [SerializeField, Min(0f)] private float reload = 6f;
        [SerializeField, Min(1f)] private float speed = 85f;
        [Tooltip("Degrees per second it turns: a hard break close in leaves it behind.")]
        [SerializeField, Min(1f)] private float turnRate = 70f;
        [SerializeField, Min(0.1f)] private float lifetime = 7f;
        [SerializeField, Min(1)] private int damage = 1;

        private ProgramPilot pilot;
        private ShootableTarget body;
        private LockOnClock clock;
        private HomingMissile[] pool;
        private Transform poolRoot;
        private LayerMask layers;

        /// <summary>Stops locking and firing; a missile already in flight flies on.</summary>
        public bool Hold { get; set; }
        /// <summary>Missiles it has fired.</summary>
        public int Fired { get; private set; }
        /// <summary>It holds its quarry and is counting toward a launch.</summary>
        public bool Locking => clock != null && clock.Locking;
        /// <summary>Its missile in flight, or null.</summary>
        public HomingMissile InFlight
        {
            get
            {
                if (pool != null) foreach (HomingMissile missile in pool) if (missile.gameObject.activeSelf) return missile;
                return null;
            }
        }

        /// <summary>The warning for <paramref name="jet"/>: any hostile missile homing on it outranks any lock on it.</summary>
        public static MissileThreat Threat(Transform jet)
        {
            if (jet == null) return MissileThreat.None;
            foreach (HomingMissile missile in HomingMissile.Active)
                if (missile.Hostile && missile.Target == jet) return MissileThreat.Launched;
            foreach (ProgramMissiles launcher in all)
                if (launcher.Locking && launcher.pilot.Quarry == jet) return MissileThreat.Locked;
            return MissileThreat.None;
        }

        /// <summary>Arms the Program with <paramref name="prefab"/>'s missile, dressed in <paramref name="core"/> and
        /// <paramref name="trail"/> (its colours), hitting <paramref name="hits"/>.</summary>
        public void Configure(HomingMissile prefab, Material core, Material trail, LayerMask hits)
        {
            pilot = GetComponent<ProgramPilot>();
            body = GetComponent<ShootableTarget>();
            clock = new LockOnClock(lockTime, reload);
            layers = hits;
            if (poolRoot != null) Destroy(poolRoot.gameObject);
            poolRoot = new GameObject(name + " Missiles").transform;
            pool = new HomingMissile[2];
            for (int i = 0; i < pool.Length; i++)
            {
                pool[i] = Instantiate(prefab, poolRoot);
                pool[i].gameObject.SetActive(false);
                if (core != null)
                    foreach (MeshRenderer part in pool[i].GetComponentsInChildren<MeshRenderer>(true)) part.sharedMaterial = core;
                if (trail != null && pool[i].Trail != null) pool[i].Trail.sharedMaterial = trail;
            }
        }

        private void OnEnable() => all.Add(this);

        private void OnDisable() => all.Remove(this);

        private void OnDestroy()
        {
            if (poolRoot != null) Destroy(poolRoot.gameObject);
        }

        private void Update()
        {
            if (clock == null || pilot.Quarry == null) return;
            if (body.IsDestroyed || Hold || pilot.HoldFire || InFlight != null)
            {
                clock.Step(Time.deltaTime, false);
                return;
            }
            if (clock.Step(Time.deltaTime, InSight())) Launch();
        }

        private bool InSight()
        {
            Vector3 offset = pilot.Quarry.position - pilot.Muzzle;
            float distance = offset.magnitude;
            if (distance > range || distance < minimumRange) return false;
            if (Vector3.Angle(pilot.State.Forward, offset) > lockCone) return false;
            return !Physics.Linecast(pilot.Muzzle, pilot.Quarry.position, out RaycastHit hit, layers,
                QueryTriggerInteraction.Ignore) || hit.collider.transform.IsChildOf(pilot.Quarry);
        }

        private void Launch()
        {
            foreach (HomingMissile missile in pool)
            {
                if (missile.gameObject.activeSelf) continue;
                missile.Launch(pilot.Muzzle, pilot.State.Forward, pilot.Quarry, speed, turnRate, lifetime, damage, layers,
                    hostile: true);
                Fired++;
                return;
            }
        }
    }
}
