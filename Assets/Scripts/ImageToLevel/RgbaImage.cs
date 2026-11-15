using System;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// The pixel buffer the image-to-level pipeline works on: RGBA bytes,
    /// row-major, row 0 at the top (the layout of the level editor's PNG
    /// import). Decoding happens outside this assembly; this type keeps the
    /// pipeline free of engine types. Immutable: the bytes are copied in.
    /// </summary>
    public sealed class RgbaImage
    {
        /// <summary>Bytes per pixel: R, G, B, A.</summary>
        public const int BytesPerPixel = 4;

        private readonly byte[] rgba;

        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>Copies <paramref name="rgba"/>; throws for a size below 1x1 or a byte count that does not match.</summary>
        public RgbaImage(int width, int height, byte[] rgba)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"An image must be at least 1x1, got {width}x{height}.");
            }

            if (rgba == null)
            {
                throw new ArgumentNullException(nameof(rgba));
            }

            if (rgba.Length != width * height * BytesPerPixel)
            {
                throw new ArgumentException($"A {width}x{height} image needs {width * height * BytesPerPixel} RGBA bytes, got {rgba.Length}.", nameof(rgba));
            }

            Width = width;
            Height = height;
            this.rgba = (byte[])rgba.Clone();
        }

        /// <summary>Red at (x, y), row 0 at the top.</summary>
        public byte R(int x, int y) => rgba[Offset(x, y)];

        /// <summary>Green at (x, y).</summary>
        public byte G(int x, int y) => rgba[Offset(x, y) + 1];

        /// <summary>Blue at (x, y).</summary>
        public byte B(int x, int y) => rgba[Offset(x, y) + 2];

        /// <summary>Alpha at (x, y).</summary>
        public byte A(int x, int y) => rgba[Offset(x, y) + 3];

        /// <summary>A copy of the bytes, for encoders.</summary>
        public byte[] CopyBytes() => (byte[])rgba.Clone();

        /// <summary>The rectangle (x, y, width, height) as a new image; throws when it leaves the image or is empty.</summary>
        public RgbaImage Crop(int x, int y, int width, int height)
        {
            if (width < 1 || height < 1 || x < 0 || y < 0 || x + width > Width || y + height > Height)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"Crop ({x}, {y}, {width}x{height}) is outside the {Width}x{Height} image.");
            }

            var bytes = new byte[width * height * BytesPerPixel];
            for (var row = 0; row < height; row++)
            {
                Array.Copy(rgba, Offset(x, y + row), bytes, row * width * BytesPerPixel, width * BytesPerPixel);
            }

            return new RgbaImage(width, height, bytes);
        }

        /// <summary>True when both hold the same size and bytes.</summary>
        public bool ContentEquals(RgbaImage other)
        {
            if (other == null || other.Width != Width || other.Height != Height)
            {
                return false;
            }

            for (var i = 0; i < rgba.Length; i++)
            {
                if (rgba[i] != other.rgba[i])
                {
                    return false;
                }
            }

            return true;
        }

        private int Offset(int x, int y)
        {
            if (x < 0 || x >= Width || y < 0 || y >= Height)
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"Pixel ({x}, {y}) is outside the {Width}x{Height} image.");
            }

            return (y * Width + x) * BytesPerPixel;
        }
    }
}
