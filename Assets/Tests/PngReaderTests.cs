using System;
using System.IO;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    public sealed class PngReaderTests
    {
        private string folder;

        [SetUp]
        public void SetUp()
        {
            // Outside Assets, so the Editor never imports these files.
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(PngReaderTests), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void Read_TwoByThreePng_RowZeroIsTheTopRow()
        {
            var red = new Color32(255, 0, 0, 255);
            var blue = new Color32(0, 0, 255, 255);
            var clear = new Color32(0, 0, 0, 0);
            var texture = new Texture2D(2, 3, TextureFormat.RGBA32, false);
            byte[] png;
            try
            {
                // Texture rows run bottom to top: bottom row blue, top row red.
                texture.SetPixels32(new[] { blue, blue, clear, clear, red, clear });
                texture.Apply();
                png = ImageConversion.EncodeToPNG(texture);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            var path = Path.Combine(folder, "picture.png");
            File.WriteAllBytes(path, png);

            var image = PngReader.Read(path);

            Assert.IsTrue(image.Succeeded, image.Error);
            Assert.AreEqual(2, image.Width);
            Assert.AreEqual(3, image.Height);
            CollectionAssert.AreEqual(
                new byte[]
                {
                    255, 0, 0, 255, 0, 0, 0, 0,
                    0, 0, 0, 0, 0, 0, 0, 0,
                    0, 0, 255, 255, 0, 0, 255, 255
                },
                image.Rgba);
        }

        [Test]
        public void Read_NotAPng_ReturnsError()
        {
            var path = Path.Combine(folder, "broken.png");
            File.WriteAllText(path, "not an image");

            var image = PngReader.Read(path);

            Assert.IsFalse(image.Succeeded);
            Assert.AreEqual(0, image.Rgba.Length);
        }

        [Test]
        public void Read_MissingFile_ReturnsError()
        {
            var image = PngReader.Read(Path.Combine(folder, "missing.png"));

            Assert.IsFalse(image.Succeeded);
            StringAssert.Contains("missing.png", image.Error);
        }
    }
}
