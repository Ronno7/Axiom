using UnityEngine;

namespace GeometricFlight.Presentation
{
    /// <summary>The light ribbon's glass, made at runtime from the always-included ribbon shader: a colour, an edge running
    /// hot toward a second colour, and a tint for what's seen through it.</summary>
    public static class RibbonLooks
    {
        /// <summary>A new ribbon material (the caller owns and destroys it), or null if the shader isn't in the build.</summary>
        public static Material Create(Color color, Color hot, string name)
        {
            Shader shader = Shader.Find("GeometricFlight/Light Ribbon");
            if (shader == null) return null;
            var m = new Material(shader) { name = name, hideFlags = HideFlags.HideAndDontSave };
            m.SetColor("_Color", AxiomPalette.MaterialColor(m, "_Color", color, 1.1f));
            m.SetColor("_HotColor", AxiomPalette.MaterialColor(m, "_HotColor", Color.Lerp(color, hot, 0.6f), 2.6f));
            m.SetColor("_Tint", AxiomPalette.MaterialColor(m, "_Tint", Color.Lerp(color, AxiomPalette.White, 0.5f)));
            return m;
        }
    }
}
