using System;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Step 1: which pixels are opaque. A pixel whose alpha is below the
    /// threshold is background and never contributes colour. Also finds the
    /// opaque bounding box, which the pipeline crops to in transparency mode so
    /// an icon with a wide empty margin fills the Board.
    /// </summary>
    public sealed class AlphaMask
    {
        private readonly bool[] opaque;

        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>Pixels at or above the threshold.</summary>
        public int OpaqueCount { get; }

        /// <summary>Pixels below the threshold.</summary>
        public int TransparentCount => Width * Height - OpaqueCount;

        /// <summary>True when any pixel is below the threshold: background removal then uses transparency, not a flood fill.</summary>
        public bool HasTransparency => TransparentCount > 0;

        /// <summary>Left column of the opaque bounding box; 0 when nothing is opaque.</summary>
        public int BoundsX { get; }

        /// <summary>Top row of the opaque bounding box; 0 when nothing is opaque.</summary>
        public int BoundsY { get; }

        /// <summary>Width of the opaque bounding box; 0 when nothing is opaque.</summary>
        public int BoundsWidth { get; }

        /// <summary>Height of the opaque bounding box; 0 when nothing is opaque.</summary>
        public int BoundsHeight { get; }

        private AlphaMask(int width, int height, bool[] opaque, int opaqueCount, int bx, int by, int bw, int bh)
        {
            Width = width;
            Height = height;
            this.opaque = opaque;
            OpaqueCount = opaqueCount;
            BoundsX = bx;
            BoundsY = by;
            BoundsWidth = bw;
            BoundsHeight = bh;
        }

        /// <summary>True when the pixel at (x, y) is opaque.</summary>
        public bool IsOpaque(int x, int y) => opaque[y * Width + x];

        /// <summary>Builds the mask; <paramref name="alphaThreshold"/> must be 1..255.</summary>
        public static AlphaMask Compute(RgbaImage image, int alphaThreshold)
        {
            if (image == null)
            {
                throw new ArgumentNullException(nameof(image));
            }

            if (alphaThreshold < 1 || alphaThreshold > byte.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(alphaThreshold), alphaThreshold, "Must be 1..255.");
            }

            var opaque = new bool[image.Width * image.Height];
            var count = 0;
            int minX = image.Width, minY = image.Height, maxX = -1, maxY = -1;
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    if (image.A(x, y) < alphaThreshold)
                    {
                        continue;
                    }

                    opaque[y * image.Width + x] = true;
                    count++;
                    minX = Math.Min(minX, x);
                    minY = Math.Min(minY, y);
                    maxX = Math.Max(maxX, x);
                    maxY = Math.Max(maxY, y);
                }
            }

            return count == 0
                ? new AlphaMask(image.Width, image.Height, opaque, 0, 0, 0, 0, 0)
                : new AlphaMask(image.Width, image.Height, opaque, count, minX, minY, maxX - minX + 1, maxY - minY + 1);
        }
    }
}
