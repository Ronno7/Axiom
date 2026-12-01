using System;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Wingtip vapour: two trails that show while a jet pulls at or near the fastest pitch rate it has. Turn rate falls
    /// toward both ends of the throttle, so that only happens near the cruise detent: vapour marks the fastest-turning
    /// setting, while the circle itself, tighter when slow, shows against the scenery. Driven by the achieved pitch rate
    /// after turn inertia, which its owner supplies as a fraction of the detent's rate; it owns no flight rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TurnVapour : MonoBehaviour
    {
        /// <summary>Pull fraction where vapour starts, and where it is full.</summary>
        public static readonly Vector2 DefaultRange = new Vector2(0.88f, 0.98f);

        [SerializeField] private Vector2 range = DefaultRange;
        [SerializeField, Min(0.01f)] private float width = 0.25f;
        [Tooltip("Seconds of trail. Short, so a tight loop's arc stays a streak at the wingtips instead of sweeping across " +
                 "the chase view (0.6 s was far too big).")]
        [SerializeField, Min(0.05f)] private float trailTime = 0.18f;

        private TrailRenderer[] trails;
        private float shown;

        /// <summary>The achieved pull as a fraction of the detent's pitch rate, read once a frame.</summary>
        public Func<float> PullFraction { get; set; }

        /// <summary>How strong the vapour is for a pull fraction: none below the range, full at its top.</summary>
        public static float Intensity(float pullFraction, Vector2 range) =>
            Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(range.x, range.y, pullFraction));

        /// <summary>The pull fraction for a turn rate (ArenaFlightState.Spin, whose x is positive nose down): only pulling
        /// counts.</summary>
        public static float Pull(Vector3 spin, float loopRate) => loopRate > 0f ? Mathf.Max(0f, -spin.x) / loopRate : 0f;

        /// <summary>Makes the two trails at the wingtips (this object's local space) with <paramref name="material"/>.</summary>
        public void Build(Vector3 leftTip, Vector3 rightTip, Material material)
        {
            trails = new[] { Trail("VapourLeft", leftTip, material), Trail("VapourRight", rightTip, material) };
        }

        private TrailRenderer Trail(string label, Vector3 tip, Material material)
        {
            var go = new GameObject(label);
            go.transform.SetParent(transform, false);
            go.transform.localPosition = tip;
            var trail = go.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = trailTime;
            trail.minVertexDistance = 0.4f;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.widthMultiplier = 0f;
            trail.emitting = false;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;
            return trail;
        }

        private void LateUpdate()
        {
            if (trails == null || PullFraction == null) return;
            float strength = Intensity(PullFraction(), range);
            // The trail already laid fades out over its own time instead of vanishing when the pull eases.
            shown = Mathf.Max(strength, shown - Time.deltaTime / trailTime);
            foreach (TrailRenderer trail in trails)
            {
                trail.emitting = strength > 0.01f;
                trail.widthMultiplier = width * shown;
            }
        }
    }
}
