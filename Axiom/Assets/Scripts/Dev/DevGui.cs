#if UNITY_EDITOR || DEVELOPMENT_BUILD
using GeometricFlight.Presentation;
using UnityEngine;

namespace GeometricFlight.Dev
{
    /// <summary>The developer overlays' shared look: laid out at 1080p and scaled to the screen, in the palette. Use only
    /// inside OnGUI.</summary>
    internal static class DevGui
    {
        private const float ReferenceHeight = 1080f;
        private static GUIStyle header, readout, corner;

        public static GUIStyle Header { get { Make(); return header; } }
        public static GUIStyle Readout { get { Make(); return readout; } }
        public static GUIStyle Corner { get { Make(); return corner; } }

        /// <summary>Scales what follows so the overlays keep their size at any resolution. Returns the screen's width in
        /// the scaled units.</summary>
        public static float Scale()
        {
            float scale = Screen.height / ReferenceHeight;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            return Screen.width / scale;
        }

        private static void Make()
        {
            if (header != null) return;
            header = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, margin = new RectOffset(4, 4, 8, 2) };
            header.normal.textColor = AxiomPalette.Cyan;
            readout = new GUIStyle(GUI.skin.label) { wordWrap = true };
            readout.normal.textColor = AxiomPalette.Text;
            corner = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontStyle = FontStyle.Bold };
            corner.normal.textColor = AxiomPalette.Orange;
        }
    }
}
#endif
