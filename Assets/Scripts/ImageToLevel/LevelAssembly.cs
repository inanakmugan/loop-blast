using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using LoopBlast.Core;

namespace LoopBlast.ImageToLevel
{
    /// <summary>
    /// Step 8: the Board from the rounded cells and the mapped colours (dropped
    /// colours leave the palette, the others keep their order), level ids from
    /// file names, and a plain Core level from explicit Queue columns for
    /// builders that do not use the editor's generator.
    /// </summary>
    public static class LevelAssembly
    {
        /// <summary>Prefix of every converted level id.</summary>
        public const string IdPrefix = "img_";

        private const char IdSeparator = '_';

        /// <summary>The Board: <paramref name="grid"/> holds indices into <paramref name="colors"/>; colours without a cell are dropped.</summary>
        public static CubeBoard BuildBoard(int[,] grid, IReadOnlyList<NamedColor> colors)
        {
            if (grid == null || colors == null)
            {
                throw new ArgumentNullException(grid == null ? nameof(grid) : nameof(colors));
            }

            var used = new bool[colors.Count];
            foreach (var value in grid)
            {
                if (value >= 0)
                {
                    used[value] = true;
                }
            }

            var remap = new int[colors.Count];
            var palette = new List<NamedColor>();
            for (var c = 0; c < colors.Count; c++)
            {
                remap[c] = used[c] ? palette.Count : LabelGrid.Background;
                if (used[c])
                {
                    palette.Add(colors[c]);
                }
            }

            var cells = new int[grid.GetLength(0), grid.GetLength(1)];
            for (var y = 0; y < grid.GetLength(1); y++)
            {
                for (var x = 0; x < grid.GetLength(0); x++)
                {
                    cells[x, y] = grid[x, y] >= 0 ? remap[grid[x, y]] : LabelGrid.Background;
                }
            }

            return new CubeBoard(cells, palette);
        }

        /// <summary>"img_" plus the file name without extension, lower case, every character outside a-z and 0-9 as "_".</summary>
        public static string LevelId(string fileName)
        {
            var stem = StemOf(fileName);
            var id = new StringBuilder(IdPrefix);
            foreach (var ch in stem.ToLowerInvariant())
            {
                id.Append((ch >= 'a' && ch <= 'z') || (ch >= '0' && ch <= '9') ? ch : IdSeparator);
            }

            return id.ToString();
        }

        /// <summary>The file name without extension, "_" and "-" as spaces, each word capitalised: "rocket_white_body.png" is "Rocket White Body".</summary>
        public static string LevelName(string fileName)
        {
            var words = StemOf(fileName).Replace('_', ' ').Replace('-', ' ').Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            for (var i = 0; i < words.Length; i++)
            {
                words[i] = words[i].Substring(0, 1).ToUpperInvariant() + words[i].Substring(1);
            }

            return string.Join(" ", words);
        }

        /// <summary>
        /// A Core level from <paramref name="board"/> and Queue columns of (palette
        /// index, Ammo), front first. Throws as Core does for structurally bad data.
        /// </summary>
        public static LevelData ToLevelData(CubeBoard board, QueueRequest request, IReadOnlyList<IReadOnlyList<(int Color, int Ammo)>> columns)
        {
            if (board == null || request == null || columns == null)
            {
                throw new ArgumentNullException(board == null ? nameof(board) : request == null ? nameof(request) : nameof(columns));
            }

            var entries = new List<PaletteEntry>();
            for (var c = 0; c < board.Palette.Count; c++)
            {
                entries.Add(new PaletteEntry(new ColorId(c), board.Palette[c].Name, board.Palette[c].Symbol, board.Palette[c].Hex));
            }

            var palette = new Palette(entries);
            var cells = new ColorId?[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    cells[x, y] = board[x, y] >= 0 ? new ColorId(board[x, y]) : (ColorId?)null;
                }
            }

            var queueCells = new List<QueueCell>();
            for (var column = 0; column < columns.Count; column++)
            {
                for (var row = 0; row < columns[column].Count; row++)
                {
                    var (color, ammo) = columns[column][row];
                    queueCells.Add(new QueueCell(column, row, new ShooterDef(new ColorId(color), ammo, false), null));
                }
            }

            return new LevelData(
                request.Id, request.Name, palette, new Board(cells), new QueueLayout(columns.Count, queueCells), request.TrayCount, request.SlotCount);
        }

        /// <summary>The validator's codes for <paramref name="level"/>, comma separated; empty when it is valid.</summary>
        public static string ValidationCodes(LevelData level)
        {
            var errors = LevelValidator.Validate(level);
            var codes = new List<string>();
            foreach (var error in errors)
            {
                codes.Add(error.Code);
            }

            return string.Join(", ", codes);
        }

        private static string StemOf(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                throw new ArgumentException("A file name is needed.", nameof(fileName));
            }

            var name = fileName.Replace('\\', '/');
            var slash = name.LastIndexOf('/');
            if (slash >= 0)
            {
                name = name.Substring(slash + 1);
            }

            var dot = name.LastIndexOf('.');
            var stem = dot > 0 ? name.Substring(0, dot) : name;
            return stem.Length == 0 ? string.Format(CultureInfo.InvariantCulture, "image") : stem;
        }
    }
}
