using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Combat
{
    /// <summary>
    /// A standing ribbon laid along the course, for the ribbon lesson's skim: grey glass (no one's colour) from <see cref="from"/> to
    /// <see cref="to"/> (local to this object), laid at once as the run starts and lasting for good. Like any ribbon it
    /// derezzes a jet that touches it and charges boost for one that skims beside it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CourseRibbon : MonoBehaviour
    {
        [SerializeField] private Vector3 from;
        [SerializeField] private Vector3 to = new Vector3(0f, 0f, 200f);

        private Material look;

        /// <summary>A standing ribbon from <paramref name="start"/> to <paramref name="end"/> (world points), under
        /// <paramref name="parent"/>, laid on its first frame.</summary>
        public static CourseRibbon Place(Vector3 start, Vector3 end, Transform parent)
        {
            var go = new GameObject("Standing ribbon");
            go.transform.SetParent(parent, true);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var ribbon = go.AddComponent<CourseRibbon>();
            ribbon.from = go.transform.InverseTransformPoint(start);
            ribbon.to = go.transform.InverseTransformPoint(end);
            return ribbon;
        }

        private void Start()
        {
            look = RibbonLooks.Create(AxiomPalette.Muted, AxiomPalette.Text, "Grey Ribbon (course)");
            var layer = new GameObject("Laid by").transform;
            layer.SetParent(transform, false);
            Ribbon ribbon = gameObject.AddComponent<Ribbon>();
            ribbon.Configure(layer, look);
            ribbon.Lifetime = 1e6f;
            ribbon.LayAlong(transform.TransformPoint(from), transform.TransformPoint(to));
        }

        private void OnDestroy()
        {
            if (look != null) Destroy(look);
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = AxiomPalette.Light;
            Gizmos.DrawLine(transform.TransformPoint(from), transform.TransformPoint(to));
        }
    }
}
