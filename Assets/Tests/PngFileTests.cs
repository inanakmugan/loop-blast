using System;
using System.IO;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 51: a screenshot's size is read only from a complete PNG.</summary>
    public sealed class PngFileTests
    {
        // A complete 1x1 PNG.
        private const string OnePixel =
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        [Test]
        public void TryReadSize_CompletePng_ReadsBigEndianSize()
        {
            var bytes = Convert.FromBase64String(OnePixel);

            // 1080x1920 in the header; the check reads the header, not the pixels.
            bytes[18] = 0x04;
            bytes[19] = 0x38;
            bytes[22] = 0x07;
            bytes[23] = 0x80;
            Assert.IsTrue(PngFile.TryReadSize(bytes, out var width, out var height));
            Assert.AreEqual(1080, width);
            Assert.AreEqual(1920, height);
        }

        [Test]
        public void TryReadSize_CutOffOrNoPng_IsFalse()
        {
            var bytes = Convert.FromBase64String(OnePixel);
            var cut = new byte[bytes.Length - 1];
            Array.Copy(bytes, cut, cut.Length);
            Assert.IsFalse(PngFile.TryReadSize(cut, out _, out _), "cut off");
            bytes[0] = 0;
            Assert.IsFalse(PngFile.TryReadSize(bytes, out _, out _), "no signature");
            Assert.IsFalse(PngFile.TryReadSize(Array.Empty<byte>(), out _, out _), "empty");
        }

        [Test]
        public void TryReadSize_MissingFile_IsFalse()
        {
            Assert.IsFalse(PngFile.TryReadSize(Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".png"), out _, out _));
        }
    }
}
