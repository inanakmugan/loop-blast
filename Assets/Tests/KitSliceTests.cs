using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40: how a sliced kit sprite fills a rectangle, and how the background covers a screen.</summary>
    public sealed class KitSliceTests
    {
        private const float Epsilon = 1e-4f;

        // The pill: 527 x 128 px at 128 per unit.
        private static readonly Vector2 Pill = new Vector2(527f / 128f, 1f);

        // The background: 1024 x 1536 px at 128 per unit.
        private static readonly Vector2 Background = new Vector2(8f, 12f);

        // The drawn size is the wanted one and the height is never stretched, so the round ends stay round.
        [TestCase(6.8f, 1.5f)]
        [TestCase(1.5f, 0.85f)]
        public void ByHeight_DrawsTheSize_HeightNatural(float width, float height)
        {
            var slice = KitSlice.ByHeight(Pill, new Vector2(width, height));

            Assert.AreEqual(width, slice.Size.x * slice.Scale, Epsilon);
            Assert.AreEqual(height, slice.Size.y * slice.Scale, Epsilon);
            Assert.AreEqual(Pill.y, slice.Size.y, Epsilon, "unstretched across the slice");
        }

        [Test]
        public void ByWidth_DrawsTheSize_WidthNatural()
        {
            var natural = new Vector2(98f / 128f, 480f / 128f);

            var slice = KitSlice.ByWidth(natural, new Vector2(0.9f, 5.6f));

            Assert.AreEqual(0.9f, slice.Size.x * slice.Scale, Epsilon);
            Assert.AreEqual(5.6f, slice.Size.y * slice.Scale, Epsilon);
            Assert.AreEqual(natural.x, slice.Size.x, Epsilon);
        }

        [Test]
        public void AtScale_KeepsTheScaleWhateverTheSize()
        {
            var slice = KitSlice.AtScale(2.5f, new Vector2(18f, 4.6f));

            Assert.AreEqual(2.5f, slice.Scale);
            Assert.AreEqual(18f, slice.Size.x * slice.Scale, Epsilon);
            Assert.AreEqual(4.6f, slice.Size.y * slice.Scale, Epsilon);
        }

        // The round ends of the smallest pills fit: 72 + 72 px of 128 at most as wide as the smallest pill.
        [TestCase(1.5f, 0.85f)]
        [TestCase(6.8f, 1.5f)]
        public void Pill_BothEndsFit(float width, float height)
        {
            const float EndsInUnits = 144f / 128f;

            var slice = KitSlice.ByHeight(Pill, new Vector2(width, height));

            Assert.GreaterOrEqual(slice.Size.x, EndsInUnits);
        }

        [Test]
        public void PillWidth_TextPlusPaddingAtLeastTheMinimum()
        {
            Assert.AreEqual(1.5f, KitSlice.PillWidth(0.3f, 0.45f, 1.5f), Epsilon);
            Assert.AreEqual(2.9f, KitSlice.PillWidth(2f, 0.45f, 1.5f), Epsilon);
        }

        // 9:16, 20:9 phones and a 16:9 window: filled on both sides, one side exactly, never stretched (one scale).
        [TestCase(18f, 32f)]
        [TestCase(18f, 40f)]
        [TestCase(56.9f, 32f)]
        public void CoverScale_FillsTheAreaExactlyOnOneSide(float width, float height)
        {
            var scale = KitSlice.CoverScale(Background, new Vector2(width, height));
            var drawn = Background * scale;

            Assert.GreaterOrEqual(drawn.x, width - Epsilon);
            Assert.GreaterOrEqual(drawn.y, height - Epsilon);
            Assert.AreEqual(0f, Mathf.Min(drawn.x - width, drawn.y - height), 0.001f);
        }
    }
}
