using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Mesh vertex colours are used as given while SpriteRenderer.color is converted to linear in Linear colour
    /// space, so a Mesh must get the converted colour to match the sprites of the same Colour (Snake body vs head).
    /// </summary>
    public sealed class ViewColorTests
    {
        private const float Tolerance = 1e-4f;

        [Test]
        public void ForVertex_LinearSpace_ConvertsLikeSpriteRendererColor()
        {
            var palette = new Color(0.5f, 0.25f, 0.75f, 1f);

            var vertex = ViewColor.ForVertex(palette, true);

            Assert.AreEqual(palette.linear.r, vertex.r, Tolerance);
            Assert.AreEqual(palette.linear.g, vertex.g, Tolerance);
            Assert.AreEqual(palette.linear.b, vertex.b, Tolerance);
            Assert.Less(vertex.r, palette.r, "A mid tone is darker in linear space; the raw value would read lighter.");
        }

        [Test]
        public void ForVertex_GammaSpace_LeavesTheColourAlone()
        {
            var palette = new Color(0.5f, 0.25f, 0.75f, 1f);

            Assert.AreEqual(palette, ViewColor.ForVertex(palette, false));
        }
    }
}
