using System;
using System.Collections.Generic;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// The distinct colours of an image's opaque pixels, in order of first
    /// appearance, and for every pixel the index of its colour (-1 when the
    /// pixel is not opaque). Each distinct colour is converted to OKLab once,
    /// so the pixel-level steps (flood fill, clustering, labelling) work on
    /// integer indices and stay fast on large images. Immutable.
    /// </summary>
    public sealed class PixelColors
    {
        /// <summary>Index of a pixel that is not opaque.</summary>
        public const int None = -1;

        private readonly int[] indexOfPixel;
        private readonly OkLabColor[] labs;
        private readonly int[] rgb;

        /// <summary>Pixels across.</summary>
        public int Width { get; }

        /// <summary>Pixels down.</summary>
        public int Height { get; }

        /// <summary>Distinct opaque colours.</summary>
        public int Count => labs.Length;

        private PixelColors(int width, int height, int[] indexOfPixel, OkLabColor[] labs, int[] rgb)
        {
            Width = width;
            Height = height;
            this.indexOfPixel = indexOfPixel;
            this.labs = labs;
            this.rgb = rgb;
        }

        /// <summary>Colour index of the pixel at (x, y), or <see cref="None"/>.</summary>
        public int IndexAt(int x, int y) => indexOfPixel[y * Width + x];

        /// <summary>Colour index of pixel number <paramref name="pixel"/> (y * Width + x), or <see cref="None"/>.</summary>
        public int IndexAt(int pixel) => indexOfPixel[pixel];

        /// <summary>OKLab of colour <paramref name="index"/>.</summary>
        public OkLabColor Lab(int index) => labs[index];

        /// <summary>sRGB bytes of colour <paramref name="index"/>.</summary>
        public (byte R, byte G, byte B) Srgb(int index) => ((byte)(rgb[index] >> 16), (byte)(rgb[index] >> 8), (byte)rgb[index]);

        /// <summary>Indexes the opaque pixels of <paramref name="image"/>.</summary>
        public static PixelColors Build(RgbaImage image, AlphaMask mask)
        {
            if (image == null || mask == null)
            {
                throw new ArgumentNullException(image == null ? nameof(image) : nameof(mask));
            }

            if (mask.Width != image.Width || mask.Height != image.Height)
            {
                throw new ArgumentException("The mask must be the image's size.", nameof(mask));
            }

            var indices = new int[image.Width * image.Height];
            var known = new Dictionary<int, int>();
            var labs = new List<OkLabColor>();
            var rgb = new List<int>();
            for (var y = 0; y < image.Height; y++)
            {
                for (var x = 0; x < image.Width; x++)
                {
                    var p = y * image.Width + x;
                    if (!mask.IsOpaque(x, y))
                    {
                        indices[p] = None;
                        continue;
                    }

                    var r = image.R(x, y);
                    var g = image.G(x, y);
                    var b = image.B(x, y);
                    var key = (r << 16) | (g << 8) | b;
                    if (!known.TryGetValue(key, out var index))
                    {
                        index = labs.Count;
                        known.Add(key, index);
                        labs.Add(ColorSpace.ToOkLab(r, g, b));
                        rgb.Add(key);
                    }

                    indices[p] = index;
                }
            }

            return new PixelColors(image.Width, image.Height, indices, labs.ToArray(), rgb.ToArray());
        }
    }
}
