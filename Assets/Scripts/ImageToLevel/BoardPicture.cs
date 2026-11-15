using System;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Draws a Board as a picture for the panel and the report: each Cube a
    /// square of its palette colour on the board panel colour, with a gap
    /// between cells. Row 0 at the top, opaque.
    /// </summary>
    public static class BoardPicture
    {
        /// <summary>The picture of <paramref name="board"/>; throws for a cell size below 1 or a gap not smaller than it.</summary>
        public static RgbaImage Render(CubeBoard board, int cellPixels, int gapPixels, string backgroundHex)
        {
            if (board == null)
            {
                throw new ArgumentNullException(nameof(board));
            }

            if (cellPixels < 1 || gapPixels < 0 || gapPixels >= cellPixels)
            {
                throw new ArgumentOutOfRangeException(nameof(cellPixels), $"Need cell >= 1 and 0 <= gap < cell, got cell {cellPixels}, gap {gapPixels}.");
            }

            ColorSpace.ParseHex(backgroundHex, out var br, out var bg, out var bb);
            var palette = new (byte R, byte G, byte B)[board.Palette.Count];
            for (var c = 0; c < palette.Length; c++)
            {
                ColorSpace.ParseHex(board.Palette[c].Hex, out var r, out var g, out var b);
                palette[c] = (r, g, b);
            }

            var width = board.Width * cellPixels;
            var height = board.Height * cellPixels;
            var bytes = new byte[width * height * RgbaImage.BytesPerPixel];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var cell = board[x / cellPixels, y / cellPixels];
                    var inGap = x % cellPixels >= cellPixels - gapPixels || y % cellPixels >= cellPixels - gapPixels;
                    var (r, g, b) = cell >= 0 && !inGap ? palette[cell] : (br, bg, bb);
                    var p = (y * width + x) * RgbaImage.BytesPerPixel;
                    bytes[p] = r;
                    bytes[p + 1] = g;
                    bytes[p + 2] = b;
                    bytes[p + 3] = byte.MaxValue;
                }
            }

            return new RgbaImage(width, height, bytes);
        }
    }
}
