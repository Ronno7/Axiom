using UnityEngine;

namespace GeometricFlight.Core
{
    /// <summary>
    /// The stadium's exit, beneath the officials' box and facing the beam. Shut, its door is wall like any other. The
    /// lessons open it when the match is won; the door rises into the wall, and flying out through the opening ends the
    /// match (<see cref="Passed"/>). This transform sits at the opening's centre in the wall's inner face, its forward
    /// pointing out of the stadium, so the lessons' flag marks the way out.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GateOfLife : MonoBehaviour
    {
        [SerializeField] private Transform door;
        [Tooltip("The opening's width and height, metres.")]
        [SerializeField] private Vector2 opening = new Vector2(160f, 100f);
        [Tooltip("Seconds for the door to rise clear.")]
        [SerializeField, Min(0.1f)] private float openSeconds = 3f;
        [Tooltip("How far past the wall's inner face the ship must be to count as out, metres.")]
        [SerializeField, Min(0f)] private float clearance = 40f;

        private Vector3 shutPosition;
        private float openedAt = -1f;

        public bool IsOpen => openedAt >= 0f;
        /// <summary>The ship has flown out through the open gate.</summary>
        public bool Passed { get; private set; }
        /// <summary>The ship is in the opening, past the wall's inner face (as of the last <see cref="Watch"/>).</summary>
        public bool InOpening { get; private set; }
        /// <summary>A point just beyond the opening, outside the stadium: a ship there has flown out.</summary>
        public Vector3 Beyond => transform.TransformPoint(0f, 0f, clearance + 10f);

        private void Awake()
        {
            if (door != null) shutPosition = door.localPosition;
        }

        public void Open()
        {
            if (!IsOpen) openedAt = Time.time;
        }

        /// <summary>Called each frame with the ship's position while the gate is open.</summary>
        public void Watch(Vector3 ship)
        {
            if (!IsOpen || Passed) return;
            Vector3 local = transform.InverseTransformPoint(ship);
            bool across = Mathf.Abs(local.x) < opening.x * 0.5f && Mathf.Abs(local.y) < opening.y * 0.5f;
            InOpening = across && local.z > 0f;
            Passed = across && local.z > clearance;
        }

        private void Update()
        {
            if (door == null || !IsOpen) return;
            float share = Mathf.SmoothStep(0f, 1f, (Time.time - openedAt) / openSeconds);
            door.localPosition = shutPosition + Vector3.up * (opening.y + 10f) * share;
        }
    }
}
