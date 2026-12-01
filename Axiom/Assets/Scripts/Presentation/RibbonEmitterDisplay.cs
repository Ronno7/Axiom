using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>Lights the actual hull seam while it lays ribbon. Its renderer still takes part in the ship build and protection blink.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(MeshRenderer))]
    public sealed class RibbonEmitterDisplay : MonoBehaviour
    {
        [SerializeField] private Material deployingMaterial;
        private MeshRenderer seam;
        private Material standbyMaterial;

        public void Show(bool deploying)
        {
            if (seam == null)
            {
                seam = GetComponent<MeshRenderer>();
                standbyMaterial = seam.sharedMaterial;
            }
            Material material = deploying && deployingMaterial != null ? deployingMaterial : standbyMaterial;
            if (seam.sharedMaterial != material) seam.sharedMaterial = material;
        }

        private void OnDisable() => Show(false);
    }
}
