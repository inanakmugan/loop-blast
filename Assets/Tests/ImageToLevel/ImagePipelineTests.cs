using System;
using System.Linq;
using LoopBlast.Core;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ImagePipelineTests
    {
        [Test]
        public void Prepare_TransparentMargins_CropsToTheSubject()
        {
            var image = SyntheticImage.Transparent(100, 60).Rect(40, 20, 20, 10, Red).Build();

            var prepared = ImagePipeline.Prepare(image, Options(longSide: 20), Settings());

            Assert.IsTrue(prepared.WasCropped);
            Assert.AreEqual((20, 10), (prepared.Sampled.Width, prepared.Sampled.Height));
            Assert.AreEqual((20, 10), (prepared.Size.Width, prepared.Size.Height));
            Assert.AreEqual(200, prepared.Background.ForegroundCount);
        }

        [Test]
        public void Prepare_CropOff_KeepsTheMargins()
        {
            var image = SyntheticImage.Transparent(100, 60).Rect(40, 20, 20, 10, Red).Build();

            var prepared = ImagePipeline.Prepare(image, Options(longSide: 20), Settings(v => v.cropToSubject = false));

            Assert.IsFalse(prepared.WasCropped);
            Assert.AreEqual((20, 12), (prepared.Size.Width, prepared.Size.Height));
        }

        [Test]
        public void Prepare_InvalidOptions_Throws()
        {
            Assert.Throws<ArgumentException>(() => ImagePipeline.Prepare(Badge(), Options(longSide: 5), Settings()));
        }

        [Test]
        public void Prepare_InvalidSettings_Throws()
        {
            Assert.Throws<ArgumentException>(() => ImagePipeline.Prepare(Badge(), Options(), Settings(v => v.tryLimit = 0)));
        }

        [Test]
        public void ForColorCount_Badge_EveryColourAMultipleOfTen()
        {
            var prepared = ImagePipeline.Prepare(Badge(), Options(), Settings());

            var result = ImagePipeline.ForColorCount(prepared, 3, Options(), Master, Settings());

            Assert.IsFalse(result.IsRefused, result.RefusalText());
            for (var c = 0; c < result.Board.Palette.Count; c++)
            {
                Assert.AreEqual(0, result.Board.CountOf(c) % LevelValidator.AmmoUnit);
                Assert.Greater(result.Board.CountOf(c), 0);
            }

            CollectionAssert.AreEquivalent(new[] { "red", "yellow", "blue" }, result.Board.Palette.Select(p => p.Name).ToArray());
        }

        [Test]
        public void Pipeline_SameImageTwice_SameBoardAndText()
        {
            var first = Run(BadgeOnWhite());
            var second = Run(new RgbaImage(48, 48, BadgeOnWhite().CopyBytes()));

            Assert.IsTrue(first.Board.ContentEquals(second.Board));
            CollectionAssert.AreEqual(first.Checks.Select(c => c.Line()).ToArray(), second.Checks.Select(c => c.Line()).ToArray());
        }

        [Test]
        public void Pipeline_DifferentKMeansSeed_StillSameBoardOnFlatColours()
        {
            var a = Run(BadgeOnWhite());
            var b = Run(BadgeOnWhite(), Settings(v => v.kMeansSeed = 99));

            Assert.IsTrue(a.Board.ContentEquals(b.Board));
        }

        private static ColorCountResult Run(RgbaImage image, ImageToLevelSettings settings = null)
        {
            settings = settings ?? Settings();
            var prepared = ImagePipeline.Prepare(image, Options(), settings);
            return ImagePipeline.ForColorCount(prepared, 3, Options(), Master, settings);
        }
    }
}
