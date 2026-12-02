using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace GeometricFlight.Presentation
{
    /// <summary>
    /// The ground's reflection: a real mirror image of the world in the floor, as in the film's black glass. A hidden
    /// camera mirrors the pilot's view under the floor plane every frame and renders the scene, clipped exactly at
    /// the floor, into a texture before the pilot's camera draws; the ground's shader reads it at the same place on
    /// screen and lets it show by Fresnel (faint looking down, a near mirror at grazing angles), under its grid
    /// lines. The mirror camera's image is also flipped side to side, which keeps every surface's winding the right
    /// way round, so the shader flips it back. Other cameras (the Scene view) see no reflection. Play only.
    /// </summary>
    [RequireComponent(typeof(InfiniteGround))]
    [DisallowMultipleComponent]
    public sealed class FloorReflection : MonoBehaviour
    {
        private static readonly int TextureId = Shader.PropertyToID("_FloorReflection");
        private static readonly int OnId = Shader.PropertyToID("_FloorReflectionOn");
        private static readonly int TexelId = Shader.PropertyToID("_FloorReflectionTexel");

        [Tooltip("The mirror image's resolution, as a share of the screen's. Its softening hides the difference.")]
        [SerializeField, Range(0.25f, 1f)] private float resolution = 0.75f;
        [Tooltip("What the floor reflects.")]
        [SerializeField] private LayerMask reflected = ~0;
        [Tooltip("How far above the floor the mirror's clip sits, metres, so things standing on it meet their image.")]
        [SerializeField, Min(0f)] private float clipOffset = 0.05f;

        private InfiniteGround ground;
        private Camera mirror;
        private readonly float[] cullDistances = new float[32];
        private float culledAt = -1f;
        private RenderTexture image;

        private void Awake() => ground = GetComponent<InfiniteGround>();

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            var holder = new GameObject("Floor mirror (generated)") { hideFlags = HideFlags.HideAndDontSave };
            mirror = holder.AddComponent<Camera>();
            mirror.enabled = false; // until it has its image to render into
            mirror.depth = -100f; // before every camera that shows the floor
            mirror.allowHDR = true;
            mirror.allowMSAA = false;
            var data = holder.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = false;
            data.renderShadows = false;
            data.requiresColorOption = CameraOverrideOption.Off;
            data.requiresDepthOption = CameraOverrideOption.Off;
            data.antialiasing = AntialiasingMode.None;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            Shader.SetGlobalFloat(OnId, 0f);
            if (mirror != null) Destroy(mirror.gameObject);
            if (image != null) image.Release();
            Destroy(image);
            mirror = null;
            image = null;
        }

        /// <summary>The camera the floor is mirrored for: the one the ground follows.</summary>
        private Camera Viewer => ground.View != null ? ground.View : Camera.main;

        private void LateUpdate()
        {
            Camera viewer = Viewer;
            mirror.enabled = viewer != null && viewer.isActiveAndEnabled;
            if (!mirror.enabled) return;
            int width = Mathf.Max(16, Mathf.RoundToInt(viewer.pixelWidth * resolution));
            int height = Mathf.Max(16, Mathf.RoundToInt(viewer.pixelHeight * resolution));
            if (image == null || image.width != width || image.height != height)
            {
                if (image != null)
                {
                    image.Release();
                    Destroy(image);
                }
                image = new RenderTexture(width, height, 24, RenderTextureFormat.RGB111110Float)
                {
                    name = "Floor reflection", hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
                };
                mirror.targetTexture = image;
            }
        }

        private void OnBeginCamera(ScriptableRenderContext context, Camera camera)
        {
            Camera viewer = Viewer;
            if (camera == mirror)
            {
                if (viewer != null) Mirror(viewer);
                return;
            }
            bool shown = camera == viewer && image != null && mirror.enabled;
            Shader.SetGlobalFloat(OnId, shown ? 1f : 0f);
            if (!shown) return;
            Shader.SetGlobalTexture(TextureId, image);
            Shader.SetGlobalVector(TexelId, new Vector4(1f / image.width, 1f / image.height, image.width, image.height));
        }

        /// <summary>Places the mirror camera: the viewer's view reflected in the floor plane, its near plane laid on the
        /// floor so nothing below it shows, and its image flipped side to side.</summary>
        private void Mirror(Camera viewer)
        {
            float floor = ground.Height;
            mirror.fieldOfView = viewer.fieldOfView;
            mirror.aspect = viewer.aspect;
            mirror.nearClipPlane = viewer.nearClipPlane;
            mirror.farClipPlane = viewer.farClipPlane;
            // The oblique near plane below bends the far plane, so the mirror would draw what lies far beyond the
            // viewer's view (the city, kilometres off, seen from the menu). Cull by distance instead: nothing past the
            // viewer's far plane is reflected.
            if (!Mathf.Approximately(culledAt, viewer.farClipPlane))
            {
                culledAt = viewer.farClipPlane;
                for (int i = 0; i < cullDistances.Length; i++) cullDistances[i] = culledAt;
                mirror.layerCullDistances = cullDistances;
                mirror.layerCullSpherical = true;
            }
            mirror.clearFlags = viewer.clearFlags;
            mirror.backgroundColor = viewer.backgroundColor;
            mirror.cullingMask = reflected & viewer.cullingMask;

            // y → 2·floor − y: the world turned upside down about the floor.
            Matrix4x4 reflect = Matrix4x4.identity;
            reflect.m11 = -1f;
            reflect.m13 = 2f * floor;
            Matrix4x4 view = viewer.worldToCameraMatrix * reflect;
            Vector3 eye = viewer.transform.position;
            mirror.transform.SetPositionAndRotation(new Vector3(eye.x, 2f * floor - eye.y, eye.z), viewer.transform.rotation);
            mirror.worldToCameraMatrix = view;

            // The clip plane (the floor, facing up) in the mirror's camera space.
            Vector3 point = view.MultiplyPoint(new Vector3(0f, floor + clipOffset, 0f));
            Vector3 normal = view.MultiplyVector(Vector3.up).normalized;
            var plane = new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal));
            mirror.projectionMatrix = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f)) * viewer.CalculateObliqueMatrix(plane);
        }
    }
}
