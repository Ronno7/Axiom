using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>How a missile's flight ended: still flying, struck something, taken by a ribbon, or spent (its life ran
    /// out or the EMP cleared it).</summary>
    public enum MissileEnd { Flying, Struck, Ribbon, Spent }

    /// <summary>A pooled, finite-life missile, the player's or a Program's. It turns toward its target at a fixed rate;
    /// once the target is outside its seeker it has overshot and flies on straight, never retargeting. Any light ribbon it
    /// crosses derezzes it, a hostile one is cleared by the EMP, and otherwise it sweeps against scenery and jets.</summary>
    [DisallowMultipleComponent]
    public sealed class HomingMissile : MonoBehaviour
    {
        private static readonly List<HomingMissile> active = new List<HomingMissile>();

        [SerializeField, Min(0.01f)] private float radius = 0.3f;
        [SerializeField] private TrailRenderer trail;
        [SerializeField, Range(1f, 180f)] private float seekerCone = 65f;
        [Tooltip("How near a light ribbon it may pass before the ribbon takes it, metres.")]
        [SerializeField, Min(0.1f)] private float ribbonFuse = 1.5f;
        private ShootableTarget shootable;
        private float speed, turnRate, remaining;
        private int damage;
        private LayerMask layers;

        /// <summary>Every missile in flight.</summary>
        public static IReadOnlyList<HomingMissile> Active => active;
        /// <summary>What it still homes on; null once it has overshot (or never had a target).</summary>
        public Transform Target { get; private set; }
        /// <summary>A Program's: it can hit the player, and the EMP clears it.</summary>
        public bool Hostile { get; private set; }
        public TrailRenderer Trail => trail;
        public MissileEnd Ended { get; private set; }
        /// <summary>What it struck, when <see cref="Ended"/> is <see cref="MissileEnd.Struck"/>.</summary>
        public Transform StruckWhat { get; private set; }

        public void Launch(Vector3 position, Vector3 direction, Transform destination, float flightSpeed,
            float degreesPerSecond, float lifetime, int hitDamage, LayerMask hitLayers, bool hostile = false)
        {
            Target = destination;
            Ended = MissileEnd.Flying;
            StruckWhat = null;
            shootable = destination != null ? destination.GetComponent<ShootableTarget>() : null;
            Hostile = hostile;
            speed = flightSpeed;
            turnRate = degreesPerSecond;
            remaining = lifetime;
            damage = hitDamage;
            layers = hitLayers;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            gameObject.SetActive(true);
            if (trail != null) trail.Clear();
        }

        private void OnEnable() => active.Add(this);

        private void OnDisable()
        {
            active.Remove(this);
            Target = null;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, remaining);
            if (dt <= 0f) return;
            Vector3 from = transform.position;
            if (Target != null && Homing())
            {
                Vector3 offset = Target.position - from;
                // An overshoot is a miss: do not circle back or acquire a different target.
                if (Vector3.Angle(transform.forward, offset) > seekerCone) Target = null;
                else if (offset.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.RotateTowards(transform.rotation,
                        Quaternion.LookRotation(offset), turnRate * dt);
            }
            else Target = null;
            Vector3 to = from + transform.forward * speed * dt;
            if (CrossesRibbon(from, to)) return;
            if (WeaponRules.TrySweep(from, to, radius, layers, out RaycastHit hit))
            {
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null && Hostile)
                    CombatEvents.Raise(new ShotStrike(hit.collider.transform, transform.forward, hit.point));
                Ended = MissileEnd.Struck;
                StruckWhat = hit.collider.transform;
                if (damageable is ShootableTarget struck) struck.LastHitByPlayer = !Hostile;
                damageable?.ApplyHit(damage);
                gameObject.SetActive(false);
                return;
            }
            transform.position = to;
            remaining -= dt;
            if (remaining <= 0f) Clear();
        }

        /// <summary>Gone without striking anything: its life ran out, or the EMP cleared it.</summary>
        public void Clear()
        {
            Ended = MissileEnd.Spent;
            gameObject.SetActive(false);
        }

        private bool Homing() => shootable != null
            ? shootable.isActiveAndEnabled && !shootable.IsDestroyed
            : Target.gameObject.activeInHierarchy;

        /// <summary>A ribbon in this frame's path takes the missile, as it takes a jet: a derez where they met.</summary>
        private bool CrossesRibbon(Vector3 from, Vector3 to)
        {
            foreach (Ribbon ribbon in Ribbon.All)
            {
                if (!ribbon.Hits(from, to, ribbonFuse, transform)) continue;
                ribbon.Nearest(to, null, out Vector3 point);
                Ended = MissileEnd.Ribbon;
                gameObject.SetActive(false); // first, so it no longer counts as in flight when the strike is heard
                CombatEvents.Raise(new RibbonStrike(ribbon, transform, point));
                return true;
            }
            return false;
        }
    }
}
