using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Far off behind the title's constructs, two light jets dogfight: a cyan jet turning hard on a looping course and
    /// an Orange Program on its tail, both trailing light, the Program loosing short bursts. The world going on without
    /// the player, kept small and in the haze so it never competes with the menu. It lives under the menu backdrop, so it
    /// glides with the constructs and goes with them at PLAY.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuDogfight : MonoBehaviour
    {
        [SerializeField] private Material leaderMaterial, chaserMaterial;
        [Tooltip("Half the course's extent on each axis, metres, round this object.")]
        [SerializeField] private Vector3 reach = new Vector3(170f, 45f, 110f);
        [Tooltip("Seconds for one loop of the course.")]
        [SerializeField, Min(2f)] private float period = 17f;
        [Tooltip("How far behind the leader the Program flies, seconds along the course.")]
        [SerializeField, Min(0.1f)] private float lag = 0.8f;
        [SerializeField, Min(0.5f)] private float jetLength = 7f;
        [Tooltip("Width of the trails, metres; the jets' outlines and the shots are drawn a little thinner.")]
        [SerializeField, Min(0.05f)] private float lineWidth = 1.2f;
        [SerializeField, Min(0.1f)] private float trailSeconds = 1.4f;
        [Tooltip("Seconds between the Program's bursts, and shots per burst.")]
        [SerializeField, Min(0.5f)] private float burstEvery = 3f;
        [SerializeField, Range(1, 6)] private int burstShots = 3;
        [SerializeField, Min(10f)] private float shotSpeed = 260f;

        private Transform leader, chaser;
        private LineRenderer[] shots;
        private float[] shotAt;
        private float nextBurst;

        private void Awake()
        {
            leader = Jet("Leader", leaderMaterial);
            chaser = Jet("Program", chaserMaterial);
            shots = new LineRenderer[burstShots];
            shotAt = new float[burstShots];
            for (int i = 0; i < burstShots; i++)
            {
                shots[i] = Line("Shot " + (i + 1), transform, chaserMaterial, 2, lineWidth * 0.7f, false);
                shots[i].enabled = false;
                shotAt[i] = -1f;
            }
            nextBurst = burstEvery;
        }

        private void Update()
        {
            float t = Time.time;
            Fly(leader, t);
            Fly(chaser, t - lag);
            if (t >= nextBurst) // a burst: the shots leave one after another along the Program's nose
            {
                nextBurst = t + burstEvery;
                for (int i = 0; i < shots.Length; i++) shotAt[i] = t + i * 0.12f;
            }
            for (int i = 0; i < shots.Length; i++) Shoot(i, t);
        }

        /// <summary>Where the course is <paramref name="t"/> seconds in: a closed loop of turns, climbs and dives.</summary>
        private Vector3 Course(float t)
        {
            float w = t / period * Mathf.PI * 2f;
            return transform.position + new Vector3(reach.x * Mathf.Sin(w), reach.y * Mathf.Sin(2f * w + 0.6f),
                reach.z * Mathf.Sin(3f * w));
        }

        /// <summary>Places a jet on the course, nose along it, banked into the turn.</summary>
        private void Fly(Transform jet, float t)
        {
            Vector3 here = Course(t), ahead = Course(t + 0.1f), further = Course(t + 0.2f);
            Vector3 velocity = ahead - here, turn = (further - ahead) - velocity;
            if (velocity.sqrMagnitude < 1e-6f) return;
            Vector3 forward = velocity.normalized;
            Vector3 lateral = Vector3.ProjectOnPlane(turn, forward);
            Vector3 up = (Vector3.up + lateral * 40f).normalized; // lean into the turn
            jet.SetPositionAndRotation(here, Quaternion.LookRotation(forward, up));
        }

        private void Shoot(int i, float t)
        {
            float age = t - shotAt[i];
            bool flying = shotAt[i] >= 0f && age >= 0f && age < 0.5f;
            shots[i].enabled = flying;
            if (!flying) return;
            Vector3 from = chaser.position + chaser.forward * (jetLength + age * shotSpeed);
            shots[i].SetPosition(0, from);
            shots[i].SetPosition(1, from + chaser.forward * 10f);
        }

        /// <summary>A jet drawn in light: a swept chevron with a trail.</summary>
        private Transform Jet(string jetName, Material material)
        {
            var jet = new GameObject(jetName).transform;
            jet.SetParent(transform, false);
            float l = jetLength, s = jetLength * 0.55f;
            LineRenderer outline = Line("Outline", jet, material, 4, lineWidth * 0.6f, true);
            outline.useWorldSpace = false;
            outline.SetPositions(new[] { new Vector3(-s, 0f, -l * 0.5f), new Vector3(0f, 0f, l * 0.5f),
                new Vector3(s, 0f, -l * 0.5f), new Vector3(0f, 0f, -l * 0.2f) });
            var trail = jet.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = trailSeconds;
            trail.widthMultiplier = lineWidth;
            trail.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 2f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return jet;
        }

        private static LineRenderer Line(string lineName, Transform parent, Material material, int points, float width,
            bool loop)
        {
            var go = new GameObject(lineName);
            go.transform.SetParent(parent, false);
            var line = go.AddComponent<LineRenderer>();
            line.sharedMaterial = material;
            line.positionCount = points;
            line.widthMultiplier = width;
            line.loop = loop;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
    }
}
