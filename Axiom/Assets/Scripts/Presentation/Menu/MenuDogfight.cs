using GeometricFlight.Core;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// Far off behind the title's constructs, two light jets dogfight: a Cyan jet on a looping course, surging and easing
    /// and now and then rolling away, and an Orange Program on its tail (its outline, or its model if one is given), both
    /// trailing light, the Program loosing short bursts. The world going on without the player, kept small and far off in the haze, in the palette's two colours,
    /// so it never competes with the menu. When the entry starts they break off and climb out of the frame. It
    /// lives under the menu backdrop, so it glides with the constructs and goes with them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuDogfight : MonoBehaviour
    {
        [Tooltip("The palette's light-line materials, Cyan for the jet and Orange for the Program, as the constructs use "
               + "them: re-tinted dimmer, at this distance and through the haze, orange reads red and cyan blue.")]
        [SerializeField] private Material leaderMaterial, chaserMaterial;
        [Tooltip("Optional: the Program's jet model (+Z forward), flown in place of its light outline and scaled to the "
               + "outline's length. Its trail and shots stay as they are. Empty: the outline.")]
        [SerializeField] private GameObject chaserModel;
        [Tooltip("Half the course's extent on each axis, metres, round this object.")]
        [SerializeField] private Vector3 reach = new Vector3(170f, 45f, 110f);
        [Tooltip("Seconds for one loop of the course.")]
        [SerializeField, Min(2f)] private float period = 17f;
        [Tooltip("How far behind the leader the Program flies, seconds along the course.")]
        [SerializeField, Min(0.1f)] private float lag = 0.8f;
        [SerializeField, Min(0.5f)] private float jetLength = 7f;
        [Tooltip("Width of the trails, metres; the outlines and the shots are drawn a little thinner.")]
        [SerializeField, Min(0.05f)] private float lineWidth = 1.2f;
        [SerializeField, Min(0.1f)] private float trailSeconds = 1.4f;
        [Tooltip("Seconds between the Program's bursts, and shots per burst.")]
        [SerializeField, Min(0.5f)] private float burstEvery = 3f;
        [SerializeField, Range(1, 6)] private int burstShots = 3;
        [SerializeField, Min(10f)] private float shotSpeed = 260f;
        [Tooltip("Seconds between the leader's evasive rolls, and how long one takes.")]
        [SerializeField, Min(1f)] private float rollEvery = 7f;
        [SerializeField, Min(0.2f)] private float rollSeconds = 1.1f;
        [Tooltip("The speed the jets break off at when the entry starts, metres per second.")]
        [SerializeField, Min(10f)] private float breakSpeed = 320f;

        private Transform leader, chaser;
        private LineRenderer[] shots;
        private float[] shotAt;
        private float nextBurst, brokeAt = -1f;
        private Vector3 leaderVelocity, chaserVelocity;
        private LevelFlow flow;

        private void Awake()
        {
            float l = jetLength * 0.5f, s = jetLength * 0.55f;
            // The Player Light Jet's planform: swept wings, clipped tips, a notched tail.
            leader = Jet("Light jet", leaderMaterial, new[] {
                new Vector3(0f, 0f, l), new Vector3(s * 0.3f, 0f, 0f), new Vector3(s, 0f, -l * 0.7f), new Vector3(s * 0.8f, 0f, -l),
                new Vector3(0f, 0f, -l * 0.6f), new Vector3(-s * 0.8f, 0f, -l), new Vector3(-s, 0f, -l * 0.7f),
                new Vector3(-s * 0.3f, 0f, 0f) });
            // A Program's jet: a sharper arrow, or its model at the arrow's length.
            chaser = Jet("Program jet", chaserMaterial, new[] {
                new Vector3(0f, 0f, l * 1.2f), new Vector3(s * 0.7f, 0f, -l), new Vector3(0f, 0f, -l * 0.4f),
                new Vector3(-s * 0.7f, 0f, -l) }, chaserModel);
            shots = new LineRenderer[burstShots];
            shotAt = new float[burstShots];
            for (int i = 0; i < burstShots; i++)
            {
                shots[i] = Line("Shot " + (i + 1), transform, chaserMaterial, 2, lineWidth * 0.7f, false);
                shots[i].enabled = false;
                shotAt[i] = -1f;
            }
            nextBurst = burstEvery;
            flow = FindAnyObjectByType<LevelFlow>();
        }

        private void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            if (brokeAt < 0f && flow != null && flow.EntryStarted) brokeAt = t;
            if (brokeAt >= 0f)
            {
                BreakAway(leader, ref leaderVelocity, t - brokeAt, dt, 0f);
                BreakAway(chaser, ref chaserVelocity, t - brokeAt, dt, 0.25f);
            }
            else
            {
                Fly(leader, Warp(t), ref leaderVelocity, dt, Roll(t));
                Fly(chaser, Warp(t - lag), ref chaserVelocity, dt, Roll(t - lag * 1.3f));
                if (t >= nextBurst) // a burst: the shots leave one after another along the Program's nose
                {
                    nextBurst = t + burstEvery;
                    for (int i = 0; i < shots.Length; i++) shotAt[i] = t + i * 0.12f;
                }
            }
            for (int i = 0; i < shots.Length; i++) Shoot(i, t);
        }

        /// <summary>Course time running a little fast and a little slow by turns, so the chase surges and eases.</summary>
        private float Warp(float t) => t + 0.9f * Mathf.Sin(t * 0.55f);

        /// <summary>The leader's evasive roll, degrees: a full turn every <see cref="rollEvery"/> seconds, eased.</summary>
        private float Roll(float t)
        {
            float into = Mathf.Repeat(t, rollEvery) / rollSeconds;
            return into < 1f ? Mathf.SmoothStep(0f, 360f, into) : 0f;
        }

        /// <summary>Where the course is at course time <paramref name="t"/>: a closed loop of turns, climbs and dives.</summary>
        private Vector3 Course(float t)
        {
            float w = t / period * Mathf.PI * 2f;
            return transform.position + new Vector3(reach.x * Mathf.Sin(w), reach.y * Mathf.Sin(2f * w + 0.6f),
                reach.z * Mathf.Sin(3f * w));
        }

        /// <summary>Places a jet on the course, nose along it, banked into the turn and rolled by <paramref name="roll"/>.</summary>
        private void Fly(Transform jet, float t, ref Vector3 velocity, float dt, float roll)
        {
            Vector3 here = Course(t), ahead = Course(t + 0.1f), further = Course(t + 0.2f);
            Vector3 step = ahead - here, turn = (further - ahead) - step;
            if (step.sqrMagnitude < 1e-6f) return;
            if (dt > 0f) velocity = (here - jet.position) / dt;
            Vector3 forward = step.normalized;
            Vector3 up = (Vector3.up + Vector3.ProjectOnPlane(turn, forward) * 40f).normalized; // lean into the turn
            jet.SetPositionAndRotation(here, Quaternion.AngleAxis(roll, forward) * Quaternion.LookRotation(forward, up));
        }

        /// <summary>At PLAY: each jet breaks off toward its side of the screen, climbing and gaining speed, and leaves the
        /// frame within about a second. The Program follows a moment later.</summary>
        private void BreakAway(Transform jet, ref Vector3 velocity, float since, float dt, float delay)
        {
            if (since < delay) { jet.position += velocity * dt; return; }
            Camera view = Camera.main;
            Vector3 heading = Vector3.up;
            if (view != null)
            {
                Vector3 offset = jet.position - view.transform.position, right = view.transform.right;
                Vector3 side = right * (Vector3.Dot(offset, right) >= 0f ? 1f : -1f);
                heading = (side * 0.85f + Vector3.up * 0.5f + Vector3.ProjectOnPlane(offset, Vector3.up).normalized * 0.2f)
                    .normalized;
            }
            float speed = Mathf.Lerp(velocity.magnitude, breakSpeed, Mathf.Clamp01((since - delay) / 1.5f));
            Vector3 direction = Vector3.Slerp(velocity.sqrMagnitude > 1e-4f ? velocity.normalized : heading, heading,
                Mathf.Clamp01(dt * 2.5f));
            velocity = direction * speed;
            jet.position += velocity * dt;
            jet.rotation = Quaternion.LookRotation(direction, Vector3.up);
        }

        private void Shoot(int i, float t)
        {
            float age = t - shotAt[i];
            bool flying = brokeAt < 0f && shotAt[i] >= 0f && age >= 0f && age < 0.5f;
            shots[i].enabled = flying;
            if (!flying) return;
            Vector3 from = chaser.position + chaser.forward * (jetLength + age * shotSpeed);
            shots[i].SetPosition(0, from);
            shots[i].SetPosition(1, from + chaser.forward * 10f);
        }

        /// <summary>A jet drawn in light: its outline, closed, or a model as long as the outline; and a trail that tapers
        /// away.</summary>
        private Transform Jet(string jetName, Material material, Vector3[] outlinePoints, GameObject model = null)
        {
            var jet = new GameObject(jetName).transform;
            jet.SetParent(transform, false);
            if (model != null) Model(jet, model, Length(outlinePoints));
            else
            {
                LineRenderer outline = Line("Outline", jet, material, outlinePoints.Length, lineWidth * 0.6f, true);
                outline.useWorldSpace = false;
                outline.SetPositions(outlinePoints);
            }
            var trail = jet.gameObject.AddComponent<TrailRenderer>();
            trail.sharedMaterial = material;
            trail.time = trailSeconds;
            trail.widthMultiplier = lineWidth;
            trail.widthCurve = AnimationCurve.EaseInOut(0f, 1f, 1f, 0f);
            trail.minVertexDistance = 2f;
            trail.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return jet;
        }

        /// <summary>Nose to tail along Z.</summary>
        private static float Length(Vector3[] points)
        {
            float min = float.PositiveInfinity, max = float.NegativeInfinity;
            foreach (Vector3 p in points) { min = Mathf.Min(min, p.z); max = Mathf.Max(max, p.z); }
            return max - min;
        }

        /// <summary>The model under <paramref name="jet"/>, scaled so it runs <paramref name="length"/> nose to tail.</summary>
        private static void Model(Transform jet, GameObject model, float length)
        {
            // At the origin, unturned, so its bounds measure the model itself.
            GameObject copy = Instantiate(model, Vector3.zero, Quaternion.identity);
            copy.name = "Model";
            Bounds bounds = default;
            bool any = false;
            foreach (Renderer part in copy.GetComponentsInChildren<Renderer>())
            {
                if (any) bounds.Encapsulate(part.bounds);
                else { bounds = part.bounds; any = true; }
            }
            copy.transform.SetParent(jet, false);
            if (any && bounds.size.z > 1e-3f) copy.transform.localScale = Vector3.one * (length / bounds.size.z);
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
