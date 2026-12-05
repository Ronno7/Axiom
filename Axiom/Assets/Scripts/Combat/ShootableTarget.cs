using System;
using System.Collections.Generic;
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>Takes projectile hits, flashes on each hit, and breaks exactly once. On breaking it
    /// stops colliding, hides its visuals, plays an optional ShatterEffect, then deactivates. A retry can
    /// <see cref="Restore"/> it whole.</summary>
    [DisallowMultipleComponent]
    public sealed class ShootableTarget : MonoBehaviour, IDamageable
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField, Min(1)] private int hitPoints = 3;
        [SerializeField] private Color hitFlashColor = AxiomPalette.Hot;
        [SerializeField, Min(0f)] private float hitFlashDuration = 0.08f;
        [SerializeField] private ShatterEffect destructionEffect;

        /// <summary>Raised once, when the target breaks. UI and scoring can observe this.</summary>
        public event Action<ShootableTarget> Destroyed;
        /// <summary>Raised when a broken target is made whole again, so what stopped with it starts again.</summary>
        public event Action<ShootableTarget> Restored;
        public bool IsDestroyed { get; private set; }
        /// <summary>Still inside the floor on a lift's rising deck, out of sight: guidance points at where it will
        /// arrive until it is up (set by <see cref="Core.FloorLift"/>).</summary>
        public bool BelowFloor { get; internal set; }
        public int RemainingHitPoints { get; private set; }
        /// <summary>The hits it takes from whole, for the HUD's hit bars.</summary>
        public int HitPoints => hitPoints;
        /// <summary>How long its breakup runs once it breaks (none without a shatter effect).</summary>
        public float ShatterSeconds => destructionEffect != null ? destructionEffect.Seconds : 0f;

        private static readonly List<ShootableTarget> active = new List<ShootableTarget>();
        /// <summary>Enabled targets that can still be hit (for aim assist and off-screen markers).</summary>
        public static IReadOnlyList<ShootableTarget> Active => active;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => active.Clear();

        private Renderer[] visuals;
        private Collider[] colliders;
        private MaterialPropertyBlock flashBlock;
        private float flashRemaining;

        private void Awake()
        {
            RemainingHitPoints = hitPoints;
            visuals = GetComponentsInChildren<Renderer>();
            colliders = GetComponentsInChildren<Collider>();
            flashBlock = new MaterialPropertyBlock();
            flashBlock.SetColor(BaseColorId, hitFlashColor);
        }

        private void OnEnable()
        {
            if (!IsDestroyed && !active.Contains(this)) active.Add(this);
        }

        private void OnDisable() => active.Remove(this);

        /// <summary>The last hit came from the pilot (a gun, missile, EMP or ribbon of theirs), not a Program's or a
        /// crash: whoever lands the breaking hit is credited with the kill (FREE FOR ALL).</summary>
        public bool LastHitByPlayer { get; set; } = true;

        /// <summary>Returns false if the target was already destroyed.</summary>
        public bool ApplyHit(int damage = 1)
        {
            if (IsDestroyed) return false;
            RemainingHitPoints = Mathf.Max(0, RemainingHitPoints - Mathf.Max(1, damage));
            if (RemainingHitPoints == 0) Break();
            else SetFlash(true);
            return true;
        }

        /// <summary>Whole again after a retry: every hit back, visible and hittable, its shatter cut short.</summary>
        public void Restore()
        {
            if (!IsDestroyed) return;
            IsDestroyed = false;
            RemainingHitPoints = hitPoints;
            if (destructionEffect != null) destructionEffect.Stop();
            foreach (Collider c in colliders) c.enabled = true;
            foreach (Renderer visual in visuals) visual.enabled = true;
            gameObject.SetActive(true);
            if (isActiveAndEnabled && !active.Contains(this)) active.Add(this);
            Restored?.Invoke(this);
        }

        private void Update()
        {
            if (flashRemaining <= 0f) return;
            flashRemaining -= Time.deltaTime;
            if (flashRemaining <= 0f) SetFlash(false);
        }

        private void SetFlash(bool on)
        {
            flashRemaining = on ? hitFlashDuration : 0f;
            foreach (Renderer visual in visuals)
                visual.SetPropertyBlock(on ? flashBlock : null);
        }

        private void Break()
        {
            IsDestroyed = true;
            active.Remove(this);
            SetFlash(false);
            foreach (Collider c in colliders) c.enabled = false;
            foreach (Renderer visual in visuals) visual.enabled = false;
            Destroyed?.Invoke(this);
            CombatEvents.Broke(this);

            if (destructionEffect != null) destructionEffect.Play(() => gameObject.SetActive(false));
            else gameObject.SetActive(false);
        }
    }
}
