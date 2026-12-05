using GeometricFlight.Combat;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// The art kit's punctuation for the gun: a spark where a player's shot lands (a target or a wall), facing back along
    /// the shot, and a core break where a turret is destroyed, apart from the turret so it plays out whatever the turret
    /// does. Both are self-playing one-shots, each removed after <see cref="lifetime"/>. Hostile shots make no spark.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatEffects : MonoBehaviour
    {
        [Tooltip("Played where a player's shot lands; its local +Z faces back along the shot.")]
        [SerializeField] private GameObject shotContact;
        [Tooltip("Played once at a destroyed turret's centre.")]
        [SerializeField] private GameObject targetBreak;
        [Tooltip("Seconds each effect lives.")]
        [SerializeField, Min(0.1f)] private float lifetime = 2f;

        private void OnEnable()
        {
            CombatEvents.ShotLanded += OnShotLanded;
            CombatEvents.TargetBroke += OnTargetBroke;
        }

        private void OnDisable()
        {
            CombatEvents.ShotLanded -= OnShotLanded;
            CombatEvents.TargetBroke -= OnTargetBroke;
        }

        /// <summary>A turret: what fires back (the rail's lesson turrets and the arena's), as against a plain target.</summary>
        public static bool IsTurret(Component target) =>
            target.GetComponent<EnemyTurret>() != null || target.GetComponent<DrawFireTurret>() != null;

        private void OnShotLanded(ShotImpact impact)
        {
            if (impact.Hostile || shotContact == null) return;
            Vector3 back = impact.Direction.sqrMagnitude > 0f ? -impact.Direction : Vector3.back;
            Spawn(shotContact, impact.Point, Quaternion.LookRotation(back));
        }

        private void OnTargetBroke(ShootableTarget target)
        {
            if (targetBreak == null || target == null || !IsTurret(target)) return;
            Spawn(targetBreak, target.transform.position, target.transform.rotation);
        }

        private void Spawn(GameObject prefab, Vector3 at, Quaternion rotation) =>
            Destroy(Instantiate(prefab, at, rotation), lifetime);
    }
}
