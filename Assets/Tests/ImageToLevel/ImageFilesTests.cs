using System;
using System.IO;
using LoopBlast.EditorTools.ImageToLevel;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests.ImageToLevel
{
    /// <summary>Decoding and encoding through Unity's image API; fixtures are encoded in code into a temp folder outside Assets.</summary>
    public sealed class ImageFilesTests
    {
        private string folder;

        [SetUp]
        public void SetUp()
        {
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(ImageFilesTests), Guid.NewGuid().ToString("N"));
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
        public void Read_PngFixture_ExactPixelsRowZeroAtTop()
        {
            var source = SyntheticImage.Transparent(4, 3).Rect(0, 0, 4, 1, "#FF0000").Pixel(3, 2, "#0000FF").Build();
            var path = Path.Combine(folder, "fixture.png");
            File.WriteAllBytes(path, ImageFiles.EncodePng(source));

            var image = ImageFiles.Read(path, out var error);

            Assert.IsNull(error);
            Assert.IsTrue(source.ContentEquals(image));
        }

        [Test]
        public void Read_JpgFixture_DecodesNearTheColours()
        {
            var texture = new Texture2D(16, 16, TextureFormat.RGB24, false);
            byte[] jpg;
            try
            {
                var pixels = new Color32[16 * 16];
                for (var i = 0; i < pixels.Length; i++)
                {
                    // Texture rows run bottom to top: the bottom half blue, the top half red.
                    pixels[i] = i / 16 < 8 ? new Color32(0, 0, 255, 255) : new Color32(255, 0, 0, 255);
                }

                texture.SetPixels32(pixels);
                texture.Apply();
                jpg = ImageConversion.EncodeToJPG(texture, 100);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }

            var path = Path.Combine(folder, "fixture.jpg");
            File.WriteAllBytes(path, jpg);

            var image = ImageFiles.Read(path, out var error);

            Assert.IsNull(error);
            Assert.AreEqual((16, 16), (image.Width, image.Height));
            Assert.Greater(image.R(4, 2), 230);
            Assert.Less(image.B(4, 2), 25);
            Assert.Greater(image.B(4, 13), 230);
            Assert.AreEqual(255, image.A(4, 13));
        }

        [Test]
        public void Read_NotAnImage_ErrorNoImage()
        {
            var path = Path.Combine(folder, "broken.png");
            File.WriteAllText(path, "not an image");

            Assert.IsNull(ImageFiles.Read(path, out var error));
            StringAssert.Contains("could not be decoded", error);
        }

        [Test]
        public void Read_MissingFile_Error()
        {
            Assert.IsNull(ImageFiles.Read(Path.Combine(folder, "missing.png"), out var error));
            Assert.IsNotNull(error);
        }

        [TestCase("a.png", true)]
        [TestCase("a.JPG", true)]
        [TestCase("a.jpeg", true)]
        [TestCase("a.gif", false)]
        [TestCase("png", false)]
        public void IsImage_ByExtension(string path, bool expected)
        {
            Assert.AreEqual(expected, ImageFiles.IsImage(path));
        }

        [Test]
        public void WriteIfChanged_SameBytes_NotRewritten()
        {
            var path = Path.Combine(folder, "a", "b.bin");
            Assert.IsTrue(ImageFiles.WriteIfChanged(path, new byte[] { 1, 2 }));
            Assert.IsFalse(ImageFiles.WriteIfChanged(path, new byte[] { 1, 2 }));
            Assert.IsTrue(ImageFiles.WriteIfChanged(path, new byte[] { 1, 3 }));
        }

        [Test]
        public void ToTexture_RowZeroIsTheTextureTop()
        {
            var texture = ImageFiles.ToTexture(SyntheticImage.Transparent(1, 2).Pixel(0, 0, "#FF0000").Build());
            try
            {
                Assert.AreEqual(255, texture.GetPixel(0, 1).r * 255, 0.5);
                Assert.AreEqual(0, texture.GetPixel(0, 0).a, 0.001);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }
}
