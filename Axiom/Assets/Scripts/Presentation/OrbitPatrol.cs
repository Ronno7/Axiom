using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// A slow lap round a centre: the object flies a level circle at its height and radius, nose along the path and
    /// banked into the turn, taking <see cref="lapSeconds"/> a lap. For set pieces that patrol the world (a Recognizer
    /// round the stadium). It moves in play only, so the scene keeps where it was placed.
    /// </summary>
    public sealed class OrbitPatrol : MonoBehaviour
    {
        [Tooltip("The lap's centre (its height is ignored; the lap flies at Height).")]
        [SerializeField] private Vector3 centre = new Vector3(0f, 0f, 6580f);
        [SerializeField, Min(1f)] private float radius = 1400f;
        [SerializeField] private float height = 600f;
        [Tooltip("Seconds a lap takes; slow reads as huge.")]
        [SerializeField, Min(1f)] private float lapSeconds = 240f;
        [Tooltip("Degrees it leans into the turn.")]
        [SerializeField, Range(0f, 45f)] private float bank = 8f;
        [Tooltip("Clockwise seen from above.")]
        [SerializeField] private bool clockwise = true;
        [Tooltip("Where on the lap it starts, 0 to 1 (0 is due north of the centre).")]
        [SerializeField, Range(0f, 1f)] private float phase;

        /// <summary>Where the lap puts it <paramref name="seconds"/> in, and which way it faces.</summary>
        public static Pose At(Vector3 centre, float radius, float height, float lapSeconds, float bank, bool clockwise,
            float phase, float seconds)
        {
            float turn = (phase + seconds / lapSeconds) * Mathf.PI * 2f * (clockwise ? 1f : -1f);
            var offset = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn)) * radius;
            Vector3 position = new Vector3(centre.x, height, centre.z) + offset;
            Vector3 along = new Vector3(Mathf.Cos(turn), 0f, -Mathf.Sin(turn)) * (clockwise ? 1f : -1f);
            Quaternion facing = Quaternion.LookRotation(along, Vector3.up)
                * Quaternion.Euler(0f, 0f, clockwise ? -bank : bank);
            return new Pose(position, facing);
        }

        private void Update()
        {
            Pose pose = At(centre, radius, height, lapSeconds, bank, clockwise, phase, Time.time);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
        }
    }
}
