using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// An opening in the world's floor: the ground is cut away over a rectangle (its shader discards there), and a lower
    /// floor of the same grid lies <see cref="depth"/> metres below, walled by dark cliffs and edged at the lip by light
    /// lines, so whatever runs beside it (the rail's glazed approach) reads as a raised causeway over a drop. The ground's
    /// lines carry on below, on the same world grid. Visual only: nothing here collides. One opening at a time.
    /// Nothing generated is saved.
    /// </summary>
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class GroundOpening : MonoBehaviour
    {
        private static readonly int OpeningId = Shader.PropertyToID("_GroundOpening");
        private static readonly int OnId = Shader.PropertyToID("_GroundOpeningOn");

        [Tooltip("The opening's size on the ground (x across, z along), metres, centred on this object.")]
        [SerializeField] private Vector2 size = new Vector2(360f, 430f);
        [SerializeField, Min(1f)] private float depth = 60f;
        [Tooltip("The floor below: the ground's grid with Below on and no reflection.")]
        [SerializeField] private Material belowMaterial;
        [SerializeField] private Material cliffMaterial, lipMaterial;
        [SerializeField, Min(0.05f)] private float lipWidth = 0.6f;

        private readonly List<Object> generated = new List<Object>();
        private bool rebuildRequested;

        private void OnEnable() => Build();

        private void OnDisable()
        {
            Shader.SetGlobalFloat(OnId, 0f);
            foreach (Object item in generated) Generated.Release(item);
            generated.Clear();
        }

        // Deferred: Unity may call OnValidate while deserializing, when objects can't be made.
        private void OnValidate() => rebuildRequested = true;

        private void Update()
        {
            if (rebuildRequested) Build();
        }

        private void Build()
        {
            rebuildRequested = false;
            foreach (Object item in generated) Generated.Release(item);
            generated.Clear();
            Vector3 c = transform.position;
            float x0 = c.x - size.x * 0.5f, x1 = c.x + size.x * 0.5f, z0 = c.z - size.y * 0.5f, z1 = c.z + size.y * 0.5f;
            Shader.SetGlobalVector(OpeningId, new Vector4(x0, x1, z0, z1));
            Shader.SetGlobalFloat(OnId, 1f);
            float floor = c.y, below = c.y - depth;

            Part("Floor below", belowMaterial, new[] {
                new Vector3(x0, below, z0), new Vector3(x0, below, z1), new Vector3(x1, below, z1), new Vector3(x1, below, z0) });
            // The cliffs face into the opening.
            Part("Cliff near", cliffMaterial, new[] {
                new Vector3(x0, below, z0), new Vector3(x1, below, z0), new Vector3(x1, floor, z0), new Vector3(x0, floor, z0) });
            Part("Cliff far", cliffMaterial, new[] {
                new Vector3(x1, below, z1), new Vector3(x0, below, z1), new Vector3(x0, floor, z1), new Vector3(x1, floor, z1) });
            Part("Cliff left", cliffMaterial, new[] {
                new Vector3(x0, below, z1), new Vector3(x0, below, z0), new Vector3(x0, floor, z0), new Vector3(x0, floor, z1) });
            Part("Cliff right", cliffMaterial, new[] {
                new Vector3(x1, below, z0), new Vector3(x1, below, z1), new Vector3(x1, floor, z1), new Vector3(x1, floor, z0) });
            // The lip: a light line along each edge, just above the ground.
            float w = lipWidth, y = floor + 0.04f;
            Part("Lip near", lipMaterial, Strip(x0, x1, z0 - w, z0, y));
            Part("Lip far", lipMaterial, Strip(x0, x1, z1, z1 + w, y));
            Part("Lip left", lipMaterial, Strip(x0 - w, x0, z0, z1, y));
            Part("Lip right", lipMaterial, Strip(x1, x1 + w, z0, z1, y));
        }

        private static Vector3[] Strip(float x0, float x1, float z0, float z1, float y) => new[] {
            new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };

        /// <summary>One quad in world space, drawn from both sides.</summary>
        private void Part(string partName, Material material, Vector3[] corners)
        {
            if (material == null) return;
            var mesh = new Mesh { name = "Ground opening " + partName, hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(corners);
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            // Built at the world's origin, its corners in world space, then kept there under this object.
            var part = new GameObject(partName) { hideFlags = HideFlags.DontSave | HideFlags.NotEditable };
            part.layer = gameObject.layer;
            part.transform.SetParent(transform, true);
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            generated.Add(mesh);
            generated.Add(part);
        }
    }
}
