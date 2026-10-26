using System;
using System.Collections.Generic;
using System.Text;
using LoopBlast.Core;

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// The board as text, one line per row from the top, one character per cell,
    /// <see cref="Board.EmptySymbol"/> for empty and palette symbols otherwise:
    /// the format drafts are exchanged in chat (ARCHITECTURE section 8).
    /// </summary>
    public static class TextGrid
    {
        private const char LineFeed = '\n';
        private const char CarriageReturn = '\r';

        /// <summary>
        /// Reads a grid. Lines may end in LF or CRLF; trailing blank lines are
        /// dropped and shorter lines are padded with empty cells to the longest.
        /// Unknown symbols (spaces included) are left empty and reported with
        /// their position. Text with no cells is an error.
        /// </summary>
        public static TextGridResult Import(string text, IReadOnlyList<DraftColor> palette)
        {
            if (palette == null)
            {
                throw new ArgumentNullException(nameof(palette));
            }

            var lines = new List<string>((text ?? string.Empty).Split(LineFeed));
            for (var i = 0; i < lines.Count; i++)
            {
                lines[i] = lines[i].TrimEnd(CarriageReturn);
            }

            while (lines.Count > 0 && lines[lines.Count - 1].Length == 0)
            {
                lines.RemoveAt(lines.Count - 1);
            }

            var width = 0;
            foreach (var line in lines)
            {
                width = Math.Max(width, line.Length);
            }

            if (width == 0)
            {
                return TextGridResult.Failure("The text grid has no cells.");
            }

            var bySymbol = new Dictionary<char, int>();
            for (var i = 0; i < palette.Count; i++)
            {
                bySymbol[palette[i].Symbol] = i;
            }

            var cells = new int[width, lines.Count];
            var unknown = new List<UnknownSymbol>();
            for (var y = 0; y < lines.Count; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    var symbol = x < lines[y].Length ? lines[y][x] : Board.EmptySymbol;
                    if (symbol == Board.EmptySymbol)
                    {
                        cells[x, y] = LevelDraft.EmptyCell;
                    }
                    else if (bySymbol.TryGetValue(symbol, out var index))
                    {
                        cells[x, y] = index;
                    }
                    else
                    {
                        cells[x, y] = LevelDraft.EmptyCell;
                        unknown.Add(new UnknownSymbol(symbol, x, y));
                    }
                }
            }

            return TextGridResult.Success(cells, unknown);
        }

        /// <summary>
        /// Writes the draft board in the same format, rows joined by LF with no
        /// final newline. Throws InvalidOperationException naming the cell if it
        /// holds a color index outside the palette.
        /// </summary>
        public static string Export(LevelDraft draft)
        {
            if (draft == null)
            {
                throw new ArgumentNullException(nameof(draft));
            }

            var text = new StringBuilder(draft.Height * (draft.Width + 1));
            for (var y = 0; y < draft.Height; y++)
            {
                if (y > 0)
                {
                    text.Append(LineFeed);
                }

                for (var x = 0; x < draft.Width; x++)
                {
                    var value = draft[x, y];
                    if (value == LevelDraft.EmptyCell)
                    {
                        text.Append(Board.EmptySymbol);
                    }
                    else if (value >= 0 && value < draft.Palette.Count)
                    {
                        text.Append(draft.Palette[value].Symbol);
                    }
                    else
                    {
                        throw new InvalidOperationException($"Board cell ({x}, {y}) uses color index {value}, which is not in the palette.");
                    }
                }
            }

            return text.ToString();
        }
    }

    /// <summary>A text grid character that is neither empty nor a palette symbol.</summary>
    public readonly struct UnknownSymbol
    {
        /// <summary>The character.</summary>
        public char Symbol { get; }

        /// <summary>Column, from the left.</summary>
        public int X { get; }

        /// <summary>Row, from the top.</summary>
        public int Y { get; }

        internal UnknownSymbol(char symbol, int x, int y)
        {
            Symbol = symbol;
            X = x;
            Y = y;
        }
    }
}
