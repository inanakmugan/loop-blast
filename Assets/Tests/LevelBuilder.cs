using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Builds a small valid level and lets a test break exactly one thing.
    /// Default: 6x10 board, color A (symbol 'A') in the left three columns and
    /// color B ('B') in the right three, 30 cubes each; a 3-column queue of
    /// ammo-10 shooters, row 0 A B A and row 1 B A B; 5 trays, 5 slots.
    /// </summary>
    public sealed class LevelBuilder
    {
        public static readonly ColorId A = new ColorId(0);
        public static readonly ColorId B = new ColorId(1);

        private const int DefaultAmmo = 10;

        private readonly List<PaletteEntry> palette = new List<PaletteEntry>
        {
            new PaletteEntry(A, "alpha", 'A', "#FF0000"),
            new PaletteEntry(B, "beta", 'B', "#0000FF")
        };

        private readonly char[][] rows;
        private readonly Dictionary<(int Column, int Row), (ColorId Color, int Ammo, bool Hidden, int? LinkId)> shooters;
        private readonly List<BoardElement> elements = new List<BoardElement>();
        private readonly HashSet<(int Column, int Row)> locked = new HashSet<(int, int)>();
        private readonly Dictionary<(int Column, int Row), List<(ColorId Color, int Ammo)>> tubes = new Dictionary<(int, int), List<(ColorId, int)>>();
        private readonly List<Coord> surprise = new List<Coord>();
        private readonly HashSet<(int Column, int Row)> hammers = new HashSet<(int, int)>();
        private int columnCount = 3;
        private int trayCount = 5;
        private int slotCount = 5;

        public LevelBuilder()
        {
            rows = new char[10][];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = "AAABBB".ToCharArray();
            }

            shooters = new Dictionary<(int, int), (ColorId, int, bool, int?)>
            {
                [(0, 0)] = (A, DefaultAmmo, false, null),
                [(1, 0)] = (B, DefaultAmmo, false, null),
                [(2, 0)] = (A, DefaultAmmo, false, null),
                [(0, 1)] = (B, DefaultAmmo, false, null),
                [(1, 1)] = (A, DefaultAmmo, false, null),
                [(2, 1)] = (B, DefaultAmmo, false, null)
            };
        }

        /// <summary>Changes the ammo of the existing shooter at (column, row).</summary>
        public LevelBuilder WithAmmo(int column, int row, int ammo)
        {
            var shooter = shooters[(column, row)];
            shooters[(column, row)] = (shooter.Color, ammo, shooter.Hidden, shooter.LinkId);
            return this;
        }

        /// <summary>Sets board cell (x, y) to a palette symbol, or '.' for empty.</summary>
        public LevelBuilder WithCell(int x, int y, char symbol)
        {
            rows[y][x] = symbol;
            return this;
        }

        /// <summary>Empties every board cell.</summary>
        public LevelBuilder WithEmptyBoard()
        {
            for (var y = 0; y < rows.Length; y++)
            {
                for (var x = 0; x < rows[y].Length; x++)
                {
                    rows[y][x] = Board.EmptySymbol;
                }
            }

            return this;
        }

        /// <summary>Joins the existing shooters at the given (column, row) cells into one link.</summary>
        public LevelBuilder WithLink(int linkId, params (int Column, int Row)[] members)
        {
            foreach (var member in members)
            {
                var shooter = shooters[member];
                shooters[member] = (shooter.Color, shooter.Ammo, shooter.Hidden, linkId);
            }

            return this;
        }

        /// <summary>Appends a palette color that no cube or shooter uses.</summary>
        public LevelBuilder WithExtraColor(string name, char symbol, string hex = "#00FF00")
        {
            palette.Add(new PaletteEntry(new ColorId(palette.Count), name, symbol, hex));
            return this;
        }

        /// <summary>
        /// Adds a Hard Pixel; ids follow the order of the calls. The board under it
        /// is not cleared, so a test can build an overlap on purpose.
        /// </summary>
        public LevelBuilder WithHardPixel(ColorId color, int x, int y, int width, int height, int hitCount)
        {
            elements.Add(new BoardElement(elements.Count, ElementType.HardPixel, color, x, y, width, height, hitCount));
            return this;
        }

        /// <summary>
        /// Adds a Key (no Color, hit count 0); ids follow the order of the element
        /// calls. The board under it is not cleared, so the test clears the Cell.
        /// </summary>
        public LevelBuilder WithKey(int x, int y, int width = 1, int height = 1)
        {
            elements.Add(new BoardElement(elements.Count, ElementType.Key, null, x, y, width, height, 0));
            return this;
        }

        /// <summary>
        /// Adds a Door; ids follow the order of the element calls. The board under
        /// it is not cleared, so the test clears the Cells.
        /// </summary>
        public LevelBuilder WithDoor(ColorId color, int x, int y, int width, int height, int hitCount, bool housingAtStart)
        {
            elements.Add(new BoardElement(elements.Count, ElementType.Door, color, x, y, width, height, hitCount, housingAtStart));
            return this;
        }

        /// <summary>
        /// Adds a Pipe covering (x, y, width, height) with <paramref name="capacity"/>;
        /// ids follow the order of the element calls. The board under it is cleared,
        /// so its Cubes leave the Color's Hit Demand.
        /// </summary>
        public LevelBuilder WithPipe(ColorId color, int x, int y, int capacity, int width = ElementRules.PipeMinSize, int height = ElementRules.PipeMinSize)
        {
            for (var row = y; row < y + height; row++)
            {
                for (var column = x; column < x + width; column++)
                {
                    rows[row][column] = Board.EmptySymbol;
                }
            }

            elements.Add(new BoardElement(elements.Count, ElementType.Pipe, color, x, y, width, height, capacity));
            return this;
        }

        /// <summary>
        /// Adds a 3x3 Pipe chain (D47) at (x, y) with <paramref name="stages"/> in
        /// order; ids follow the order of the element calls. The board under it is
        /// cleared, so its Cubes leave the Color's Hit Demand.
        /// </summary>
        public LevelBuilder WithPipeChain(int x, int y, params (ColorId Color, int Capacity)[] stages)
        {
            for (var row = y; row < y + ElementRules.PipeMinSize; row++)
            {
                for (var column = x; column < x + ElementRules.PipeMinSize; column++)
                {
                    rows[row][column] = Board.EmptySymbol;
                }
            }

            var list = new PipeStage[stages.Length];
            for (var i = 0; i < list.Length; i++)
            {
                list[i] = new PipeStage(stages[i].Color, stages[i].Capacity);
            }

            elements.Add(BoardElement.Pipe(elements.Count, x, y, ElementRules.PipeMinSize, ElementRules.PipeMinSize, list));
            return this;
        }

        /// <summary>
        /// Adds a Wall (no Color, hit count 0) covering (x, y, width, height); ids
        /// follow the order of the element calls. The board under it is cleared.
        /// </summary>
        public LevelBuilder WithWall(int x, int y, int width = 1, int height = 1)
        {
            for (var row = y; row < y + height; row++)
            {
                for (var column = x; column < x + width; column++)
                {
                    rows[row][column] = Board.EmptySymbol;
                }
            }

            elements.Add(new BoardElement(elements.Count, ElementType.Wall, null, x, y, width, height, 0));
            return this;
        }

        /// <summary>
        /// Adds an Ice Block (no Color) covering (x, y, width, height) with
        /// <paramref name="count"/>; ids follow the order of the element calls.
        /// The Cubes under it stay (D46).
        /// </summary>
        public LevelBuilder WithIce(int x, int y, int width, int height, int count)
        {
            elements.Add(new BoardElement(elements.Count, ElementType.Ice, null, x, y, width, height, count));
            return this;
        }

        /// <summary>
        /// Adds a Snake along <paramref name="path"/>, head first (D44); ids follow
        /// the order of the element calls. The board under the path is cleared, so
        /// its Cubes leave the Color's Hit Demand. The path is not checked, and
        /// Cells off the board are kept for the validator to report.
        /// </summary>
        public LevelBuilder WithSnake(ColorId color, params (int X, int Y)[] path)
        {
            var cells = new Coord[path.Length];
            for (var i = 0; i < path.Length; i++)
            {
                if (path[i].Y >= 0 && path[i].Y < rows.Length && path[i].X >= 0 && path[i].X < rows[path[i].Y].Length)
                {
                    rows[path[i].Y][path[i].X] = Board.EmptySymbol;
                }

                cells[i] = new Coord(path[i].X, path[i].Y);
            }

            elements.Add(BoardElement.Snake(elements.Count, color, cells));
            return this;
        }

        /// <summary>
        /// Adds a Plank (no Color) covering (x, y, width, height) with
        /// <paramref name="count"/> (D56); ids follow the order of the element
        /// calls. The Cubes under it stay.
        /// </summary>
        public LevelBuilder WithPlank(int x, int y, int width, int height, int count)
        {
            elements.Add(new BoardElement(elements.Count, ElementType.Plank, null, x, y, width, height, count));
            return this;
        }

        /// <summary>
        /// Puts a Hammer (D56) at (column, row), replacing any Shooter there but
        /// keeping its hidden, lock and link flags so a test can break them. The
        /// caller keeps rows contiguous and I1 balanced.
        /// </summary>
        public LevelBuilder WithHammer(int column, int row)
        {
            if (!shooters.ContainsKey((column, row)))
            {
                shooters[(column, row)] = (A, DefaultAmmo, false, null);
            }

            hammers.Add((column, row));
            return this;
        }

        /// <summary>Marks board cell (x, y) Surprise (D39); the Cell is not checked for a Cube.</summary>
        public LevelBuilder WithSurprise(int x, int y)
        {
            surprise.Add(new Coord(x, y));
            return this;
        }

        /// <summary>Puts a Lock on the existing shooter at (column, row).</summary>
        public LevelBuilder WithLocked(int column, int row)
        {
            locked.Add((column, row));
            return this;
        }

        /// <summary>
        /// Adds or replaces the unlinked shooter at (column, row). The caller
        /// keeps rows contiguous and I1 balanced.
        /// </summary>
        public LevelBuilder WithShooter(int column, int row, ColorId color, int ammo)
        {
            shooters[(column, row)] = (color, ammo, false, null);
            tubes.Remove((column, row));
            hammers.Remove((column, row));
            return this;
        }

        /// <summary>Removes the shooter at (column, row); the caller keeps rows contiguous.</summary>
        public LevelBuilder WithoutShooter(int column, int row)
        {
            shooters.Remove((column, row));
            tubes.Remove((column, row));
            hammers.Remove((column, row));
            return this;
        }

        /// <summary>
        /// Turns the cell at (column, row) into a Shooter Tube (D41, D45): the
        /// first member becomes the shown Shooter (taking the place of the one
        /// there, keeping its hidden, lock and link flags so a test can break
        /// them), the rest stay inside in order. One member gives a Tube that is
        /// too short. The caller keeps I1 balanced.
        /// </summary>
        public LevelBuilder WithTube(int column, int row, params (ColorId Color, int Ammo)[] members)
        {
            var hidden = false;
            int? linkId = null;
            if (shooters.TryGetValue((column, row), out var existing))
            {
                hidden = existing.Hidden;
                linkId = existing.LinkId;
            }

            shooters[(column, row)] = (members[0].Color, members[0].Ammo, hidden, linkId);
            var inside = new List<(ColorId, int)>();
            for (var k = 1; k < members.Length; k++)
            {
                inside.Add(members[k]);
            }

            tubes[(column, row)] = inside;
            return this;
        }

        /// <summary>Sets the number of queue columns (default 3).</summary>
        public LevelBuilder WithColumnCount(int count)
        {
            columnCount = count;
            return this;
        }

        /// <summary>Makes the existing shooter at (column, row) a Surprise Shooter.</summary>
        public LevelBuilder WithHidden(int column, int row)
        {
            var shooter = shooters[(column, row)];
            shooters[(column, row)] = (shooter.Color, shooter.Ammo, true, shooter.LinkId);
            return this;
        }

        public LevelBuilder WithTrayCount(int count)
        {
            trayCount = count;
            return this;
        }

        public LevelBuilder WithSlotCount(int count)
        {
            slotCount = count;
            return this;
        }

        public LevelData Build()
        {
            var builtPalette = new Palette(palette);
            var textRows = new string[rows.Length];
            for (var y = 0; y < rows.Length; y++)
            {
                textRows[y] = new string(rows[y]);
            }

            var cells = new List<QueueCell>();
            foreach (var pair in shooters)
            {
                var shooter = hammers.Contains(pair.Key)
                    ? ShooterDef.Hammer(pair.Value.Hidden, locked.Contains(pair.Key))
                    : new ShooterDef(pair.Value.Color, pair.Value.Ammo, pair.Value.Hidden, locked.Contains(pair.Key));
                if (tubes.TryGetValue(pair.Key, out var inside))
                {
                    var members = new List<ShooterDef> { shooter };
                    foreach (var member in inside)
                    {
                        members.Add(new ShooterDef(member.Color, member.Ammo, false));
                    }

                    cells.Add(new QueueCell(pair.Key.Column, pair.Key.Row, members, pair.Value.LinkId));
                }
                else
                {
                    cells.Add(new QueueCell(pair.Key.Column, pair.Key.Row, shooter, pair.Value.LinkId));
                }
            }

            return new LevelData(
                "test_level",
                "Test Level",
                builtPalette,
                Board.FromRows(textRows, builtPalette).WithSurprise(surprise),
                new QueueLayout(columnCount, cells),
                trayCount,
                slotCount,
                elements);
        }

        /// <summary>The built level as a file DTO.</summary>
        public LevelDto BuildDto() => LevelMapper.ToDto(Build());
    }

    /// <summary>Field-by-field DTO comparison shared by the serialization tests.</summary>
    public static class LevelDtoAssert
    {
        public static void AreEqual(LevelDto expected, LevelDto actual)
        {
            Assert.AreEqual(expected.formatVersion, actual.formatVersion, "formatVersion");
            Assert.AreEqual(expected.id, actual.id, "id");
            Assert.AreEqual(expected.name, actual.name, "name");
            Assert.AreEqual(expected.trayCount, actual.trayCount, "trayCount");
            Assert.AreEqual(expected.slotCount, actual.slotCount, "slotCount");

            Assert.AreEqual(expected.palette.Length, actual.palette.Length, "palette length");
            for (var i = 0; i < expected.palette.Length; i++)
            {
                Assert.AreEqual(expected.palette[i].id, actual.palette[i].id, $"palette[{i}].id");
                Assert.AreEqual(expected.palette[i].name, actual.palette[i].name, $"palette[{i}].name");
                Assert.AreEqual(expected.palette[i].symbol, actual.palette[i].symbol, $"palette[{i}].symbol");
                Assert.AreEqual(expected.palette[i].hex, actual.palette[i].hex, $"palette[{i}].hex");
            }

            Assert.AreEqual(expected.board.width, actual.board.width, "board.width");
            Assert.AreEqual(expected.board.height, actual.board.height, "board.height");
            CollectionAssert.AreEqual(expected.board.rows, actual.board.rows, "board.rows");

            Assert.AreEqual(expected.queue.columnCount, actual.queue.columnCount, "queue.columnCount");
            Assert.AreEqual(expected.queue.cells.Length, actual.queue.cells.Length, "queue.cells length");
            for (var i = 0; i < expected.queue.cells.Length; i++)
            {
                var e = expected.queue.cells[i];
                var a = actual.queue.cells[i];
                Assert.AreEqual(e.column, a.column, $"cells[{i}].column");
                Assert.AreEqual(e.row, a.row, $"cells[{i}].row");
                Assert.AreEqual(e.color, a.color, $"cells[{i}].color");
                Assert.AreEqual(e.ammo, a.ammo, $"cells[{i}].ammo");
                Assert.AreEqual(e.hidden, a.hidden, $"cells[{i}].hidden");
                Assert.AreEqual(e.linkId, a.linkId, $"cells[{i}].linkId");
                Assert.AreEqual(e.locked, a.locked, $"cells[{i}].locked");
                var expectedTube = e.tube ?? new TubeMemberDto[0];
                var actualTube = a.tube ?? new TubeMemberDto[0];
                Assert.AreEqual(expectedTube.Length, actualTube.Length, $"cells[{i}].tube length");
                for (var k = 0; k < expectedTube.Length; k++)
                {
                    Assert.AreEqual(
                        (expectedTube[k].color, expectedTube[k].ammo, expectedTube[k].hidden, expectedTube[k].locked, expectedTube[k].hammer),
                        (actualTube[k].color, actualTube[k].ammo, actualTube[k].hidden, actualTube[k].locked, actualTube[k].hammer),
                        $"cells[{i}].tube[{k}]");
                }
            }

            var expectedElements = expected.elements ?? new ElementDto[0];
            var actualElements = actual.elements ?? new ElementDto[0];
            Assert.AreEqual(expectedElements.Length, actualElements.Length, "elements length");
            for (var i = 0; i < expectedElements.Length; i++)
            {
                var e = expectedElements[i];
                var a = actualElements[i];
                Assert.AreEqual(e.type, a.type, $"elements[{i}].type");
                Assert.AreEqual(e.color, a.color, $"elements[{i}].color");
                Assert.AreEqual(e.x, a.x, $"elements[{i}].x");
                Assert.AreEqual(e.y, a.y, $"elements[{i}].y");
                Assert.AreEqual(e.width, a.width, $"elements[{i}].width");
                Assert.AreEqual(e.height, a.height, $"elements[{i}].height");
                Assert.AreEqual(e.hitCount, a.hitCount, $"elements[{i}].hitCount");
                Assert.AreEqual(e.housingAtStart, a.housingAtStart, $"elements[{i}].housingAtStart");
                var expectedPath = e.path ?? new PathCellDto[0];
                var actualPath = a.path ?? new PathCellDto[0];
                Assert.AreEqual(expectedPath.Length, actualPath.Length, $"elements[{i}].path length");
                for (var p = 0; p < expectedPath.Length; p++)
                {
                    Assert.AreEqual((expectedPath[p].x, expectedPath[p].y), (actualPath[p].x, actualPath[p].y), $"elements[{i}].path[{p}]");
                }

                var expectedStages = e.stages ?? new PipeStageDto[0];
                var actualStages = a.stages ?? new PipeStageDto[0];
                Assert.AreEqual(expectedStages.Length, actualStages.Length, $"elements[{i}].stages length");
                for (var s = 0; s < expectedStages.Length; s++)
                {
                    Assert.AreEqual(
                        (expectedStages[s].color, expectedStages[s].capacity), (actualStages[s].color, actualStages[s].capacity), $"elements[{i}].stages[{s}]");
                }
            }

            var expectedSurprise = expected.surprise ?? new SurpriseCellDto[0];
            var actualSurprise = actual.surprise ?? new SurpriseCellDto[0];
            Assert.AreEqual(expectedSurprise.Length, actualSurprise.Length, "surprise length");
            for (var i = 0; i < expectedSurprise.Length; i++)
            {
                Assert.AreEqual(expectedSurprise[i].x, actualSurprise[i].x, $"surprise[{i}].x");
                Assert.AreEqual(expectedSurprise[i].y, actualSurprise[i].y, $"surprise[{i}].y");
            }
        }
    }
}
