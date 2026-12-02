using GeometricFlight.Core;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// The officials' box's five start lamps, used once a match: dark until the final wave's warning, lit through it, and
    /// out together the moment the fight begins, so the pilot sees the start in the stadium itself. One renderer carries
    /// all five lenses; they change by material.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StartLamps : MonoBehaviour
    {
        [Tooltip("The renderer of the five lenses.")]
        [SerializeField] private Renderer lenses;
        [Tooltip("The lenses lit (a white lamp material) and dark.")]
        [SerializeField] private Material lit, dark;
        [Tooltip("The final wave: its warning lights the lamps, its fight puts them out.")]
        [SerializeField] private ArenaEncounter wave;

        private bool shown;

        public bool Lit => shown;

        private void Start() => Show(false);

        private void Update()
        {
            bool warning = wave != null && wave.State != null && wave.State.Phase == ArenaWavePhase.Incoming;
            if (warning != shown) Show(warning);
        }

        private void Show(bool on)
        {
            shown = on;
            if (lenses != null && lit != null && dark != null) lenses.sharedMaterial = on ? lit : dark;
        }
    }
}
