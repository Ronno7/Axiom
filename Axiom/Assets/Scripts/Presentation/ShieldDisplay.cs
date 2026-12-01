using GeometricFlight.Core;
using GeometricFlight.Player;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>Diegetic shield readout: hull segments switch from lit to dark as the shield is lost,
    /// and the aircraft blinks while post-hit protection lasts: its renderers and its exhaust jets together.</summary>
    [DisallowMultipleComponent]
    public sealed class ShieldDisplay : MonoBehaviour
    {
        [SerializeField] private ShipShield shield;
        [Tooltip("One renderer per shield segment, lost from last to first.")]
        [SerializeField] private Renderer[] segments;
        [SerializeField] private Material litMaterial;
        [Tooltip("The final charged cell, matching the cockpit's low-shield color.")]
        [SerializeField] private Material lastCellMaterial;
        [SerializeField] private Material lostMaterial;
        [Tooltip("Renderers hidden and shown while protected. Usually the whole aircraft.")]
        [SerializeField] private Renderer[] blinkRenderers;
        [SerializeField, Min(1f)] private float blinkRate = 12f;

        private bool blinking;
        private ThrustDisplay[] jets;

        // The exhaust redraws itself every frame, so it blinks through its own flag rather than the renderer list.
        private void Awake() => jets = GetComponentsInChildren<ThrustDisplay>(true);

        private void OnEnable()
        {
            if (shield == null) return;
            shield.Changed += ShowSegments;
            if (shield.State != null) ShowSegments(shield.State.Current);
        }

        private void OnDisable()
        {
            if (shield != null) shield.Changed -= ShowSegments;
            SetVisible(true);
        }

        private void ShowSegments(int remaining)
        {
            Material charged = remaining == 1 && lastCellMaterial != null ? lastCellMaterial : litMaterial;
            for (int i = 0; i < segments.Length; i++)
                segments[i].sharedMaterial = i < remaining ? charged : lostMaterial;
        }

        private void Update()
        {
            bool protectedNow = shield != null && shield.State.IsProtected;
            if (!protectedNow && !blinking) return;
            blinking = protectedNow;
            // Unscaled time keeps the blink phase steady; while paused, the ship stays visible.
            SetVisible(!protectedNow || Time.timeScale == 0f
                || Mathf.Repeat(UiClock.Now * blinkRate, 1f) < 0.5f);
        }

        private void SetVisible(bool visible)
        {
            if (jets != null)
                foreach (ThrustDisplay jet in jets)
                    if (jet != null) jet.Hidden = !visible;
            if (blinkRenderers == null) return;
            foreach (Renderer r in blinkRenderers) r.enabled = visible;
        }
    }
}
