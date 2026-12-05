using System;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>Pooled straight-line shot. Any collider stops it; an IDamageable also takes a hit.
    /// The owning weapon reactivates it; it deactivates itself on impact or when its lifetime ends.
    /// A weapon that needs to know what its shot struck (draw fire's readout and credit) passes a struck callback.</summary>
    [DisallowMultipleComponent]
    public sealed class Projectile : MonoBehaviour
    {
        [Tooltip("Collision radius for the swept hit test, in world units.")]
        [SerializeField, Min(0.01f)] private float radius = 0.15f;
        [Tooltip("Optional laser streak (a child stretched along local Z). It grows out of the muzzle up to Streak "
               + "Length, trailing behind the shot's head, so it never shows behind the gun.")]
        [SerializeField] private Transform streak;
        [SerializeField, Min(0f)] private float streakLength;

        private Vector3 velocity;
        private float remainingLifetime;
        private LayerMask hitLayers;
        private Action onDamageDealt;
        private Action<Collider> onStruck;
        private float travelled;
        public bool Hostile { get; private set; }

        /// <param name="damageDealt">Optional; invoked when this shot damages something.</param>
        /// <param name="struck">Optional; invoked with the collider of anything damageable this shot hits, just before
        /// the hit lands, so the shooter knows what it struck even when the hit destroys it.</param>
        public void Launch(Vector3 position, Vector3 worldVelocity, float lifetime, LayerMask layers,
            Action damageDealt = null, bool hostile = false, Action<Collider> struck = null)
        {
            velocity = worldVelocity;
            Hostile = hostile;
            remainingLifetime = lifetime;
            hitLayers = layers;
            onDamageDealt = damageDealt;
            onStruck = struck;
            travelled = 0f;
            SetStreak(0f);
            transform.SetPositionAndRotation(position,
                velocity.sqrMagnitude > 0f ? Quaternion.LookRotation(velocity) : Quaternion.identity);
            gameObject.SetActive(true);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;

            Vector3 from = transform.position;
            Vector3 to = from + velocity * deltaTime;
            if (WeaponRules.TrySweep(from, to, radius, hitLayers, out RaycastHit hit))
            {
                IDamageable damageable = hit.collider.GetComponentInParent<IDamageable>();
                if (damageable != null)
                {
                    CombatEvents.Raise(new ShotStrike(hit.collider.transform, velocity.normalized, hit.point));
                    onStruck?.Invoke(hit.collider);
                    if (damageable is ShootableTarget struck) struck.LastHitByPlayer = !Hostile;
                    if (damageable.ApplyHit()) onDamageDealt?.Invoke();
                }
                CombatEvents.Raise(new ShotImpact(hit.point, velocity.normalized, Hostile));
                gameObject.SetActive(false);
                return;
            }

            transform.position = to;
            travelled += (to - from).magnitude;
            SetStreak(travelled);
            remainingLifetime -= deltaTime;
            if (remainingLifetime <= 0f) gameObject.SetActive(false);
        }

        private void SetStreak(float distance)
        {
            if (streak == null || streakLength <= 0f) return;
            float length = Mathf.Clamp(distance, 0.01f, streakLength);
            Vector3 scale = streak.localScale;
            streak.localScale = new Vector3(scale.x, scale.y, length);
            streak.localPosition = new Vector3(0f, 0f, -length * 0.5f);
        }
    }
}
