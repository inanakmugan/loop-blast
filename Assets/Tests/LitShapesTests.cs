using LoopBlast.EditorTools.Art;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LitShapesTests
    {
        private const int Cell = 128;
        private const int Large = 256;

        // Unpremultiplied shade of (x, y).
        private static double ShadeAt(LitPart part, int x, int y)
        {
            var i = y * part.Width + x;
            return part.Shade[i] / part.Alpha[i];
        }

        private static byte Channel(RgbaImage image, int x, int y, int channel) =>
            image.Pixels[(y * image.Width + x) * RgbaImage.BytesPerPixel + channel];

        [Test]
        public void PackTinted_GeneratedTwice_IsIdentical()
        {
            Assert.That(LitShapes.PackTinted(LitShapes.Cube(Cell)).Pixels, Is.EqualTo(LitShapes.PackTinted(LitShapes.Cube(Cell)).Pixels));
            Assert.That(LitShapes.PackTinted(LitShapes.HardPixel(Large, Large, Large)).Pixels, Is.EqualTo(LitShapes.PackTinted(LitShapes.HardPixel(Large, Large, Large)).Pixels));
            Assert.That(LitShapes.PackTinted(LitShapes.Pipe(Large)).Pixels, Is.EqualTo(LitShapes.PackTinted(LitShapes.Pipe(Large)).Pixels));
        }

        [Test]
        public void PackTinted_CubeFaceCentre_HasShadeOneSoTheFullColourShows()
        {
            var packed = LitShapes.PackTinted(LitShapes.Cube(Cell));

            // R and B carry the shade; a flat face is normalised to exactly 1.
            Assert.That(Channel(packed, Cell / 2, Cell / 2, 0), Is.EqualTo(255));
            Assert.That(Channel(packed, Cell / 2, Cell / 2, 2), Is.EqualTo(255));
            Assert.That(Channel(packed, Cell / 2, Cell / 2, 3), Is.EqualTo(255));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Light_TopLeftBevel_IsBrighterThanBottomRight(int partIndex)
        {
            var part = partIndex == 0 ? LitShapes.Cube(Cell) : LitShapes.HardPixel(Large, Large, Large);
            var size = part.Width;
            var near = size / 10;
            var far = size - 1 - near;
            var middle = size / 2;

            // The light comes from the top left (MECHANICS-independent art rule, D49 round 6).
            Assert.That(ShadeAt(part, near, middle), Is.GreaterThan(ShadeAt(part, far, middle)), "left over right");
            Assert.That(ShadeAt(part, middle, near), Is.GreaterThan(ShadeAt(part, middle, far)), "top over bottom");

            // The lit bevel rises above the face; packing carries the excess into G.
            Assert.That(ShadeAt(part, near, middle), Is.GreaterThan(LitShapes.FlatFaceShade));
        }

        [Test]
        public void HardPixel_NineSliceMiddle_IsPlainSoStretchingNeverStreaks()
        {
            var packed = LitShapes.PackTinted(LitShapes.HardPixel(Large, Large, Large));
            var border = (int)System.Math.Round(Large * GameplaySpriteRecipe.HardPixelLitBorderFraction);
            for (var y = border; y < Large - border; y++)
            {
                for (var x = border; x < Large - border; x++)
                {
                    for (var c = 0; c < RgbaImage.BytesPerPixel; c++)
                    {
                        Assert.That(
                            Channel(packed, x, y, c), Is.EqualTo(Channel(packed, Large / 2, Large / 2, c)).Within(1),
                            $"pixel ({x}, {y}) channel {c}");
                    }
                }
            }
        }

        [Test]
        public void SlotPad_GeneratedTwice_IsIdentical()
        {
            Assert.That(LitShapes.SlotPad(Large).Pixels, Is.EqualTo(LitShapes.SlotPad(Large).Pixels));
        }

        [Test]
        public void SlotPad_Light_TopLeftFrameBevelIsBrighterThanBottomRight()
        {
            var part = LitShapes.SlotPadLight(Large);
            var bevel = (int)(Large * LitShapes.SlotPadOuterBevelWidth * 0.5);
            var middle = Large / 2;

            Assert.That(ShadeAt(part, bevel, middle), Is.GreaterThan(ShadeAt(part, Large - 1 - bevel, middle)), "left over right");
            Assert.That(ShadeAt(part, middle, bevel), Is.GreaterThan(ShadeAt(part, middle, Large - 1 - bevel)), "top over bottom");
        }

        [Test]
        public void SlotPad_FloorCentre_IsTheFloorColourLitFlat()
        {
            var pad = LitShapes.SlotPad(Large);
            var floor = new byte[] { 0xC4, 0xC9, 0xDC };

            // A flat face (shade 0.986) plus a faint highlight stays within a few steps of the colour.
            for (var c = 0; c < floor.Length; c++)
            {
                Assert.That(Channel(pad, Large / 2, Large / 2, c), Is.EqualTo(floor[c]).Within(6), $"channel {c}");
            }
        }

        [Test]
        public void Pipe_HoleCentre_IsDarkAndAtTheMiddleOfTheSprite()
        {
            var part = LitShapes.Pipe(Large);
            var center = LitShapes.PipeHoleCenter;

            Assert.That(center.X, Is.EqualTo(0.5));
            Assert.That(center.Y, Is.EqualTo(0.5));
            var inHole = ShadeAt(part, Large / 2, Large / 2);
            var onFace = ShadeAt(part, Large / 2, Large / 10);
            Assert.That(inHole, Is.LessThan(onFace * (1 - LitShapes.PipeHoleDarken) * 1.5));
        }
    }
}
