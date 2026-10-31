using UnityEngine;

namespace LoopBlast.Runtime
{
    /// <summary>
    /// Keeps code-built meshes the same Colour as sprites. In Linear colour
    /// space Unity converts SpriteRenderer.color from gamma to linear before
    /// drawing, but colours written into a Mesh are used as given, so a Mesh
    /// tinted with a palette Colour would read lighter than the Bots and Cubes
    /// of that Colour (the Snake body strip). Meshes therefore get the colour
    /// through <see cref="ForVertex"/>.
    /// </summary>
    public static class ViewColor
    {
        /// <summary>True when the project renders in Linear colour space (ProjectSettings m_ActiveColorSpace 1).</summary>
        public static bool IsLinear => QualitySettings.activeColorSpace == ColorSpace.Linear;

        /// <summary>
        /// The vertex colour that shows <paramref name="color"/> exactly as a
        /// SpriteRenderer tinted with it does: converted to linear when
        /// <paramref name="isLinear"/>, unchanged otherwise.
        /// </summary>
        public static Color ForVertex(Color color, bool isLinear) => isLinear ? color.linear : color;
    }
}
