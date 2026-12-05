using GeometricFlight.Combat;
using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// A Program's tells, where they come from: its ribbon emitter glows Orange as it readies a ribbon
    /// and stays lit while laying; its gun flashes Ember with each shot. Soft glows that always face the camera, so a
    /// pilot reads what the Program is about to do from the jet itself. Reads <see cref="ProgramPilot"/>; owns no rules.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProgramTells : MonoBehaviour
    {
        private const float EmitterSize = 7f, FlashSize = 5f, FlashFade = 12f;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private ProgramPilot pilot;
        private Transform emitter, gun;
        private Renderer emitterRenderer, gunRenderer;
        private MaterialPropertyBlock block;
        private Mesh quad;
        private Material material;
        private float flash;

        /// <summary>Shows <paramref name="program"/>'s tells.</summary>
        public void Configure(ProgramPilot program)
        {
            pilot = program;
            Shader shader = Shader.Find("GeometricFlight/Additive Glow");
            if (shader == null) { enabled = false; return; }
            material = new Material(shader) { name = "Program tell", hideFlags = HideFlags.HideAndDontSave };
            material.SetFloat("_Mode", 1f);
            material.SetFloat("_Power", 2f);
            quad = Quad();
            block = new MaterialPropertyBlock();
            emitter = Glow("EmitterTell", out emitterRenderer);
            gun = Glow("GunTell", out gunRenderer);
            pilot.Fired += OnFired;
        }

        private void OnDestroy()
        {
            if (pilot != null) pilot.Fired -= OnFired;
            if (emitter != null) Destroy(emitter.gameObject);
            if (gun != null) Destroy(gun.gameObject);
            if (material != null) Destroy(material);
            if (quad != null) Destroy(quad);
        }

        private void OnFired() => flash = 1f;

        private void LateUpdate()
        {
            if (pilot == null || emitter == null) return;
            Camera view = Camera.main;
            bool shown = pilot.isActiveAndEnabled && view != null;
            float glow = shown ? pilot.EmitterGlow : 0f;
            if (glow > 0.99f) glow = 0.85f + 0.15f * Mathf.Sin(Time.time * 40f); // laying: a live flicker
            flash = Mathf.Max(0f, flash - Time.deltaTime * FlashFade);
            Show(emitter, emitterRenderer, pilot.Tail, glow, EmitterSize, AxiomPalette.Orange, view);
            // The burst's tell glows first, softer than the shot's flash.
            Show(gun, gunRenderer, pilot.Muzzle, shown ? Mathf.Max(flash, pilot.GunTell * 0.6f) : 0f, FlashSize,
                AxiomPalette.Ember, view);
        }

        private void Show(Transform glowAt, Renderer glowRenderer, Vector3 position, float amount, float size, Color colour, Camera view)
        {
            glowRenderer.enabled = amount > 0.01f;
            if (!glowRenderer.enabled) return;
            glowAt.SetPositionAndRotation(position, view.transform.rotation);
            glowAt.localScale = Vector3.one * (size * (0.6f + 0.4f * amount));
            block.SetColor(ColorId, AxiomPalette.ShaderColor(colour, 3f * amount));
            glowRenderer.SetPropertyBlock(block);
        }

        private Transform Glow(string label, out Renderer glowRenderer)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var meshRenderer = go.AddComponent<MeshRenderer>();
            meshRenderer.sharedMaterial = material;
            meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            meshRenderer.receiveShadows = false;
            meshRenderer.enabled = false;
            glowRenderer = meshRenderer;
            return go.transform;
        }

        /// <summary>A unit quad facing +Z with white vertex colours (the glow shader reads their alpha).</summary>
        private static Mesh Quad()
        {
            var mesh = new Mesh { name = "Tell quad", hideFlags = HideFlags.HideAndDontSave };
            mesh.SetVertices(new[] { new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f) });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 1f) });
            mesh.SetColors(new[] { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
