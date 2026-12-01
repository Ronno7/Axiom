#if UNITY_EDITOR || DEVELOPMENT_BUILD
using GeometricFlight.Core;
using GeometricFlight.Input;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GeometricFlight.Dev
{
    /// <summary>
    /// F3 shows live diagnostics in the top right corner: the frame rate and frame times over the last second, what the
    /// frame drew, memory, the display and any frame cap, and the input links. It installs itself in the Editor and in
    /// Development builds. In the Editor the render counts include the Editor's own views.
    /// </summary>
    public sealed class DiagnosticsPanel : MonoBehaviour
    {
        private const float Width = 360f;
        private const float Window = 1f;

        private bool open;
        private ProfilerRecorder batches, setPass, triangles, gcAllocated;
        private float windowTime, worstFrame;
        private int windowFrames;
        private float fps, averageMs, worstMs;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(DiagnosticsPanel));
            DontDestroyOnLoad(go);
            go.AddComponent<DiagnosticsPanel>();
        }

        private void OnEnable()
        {
            batches = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Batches Count");
            setPass = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count");
            triangles = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        }

        private void OnDisable()
        {
            batches.Dispose();
            setPass.Dispose();
            triangles.Dispose();
            gcAllocated.Dispose();
        }

        private void Update()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && keys.f3Key.wasPressedThisFrame) open = !open;

            // Frame times in windows of a second, so the numbers hold still long enough to read.
            float frame = Time.unscaledDeltaTime;
            windowTime += frame;
            windowFrames++;
            worstFrame = Mathf.Max(worstFrame, frame);
            if (windowTime < Window) return;
            fps = windowFrames / windowTime;
            averageMs = windowTime / windowFrames * 1000f;
            worstMs = worstFrame * 1000f;
            windowTime = worstFrame = 0f;
            windowFrames = 0;
        }

        private void OnGUI()
        {
            if (!open) return;
            float screenWidth = DevGui.Scale();
            GUILayout.BeginArea(new Rect(screenWidth - Width - 16f, 36f, Width, 600f), GUI.skin.box);
            Section("FRAME", $"{fps:0} fps   {averageMs:0.0} ms average   {worstMs:0.0} ms worst");
            Section("RENDER", $"Batches {Count(batches)}   SetPass {Count(setPass)}   Triangles {Count(triangles)}");
            Section("MEMORY", $"Native {Megabytes(UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong())}   " +
                              $"Managed {Megabytes(System.GC.GetTotalMemory(false))}   " +
                              $"GC {Bytes(gcAllocated.LastValue)} a frame");
            Section("DISPLAY", Display());
            Section("INPUT", Inputs());
            GUILayout.EndArea();
        }

        private static void Section(string title, string body)
        {
            GUILayout.Label(title, DevGui.Header);
            GUILayout.Label(body, DevGui.Readout);
        }

        private static string Display()
        {
            Resolution screen = Screen.currentResolution;
            string cap = QualitySettings.vSyncCount > 0 ? $"vsync every {QualitySettings.vSyncCount} refresh"
                : Application.targetFrameRate > 0 ? $"capped at {Application.targetFrameRate} fps"
                : "uncapped (vsync off, no target rate)";
            string quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
            return $"{Screen.width} × {Screen.height}   {screen.refreshRateRatio.value:0} Hz   {Screen.fullScreenMode}\n" +
                   $"Frame rate {cap}\n" +
                   $"Quality {quality}   CRT {(GameSettings.ArcadeMode ? "on" : "off")}   Time ×{Time.timeScale:0.##}";
        }

        private static string Inputs()
        {
            string cockpit = "Cockpit off";
            ControllerService service = ControllerService.Current;
            if (GameSettings.CockpitEnabled && service != null)
            {
                LinkSnapshot link = service.Link;
                string port = string.IsNullOrEmpty(link.PortName) ? "" : " " + link.PortName;
                cockpit = $"Cockpit {link.State}{port}   {link.PacketCount:N0} packets, {link.RejectedCount:N0} rejected";
                if (!string.IsNullOrEmpty(link.LastError)) cockpit += "\n" + link.LastError;
            }
            Gamepad pad = Gamepad.current;
            string gamepad = pad == null ? "No pad" : pad.displayName + (CombinedFlightInput.GamepadInUse ? " (in use)" : "");
            return cockpit + "\n" + gamepad;
        }

        private static string Count(ProfilerRecorder recorder)
        {
            if (!recorder.Valid) return "n/a";
            long value = recorder.LastValue;
            return value >= 10000 ? $"{value / 1000f:0.#}k" : value.ToString();
        }

        private static string Megabytes(long bytes) => $"{bytes / (1024f * 1024f):0} MB";

        private static string Bytes(long bytes) => bytes < 1024 ? $"{bytes} B" : $"{bytes / 1024f:0.#} KB";
    }
}
#endif
