using System;
using System.IO;
using UnityEngine;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// Reads a PNG file into RGBA bytes for <see cref="PixelImport"/>, row 0 at
    /// the top. The one class of the level editor core that uses UnityEngine:
    /// ImageConversion.LoadImage(Texture2D, byte[], bool) and Texture2D.GetPixels32
    /// (verified in the 6000.3.25f1 managed module docs). The texture is temporary
    /// and always destroyed.
    /// </summary>
    public static class PngReader
    {
        private const int PlaceholderSize = 2;
        private const int BytesPerPixel = 4;

        /// <summary>Decodes <paramref name="path"/>; a missing or undecodable file yields an error, never an exception.</summary>
        public static PngImage Read(string path)
        {
            byte[] data;
            try
            {
                data = File.ReadAllBytes(path);
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException || exception is NotSupportedException)
            {
                return PngImage.Failure($"Could not read '{path}': {exception.Message}");
            }

            // LoadImage resizes the texture to the image; markNonReadable false keeps it readable.
            var texture = new Texture2D(PlaceholderSize, PlaceholderSize, TextureFormat.RGBA32, false);
            try
            {
                if (!ImageConversion.LoadImage(texture, data, false))
                {
                    return PngImage.Failure($"'{path}' is not a PNG the editor can decode.");
                }

                var width = texture.width;
                var height = texture.height;
                var pixels = texture.GetPixels32();
                var rgba = new byte[width * height * BytesPerPixel];
                for (var y = 0; y < height; y++)
                {
                    // Texture rows start at the bottom; board rows start at the top.
                    var sourceRow = (height - 1 - y) * width;
                    for (var x = 0; x < width; x++)
                    {
                        var pixel = pixels[sourceRow + x];
                        var p = (y * width + x) * BytesPerPixel;
                        rgba[p] = pixel.r;
                        rgba[p + 1] = pixel.g;
                        rgba[p + 2] = pixel.b;
                        rgba[p + 3] = pixel.a;
                    }
                }

                return PngImage.Success(width, height, rgba);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(texture);
            }
        }
    }

    /// <summary>A decoded picture, or why it could not be decoded.</summary>
    public sealed class PngImage
    {
        /// <summary>Pixels across; 0 on failure.</summary>
        public int Width { get; }

        /// <summary>Pixels down; 0 on failure.</summary>
        public int Height { get; }

        /// <summary>RGBA bytes, row-major, row 0 at the top; empty on failure.</summary>
        public byte[] Rgba { get; }

        /// <summary>Why decoding failed; null on success.</summary>
        public string Error { get; }

        /// <summary>True when the picture was decoded.</summary>
        public bool Succeeded => Error == null;

        private PngImage(int width, int height, byte[] rgba, string error)
        {
            Width = width;
            Height = height;
            Rgba = rgba;
            Error = error;
        }

        internal static PngImage Success(int width, int height, byte[] rgba) => new PngImage(width, height, rgba, null);

        internal static PngImage Failure(string error) => new PngImage(0, 0, Array.Empty<byte>(), error);
    }
}
