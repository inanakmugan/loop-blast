using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using LoopBlast.Core;

// Lets tests put a draft into states the tools never produce (a lone link member).
[assembly: InternalsVisibleTo("LoopBlast.Tests")]

namespace LoopBlast.EditorTools.LevelEditing
{
    /// <summary>
    /// A level being edited. Unlike <see cref="LevelData"/> it may be
    /// half-finished or invalid and never throws for that; <see cref="TryBuild"/>
    /// says what is structurally wrong. Board row 0 is the top row and queue row
    /// 0 is the front, as in the level file. Palette, board, elements and queue
    /// change only through <see cref="BoardTools"/>, <see cref="ElementTools"/>,
    /// <see cref="PaletteTools"/> and <see cref="QueueTools"/>, so the grid always
    /// matches Width x Height and Cube painting never lands on an element Cell.
    /// </summary>
    public sealed class LevelDraft
    {
        /// <summary>Board value of an empty cell; any other value is a palette index.</summary>
        public const int EmptyCell = -1;

        /// <summary>Tray total of a new level (ARCHITECTURE section 2).</summary>
        public const int DefaultTrayCount = 5;

        /// <summary>Slot count of a new level (ARCHITECTURE section 2).</summary>
        public const int DefaultSlotCount = 5;

        private const string StarterName1 = "color1";
        private const char StarterSymbol1 = 'A';
        private const string StarterHex1 = "#F063B0";
        private const string StarterName2 = "color2";
        private const char StarterSymbol2 = 'B';
        private const string StarterHex2 = "#4FD8F0";

        private readonly List<DraftColor> palette;
        private readonly List<List<DraftShooter>> columns;
        private readonly List<DraftElement> elements;
        private int[,] cells;
        private bool[,] surprise;

        /// <summary>Level id; becomes the file name on save.</summary>
        public string Id { get; set; }

        /// <summary>Display name.</summary>
        public string Name { get; set; }

        /// <summary>Tray total at the Gate.</summary>
        public int TrayCount { get; set; }

        /// <summary>Number of Slots.</summary>
        public int SlotCount { get; set; }

        /// <summary>Palette in ColorId order.</summary>
        public IReadOnlyList<DraftColor> Palette => palette;

        /// <summary>Board columns.</summary>
        public int Width => cells.GetLength(0);

        /// <summary>Board rows.</summary>
        public int Height => cells.GetLength(1);

        /// <summary>Number of Queue columns.</summary>
        public int ColumnCount => columns.Count;

        /// <summary>Board value at (x, y): <see cref="EmptyCell"/> or a palette index. Throws outside the board.</summary>
        public int this[int x, int y]
        {
            get
            {
                if (!IsInside(x, y))
                {
                    throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) is outside the {Width}x{Height} board.");
                }

                return cells[x, y];
            }
        }

        internal List<DraftColor> PaletteList => palette;

        internal List<List<DraftShooter>> ColumnList => columns;

        internal List<DraftElement> ElementList => elements;

        /// <summary>Board Elements in id order. Their Cells hold <see cref="EmptyCell"/> in the Cube grid, except under Ice, which lies over Cubes (D46).</summary>
        public IReadOnlyList<DraftElement> Elements => elements;

        private LevelDraft(
            string id,
            string name,
            int[,] cells,
            bool[,] surprise,
            List<DraftColor> palette,
            List<List<DraftShooter>> columns,
            List<DraftElement> elements,
            int trayCount,
            int slotCount)
        {
            Id = id;
            Name = name;
            this.cells = cells;
            this.surprise = surprise;
            this.palette = palette;
            this.columns = columns;
            this.elements = elements;
            TrayCount = trayCount;
            SlotCount = slotCount;
        }

        /// <summary>
        /// True when the Cube at (x, y) is a Surprise Pixel (D39). Only Cubes carry
        /// the flag: emptying a Cell clears it, painting another Color keeps it.
        /// Throws outside the board.
        /// </summary>
        public bool IsSurprise(int x, int y)
        {
            if (!IsInside(x, y))
            {
                throw new ArgumentOutOfRangeException(nameof(x), $"Cell ({x}, {y}) is outside the {Width}x{Height} board.");
            }

            return surprise[x, y];
        }

        /// <summary>Number of Surprise Cubes; the import and export messages mention them.</summary>
        public int SurpriseCount
        {
            get
            {
                var count = 0;
                for (var y = 0; y < Height; y++)
                {
                    for (var x = 0; x < Width; x++)
                    {
                        if (surprise[x, y])
                        {
                            count++;
                        }
                    }
                }

                return count;
            }
        }

        /// <summary>True when (x, y) lies on the board.</summary>
        public bool IsInside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

        /// <summary>Index of the element covering (x, y), or -1. The last one wins if a broken draft has two.</summary>
        public int ElementAt(int x, int y)
        {
            for (var i = elements.Count - 1; i >= 0; i--)
            {
                if (elements[i].Contains(x, y))
                {
                    return i;
                }
            }

            return -1;
        }

        /// <summary>The Shooters of Queue <paramref name="column"/>, front first. Throws for a column outside the queue.</summary>
        public IReadOnlyList<DraftShooter> Column(int column)
        {
            if (column < 0 || column >= columns.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(column), column, $"Queue has columns 0..{columns.Count - 1}.");
            }

            return columns[column];
        }

        /// <summary>Number of Queue Shooters in every column together, each Shooter of a Tube counted; Hammers are not Shooters (D56).</summary>
        public int ShooterCount
        {
            get
            {
                var count = 0;
                foreach (var column in columns)
                {
                    foreach (var shooter in column)
                    {
                        count += shooter.IsTube ? shooter.TubeMembers.Count : shooter.IsHammer ? 0 : 1;
                    }
                }

                return count;
            }
        }

        /// <summary>Number of Hammers in the Queue (D56), for the live panel's Hammers line.</summary>
        public int HammerCount
        {
            get
            {
                var count = 0;
                foreach (var column in columns)
                {
                    foreach (var shooter in column)
                    {
                        count += shooter.IsHammer ? 1 : 0;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// A blank level: an empty <paramref name="width"/> x <paramref name="height"/>
        /// board, a two-color starter palette, one empty queue column and the
        /// default Tray and Slot counts. Throws for a size below 1x1.
        /// </summary>
        public static LevelDraft NewEmpty(string id, int width, int height)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), $"Board must be at least 1x1, got {width}x{height}.");
            }

            var grid = new int[width, height];
            Fill(grid, EmptyCell);
            var starter = new List<DraftColor>
            {
                new DraftColor(StarterName1, StarterSymbol1, StarterHex1),
                new DraftColor(StarterName2, StarterSymbol2, StarterHex2)
            };
            var queue = new List<List<DraftShooter>>();
            for (var c = 0; c < QueueLayout.MinColumnCount; c++)
            {
                queue.Add(new List<DraftShooter>());
            }

            return new LevelDraft(id, string.Empty, grid, new bool[width, height], starter, queue, new List<DraftElement>(), DefaultTrayCount, DefaultSlotCount);
        }

        /// <summary>An editable copy of <paramref name="level"/>.</summary>
        public static LevelDraft FromLevel(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var draftPalette = new List<DraftColor>();
            foreach (var entry in level.Palette.Entries)
            {
                draftPalette.Add(new DraftColor(entry.Name, entry.Symbol, entry.Hex));
            }

            var board = level.Board;
            var grid = new int[board.Width, board.Height];
            var flags = new bool[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    var color = board[x, y];
                    grid[x, y] = color.HasValue ? color.Value.Value : EmptyCell;
                    flags[x, y] = board.IsSurprise(x, y);
                }
            }

            var queue = new List<List<DraftShooter>>();
            for (var c = 0; c < level.Queue.ColumnCount; c++)
            {
                var column = new List<DraftShooter>();
                for (var r = 0; r < level.Queue.RowCount(c); r++)
                {
                    var cell = level.Queue.Get(c, r).Value;
                    var tube = new DraftTubeMember[cell.TubeContents.Count];
                    for (var k = 0; k < tube.Length; k++)
                    {
                        tube[k] = new DraftTubeMember(cell.TubeContents[k].Color.Value, cell.TubeContents[k].Ammo);
                    }

                    // A Hammer keeps its flags so the live panel reports them (D56).
                    column.Add(new DraftShooter(
                        cell.Shooter.Color.Value, cell.Shooter.Ammo, cell.Shooter.Hidden, cell.LinkId, cell.Shooter.IsLocked, tube, cell.IsHammer));
                }

                queue.Add(column);
            }

            var draftElements = new List<DraftElement>();
            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Snake)
                {
                    var path = new (int X, int Y)[element.Cells.Count];
                    for (var i = 0; i < path.Length; i++)
                    {
                        path[i] = (element.Cells[i].X, element.Cells[i].Y);
                    }

                    draftElements.Add(DraftElement.Snake(element.Color.HasValue ? element.Color.Value.Value : DraftElement.NoColor, path));
                    continue;
                }

                if (element.Type == ElementType.Pipe && element.Stages.Count > 0)
                {
                    // D47: the stages are the Pipe's source of truth.
                    var stages = new DraftPipeStage[element.Stages.Count];
                    for (var s = 0; s < stages.Length; s++)
                    {
                        stages[s] = new DraftPipeStage(element.Stages[s].Color.Value, element.Stages[s].Capacity);
                    }

                    draftElements.Add(DraftElement.Pipe(element.X, element.Y, element.Width, element.Height, stages));
                    continue;
                }

                draftElements.Add(new DraftElement(
                    element.Type,
                    element.Color.HasValue ? element.Color.Value.Value : DraftElement.NoColor,
                    element.X,
                    element.Y,
                    element.Width,
                    element.Height,
                    element.HitCount,
                    element.HousingAtStart));
            }

            return new LevelDraft(level.Id, level.Name, grid, flags, draftPalette, queue, draftElements, level.TrayCount, level.SlotCount);
        }

        /// <summary>A deep copy; palette entries, Shooters and elements are immutable and shared.</summary>
        public LevelDraft Clone()
        {
            var queue = new List<List<DraftShooter>>(columns.Count);
            foreach (var column in columns)
            {
                queue.Add(new List<DraftShooter>(column));
            }

            return new LevelDraft(
                Id,
                Name,
                (int[,])cells.Clone(),
                (bool[,])surprise.Clone(),
                new List<DraftColor>(palette),
                queue,
                new List<DraftElement>(elements),
                TrayCount,
                SlotCount);
        }

        /// <summary>True when every field, cell, palette entry, Shooter and element is equal.</summary>
        public bool ContentEquals(LevelDraft other)
        {
            if (other == null || Id != other.Id || Name != other.Name || TrayCount != other.TrayCount || SlotCount != other.SlotCount)
            {
                return false;
            }

            if (Width != other.Width || Height != other.Height || palette.Count != other.palette.Count || columns.Count != other.columns.Count ||
                elements.Count != other.elements.Count)
            {
                return false;
            }

            for (var i = 0; i < elements.Count; i++)
            {
                if (!elements[i].ContentEquals(other.elements[i]))
                {
                    return false;
                }
            }

            for (var i = 0; i < palette.Count; i++)
            {
                if (!palette[i].ContentEquals(other.palette[i]))
                {
                    return false;
                }
            }

            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    if (cells[x, y] != other.cells[x, y] || surprise[x, y] != other.surprise[x, y])
                    {
                        return false;
                    }
                }
            }

            for (var c = 0; c < columns.Count; c++)
            {
                if (columns[c].Count != other.columns[c].Count)
                {
                    return false;
                }

                for (var r = 0; r < columns[c].Count; r++)
                {
                    if (!columns[c][r].ContentEquals(other.columns[c][r]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>
        /// Builds a LevelData through the Core constructors, or lists every
        /// structural problem found, each naming its element. Never throws. Does
        /// not run <see cref="LevelValidator"/>; the caller does that on the result.
        /// </summary>
        public BuildResult TryBuild()
        {
            var problems = new List<string>();

            var entries = new PaletteEntry[palette.Count];
            for (var i = 0; i < palette.Count; i++)
            {
                try
                {
                    entries[i] = new PaletteEntry(new ColorId(i), palette[i].Name, palette[i].Symbol, palette[i].Hex);
                }
                catch (ArgumentException exception)
                {
                    problems.Add(exception.Message);
                }
            }

            Palette corePalette = null;
            if (problems.Count == 0)
            {
                corePalette = TryCreate(() => new Palette(entries), problems);
            }

            TryBuildBoard(out var board, out var boardProblems);
            problems.AddRange(boardProblems);

            var queueCells = new List<QueueCell>();
            for (var c = 0; c < columns.Count; c++)
            {
                for (var r = 0; r < columns[c].Count; r++)
                {
                    var shooter = columns[c][r];
                    if (shooter.IsHammer && !shooter.IsTube)
                    {
                        // D56: no Color to check; the flags go to the validator (HammerFlagsInvalid).
                        queueCells.Add(new QueueCell(c, r, ShooterDef.Hammer(shooter.Hidden, shooter.IsLocked), shooter.LinkId));
                        continue;
                    }

                    if (shooter.ColorIndex < 0 || shooter.ColorIndex >= palette.Count)
                    {
                        problems.Add($"Queue cell (column {c}, row {r}) uses color index {shooter.ColorIndex}, which is not in the {palette.Count}-entry palette.");
                        continue;
                    }

                    try
                    {
                        var def = shooter.IsHammer
                            ? ShooterDef.Hammer(shooter.Hidden, shooter.IsLocked)
                            : new ShooterDef(new ColorId(shooter.ColorIndex), shooter.Ammo, shooter.Hidden, shooter.IsLocked);
                        if (shooter.IsTube)
                        {
                            queueCells.Add(new QueueCell(c, r, TubeDefs(shooter, def), shooter.LinkId));
                        }
                        else
                        {
                            queueCells.Add(new QueueCell(c, r, def, shooter.LinkId));
                        }
                    }
                    catch (ArgumentException exception)
                    {
                        problems.Add($"Queue cell (column {c}, row {r}): {exception.Message}");
                    }
                }
            }

            var queue = TryCreate(() => new QueueLayout(columns.Count, queueCells), problems);

            TryBuildElements(out var coreElements, out var elementProblems);
            problems.AddRange(elementProblems);

            if (problems.Count > 0)
            {
                return BuildResult.Failure(problems);
            }

            var level = TryCreate(() => new LevelData(Id, Name, corePalette, board, queue, TrayCount, SlotCount, coreElements), problems);
            return level != null ? BuildResult.Success(level) : BuildResult.Failure(problems);
        }

        // A Tube cell's Shooters for the Core model: the shown one (with the
        // cell's flags, so the validator reports TubeHidden and TubeLocked), then
        // the members inside. Throws ArgumentException naming a bad member.
        private ShooterDef[] TubeDefs(DraftShooter shooter, ShooterDef shown)
        {
            var defs = new ShooterDef[shooter.TubeMembers.Count];
            defs[0] = shown;
            for (var k = 1; k < defs.Length; k++)
            {
                var member = shooter.TubeMembers[k];
                if (member.ColorIndex < 0 || member.ColorIndex >= palette.Count)
                {
                    throw new ArgumentException($"Tube member {k} uses color index {member.ColorIndex}, which is not in the {palette.Count}-entry palette.");
                }

                defs[k] = new ShooterDef(new ColorId(member.ColorIndex), member.Ammo, false);
            }

            return defs;
        }

        /// <summary>
        /// The elements as Core <see cref="BoardElement"/>s (ids are list indices),
        /// for Hit Demand and layer depth from a draft that may not build as a
        /// whole. False, with one message per element that cannot be constructed
        /// (a negative color index, a size below 1x1), when any fails. Bounds,
        /// overlap, palette and hit count are left to the validator. Never throws.
        /// </summary>
        public bool TryBuildElements(out IReadOnlyList<BoardElement> built, out IReadOnlyList<string> problems)
        {
            var found = new List<string>();
            var result = new BoardElement[elements.Count];
            for (var i = 0; i < elements.Count; i++)
            {
                var element = elements[i];
                try
                {
                    // Types without a Color (Keys) are built with none, whatever the index says.
                    var color = ElementRules.HasColor(element.Type) ? new ColorId(element.ColorIndex) : (ColorId?)null;
                    if (element.IsSnake)
                    {
                        var path = new Coord[element.Path.Count];
                        for (var p = 0; p < path.Length; p++)
                        {
                            path[p] = new Coord(element.Path[p].X, element.Path[p].Y);
                        }

                        result[i] = BoardElement.Snake(i, color, path);
                        continue;
                    }

                    if (element.IsPipe && element.Stages.Count > 1)
                    {
                        // D47: a chain; a one-stage Pipe is built as before from its Color and hit count.
                        var stages = new PipeStage[element.Stages.Count];
                        for (var s = 0; s < stages.Length; s++)
                        {
                            stages[s] = new PipeStage(new ColorId(element.Stages[s].ColorIndex), element.Stages[s].Capacity);
                        }

                        result[i] = BoardElement.Pipe(i, element.X, element.Y, element.Width, element.Height, stages);
                        continue;
                    }

                    result[i] = new BoardElement(
                        i, element.Type, color, element.X, element.Y, element.Width, element.Height, element.HitCount, element.HousingAtStart);
                }
                catch (ArgumentException exception)
                {
                    found.Add($"Element {i}: {exception.Message}");
                }
            }

            built = found.Count == 0 ? Array.AsReadOnly(result) : null;
            problems = found.AsReadOnly();
            return built != null;
        }

        /// <summary>
        /// The board alone as a Core <see cref="Board"/>, for callers that need Hit
        /// Demand or layer depth from a draft that may not build as a whole (no
        /// queue yet, a bad link). False, with one message per cell whose value is
        /// not a palette index, when the board cannot be built. Never throws.
        /// </summary>
        public bool TryBuildBoard(out Board board, out IReadOnlyList<string> problems)
        {
            var found = new List<string>();
            var grid = new ColorId?[Width, Height];
            for (var y = 0; y < Height; y++)
            {
                for (var x = 0; x < Width; x++)
                {
                    var value = cells[x, y];
                    if (value == EmptyCell)
                    {
                        continue;
                    }

                    if (value < 0 || value >= palette.Count)
                    {
                        found.Add($"Board cell ({x}, {y}) uses color index {value}, which is not in the {palette.Count}-entry palette.");
                        continue;
                    }

                    grid[x, y] = new ColorId(value);
                }
            }

            var flags = (bool[,])surprise.Clone();
            board = found.Count == 0 ? TryCreate(() => new Board(grid, flags), found) : null;
            problems = found.AsReadOnly();
            return board != null;
        }

        // Emptying a Cell clears its Surprise flag; painting a Color keeps it (Module 15).
        internal void SetCell(int x, int y, int value)
        {
            cells[x, y] = value;
            if (value == EmptyCell)
            {
                surprise[x, y] = false;
            }
        }

        // The caller has checked that (x, y) is on the board and holds a Cube when isSurprise is true.
        internal void SetSurprise(int x, int y, bool isSurprise) => surprise[x, y] = isSurprise;

        /// <summary>Replaces the whole board, size included, without Surprise flags. The array is taken, not copied.</summary>
        internal void ReplaceCells(int[,] grid) => ReplaceCells(grid, null);

        /// <summary>
        /// Replaces the whole board, size included, with Surprise flags of the
        /// same size (null for none); a flag on an empty Cell is dropped. Both
        /// arrays are taken, not copied.
        /// </summary>
        internal void ReplaceCells(int[,] grid, bool[,] flags)
        {
            var width = grid.GetLength(0);
            var height = grid.GetLength(1);
            if (flags == null)
            {
                flags = new bool[width, height];
            }
            else if (flags.GetLength(0) != width || flags.GetLength(1) != height)
            {
                throw new ArgumentException($"Surprise flags are {flags.GetLength(0)}x{flags.GetLength(1)}; the board is {width}x{height}.", nameof(flags));
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (grid[x, y] == EmptyCell)
                    {
                        flags[x, y] = false;
                    }
                }
            }

            cells = grid;
            surprise = flags;
        }

        // A copy of the Surprise flags, for tools that move them with the picture.
        internal bool[,] CopySurprise() => (bool[,])surprise.Clone();

        internal static void Fill(int[,] grid, int value)
        {
            for (var y = 0; y < grid.GetLength(1); y++)
            {
                for (var x = 0; x < grid.GetLength(0); x++)
                {
                    grid[x, y] = value;
                }
            }
        }

        private static T TryCreate<T>(Func<T> create, List<string> problems) where T : class
        {
            try
            {
                return create();
            }
            catch (ArgumentException exception)
            {
                problems.Add(exception.Message);
                return null;
            }
        }
    }
}
