using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// A generated enclosed rail passage along world +Z: a beveled tunnel of dark surfaces, light ribs,
    /// edge lines and floor markings that continue the menu runway. It is built in **sections**, the rail's chapters:
    /// each has its own width, height, bevel and rib spacing (ribs closing to half spacing over chosen stretches), and
    /// can stand a kit piece (a pier) on both walls at its ribs; where two sections meet, a header plate closes the
    /// step between their outlines, so a change of chapter reads as a gate. Every part is built in chunks, so what's
    /// behind the camera is culled. It builds itself as three world-Z fronts advance (markings, ribs, surfaces, kit
    /// pieces with the surfaces); with no caller it stays complete. Wall colliders are generated with it and marked
    /// lethal: touching a wall destroys the ship. Proximity warns first. The floor itself is a separate scene object.
    /// Nothing generated here is saved.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [SelectionBase] // Clicking a generated (hidden) part selects this object.
    public sealed class EnclosedPassage : MonoBehaviour
    {
        public enum Side { Left, Right, Both, Roof }

        /// <summary>A kit piece stood at one place in a section: on a wall (its joint frame), both walls, or hung from the
        /// ceiling's centre.</summary>
        [Serializable]
        public sealed class Placement
        {
            public GameObject piece;
            [Tooltip("Local Z.")]
            public float z;
            public Side side = Side.Both;
        }

        /// <summary>One chapter of the passage, from <see cref="fromZ"/> to the next section (the last to the far end).</summary>
        [Serializable]
        public sealed class Section
        {
            public string name = "Section";
            [Tooltip("Local Z where this section begins.")]
            public float fromZ;
            [Min(4f)] public float width = 72f;
            [Min(4f)] public float height = 34f;
            [Min(0f)] public float bevel = 10f;
            [Min(2f)] public float ribSpacing = 24f;
            [Tooltip("Stretches of local Z (from, to) where the ribs come at half spacing: the passage tightening.")]
            public Vector2[] denseRibs = new Vector2[0];
            [Tooltip("Stood on both walls at every Nth rib. Its frame: origin on the floor at the wall's inner face, +x into "
                   + "the passage, +y up. Solid parts carry their own colliders and LethalSurface.")]
            public GameObject wallPiece;
            [Min(1)] public int pieceEvery = 1;
            [Tooltip("Hung from the ceiling's centre at every Nth rib (a ceiling plate). Its frame: origin at the ceiling's "
                   + "centre, +y up (the piece hangs below it), +z along the rail.")]
            public GameObject roofPiece;
            [Min(1)] public int roofEvery = 1;
            [Tooltip("Local Z where the section closes down to the narrowest envelope: a wall around the passage's usual "
                   + "opening, as each lattice's gate in the trench.")]
            public float[] gates = new float[0];
            [Tooltip("Pieces stood at particular places (a bay behind each target), besides the regular kit.")]
            public Placement[] placements = new Placement[0];
            [Tooltip("Surfaces of glass: seen through, and lethal like any wall. A glass wall takes its bevel with it.")]
            public bool glassCeiling, glassLeftWall, glassRightWall;
        }

        [Header("Shape (local metres): the narrowest envelope, used where no section says otherwise")]
        [SerializeField, Min(4f)] private float width = 64f;
        [SerializeField, Min(4f)] private float height = 34f;
        [Tooltip("Bevel between each wall and the ceiling.")]
        [SerializeField, Min(0f)] private float bevel = 10f;
        [Tooltip("Open strip along the ceiling's centre; 0 closes it.")]
        [SerializeField, Min(0f)] private float ceilingSlot = 14f;
        [SerializeField] private float startZ = -150f;
        [SerializeField] private float endZ = 900f;
        [SerializeField, Min(2f)] private float ribSpacing = 24f;
        [SerializeField, Min(0.05f)] private float ribThickness = 0.4f;
        [SerializeField, Min(0.02f)] private float edgeThickness = 0.25f;
        [Tooltip("The rail's chapters, by their start. Empty builds one section from the shape above.")]
        [SerializeField] private Section[] sections = new Section[0];
        [Tooltip("Rest windows: stretches of local Z (from, to) between lessons where both flanks, walls and bevels, turn "
               + "to glass, whatever the section. Lethal like any wall. Needs the glass material.")]
        [SerializeField] private Vector2[] restWindows = new Vector2[0];
        [Tooltip("Ribs per chunk: each chunk is its own mesh, culled when out of view.")]
        [SerializeField, Min(2)] private int chunkRibs = 20;

        [Header("Floor markings (on the ground's grid)")]
        [Tooltip("Distance of the two runway seams from the centre line. 12 puts them on the ground's 12 m lines. The "
               + "floor markers run from seam to seam.")]
        [SerializeField, Min(0f)] private float seamOffset = 12f;
        [SerializeField, Min(1f)] private float markerSpacing = 12f;
        [Tooltip("World Z of one marker, modulo the spacing. 0 puts every marker on one of the ground's 12 m lines.")]
        [SerializeField] private float markerPhase;

        [Header("Construction")]
        [Tooltip("Front travel over which one rib draws from both feet to its apex.")]
        [SerializeField, Min(0.1f)] private float ribDrawLength = 40f;
        [Tooltip("How far the edge lines race ahead of the ribs, once they have overtaken them.")]
        [SerializeField] private float edgeLead = 60f;
        [SerializeField] private Material surfaceMaterial, ribMaterial, edgeMaterial, markingMaterial;
        [Tooltip("For a section's glass surfaces: transparent, so it shows when the walls around it are built.")]
        [SerializeField] private Material glassMaterial;

        private static readonly int FrontId = Shader.PropertyToID("_BuildFront");
        private static readonly int DrawLengthId = Shader.PropertyToID("_DrawLength");
        private const float Complete = 1e7f;

        private readonly List<Object> generated = new List<Object>();
        private readonly List<Renderer> surfaces = new List<Renderer>(), ribs = new List<Renderer>();
        private readonly List<Renderer> edges = new List<Renderer>(), markings = new List<Renderer>();
        private readonly List<(GameObject Piece, float WorldZ)> pieces = new List<(GameObject, float)>();
        private readonly List<(Renderer Glass, float WorldZ)> panes = new List<(Renderer, float)>();
        private readonly List<float> allRibs = new List<float>();
        private MaterialPropertyBlock block;
        private bool rebuildRequested;
        private float markingFront = Complete, ribFront = Complete, surfaceFront = Complete, edgeFront = Complete;

        /// <summary>The narrowest envelope: no section is narrower or lower.</summary>
        public float Width => width;
        public float Height => height;
        /// <summary>World Z of the mouth and the far end.</summary>
        public float MouthZ => transform.TransformPoint(0f, 0f, startZ).z;
        public float EndZ => transform.TransformPoint(0f, 0f, endZ).z;
        public int RibCount => allRibs.Count;
        /// <summary>World Z of rib <paramref name="index"/>, counting from the mouth.</summary>
        public float RibZ(int index) => transform.TransformPoint(0f, 0f, allRibs[Mathf.Clamp(index, 0, allRibs.Count - 1)]).z;
        public bool IsComplete => surfaceFront >= EndZ && ribFront >= EndZ + ribDrawLength && markingFront >= EndZ;

        private void OnEnable() => Rebuild();
        private void OnDisable() => Release();
        private void OnValidate() => rebuildRequested = true;

        private void Update()
        {
            if (rebuildRequested) Rebuild();
        }

        /// <summary>Advances construction. Each value is a world Z; geometry before it is built. The edge lines lead the
        /// ribs, but no further than <paramref name="edgesLimit"/>, so they can start behind the camera and overtake.</summary>
        public void SetFronts(float markingsFront, float ribsFront, float surfacesFront, float edgesLimit = Complete)
        {
            // A front that has not started is -infinity; keep GPU values finite.
            markingFront = Mathf.Clamp(markingsFront, -Complete, Complete);
            ribFront = Mathf.Clamp(ribsFront, -Complete, Complete);
            surfaceFront = Mathf.Clamp(surfacesFront, -Complete, Complete);
            edgeFront = Mathf.Min(ribFront + edgeLead, Mathf.Clamp(edgesLimit, -Complete, Complete));
            ApplyFronts();
        }

        public void ShowComplete() => SetFronts(Complete, Complete, Complete);
        public void HideAll() => SetFronts(-Complete, -Complete, -Complete);

        /// <summary>The cross-section from the left foot over the ceiling to the right foot (x, y).</summary>
        public static Vector2[] Outline(float width, float height, float bevel)
        {
            float half = width * 0.5f;
            bevel = Mathf.Clamp(bevel, 0f, Mathf.Min(half, height) * 0.9f);
            return new[]
            {
                new Vector2(-half, 0f), new Vector2(-half, height - bevel), new Vector2(-half + bevel, height),
                new Vector2(half - bevel, height), new Vector2(half, height - bevel), new Vector2(half, 0f),
            };
        }

        /// <summary>Drawing parameter at each outline point: 0 at both feet, 1 at the ceiling's centre,
        /// so a rib's legs rise together and meet overhead.</summary>
        public static float[] PathParameters(Vector2[] outline)
        {
            var arc = new float[outline.Length];
            for (int i = 1; i < outline.Length; i++) arc[i] = arc[i - 1] + Vector2.Distance(outline[i - 1], outline[i]);
            float halfLength = arc[arc.Length - 1] * 0.5f;
            var parameters = new float[outline.Length];
            for (int i = 0; i < outline.Length; i++)
                parameters[i] = halfLength > 0f ? Mathf.Min(arc[i], arc[arc.Length - 1] - arc[i]) / halfLength : 0f;
            return parameters;
        }

        /// <summary>Local Z of every rib, mouth first, the last at the far end.</summary>
        public static List<float> RibPositions(float startZ, float endZ, float spacing) =>
            RibPositions(startZ, endZ, spacing, null);

        /// <summary>Local Z of every rib from <paramref name="startZ"/> to <paramref name="endZ"/>, both ends included,
        /// at half spacing inside the <paramref name="dense"/> stretches.</summary>
        public static List<float> RibPositions(float startZ, float endZ, float spacing, IReadOnlyList<Vector2> dense)
        {
            var positions = new List<float>();
            if (spacing <= 0f || endZ < startZ) return positions;
            float z = startZ;
            while (z < endZ - spacing * 0.25f)
            {
                positions.Add(z);
                z += InDense(z, dense) ? spacing * 0.5f : spacing;
            }
            positions.Add(endZ);
            return positions;
        }

        private static bool InDense(float z, IReadOnlyList<Vector2> dense)
        {
            if (dense == null) return false;
            foreach (Vector2 stretch in dense) if (z >= stretch.x - 0.01f && z < stretch.y - 0.01f) return true;
            return false;
        }

        [ContextMenu("Rebuild passage")]
        public void Rebuild()
        {
            rebuildRequested = false;
            Release();
            if (surfaceMaterial == null || ribMaterial == null || edgeMaterial == null || markingMaterial == null) return;
            block ??= new MaterialPropertyBlock();

            List<(Section Shape, float From, float To)> spans = Spans();
            for (int i = 0; i < spans.Count; i++)
            {
                (Section shape, float from, float to) = spans[i];
                Vector2[] outline = Outline(shape.width, shape.height, shape.bevel);
                float[] path = PathParameters(outline);
                List<float> ribZ = RibPositions(from, to, shape.ribSpacing, shape.denseRibs);
                foreach (float z in ribZ)
                    if (allRibs.Count == 0 || z > allRibs[allRibs.Count - 1] + 0.01f) allRibs.Add(z);
                for (int first = 0; first < ribZ.Count - 1; first += chunkRibs)
                {
                    List<float> chunk = ribZ.GetRange(first, Mathf.Min(chunkRibs, ribZ.Count - 1 - first) + 1);
                    string label = shape.name + " " + (first / chunkRibs + 1);
                    surfaces.Add(Part("Walls " + label, BuildSurfaces(outline, chunk, shape, false, false), surfaceMaterial));
                    surfaces.Add(Part("Roof " + label, BuildSurfaces(outline, chunk, shape, true, false), surfaceMaterial));
                    if (glassMaterial != null && (shape.glassCeiling || shape.glassLeftWall || shape.glassRightWall
                            || WindowOverlaps(chunk[0], chunk[chunk.Count - 1])))
                        panes.Add((Part("Glass " + label, BuildSurfaces(outline, chunk, shape, false, true), glassMaterial),
                            transform.TransformPoint(0f, 0f, chunk[0]).z));
                    ribs.Add(Part("Ribs " + label, BuildRibs(outline, path, chunk), ribMaterial));
                    edges.Add(Part("Edges " + label, BuildEdges(outline, chunk, shape), edgeMaterial));
                }
                BuildColliders(outline, from, to, shape.name);
                var gateRibs = new MeshBuilder();
                foreach (float gate in shape.gates)
                {
                    if (gate <= from || gate >= to) continue;
                    BuildFrame(shape, Narrowest(), gate, shape.name + " gate " + Mathf.RoundToInt(gate), 0f);
                    // Lit like a joint: a rib round the opening and one round the section's own outline.
                    Vector2[] opening = Outline(width, height, bevel);
                    AddRib(gateRibs, opening, PathParameters(opening), gate);
                    AddRib(gateRibs, outline, path, gate);
                }
                if (shape.gates.Length > 0) ribs.Add(Part("Gate ribs " + shape.name, gateRibs.ToMesh("Passage gate ribs"), ribMaterial));
                PlacePieces(shape, ribZ);
                if (i > 0) BuildHeader(spans[i - 1].Shape, shape, from);
            }
            float markingChunk = ribSpacing * chunkRibs;
            for (float z = startZ; z < endZ; z += markingChunk)
                markings.Add(Part("Floor markings " + Mathf.RoundToInt(z), BuildMarkings(z, Mathf.Min(endZ, z + markingChunk)),
                    markingMaterial));
            ApplyFronts();
        }

        /// <summary>The sections in order, each with the stretch of local Z it covers; the shape above when none.</summary>
        private List<(Section Shape, float From, float To)> Spans()
        {
            var ordered = new List<Section>();
            foreach (Section s in sections) if (s != null && s.fromZ < endZ) ordered.Add(s);
            ordered.Sort((a, b) => a.fromZ.CompareTo(b.fromZ));
            if (ordered.Count == 0 || ordered[0].fromZ > startZ + 0.01f)
                ordered.Insert(0, new Section { name = "Passage", fromZ = startZ, width = width, height = height,
                    bevel = bevel, ribSpacing = ribSpacing });
            var spans = new List<(Section, float, float)>();
            for (int i = 0; i < ordered.Count; i++)
            {
                float from = Mathf.Max(startZ, ordered[i].fromZ), to = i + 1 < ordered.Count ? ordered[i + 1].fromZ : endZ;
                if (to > from + 0.01f) spans.Add((ordered[i], from, to));
            }
            return spans;
        }

        private void ApplyFronts()
        {
            if (block == null) return;
            foreach (Renderer r in surfaces) Apply(r, surfaceFront, 1f);
            foreach (Renderer r in ribs) Apply(r, ribFront, ribDrawLength);
            // Edge and marking lines draw along Z; the draw length sets their glowing tip (8% of it).
            foreach (Renderer r in edges) Apply(r, edgeFront, 100f);
            foreach (Renderer r in markings) Apply(r, markingFront, 60f);
            foreach ((Renderer pane, float worldZ) in panes)
                if (pane != null) pane.enabled = surfaceFront >= worldZ;
            // Kit pieces stand once the walls around them are built.
            foreach ((GameObject piece, float worldZ) in pieces)
                if (piece != null && piece.activeSelf != surfaceFront >= worldZ) piece.SetActive(surfaceFront >= worldZ);
        }

        private void Apply(Renderer target, float front, float drawLength)
        {
            if (target == null) return;
            block.Clear();
            block.SetFloat(FrontId, front);
            block.SetFloat(DrawLengthId, drawLength);
            target.SetPropertyBlock(block);
        }

        /// <summary>The walls (<paramref name="roofOnly"/> false) or the roof: the bevels and ceiling, every segment
        /// that doesn't touch the floor; or, with <paramref name="glass"/>, only the section's glass surfaces.</summary>
        private Mesh BuildSurfaces(Vector2[] outline, List<float> ribZ, Section shape, bool roofOnly, bool glass)
        {
            var mesh = new MeshBuilder();
            float slot = Slot(shape);
            for (int s = 0; s < outline.Length - 1; s++)
            {
                Vector2 a = outline[s], b = outline[s + 1];
                bool isRoof = a.y > 0.01f && b.y > 0.01f;
                bool ceiling = Mathf.Approximately(a.y, shape.height) && Mathf.Approximately(b.y, shape.height);
                // A glass flank is its wall and the bevel above it, so the view out reaches up to the ceiling.
                bool flank = s <= 1 || s >= outline.Length - 3;
                bool sectionGlass = ceiling && shape.glassCeiling || s <= 1 && shape.glassLeftWall
                    || s >= outline.Length - 3 && shape.glassRightWall;
                if (!glass && isRoof != roofOnly) continue;
                for (int r = 0; r < ribZ.Count - 1; r++)
                {
                    bool isGlass = sectionGlass || flank && glassMaterial != null && InWindow(ribZ[r], ribZ[r + 1]);
                    if (isGlass != glass) continue;
                    if (ceiling && slot > 0f)
                    {
                        mesh.Quad(a, new Vector2(-slot * 0.5f, shape.height), ribZ[r], ribZ[r + 1]);
                        mesh.Quad(new Vector2(slot * 0.5f, shape.height), b, ribZ[r], ribZ[r + 1]);
                    }
                    else mesh.Quad(a, b, ribZ[r], ribZ[r + 1]);
                }
            }
            return mesh.ToMesh(roofOnly ? "Passage roof" : "Passage walls");
        }

        /// <summary>Whether the bay between two ribs lies in a rest window (by its middle).</summary>
        private bool InWindow(float fromZ, float toZ)
        {
            float middle = (fromZ + toZ) * 0.5f;
            foreach (Vector2 window in restWindows) if (middle >= window.x && middle < window.y) return true;
            return false;
        }

        private bool WindowOverlaps(float fromZ, float toZ)
        {
            foreach (Vector2 window in restWindows) if (window.x < toZ && window.y > fromZ) return true;
            return false;
        }

        private float Slot(Section shape) => Mathf.Min(ceilingSlot, Mathf.Max(0f, shape.width - 2f * shape.bevel) - 1f);

        private Mesh BuildRibs(Vector2[] outline, float[] path, List<float> ribZ)
        {
            var mesh = new MeshBuilder();
            foreach (float z in ribZ) AddRib(mesh, outline, path, z);
            return mesh.ToMesh("Passage ribs");
        }

        private void AddRib(MeshBuilder mesh, Vector2[] outline, float[] path, float z)
        {
            float worldZ = transform.TransformPoint(0f, 0f, z).z;
            for (int s = 0; s < outline.Length - 1; s++)
                mesh.CrossBar(outline[s], outline[s + 1], z, ribThickness, path[s], path[s + 1], worldZ);
        }

        private Mesh BuildEdges(Vector2[] outline, List<float> ribZ, Section shape)
        {
            var mesh = new MeshBuilder();
            var corners = new List<Vector2>(outline);
            float slot = Slot(shape);
            if (slot > 0f)
            {
                corners.Add(new Vector2(-slot * 0.5f, shape.height));
                corners.Add(new Vector2(slot * 0.5f, shape.height));
            }
            // One run of segments per corner: only its two ends are capped, and those sit just inside, never in the
            // plane of a header standing at the section's end (two faces in one plane flicker).
            foreach (Vector2 corner in corners)
                for (int r = 0; r < ribZ.Count - 1; r++)
                    mesh.LongBar(corner, ribZ[r], ribZ[r + 1], edgeThickness, transform, r == 0, r == ribZ.Count - 2);
            return mesh.ToMesh("Passage edges");
        }

        private Mesh BuildMarkings(float from, float to)
        {
            var mesh = new MeshBuilder();
            const float lift = 0.02f;
            for (float z = from; z < to; z += ribSpacing)
            {
                float end = Mathf.Min(to, z + ribSpacing);
                mesh.FloorStrip(-seamOffset - 0.05f, -seamOffset + 0.05f, z, end, lift, transform);
                mesh.FloorStrip(seamOffset - 0.05f, seamOffset + 0.05f, z, end, lift, transform);
            }
            foreach (float z in MarkerPositions(from, to, markerSpacing, markerPhase, MouthZ - startZ))
                mesh.FloorStrip(-seamOffset, seamOffset, z - 0.03f, z + 0.03f, lift, transform);
            return mesh.ToMesh("Passage floor markings");
        }

        /// <summary>Local Z of each floor marker between the ends: one every <paramref name="spacing"/> metres at world
        /// Z ≡ <paramref name="phase"/> (mod spacing), where <paramref name="originZ"/> is the world Z of local 0.</summary>
        public static List<float> MarkerPositions(float startZ, float endZ, float spacing, float phase, float originZ)
        {
            var positions = new List<float>();
            if (spacing <= 0f) return positions;
            for (float z = startZ + Mathf.Repeat(phase - originZ - startZ, spacing); z < endZ; z += spacing) positions.Add(z);
            return positions;
        }

        private void BuildColliders(Vector2[] outline, float from, float to, string label)
        {
            float length = to - from, center = (from + to) * 0.5f;
            const float thickness = 1f;
            for (int s = 0; s < outline.Length - 1; s++)
            {
                Vector2 a = outline[s], b = outline[s + 1];
                Vector2 along = (b - a).normalized;
                // The outline runs clockwise when seen from behind, so outward is to its left.
                Vector2 outward = new Vector2(-along.y, along.x);
                Vector2 mid = (a + b) * 0.5f + outward * thickness * 0.5f;
                Collider("Wall collider " + label + " " + s, new Vector3(mid.x, mid.y, center),
                    Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg),
                    new Vector3(Vector2.Distance(a, b), thickness, length));
            }
            // The floor across the section's full width: a wide section reaches past the ground's own floor.
            float across = outline[outline.Length - 1].x - outline[0].x;
            Collider("Floor collider " + label, new Vector3(0f, -thickness * 0.5f, center), Quaternion.identity,
                new Vector3(across, thickness, length));
        }

        /// <summary>The narrowest envelope as a section: the opening every gate frames.</summary>
        private Section Narrowest() => new Section { name = "Narrowest", width = width, height = height, bevel = bevel };

        /// <summary>Where two sections meet: the face of the larger one around the smaller one's opening, seen from inside
        /// the larger one as a gate, set into the smaller one's end.</summary>
        private void BuildHeader(Section before, Section after, float z)
        {
            bool afterLarger = after.height > before.height + 0.01f || after.width > before.width + 0.01f;
            BuildFrame(afterLarger ? after : before, afterLarger ? before : after, z, after.name, afterLarger ? -0.5f : 0.5f);
        }

        /// <summary>A wall across the passage at <paramref name="z"/>: the <paramref name="outer"/> outline's face around the
        /// <paramref name="inner"/> one's opening. It draws and kills like a wall; its colliders sit
        /// <paramref name="back"/> metres along Z from it.</summary>
        private void BuildFrame(Section outer, Section inner, float z, string label, float back)
        {
            if (outer.height <= inner.height + 0.01f && outer.width <= inner.width + 0.01f) return; // the same outline
            float outerHalf = outer.width * 0.5f, outerHeight = outer.height;
            float innerHalf = inner.width * 0.5f, innerHeight = inner.height;
            float bevelIn = Mathf.Clamp(inner.bevel, 0f, Mathf.Min(innerHalf, innerHeight) * 0.9f);
            var mesh = new MeshBuilder();
            if (outerHalf > innerHalf + 0.01f) // the sides beside the smaller opening
            {
                mesh.Face(new Vector2(-outerHalf, 0f), new Vector2(-innerHalf, 0f), new Vector2(-innerHalf, outerHeight),
                    new Vector2(-outerHalf, outerHeight), z);
                mesh.Face(new Vector2(innerHalf, 0f), new Vector2(outerHalf, 0f), new Vector2(outerHalf, outerHeight),
                    new Vector2(innerHalf, outerHeight), z);
            }
            if (outerHeight > innerHeight - bevelIn + 0.01f) // above it, round its bevels
            {
                float left = -innerHalf + bevelIn, right = innerHalf - bevelIn, shoulder = innerHeight - bevelIn;
                mesh.Face(new Vector2(-innerHalf, shoulder), new Vector2(left, innerHeight), new Vector2(left, outerHeight),
                    new Vector2(-innerHalf, outerHeight), z);
                mesh.Face(new Vector2(left, innerHeight), new Vector2(right, innerHeight), new Vector2(right, outerHeight),
                    new Vector2(left, outerHeight), z);
                mesh.Face(new Vector2(right, innerHeight), new Vector2(innerHalf, shoulder), new Vector2(innerHalf, outerHeight),
                    new Vector2(right, outerHeight), z);
            }
            surfaces.Add(Part("Header " + label, mesh.ToMesh("Passage header"), surfaceMaterial));
            const float thickness = 1f;
            if (outerHalf > innerHalf + 0.01f)
                for (int side = -1; side <= 1; side += 2)
                    Collider("Header collider " + label + (side < 0 ? " left" : " right"),
                        new Vector3(side * (outerHalf + innerHalf) * 0.5f, outerHeight * 0.5f, z + back), Quaternion.identity,
                        new Vector3(outerHalf - innerHalf, outerHeight, thickness));
            if (outerHeight > innerHeight + 0.01f)
                Collider("Header collider " + label + " top", new Vector3(0f, (innerHeight + outerHeight) * 0.5f, z + back),
                    Quaternion.identity, new Vector3(2f * innerHalf, outerHeight - innerHeight, thickness));
        }

        /// <summary>The section's kit: its wall piece on both walls and its roof piece at the ceiling's centre, at every
        /// Nth rib, and its placements, all standing once the walls are built.</summary>
        private void PlacePieces(Section shape, List<float> ribZ)
        {
            float half = shape.width * 0.5f;
            if (shape.wallPiece != null)
                for (int r = 0; r < ribZ.Count; r += Mathf.Max(1, shape.pieceEvery))
                    for (int side = -1; side <= 1; side += 2) // +x into the passage: the right wall's frame turned about y
                        Stand(shape.wallPiece, side < 0 ? " left " : " right ", new Vector3(side * half, 0f, ribZ[r]),
                            side < 0 ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f));
            if (shape.roofPiece != null)
                for (int r = 0; r < ribZ.Count; r += Mathf.Max(1, shape.roofEvery))
                    Stand(shape.roofPiece, " ", new Vector3(0f, shape.height, ribZ[r]), Quaternion.identity);
            foreach (Placement place in shape.placements)
            {
                if (place == null || place.piece == null) continue;
                if (place.side == Side.Roof) Stand(place.piece, " ", new Vector3(0f, shape.height, place.z), Quaternion.identity);
                if (place.side == Side.Left || place.side == Side.Both)
                    Stand(place.piece, " left ", new Vector3(-half, 0f, place.z), Quaternion.identity);
                if (place.side == Side.Right || place.side == Side.Both)
                    Stand(place.piece, " right ", new Vector3(half, 0f, place.z), Quaternion.Euler(0f, 180f, 0f));
            }
        }

        private void Stand(GameObject prefab, string where, Vector3 localPosition, Quaternion localRotation)
        {
            GameObject piece = Instantiate(prefab, transform, false);
            piece.name = prefab.name + where + Mathf.RoundToInt(localPosition.z);
            foreach (Transform t in piece.GetComponentsInChildren<Transform>(true))
            {
                t.gameObject.hideFlags = HideFlags.DontSave | HideFlags.NotEditable;
                t.gameObject.layer = gameObject.layer;
            }
            piece.transform.localPosition = localPosition;
            piece.transform.localRotation = localRotation;
            generated.Add(piece);
            pieces.Add((piece, transform.TransformPoint(0f, 0f, localPosition.z).z));
        }

        private void Collider(string colliderName, Vector3 localPosition, Quaternion localRotation, Vector3 size)
        {
            var part = new GameObject(colliderName) { hideFlags = HideFlags.HideAndDontSave };
            part.layer = gameObject.layer;
            part.transform.SetParent(transform, false);
            part.transform.localPosition = localPosition;
            part.transform.localRotation = localRotation;
            part.AddComponent<Player.LethalSurface>();
            part.AddComponent<BoxCollider>().size = size;
            generated.Add(part);
        }

        private Renderer Part(string partName, Mesh mesh, Material material)
        {
            // Shown (greyed, never saved) so a Scene view click can select it; [SelectionBase] then selects the owner.
            var part = new GameObject(partName) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            part.layer = gameObject.layer;
            part.transform.SetParent(transform, false);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            generated.Add(mesh);
            generated.Add(part);
            return renderer;
        }

        private void Release()
        {
            foreach (Object item in generated) Generated.Release(item);
            generated.Clear();
            surfaces.Clear();
            ribs.Clear();
            edges.Clear();
            markings.Clear();
            pieces.Clear();
            panes.Clear();
            allRibs.Clear();
        }

        /// <summary>Small mesh accumulator. UV.x is the drawing parameter, UV.y the world Z it starts at.</summary>
        private sealed class MeshBuilder
        {
            private readonly List<Vector3> vertices = new List<Vector3>();
            private readonly List<Vector2> uvs = new List<Vector2>();
            private readonly List<int> indices = new List<int>();

            public void Quad(Vector2 a, Vector2 b, float z0, float z1)
            {
                int i = vertices.Count;
                vertices.Add(new Vector3(a.x, a.y, z0)); vertices.Add(new Vector3(b.x, b.y, z0));
                vertices.Add(new Vector3(b.x, b.y, z1)); vertices.Add(new Vector3(a.x, a.y, z1));
                for (int k = 0; k < 4; k++) uvs.Add(Vector2.zero);
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3 });
            }

            /// <summary>A flat face across the passage at z with corners a, b, c, d (x, y), drawn from both sides.</summary>
            public void Face(Vector2 a, Vector2 b, Vector2 c, Vector2 d, float z)
            {
                int i = vertices.Count;
                vertices.Add(new Vector3(a.x, a.y, z)); vertices.Add(new Vector3(b.x, b.y, z));
                vertices.Add(new Vector3(c.x, c.y, z)); vertices.Add(new Vector3(d.x, d.y, z));
                for (int k = 0; k < 4; k++) uvs.Add(Vector2.zero);
                indices.AddRange(new[] { i, i + 1, i + 2, i, i + 2, i + 3, i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            /// <summary>A bar across the passage from a to b at z, drawing from pa to pb.</summary>
            public void CrossBar(Vector2 a, Vector2 b, float z, float thickness, float pa, float pb, float worldZ)
            {
                Vector2 along = (b - a).normalized, normal = new Vector2(-along.y, along.x) * (thickness * 0.5f);
                float h = thickness * 0.5f;
                Box(new[]
                {
                    new Vector3(a.x - normal.x, a.y - normal.y, z - h), new Vector3(a.x + normal.x, a.y + normal.y, z - h),
                    new Vector3(a.x + normal.x, a.y + normal.y, z + h), new Vector3(a.x - normal.x, a.y - normal.y, z + h),
                    new Vector3(b.x - normal.x, b.y - normal.y, z - h), new Vector3(b.x + normal.x, b.y + normal.y, z - h),
                    new Vector3(b.x + normal.x, b.y + normal.y, z + h), new Vector3(b.x - normal.x, b.y - normal.y, z + h),
                }, k => new Vector2(k < 4 ? pa : pb, worldZ));
            }

            /// <summary>How far a long bar's end cap sits inside its end, so it never shares a header's plane.</summary>
            public const float CapInset = 0.02f;

            /// <summary>A bar along Z at a cross-section point; it races with the front (UV.x 0). Its ends are capped only
            /// where asked (a run's first and last segment), each cap <see cref="CapInset"/> inside.</summary>
            public void LongBar(Vector2 at, float z0, float z1, float thickness, Transform frame, bool capStart = true,
                bool capEnd = true)
            {
                float h = thickness * 0.5f;
                float w0 = frame.TransformPoint(0f, 0f, z0).z, w1 = frame.TransformPoint(0f, 0f, z1).z;
                Box(new[]
                {
                    new Vector3(at.x - h, at.y - h, z0), new Vector3(at.x + h, at.y - h, z0),
                    new Vector3(at.x + h, at.y + h, z0), new Vector3(at.x - h, at.y + h, z0),
                    new Vector3(at.x - h, at.y - h, z1), new Vector3(at.x + h, at.y - h, z1),
                    new Vector3(at.x + h, at.y + h, z1), new Vector3(at.x - h, at.y + h, z1),
                }, k => new Vector2(0f, k < 4 ? w0 : w1), false, false);
                if (capStart) Cap(at, h, z0 + CapInset, w0, true);
                if (capEnd) Cap(at, h, z1 - CapInset, w1, false);
            }

            private void Cap(Vector2 at, float h, float z, float w, bool facingStart)
            {
                int i = vertices.Count;
                vertices.Add(new Vector3(at.x - h, at.y - h, z)); vertices.Add(new Vector3(at.x + h, at.y - h, z));
                vertices.Add(new Vector3(at.x + h, at.y + h, z)); vertices.Add(new Vector3(at.x - h, at.y + h, z));
                for (int k = 0; k < 4; k++) uvs.Add(new Vector2(0f, w));
                indices.AddRange(facingStart ? new[] { i, i + 1, i + 2, i, i + 2, i + 3 } : new[] { i, i + 3, i + 2, i, i + 2, i + 1 });
            }

            /// <summary>A flat strip lying on the floor (upward face only).</summary>
            public void FloorStrip(float x0, float x1, float z0, float z1, float y, Transform frame)
            {
                int i = vertices.Count;
                float w0 = frame.TransformPoint(0f, 0f, z0).z, w1 = frame.TransformPoint(0f, 0f, z1).z;
                vertices.Add(new Vector3(x0, y, z0)); vertices.Add(new Vector3(x1, y, z0));
                vertices.Add(new Vector3(x1, y, z1)); vertices.Add(new Vector3(x0, y, z1));
                uvs.Add(new Vector2(0f, w0)); uvs.Add(new Vector2(0f, w0));
                uvs.Add(new Vector2(0f, w1)); uvs.Add(new Vector2(0f, w1));
                indices.AddRange(new[] { i, i + 2, i + 1, i, i + 3, i + 2 });
            }

            /// <summary>A box from its eight corners (four at each end); <paramref name="startFace"/> and
            /// <paramref name="endFace"/> say whether its two ends are closed.</summary>
            private void Box(Vector3[] corners, System.Func<int, Vector2> uv, bool startFace = true, bool endFace = true)
            {
                int i = vertices.Count;
                for (int k = 0; k < 8; k++) { vertices.Add(corners[k]); uvs.Add(uv(k)); }
                int[] faces = { 0, 1, 2, 3, 4, 7, 6, 5, 0, 4, 5, 1, 1, 5, 6, 2, 2, 6, 7, 3, 3, 7, 4, 0 };
                for (int f = (startFace ? 0 : 4); f < faces.Length; f += 4)
                    if (f != 4 || endFace)
                    indices.AddRange(new[] { i + faces[f], i + faces[f + 1], i + faces[f + 2],
                        i + faces[f], i + faces[f + 2], i + faces[f + 3] });
            }

            public Mesh ToMesh(string meshName)
            {
                var mesh = new Mesh { name = meshName, hideFlags = HideFlags.HideAndDontSave,
                    indexFormat = vertices.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
                mesh.SetVertices(vertices);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(indices, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
