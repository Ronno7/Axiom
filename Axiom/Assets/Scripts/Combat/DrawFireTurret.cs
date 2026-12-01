using System;
using System.Collections.Generic;
using UnityEngine;

namespace GeometricFlight.Combat
{
    public enum DrawFirePhase { Searching, Tracking, Committed, Firing, Cooling }

    /// <summary>Draw fire's clock, with no scene. Seeing a target starts tracking; tracking it long enough commits; the
    /// burst follows a fixed delay later, its shots spread over the burst's length; then the turret cools and searches
    /// again. Losing sight before the commit starts over; after the commit nothing stops the burst.</summary>
    public sealed class DrawFireClock
    {
        private readonly float trackTime, commitDelay, burstLength, coolTime;
        private readonly int burstShots;
        private float timer;
        private int fired;

        public DrawFireClock(float trackTime, float commitDelay, int burstShots, float burstLength, float coolTime)
        {
            this.trackTime = Mathf.Max(0.01f, trackTime);
            this.commitDelay = Mathf.Max(0f, commitDelay);
            this.burstShots = Mathf.Max(1, burstShots);
            this.burstLength = Mathf.Max(0f, burstLength);
            this.coolTime = Mathf.Max(0f, coolTime);
        }

        public DrawFirePhase Phase { get; private set; }

        /// <summary>Advances the clock by <paramref name="deltaTime"/>; returns how many shots the burst fires now.</summary>
        public int Step(float deltaTime, bool targetSeen)
        {
            switch (Phase)
            {
                case DrawFirePhase.Searching:
                    if (targetSeen) Begin(DrawFirePhase.Tracking);
                    return 0;
                case DrawFirePhase.Tracking:
                    if (!targetSeen)
                    {
                        Begin(DrawFirePhase.Searching);
                        return 0;
                    }
                    timer += deltaTime;
                    if (timer >= trackTime) Begin(DrawFirePhase.Committed);
                    return 0;
                case DrawFirePhase.Committed:
                    timer += deltaTime;
                    if (timer < commitDelay) return 0;
                    Phase = DrawFirePhase.Firing;
                    timer -= commitDelay;
                    fired = 0;
                    return Fire();
                case DrawFirePhase.Firing:
                    timer += deltaTime;
                    return Fire();
                default:
                    timer += deltaTime;
                    if (timer >= coolTime) Begin(DrawFirePhase.Searching);
                    return 0;
            }
        }

        public void Reset() => Begin(DrawFirePhase.Searching);

        private void Begin(DrawFirePhase phase)
        {
            Phase = phase;
            timer = 0f;
        }

        private int Fire()
        {
            float interval = burstShots > 1 ? burstLength / (burstShots - 1) : 0f;
            int due = interval > 0f ? Mathf.Min(burstShots, Mathf.FloorToInt(timer / interval + 1e-4f) + 1) : burstShots;
            int shots = due - fired;
            fired = due;
            if (fired >= burstShots) Begin(DrawFirePhase.Cooling);
            return shots;
        }
    }

    /// <summary>
    /// Draw fire: a turret that tracks the nearest jet it can see, slewing its barrel visibly toward where the jet is
    /// going, then commits: the barrel holds still, a line lights along it, and a short burst follows along that line,
    /// hitting whatever crosses it, the jet it aimed at or any other. It keeps the jet it chose from the first moment of
    /// tracking to the end of the burst; losing sight of that jet before the commit starts over. Scenery blocks its sight
    /// and its shots. The same rule for every jet, so a pilot can drag a commit across a pursuer.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DrawFireTurret : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float range = 400f;
        [Tooltip("How fast the barrel turns while tracking, degrees per second.")]
        [SerializeField, Min(1f)] private float slewRate = 45f;
        [SerializeField, Min(0.1f)] private float trackTime = 1.5f;
        [Tooltip("Seconds between the barrel holding still and the burst.")]
        [SerializeField, Min(0f)] private float commitDelay = 0.6f;
        [SerializeField, Min(1)] private int burstShots = 8;
        [SerializeField, Min(0f)] private float burstLength = 0.5f;
        [SerializeField, Min(0f)] private float coolTime = 1.5f;
        [SerializeField, Min(1f)] private float shotSpeed = 90f;
        [SerializeField, Min(0.1f)] private float shotLifetime = 5f;
        [SerializeField, Min(0f)] private float muzzleOffset = 4f;
        [SerializeField, Min(1)] private int poolSize = 16;

        private readonly List<Transform> jets = new List<Transform>();
        private DrawFireClock clock;
        private Transform barrel;
        private LineRenderer line;
        private ProjectilePool pool;
        private LayerMask sightLayers;
        private ShootableTarget body;
        private Vector3 lastTargetPosition, targetVelocity;
        private bool watching;

        /// <summary>A shot of the burst struck something damageable: the jet the burst was aimed at, and the collider it
        /// struck (draw fire succeeds when they differ).</summary>
        public event Action<Transform, Collider> ShotLanded;

        public DrawFirePhase Phase => clock != null ? clock.Phase : DrawFirePhase.Searching;
        /// <summary>The jet it is tracking or has committed on; null while searching or cooling.</summary>
        public Transform Target { get; private set; }
        public Vector3 Muzzle => barrel.position + barrel.forward * muzzleOffset;
        public Vector3 LineDirection => barrel.forward;
        public float Range => range;

        /// <summary>Gives the turret its barrel (turned to aim, its +Z along the bore), the line shown on commit, its
        /// shot, and what blocks its sight and takes its shots.</summary>
        public void Configure(Transform bore, LineRenderer commitLine, Projectile shot, LayerMask sight)
        {
            barrel = bore;
            line = commitLine;
            sightLayers = sight;
            pool?.Dispose();
            pool = shot != null ? new ProjectilePool(shot, poolSize, name + " Shots") : null;
            clock = new DrawFireClock(trackTime, commitDelay, burstShots, burstLength, coolTime);
            body = GetComponent<ShootableTarget>();
            if (body != null) body.Destroyed += _ => Stop();
            ShowLine(false);
        }

        /// <summary>The jets it may track from now on (a relaunched jet replaces the one it lost).</summary>
        public void Track(params Transform[] trackable)
        {
            jets.Clear();
            foreach (Transform jet in trackable) if (jet != null) jets.Add(jet);
        }

        /// <summary>Back to searching, its shots cleared (a repeated pass).</summary>
        public void ResetClock()
        {
            clock?.Reset();
            Target = null;
            pool?.Clear();
            ShowLine(false);
        }

        private void OnDestroy() => pool?.Dispose();

        private void Stop()
        {
            Target = null;
            ShowLine(false);
            enabled = false;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f || clock == null || barrel == null) return;
            if (clock.Phase == DrawFirePhase.Searching) Choose();
            bool seen = Target != null && Target.gameObject.activeInHierarchy && Sees(Target);
            if (clock.Phase == DrawFirePhase.Searching || clock.Phase == DrawFirePhase.Tracking) Aim(deltaTime);
            int shots = clock.Step(deltaTime, seen);
            for (int i = 0; i < shots; i++) Fire();
            if (clock.Phase == DrawFirePhase.Searching || clock.Phase == DrawFirePhase.Cooling) Target = null;
            ShowLine(clock.Phase == DrawFirePhase.Committed || clock.Phase == DrawFirePhase.Firing);
        }

        /// <summary>The nearest jet in range that it can see.</summary>
        private void Choose()
        {
            Transform best = null;
            float bestDistance = range;
            foreach (Transform jet in jets)
            {
                if (jet == null || !jet.gameObject.activeInHierarchy) continue;
                float distance = Vector3.Distance(Muzzle, jet.position);
                if (distance < bestDistance && Sees(jet))
                {
                    best = jet;
                    bestDistance = distance;
                }
            }
            if (best != Target) watching = false;
            Target = best;
        }

        private bool Sees(Transform jet)
        {
            if (Vector3.Distance(Muzzle, jet.position) > range) return false;
            return !Physics.Linecast(Muzzle, jet.position, out RaycastHit hit, sightLayers, QueryTriggerInteraction.Ignore)
                || hit.collider.transform.IsChildOf(jet);
        }

        /// <summary>Where to point so a shot fired <paramref name="delay"/> seconds from now meets a target holding its
        /// velocity: the burst comes the commit delay after the barrel stops, so a jet that keeps its course is hit and
        /// one that changes it at the commit is missed.</summary>
        public static Vector3 AimPoint(Vector3 position, Vector3 velocity, Vector3 muzzle, float shotSpeed, float delay)
        {
            Vector3 atFire = position + velocity * delay;
            float meet = WeaponRules.InterceptTime(atFire - muzzle, velocity, shotSpeed);
            return meet > 0f ? atFire + velocity * meet : atFire;
        }

        /// <summary>Slews the barrel toward where the target will be when the burst, a commit delay away, reaches it.</summary>
        private void Aim(float deltaTime)
        {
            if (Target == null) return;
            Vector3 position = Target.position;
            if (watching)
            {
                Vector3 seen = Vector3.ClampMagnitude((position - lastTargetPosition) / deltaTime, 150f);
                targetVelocity = Vector3.Lerp(targetVelocity, seen, 1f - Mathf.Exp(-deltaTime / 0.15f));
            }
            else targetVelocity = Vector3.zero;
            lastTargetPosition = position;
            watching = true;

            Vector3 toAim = AimPoint(position, targetVelocity, Muzzle, shotSpeed, commitDelay) - barrel.position;
            if (toAim.sqrMagnitude < 1e-4f) return;
            barrel.rotation = Quaternion.RotateTowards(barrel.rotation, Quaternion.LookRotation(toAim), slewRate * deltaTime);
        }

        private void Fire()
        {
            Projectile shot = pool?.Take();
            if (shot == null) return;
            Transform aimedAt = Target;
            shot.Launch(Muzzle, barrel.forward * shotSpeed, shotLifetime, sightLayers, hostile: true,
                struck: c => ShotLanded?.Invoke(aimedAt, c));
        }

        private void ShowLine(bool on)
        {
            if (line == null) return;
            line.enabled = on;
            if (!on) return;
            line.SetPosition(0, Muzzle);
            line.SetPosition(1, Muzzle + barrel.forward * range);
        }
    }
}
