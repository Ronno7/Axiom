using System.Collections.Generic;
using GeometricFlight.Presentation;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeometricFlight.Combat
{
    /// <summary>A solid ribbon swept from the tail seam. Its lower edge opens along the bank
    /// at deposition. The laid wall stays in world space after release.</summary>
    [DisallowMultipleComponent]
    public sealed class Ribbon : MonoBehaviour
    {
        /// <summary>The pilot's own ribbon, not a Program's (a jet it derezzes is the pilot's kill).</summary>
        public bool Pilots { get; set; }

        public const float Spared = 0.5f;
        private const float Fade = 1f;
        private const int Sides = RibbonSample.CornerCount;
        private static readonly int HeightId = Shader.PropertyToID("_Height");
        private static readonly int ThicknessId = Shader.PropertyToID("_Thickness");
        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        [Tooltip("Height for jets without an authored seam, metres below the flight path.")]
        [SerializeField, Min(0.5f)] private float height = 6f;
        [SerializeField, Min(0.5f)] private float lifetime = 8f;
        [Tooltip("Travel between fixed sections. The newest section always touches the live seam.")]
        [SerializeField, Min(0.1f)] private float spacing = 1.25f;
        [Tooltip("Tail position for jets without an authored seam, metres behind their centre.")]
        [SerializeField, Min(0f)] private float tailOffset = 2f;
        [Tooltip("Band thickness for jets without an authored width marker, metres.")]
        [SerializeField, Min(0.01f)] private float thickness = 0.45f;

        private static readonly List<Ribbon> all = new List<Ribbon>();
        private readonly List<RibbonSample> samples = new List<RibbonSample>();
        private readonly List<(RibbonSample seam, Vector3 up)> impressions = new List<(RibbonSample, Vector3)>();
        private readonly List<Vector3> vertices = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector3> placement = new List<Vector3>();
        private readonly List<Vector2> ages = new List<Vector2>();
        private readonly List<int> triangles = new List<int>();
        private Transform jet, upper, lower, knee, widthMarker;
        private RibbonEmitterDisplay emitter;
        private Mesh mesh;
        private MeshRenderer surface;
        private MaterialPropertyBlock block;
        private bool updatingTip, wasDeploying;
        private int stroke;

        public static IReadOnlyList<Ribbon> All => all;
        public bool Laying { get; set; }
        public bool IsDeploying => Laying && isActiveAndEnabled && jet != null && jet.gameObject.activeInHierarchy;
        public Transform Jet => jet;
        public float Lifetime { get => lifetime; set => lifetime = Mathf.Max(0.5f, value); }
        public IReadOnlyList<RibbonSample> Samples => samples;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatic() => all.Clear();

        public void Configure(Transform laidBy, Material material)
        {
            Clear();
            jet = laidBy;
            upper = lower = knee = widthMarker = null;
            emitter = jet != null ? jet.GetComponentInChildren<RibbonEmitterDisplay>(true) : null;
            if (jet != null)
            {
                foreach (Transform child in jet.GetComponentsInChildren<Transform>(true))
                {
                    switch (child.name)
                    {
                        case "Ribbon_Seam_Upper": upper = child; break;
                        case "Ribbon_Seam_Lower": lower = child; break;
                        case "Ribbon_Seam_Bend": knee = child; break;
                        case "Ribbon_Seam_Side": widthMarker = child; break;
                    }
                }
            }
            transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            if (mesh == null)
            {
                mesh = new Mesh { name = "Ribbon", hideFlags = HideFlags.HideAndDontSave, indexFormat = IndexFormat.UInt32 };
                mesh.MarkDynamic();
                gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
                surface = gameObject.AddComponent<MeshRenderer>();
                surface.shadowCastingMode = ShadowCastingMode.Off;
                surface.receiveShadows = false;
            }
            surface.sharedMaterial = material;
            block ??= new MaterialPropertyBlock();
            float wallHeight = upper != null && lower != null
                ? Mathf.Abs(Vector3.Dot(upper.position - lower.position, jet.up)) : height;
            block.SetFloat(HeightId, Mathf.Max(0.01f, wallHeight));
            block.SetFloat(ThicknessId, upper != null && widthMarker != null
                ? 2f * Vector3.Distance(upper.position, widthMarker.position) : thickness);
            block.SetVector(FlashId, new Vector4(0f, 0f, 0f, -10f));
            surface.SetPropertyBlock(block);
            if (emitter != null) emitter.Show(false);
        }

        public void Clear()
        {
            StopFeeding();
            Laying = false;
            samples.Clear();
            impressions.Clear();
            if (mesh != null) mesh.Clear();
        }

        public bool Hits(Vector3 from, Vector3 to, float radius, Transform mover) =>
            RibbonRules.Hits(samples, Time.time, Spared, mover == jet, from, to, radius);

        /// <summary>Lays a whole straight ribbon at once from <paramref name="from"/> to <paramref name="to"/>, upright (a
        /// course piece): the transform it was configured with walks the line, a section every <paramref name="step"/>
        /// metres.</summary>
        public void LayAlong(Vector3 from, Vector3 to, float step = 2f)
        {
            Vector3 line = to - from;
            float length = line.magnitude;
            if (length < 0.01f || jet == null) return;
            Vector3 way = line / length;
            jet.SetPositionAndRotation(from, Quaternion.LookRotation(way, Vector3.up));
            stroke++;
            float now = Time.time;
            for (float d = 0f; ; d += Mathf.Max(0.5f, step))
            {
                jet.position = from + way * Mathf.Min(d, length);
                SampleSeam(now);
                updatingTip = false;
                if (d >= length) break;
            }
        }

        public float Nearest(Vector3 point, Transform asker, out Vector3 closest, float unseenFor = 0f) =>
            RibbonRules.Nearest(samples, Time.time, Spared, asker == jet, point, out closest, unseenFor);

        private void OnEnable()
        {
            all.Add(this);
            CombatEvents.RibbonStruck += OnStruck;
        }

        private void OnDisable()
        {
            StopFeeding();
            all.Remove(this);
            CombatEvents.RibbonStruck -= OnStruck;
        }

        private void StopFeeding()
        {
            if (wasDeploying && emitter != null) emitter.Show(false);
            wasDeploying = updatingTip = false;
        }

        private void OnStruck(RibbonStrike strike)
        {
            if (strike.Ribbon != this || block == null) return;
            block.SetVector(FlashId, new Vector4(strike.Point.x, strike.Point.y, strike.Point.z, Time.timeSinceLevelLoad));
            surface.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (mesh == null) return;
            if (Application.isPlaying) Destroy(mesh);
            else DestroyImmediate(mesh);
        }

        private void LateUpdate()
        {
            if (mesh == null) return;
            float now = Time.time;
            int expired = 0;
            while (expired < samples.Count && now - samples[expired].Time > lifetime) expired++;
            if (expired > 0)
            {
                samples.RemoveRange(0, expired);
                impressions.RemoveRange(0, expired);
            }

            if (IsDeploying)
            {
                if (!wasDeploying)
                {
                    stroke++;
                    if (emitter != null) emitter.Show(true);
                }
                SampleSeam(now);
                wasDeploying = true;
            }
            else if (wasDeploying) StopFeeding();
            if (samples.Count > 0 || mesh.vertexCount > 0) Draw(now);
        }

        private void SampleSeam(float now)
        {
            Vector3 high, low, bend, half;
            if (upper != null && lower != null)
            {
                high = upper.position;
                low = lower.position;
                bend = knee != null ? knee.position : (high + low) * 0.5f;
                half = widthMarker != null ? widthMarker.position - high : upper.right * (thickness * 0.5f);
            }
            else
            {
                RibbonRules.Strip(jet.position - jet.forward * tailOffset, jet.rotation, height, out low, out high);
                bend = (low + high) * 0.5f;
                half = jet.right * (thickness * 0.5f);
            }

            // While a section is forming, both the world mesh and contact see its live end.
            // On release this last impression remains exactly where it was last visible.
            if (updatingTip && samples.Count > 0)
            {
                samples.RemoveAt(samples.Count - 1);
                impressions.RemoveAt(impressions.Count - 1);
            }
            updatingTip = false;
            float distance = 0f;
            if (samples.Count > 0 && samples[samples.Count - 1].Stroke == stroke)
            {
                RibbonSample previous = impressions[impressions.Count - 1].seam;
                float travel = Mathf.Max((high - previous.High).sqrMagnitude, (low - previous.Low).sqrMagnitude);
                travel = Mathf.Max(travel, (bend - previous.Bend).sqrMagnitude);
                if (travel < 1e-10f) return;
                distance = previous.Distance + ((high - previous.High).magnitude + (low - previous.Low).magnitude) * 0.5f;
                updatingTip = travel < spacing * spacing;
            }
            var section = new RibbonSample(low, bend, high, half, now, stroke, distance);
            samples.Add(section);
            impressions.Add((section, jet.up));
            if (upper == null || lower == null) return;

            // Use each impression's original bank. The renderer and contact queries share these sections.
            for (int i = samples.Count - 2; i >= 0 && samples[i].Stroke == stroke; i--)
            {
                var original = impressions[i];
                var grown = RibbonRules.SettledSection(original.seam, original.up, distance - original.seam.Distance);
                bool settled = distance - original.seam.Distance >= RibbonRules.SettleDistance
                    && samples[i].Low.Equals(grown.Low);
                samples[i] = grown;
                if (settled) break;
            }
        }

        private void Draw(float now)
        {
            vertices.Clear();
            normals.Clear();
            placement.Clear();
            ages.Clear();
            triangles.Clear();
            int previous = -1;
            for (int i = 0; i < samples.Count; i++)
            {
                RibbonSample s = samples[i];
                bool before = i > 0 && samples[i - 1].Stroke == s.Stroke;
                bool after = i + 1 < samples.Count && samples[i + 1].Stroke == s.Stroke;
                if (!before && !after) continue;
                Vector3 along = samples[after ? i + 1 : i].High - samples[before ? i - 1 : i].High;
                float age = now - s.Time;
                Vector2 clock = new Vector2(age, Mathf.Clamp01((lifetime - age) / Fade));
                int ring = AddRing(s, along, clock);
                if (before) Connect(previous, ring);
                else Cap(s, false, clock);
                if (!after) Cap(s, true, clock);
                previous = ring;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, placement);
            mesh.SetUVs(1, ages);
            mesh.SetTriangles(triangles, 0, true);
        }

        private int AddRing(RibbonSample s, Vector3 along, Vector2 clock)
        {
            float upperLength = Vector3.Distance(s.High, s.Bend);
            float bendDepth = upperLength / Mathf.Max(0.0001f, upperLength + Vector3.Distance(s.Bend, s.Low));
            int ring = vertices.Count;
            for (int i = 0; i < Sides; i++)
            {
                int j = (i + 1) % Sides;
                Vector3 a = s.Corner(i), b = s.Corner(j);
                Vector3 normal = Vector3.Cross(along, b - a).normalized;
                float role = i == 0 ? 1f : i == 3 ? 2f : 0f;
                AddVertex(a, normal, s.Distance, Depth(i, bendDepth), role, clock);
                AddVertex(b, normal, s.Distance, Depth(j, bendDepth), role, clock);
            }
            return ring;
        }

        private static float Depth(int i, float bendDepth) => i < 2 ? 0f : (i == 3 || i == 4) ? 1f : bendDepth;

        private void AddVertex(Vector3 p, Vector3 normal, float distance, float depth, float role, Vector2 clock)
        {
            vertices.Add(p);
            normals.Add(normal);
            placement.Add(new Vector3(distance, depth, role));
            ages.Add(clock);
        }

        private void Connect(int a, int b)
        {
            for (int i = 0; i < 2 * Sides; i += 2)
                Quad(a + i, b + i, b + i + 1, a + i + 1);
        }

        private void Quad(int a, int b, int c, int d)
        {
            triangles.Add(a); triangles.Add(b); triangles.Add(c);
            triangles.Add(a); triangles.Add(c); triangles.Add(d);
        }

        private void Cap(RibbonSample s, bool forward, Vector2 clock)
        {
            CapPart(s, s.High, s.Bend, forward, clock);
            CapPart(s, s.Bend, s.Low, forward, clock);
        }

        private void CapPart(RibbonSample s, Vector3 top, Vector3 bottom, bool forward, Vector2 clock)
        {
            int start = vertices.Count;
            Vector3 normal = Vector3.Cross(s.HalfWidth, bottom - top).normalized * (forward ? -1f : 1f);
            AddVertex(top - s.HalfWidth, normal, s.Distance, 0f, 3f, clock);
            AddVertex(top + s.HalfWidth, normal, s.Distance, 0f, 3f, clock);
            AddVertex(bottom + s.HalfWidth, normal, s.Distance, 1f, 3f, clock);
            AddVertex(bottom - s.HalfWidth, normal, s.Distance, 1f, 3f, clock);
            if (forward) Quad(start, start + 3, start + 2, start + 1);
            else Quad(start, start + 1, start + 2, start + 3);
        }
    }
}
