using System;
using System.Collections.Generic;
using static System.FormattableString;

namespace LoopBlast.Core
{
    /// <summary>
    /// Checks the gameplay invariants of MECHANICS section 2 and the level format
    /// limits, so that broken levels are rejected at load time rather than
    /// discovered in play. Reports every violation it finds; never throws for a
    /// constructed <see cref="LevelData"/>. Errors come in a fixed order (rule
    /// order below, colors by id, queue cells by column then row).
    /// </summary>
    public static class LevelValidator
    {
        /// <summary>Summed queue Ammo of a Color differs from its Hit Demand (I1, D21).</summary>
        public const string AmmoMismatch = "AmmoMismatch";

        /// <summary>A Color's Hit Demand is not a multiple of <see cref="AmmoUnit"/> (I1a).</summary>
        public const string HitDemandNotMultipleOf10 = "HitDemandNotMultipleOf10";

        /// <summary>A queue Shooter's Ammo is not a multiple of <see cref="AmmoUnit"/>.</summary>
        public const string AmmoNotMultipleOf10 = "AmmoNotMultipleOf10";

        /// <summary>A palette Color has no Cubes, no Board Elements and no Shooters.</summary>
        public const string UnusedColor = "UnusedColor";

        /// <summary>The board has no Hit Demand at all: no Cubes and no element with demand above 0.</summary>
        public const string EmptyBoard = "EmptyBoard";

        /// <summary>A Board Element covers a Cell outside the board.</summary>
        public const string ElementOutOfBounds = "ElementOutOfBounds";

        /// <summary>A Board Element covers a Cell that holds a Cube or belongs to an earlier element; Ice is checked by <see cref="IceOverElement"/> instead.</summary>
        public const string ElementOverlap = "ElementOverlap";

        /// <summary>A Board Element's Color is not in the palette.</summary>
        public const string ElementColorNotInPalette = "ElementColorNotInPalette";

        /// <summary>A Board Element's HitCount is below 1.</summary>
        public const string ElementHitCountInvalid = "ElementHitCountInvalid";

        /// <summary>The number of Keys on the Board differs from the number of Locked Shooters (MECHANICS 3.1, D35).</summary>
        public const string KeyLockCountMismatch = "KeyLockCountMismatch";

        /// <summary>A Locked Shooter is also a Surprise Shooter (D35).</summary>
        public const string LockedHidden = "LockedHidden";

        /// <summary>A Locked Shooter is a link member (D35).</summary>
        public const string LockedLinked = "LockedLinked";

        /// <summary>A Shooter Tube holds fewer than <see cref="MinTubeSize"/> Shooters (D45).</summary>
        public const string TubeTooShort = "TubeTooShort";

        /// <summary>A Shooter Tube is a link member (D41, D45).</summary>
        public const string TubeLinked = "TubeLinked";

        /// <summary>A Shooter in a Tube is Locked (D41, D45).</summary>
        public const string TubeLocked = "TubeLocked";

        /// <summary>A Shooter in a Tube is a Surprise Shooter (D41, D45).</summary>
        public const string TubeHidden = "TubeHidden";

        /// <summary>Fewest Shooters a Tube holds (D45); with one it would be an ordinary cell.</summary>
        public const int MinTubeSize = 2;

        /// <summary>A Key is not 1x1 (D35).</summary>
        public const string KeySize = "KeySize";

        /// <summary>A Door is not a straight 1-Cell-thick line: neither its width nor its height is 1 (D37).</summary>
        public const string DoorShape = "DoorShape";

        /// <summary>A Pipe is not a square of <see cref="ElementRules.PipeMinSize"/> to <see cref="ElementRules.PipeMaxSize"/> Cells (D62).</summary>
        public const string PipeShape = "PipeShape";

        /// <summary>
        /// A stage Color of a Pipe has no Cube on the Board, so that stage could
        /// never refill anything (D38, D47); once per Pipe and Color.
        /// </summary>
        public const string PipeWithoutCubes = "PipeWithoutCubes";

        /// <summary>
        /// A stage of a Pipe with two or more stages has a capacity below 1 or a
        /// Color not in the palette (D47); once per stage. A one-stage Pipe
        /// reports <see cref="ElementColorNotInPalette"/> and
        /// <see cref="ElementHitCountInvalid"/> instead.
        /// </summary>
        public const string PipeStageInvalid = "PipeStageInvalid";

        /// <summary>A Snake has fewer than 2 Cells: it needs a head and a nest (D44).</summary>
        public const string SnakeTooShort = "SnakeTooShort";

        /// <summary>Two consecutive Cells of a Snake's path are not orthogonally next to each other (D44).</summary>
        public const string SnakePathBroken = "SnakePathBroken";

        /// <summary>A Snake's path holds the same Cell twice (D44).</summary>
        public const string SnakeSelfOverlap = "SnakeSelfOverlap";

        /// <summary>
        /// A Board Element lies under or across an Ice Block (D46); for two
        /// overlapping Ice Blocks it is reported on the later one. Cubes, Surprise
        /// Cubes included, may lie under Ice.
        /// </summary>
        public const string IceOverElement = "IceOverElement";

        /// <summary>
        /// An Ice Block can never reach a count of 0 (D46): with the Ice Blocks
        /// sorted by count, the Cubes outside all Ice plus every Pipe's total capacity over all its stages,
        /// plus the Cubes of each Block broken before it, are fewer than its count.
        /// </summary>
        public const string IceUnbreakable = "IceUnbreakable";

        /// <summary>An Ice Block covers no Cube (Module 19): it would stay on the Board after the win.</summary>
        public const string IceWithoutCubes = "IceWithoutCubes";

        /// <summary>
        /// A Board Element lies under or across the Plank, or the Plank overlaps
        /// Ice (D56); reported once, on the Plank. Cubes, Surprise Cubes
        /// included, may lie under it.
        /// </summary>
        public const string PlankOverElement = "PlankOverElement";

        /// <summary>The Plank covers no Cube (D56): it would stay on the Board after the win.</summary>
        public const string PlankWithoutCubes = "PlankWithoutCubes";

        /// <summary>More than <see cref="MaxPlankCount"/> Plank on the Board (D56); reported on each extra one.</summary>
        public const string TooManyPlanks = "TooManyPlanks";

        /// <summary>The Hammers in the Queue differ from the Plank's count, or there are Hammers and no Plank (D56).</summary>
        public const string HammerCountMismatch = "HammerCountMismatch";

        /// <summary>A Hammer is Hidden, Locked, Linked or inside a Tube (D56).</summary>
        public const string HammerFlagsInvalid = "HammerFlagsInvalid";

        /// <summary>Most Planks a level may have (D56).</summary>
        public const int MaxPlankCount = 1;

        /// <summary>A Cell carries the Surprise flag but holds no Cube (D39).</summary>
        public const string SurpriseOnEmpty = "SurpriseOnEmpty";

        /// <summary>
        /// A Cube or a Board Element other than a Wall or Pipe can never be reached:
        /// each of the four straight lines from each of its Cells to the edges
        /// meets a Wall Cell (D39). Only Walls count, since everything else can
        /// be removed; a Pipe is never hit and empties through refills, so it is
        /// not checked.
        /// </summary>
        public const string UnreachableBehindWalls = "UnreachableBehindWalls";

        /// <summary>
        /// Two palette entries share a hex (compared ignoring case). They look
        /// identical but are different Colors to the game, so the level cannot be read.
        /// </summary>
        public const string DuplicatePaletteHex = "DuplicatePaletteHex";

        /// <summary>
        /// A link member column outside the queue. Kept for completeness; it cannot
        /// be produced, because QueueLayout already rejects such cells.
        /// </summary>
        public const string LinkCrossesColumns = "LinkCrossesColumns";

        /// <summary>TrayCount outside <see cref="MinTrayCount"/>..<see cref="MaxTrayCount"/>.</summary>
        public const string TrayCountOutOfRange = "TrayCountOutOfRange";

        /// <summary>SlotCount outside <see cref="MinSlotCount"/>..<see cref="MaxSlotCount"/>.</summary>
        public const string SlotCountOutOfRange = "SlotCountOutOfRange";

        /// <summary>
        /// SlotCount is greater than TrayCount (D19). Required so that everything
        /// left when the Finale closes the exit can ride at once.
        /// </summary>
        public const string SlotsExceedTrays = "SlotsExceedTrays";

        /// <summary>
        /// A linked group has more members than the level's Tray count (D63):
        /// one Tray per member is needed at once, so it can never launch without a
        /// booster. Once per link.
        /// </summary>
        public const string LinkGroupLargerThanTrays = "LinkGroupLargerThanTrays";

        /// <summary>
        /// A linked group has more members than the level's Slot count (D63): it
        /// parks as a whole, so it can never park and loses whenever it comes back
        /// with Ammo. Once per link.
        /// </summary>
        public const string LinkGroupLargerThanSlots = "LinkGroupLargerThanSlots";

        /// <summary>
        /// No launch order empties the Queue (D63): the linked groups named wait
        /// for each other's columns for ever (<see cref="QueueRules.FindDeadlockedLinks"/>).
        /// Once per group left waiting at a column front.
        /// </summary>
        public const string LinkDeadlock = "LinkDeadlock";

        /// <summary>More Locked Shooters than <see cref="MaxLockCount"/>, the most the stall check can follow (Module 29).</summary>
        public const string TooManyLocks = "TooManyLocks";

        /// <summary>
        /// Most Locked Shooters a level may have: the stall check keeps one bit
        /// per Lock in a 64-bit word (StallDetector reads this constant).
        /// </summary>
        public const int MaxLockCount = 64;

        /// <summary>Queue Ammo and per-Color Hit Demand come in multiples of this (MECHANICS 5, I1a).</summary>
        public const int AmmoUnit = 10;

        /// <summary>Format limit: fewest Trays a level may have.</summary>
        public const int MinTrayCount = 1;

        /// <summary>Format limit: most Trays a level may have.</summary>
        public const int MaxTrayCount = 10;

        /// <summary>Format limit: fewest Slots a level may have.</summary>
        public const int MinSlotCount = 1;

        /// <summary>Format limit: most Slots a level may have.</summary>
        public const int MaxSlotCount = 10;

        /// <summary>Returns every rule violation in <paramref name="level"/>; empty for a valid level.</summary>
        public static IReadOnlyList<ValidationError> Validate(LevelData level)
        {
            if (level == null)
            {
                throw new ArgumentNullException(nameof(level));
            }

            var errors = new List<ValidationError>();
            var palette = level.Palette;
            var board = level.Board;
            var cells = level.Queue.Cells;
            var demand = HitDemand.PerColor(level);

            var totalDemand = 0;
            for (var c = 0; c < demand.Length; c++)
            {
                totalDemand += demand[c];
            }

            if (totalDemand == 0)
            {
                errors.Add(new ValidationError(EmptyBoard, Invariant($"Board {board.Width}x{board.Height} has no cubes and no elements with hit demand.")));
            }

            var ammoByColor = new int[palette.Count];
            var shootersByColor = new int[palette.Count];
            // Every Shooter of a Tube counts for I1 (D41, D45).
            for (var i = 0; i < cells.Count; i++)
            {
                var shooters = ShootersOf(cells[i]);
                for (var k = 0; k < shooters.Count; k++)
                {
                    var color = shooters[k].Color.Value;
                    ammoByColor[color] += shooters[k].Ammo;
                    shootersByColor[color]++;
                }
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                if (ammoByColor[c] != demand[c])
                {
                    var delta = ammoByColor[c] - demand[c];
                    errors.Add(new ValidationError(AmmoMismatch,
                        Invariant($"{Describe(palette, color)} has {ammoByColor[c]} queue ammo but {demand[c]} hit demand (delta {delta:+0;-0})."),
                        color: color));
                }
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                if (demand[c] % AmmoUnit != 0)
                {
                    errors.Add(new ValidationError(HitDemandNotMultipleOf10,
                        Invariant($"{Describe(palette, color)} has hit demand {demand[c]}, remainder {demand[c] % AmmoUnit} when divided by {AmmoUnit}."),
                        color: color));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var shooters = ShootersOf(cell);
                for (var k = 0; k < shooters.Count; k++)
                {
                    var shooter = shooters[k];
                    if (shooter.Ammo % AmmoUnit != 0)
                    {
                        var member = cell.IsTube ? Invariant($" Tube member {k}") : string.Empty;
                        errors.Add(new ValidationError(AmmoNotMultipleOf10,
                            Invariant($"Queue cell (column {cell.Column}, row {cell.Row}){member} {Describe(palette, shooter.Color)} has ammo {shooter.Ammo}, not a multiple of {AmmoUnit}."),
                            color: shooter.Color, column: cell.Column, row: cell.Row));
                    }
                }
            }

            var elementsByColor = new int[palette.Count];
            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Pipe)
                {
                    // Every stage Color is used by the Pipe (D47).
                    foreach (var stage in element.Stages)
                    {
                        if (stage.Color.Value < palette.Count)
                        {
                            elementsByColor[stage.Color.Value]++;
                        }
                    }
                }
                else if (element.Color.HasValue && element.Color.Value.Value < palette.Count)
                {
                    elementsByColor[element.Color.Value.Value]++;
                }
            }

            for (var c = 0; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                if (board.CubeCount(color) == 0 && elementsByColor[c] == 0 && shootersByColor[c] == 0)
                {
                    errors.Add(new ValidationError(UnusedColor,
                        Invariant($"{Describe(palette, color)} has no cubes, no elements and no shooters."), color: color));
                }
            }

            // Each later entry is reported once, against the first entry with the same hex.
            for (var c = 1; c < palette.Count; c++)
            {
                var color = new ColorId(c);
                for (var earlier = 0; earlier < c; earlier++)
                {
                    var first = new ColorId(earlier);
                    if (string.Equals(palette[first].Hex, palette[color].Hex, StringComparison.OrdinalIgnoreCase))
                    {
                        errors.Add(new ValidationError(DuplicatePaletteHex,
                            Invariant($"{Describe(palette, first)} and {Describe(palette, color)} have the same hex {palette[color].Hex}; two Colors must look different."),
                            color: color));
                        break;
                    }
                }
            }

            if (level.TrayCount < MinTrayCount || level.TrayCount > MaxTrayCount)
            {
                errors.Add(new ValidationError(TrayCountOutOfRange,
                    Invariant($"TrayCount is {level.TrayCount}, allowed {MinTrayCount}..{MaxTrayCount}.")));
            }

            if (level.SlotCount < MinSlotCount || level.SlotCount > MaxSlotCount)
            {
                errors.Add(new ValidationError(SlotCountOutOfRange,
                    Invariant($"SlotCount is {level.SlotCount}, allowed {MinSlotCount}..{MaxSlotCount}.")));
            }

            if (level.SlotCount > level.TrayCount)
            {
                errors.Add(new ValidationError(SlotsExceedTrays,
                    Invariant($"SlotCount {level.SlotCount} is greater than TrayCount {level.TrayCount}; Slots must not exceed Trays (D19).")));
            }

            AddElementErrors(level, errors);
            AddKeyAndLockErrors(level, errors);
            AddTubeErrors(level, errors);
            AddDoorErrors(level, errors);
            AddPipeErrors(level, errors);
            AddSnakeErrors(level, errors);
            AddSurpriseErrors(level, errors);
            AddWallErrors(level, errors);
            AddIceErrors(level, errors);
            AddPlankErrors(level, errors);
            AddHammerErrors(level, errors);
            AddLinkErrors(level, errors);
            AddLockLimitErrors(level, errors);
            return errors.AsReadOnly();
        }

        // D63: a group fits the level's Trays and Slots, and some launch order
        // empties the Queue. Links by id; size rules before the deadlock rule.
        private static void AddLinkErrors(LevelData level, List<ValidationError> errors)
        {
            var links = level.Queue.Links;
            var ids = new List<int>(links.Keys);
            ids.Sort();
            foreach (var id in ids)
            {
                var members = links[id];
                var first = members[0];
                if (members.Count > level.TrayCount)
                {
                    errors.Add(new ValidationError(LinkGroupLargerThanTrays,
                        Invariant($"Link {id} has {members.Count} members but the level has {level.TrayCount} Trays; a group needs one Tray per member at once."),
                        column: first.Column, row: first.Row, linkId: id));
                }
            }

            foreach (var id in ids)
            {
                var members = links[id];
                var first = members[0];
                if (members.Count > level.SlotCount)
                {
                    errors.Add(new ValidationError(LinkGroupLargerThanSlots,
                        Invariant($"Link {id} has {members.Count} members but the level has {level.SlotCount} Slots; a group parks whole, so it could never park."),
                        column: first.Column, row: first.Row, linkId: id));
                }
            }

            foreach (var id in QueueRules.FindDeadlockedLinks(level.Queue))
            {
                var members = links[id];
                var first = members[0];
                var cells = new string[members.Count];
                for (var k = 0; k < cells.Length; k++)
                {
                    cells[k] = Invariant($"(column {members[k].Column}, row {members[k].Row})");
                }

                errors.Add(new ValidationError(LinkDeadlock,
                    Invariant($"Link {id} at {string.Join(", ", cells)} can never launch: no launch order brings its members to the front together."),
                    column: first.Column, row: first.Row, linkId: id));
            }
        }

        // Module 29: the stall check follows at most MaxLockCount Locks; every Locked Shooter counts, Tube members included.
        private static void AddLockLimitErrors(LevelData level, List<ValidationError> errors)
        {
            var lockCount = 0;
            var cells = level.Queue.Cells;
            for (var i = 0; i < cells.Count; i++)
            {
                var shooters = ShootersOf(cells[i]);
                for (var k = 0; k < shooters.Count; k++)
                {
                    if (shooters[k].IsLocked)
                    {
                        lockCount++;
                    }
                }

                if (cells[i].IsHammer && cells[i].Shooter.IsLocked)
                {
                    lockCount++;
                }
            }

            if (lockCount > MaxLockCount)
            {
                errors.Add(new ValidationError(TooManyLocks,
                    Invariant($"The queue has {lockCount} locked shooters; a level may have at most {MaxLockCount}.")));
            }
        }

        // D46: Ice covers Cubes and empty Cells only, covers at least one Cube,
        // and can break: Blocks sorted by count (ties by id), the running total
        // starts at the Cubes outside all Ice (Cubes under a Plank included:
        // Hammers open it without any destruction, Module 25) plus every Pipe's capacity (its
        // HitCount, the total over its stages, D47), and
        // each Block that reaches its count adds the Cubes under it. A Block that
        // cannot is reported and adds nothing. Cells off the board are left to
        // ElementOutOfBounds.
        private static void AddIceErrors(LevelData level, List<ValidationError> errors)
        {
            var board = level.Board;
            var elements = level.Elements;
            var ice = new List<BoardElement>();
            foreach (var element in elements)
            {
                if (element.Type == ElementType.Ice)
                {
                    ice.Add(element);
                }
            }

            if (ice.Count == 0)
            {
                return;
            }

            foreach (var block in ice)
            {
                BoardElement under = null;
                Coord underCell = default;
                foreach (var other in elements)
                {
                    // Of two overlapping Ice Blocks only the later one is reported; Ice
                    // and a Plank overlapping are PlankOverElement (D56).
                    if (other.Id == block.Id || (other.Type == ElementType.Ice && other.Id > block.Id) || other.Type == ElementType.Plank)
                    {
                        continue;
                    }

                    foreach (var cell in other.Cells)
                    {
                        if (block.Covers(cell))
                        {
                            under = other;
                            underCell = cell;
                            break;
                        }
                    }

                    if (under != null)
                    {
                        break;
                    }
                }

                if (under != null)
                {
                    errors.Add(new ValidationError(IceOverElement,
                        Invariant($"Element {block.Id} (Ice) covers {underCell} of element {under.Id} ({under.Type}); Ice may cover only cubes and empty cells."),
                        cell: underCell));
                }
            }

            var isCovered = new bool[board.Width, board.Height];
            var cubesUnder = new int[elements.Count];
            foreach (var block in ice)
            {
                foreach (var cell in block.Cells)
                {
                    if (!board.IsInside(cell) || isCovered[cell.X, cell.Y])
                    {
                        continue;
                    }

                    isCovered[cell.X, cell.Y] = true;
                    if (board[cell].HasValue)
                    {
                        cubesUnder[block.Id]++;
                    }
                }
            }

            foreach (var block in ice)
            {
                var hasCube = false;
                foreach (var cell in block.Cells)
                {
                    if (board.IsInside(cell) && board[cell].HasValue)
                    {
                        hasCube = true;
                        break;
                    }
                }

                if (!hasCube)
                {
                    errors.Add(new ValidationError(IceWithoutCubes,
                        Invariant($"Element {block.Id} (Ice) covers no cube; an Ice Block must cover at least one cube."),
                        cell: block.Cells[0]));
                }
            }

            var total = 0;
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board[x, y].HasValue && !isCovered[x, y])
                    {
                        total++;
                    }
                }
            }

            foreach (var element in elements)
            {
                if (element.Type == ElementType.Pipe && element.HitCount > 0)
                {
                    total += element.HitCount;
                }
            }

            ice.Sort((a, b) => a.HitCount != b.HitCount ? a.HitCount.CompareTo(b.HitCount) : a.Id.CompareTo(b.Id));
            foreach (var block in ice)
            {
                if (total < block.HitCount)
                {
                    errors.Add(new ValidationError(IceUnbreakable,
                        Invariant($"Element {block.Id} (Ice) has count {block.HitCount}, but at most {total} cubes can be destroyed before it; it can never break."),
                        cell: block.Cells[0]));
                    continue;
                }

                total += cubesUnder[block.Id];
            }
        }

        // D44: a Snake is a head and a nest at least, each Cell orthogonally next to
        // the one before, never crossing itself. One error per Snake and rule, at
        // the first offending Cell.
        private static void AddSnakeErrors(LevelData level, List<ValidationError> errors)
        {
            foreach (var element in level.Elements)
            {
                if (element.Type != ElementType.Snake)
                {
                    continue;
                }

                var path = element.Cells;
                if (path.Count < 2)
                {
                    errors.Add(new ValidationError(SnakeTooShort,
                        Invariant($"Element {element.Id} (Snake) has {path.Count} cell; a Snake needs a head and a nest, at least 2 cells."),
                        cell: path[0]));
                }

                for (var i = 1; i < path.Count; i++)
                {
                    if (Math.Abs(path[i].X - path[i - 1].X) + Math.Abs(path[i].Y - path[i - 1].Y) != 1)
                    {
                        errors.Add(new ValidationError(SnakePathBroken,
                            Invariant($"Element {element.Id} (Snake) steps from {path[i - 1]} to {path[i]}; each cell must be next to the one before, not diagonal."),
                            cell: path[i]));
                        break;
                    }
                }

                var seen = new HashSet<Coord>();
                for (var i = 0; i < path.Count; i++)
                {
                    if (!seen.Add(path[i]))
                    {
                        errors.Add(new ValidationError(SnakeSelfOverlap,
                            Invariant($"Element {element.Id} (Snake) passes {path[i]} twice; a Snake never crosses itself."),
                            cell: path[i]));
                        break;
                    }
                }
            }
        }

        // D39: the Surprise flag belongs on a Cube; element Cells hold no Cube.
        private static void AddSurpriseErrors(LevelData level, List<ValidationError> errors)
        {
            var board = level.Board;
            if (board.SurpriseCount == 0)
            {
                return;
            }

            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    if (board.IsSurprise(x, y) && !board[x, y].HasValue)
                    {
                        errors.Add(new ValidationError(SurpriseOnEmpty,
                            Invariant($"Cell {new Coord(x, y)} is marked Surprise but holds no cube."),
                            cell: new Coord(x, y)));
                    }
                }
            }
        }

        // D39: a Cube or element is unreachable when every line from every one of
        // its Cells to the four edges meets a Wall Cell. Four prefix scans mark,
        // per Cell and direction, whether a Wall lies between the Cell and that edge.
        private static void AddWallErrors(LevelData level, List<ValidationError> errors)
        {
            var board = level.Board;
            var width = board.Width;
            var height = board.Height;
            var isWall = new bool[width, height];
            var hasWall = false;
            foreach (var element in level.Elements)
            {
                if (element.Type != ElementType.Wall)
                {
                    continue;
                }

                foreach (var cell in element.Cells)
                {
                    if (board.IsInside(cell))
                    {
                        isWall[cell.X, cell.Y] = true;
                        hasWall = true;
                    }
                }
            }

            if (!hasWall)
            {
                return;
            }

            var isEnclosed = new bool[width, height];
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    isEnclosed[x, y] = true;
                }
            }

            for (var y = 0; y < height; y++)
            {
                var seen = false;
                for (var x = 0; x < width; x++)
                {
                    isEnclosed[x, y] &= seen;
                    seen |= isWall[x, y];
                }

                seen = false;
                for (var x = width - 1; x >= 0; x--)
                {
                    isEnclosed[x, y] &= seen;
                    seen |= isWall[x, y];
                }
            }

            for (var x = 0; x < width; x++)
            {
                var seen = false;
                for (var y = 0; y < height; y++)
                {
                    isEnclosed[x, y] &= seen;
                    seen |= isWall[x, y];
                }

                seen = false;
                for (var y = height - 1; y >= 0; y--)
                {
                    isEnclosed[x, y] &= seen;
                    seen |= isWall[x, y];
                }
            }

            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    if (board[x, y].HasValue && isEnclosed[x, y])
                    {
                        errors.Add(new ValidationError(UnreachableBehindWalls,
                            Invariant($"The cube at {new Coord(x, y)} is walled in from all four edges."),
                            color: board[x, y], cell: new Coord(x, y)));
                    }
                }
            }

            foreach (var element in level.Elements)
            {
                // Ice and a Plank are never hit; the Cubes under them are checked one by one above.
                if (element.Type == ElementType.Wall || element.Type == ElementType.Pipe || ElementRules.SharesCellsWithCubes(element.Type))
                {
                    continue;
                }

                // An element wholly off the board is left to ElementOutOfBounds.
                var isReachable = false;
                var isOnBoard = false;
                foreach (var cell in element.Cells)
                {
                    if (!board.IsInside(cell))
                    {
                        continue;
                    }

                    isOnBoard = true;
                    if (!isEnclosed[cell.X, cell.Y])
                    {
                        isReachable = true;
                        break;
                    }
                }

                if (isOnBoard && !isReachable)
                {
                    errors.Add(new ValidationError(UnreachableBehindWalls,
                        Invariant($"Element {element.Id} ({element.Type}) is walled in from all four edges."),
                        cell: element.Cells[0]));
                }
            }
        }

        // D62, D47: a Pipe is a square of 3 to 8 Cells; every stage of a chain has a capacity of at
        // least 1 and a palette Color; every stage Color has Cubes to refill.
        // Several Pipes may share a Color. A one-stage Pipe's Color and capacity
        // are left to ElementColorNotInPalette and ElementHitCountInvalid.
        private static void AddPipeErrors(LevelData level, List<ValidationError> errors)
        {
            var elements = level.Elements;
            foreach (var element in elements)
            {
                if (element.Type == ElementType.Pipe && !ElementRules.IsPipeShape(element.Width, element.Height))
                {
                    errors.Add(new ValidationError(PipeShape,
                        Invariant($"Element {element.Id} (Pipe) is {element.Width}x{element.Height}; a Pipe must be a square of {ElementRules.PipeMinSize} to {ElementRules.PipeMaxSize} Cells."),
                        cell: element.Cells[0]));
                }
            }

            var paletteCount = level.Palette.Count;
            foreach (var element in elements)
            {
                if (!IsChain(element))
                {
                    continue;
                }

                for (var s = 0; s < element.Stages.Count; s++)
                {
                    var stage = element.Stages[s];
                    var isInPalette = stage.Color.Value < paletteCount;
                    if (stage.Capacity < 1 || !isInPalette)
                    {
                        var problem = !isInPalette
                            ? Invariant($"uses {stage.Color}, which is not in the {paletteCount}-entry palette")
                            : Invariant($"has capacity {stage.Capacity}; it must be at least 1");
                        errors.Add(new ValidationError(PipeStageInvalid,
                            Invariant($"Element {element.Id} (Pipe) stage {s} {problem}."),
                            color: isInPalette ? stage.Color : (ColorId?)null, cell: element.Cells[0]));
                    }
                }
            }

            foreach (var element in elements)
            {
                if (element.Type != ElementType.Pipe)
                {
                    continue;
                }

                var reported = new bool[paletteCount];
                foreach (var stage in element.Stages)
                {
                    var c = stage.Color.Value;
                    if (c >= paletteCount || reported[c] || level.Board.CubeCount(stage.Color) > 0)
                    {
                        continue;
                    }

                    reported[c] = true;
                    errors.Add(new ValidationError(PipeWithoutCubes,
                        Invariant($"Element {element.Id} (Pipe) has {Describe(level.Palette, stage.Color)}, which has no cubes on the board to refill."),
                        color: stage.Color, cell: element.Cells[0]));
                }
            }
        }

        // A Pipe with two or more stages, whose stages are checked by PipeStageInvalid (D47).
        private static bool IsChain(BoardElement element) => element.Type == ElementType.Pipe && element.Stages.Count > 1;

        // D37: a Door is a straight line, horizontal or vertical; 1x1 is allowed.
        private static void AddDoorErrors(LevelData level, List<ValidationError> errors)
        {
            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Door && element.Width != 1 && element.Height != 1)
                {
                    errors.Add(new ValidationError(DoorShape,
                        Invariant($"Element {element.Id} (Door) is {element.Width}x{element.Height}; a Door must be 1 cell wide or 1 cell high."),
                        cell: element.Cells[0]));
                }
            }
        }

        // D35: Keys are 1x1, Keys and Locks are equal in number, and a Locked
        // Shooter is neither Hidden nor Linked. A Key free at the start is valid.
        private static void AddKeyAndLockErrors(LevelData level, List<ValidationError> errors)
        {
            var keyCount = 0;
            foreach (var element in level.Elements)
            {
                if (element.Type != ElementType.Key)
                {
                    continue;
                }

                keyCount++;
                if (element.Width != 1 || element.Height != 1)
                {
                    errors.Add(new ValidationError(KeySize,
                        Invariant($"Element {element.Id} (Key) is {element.Width}x{element.Height}; a Key must be 1x1."),
                        cell: element.Cells[0]));
                }
            }

            var cells = level.Queue.Cells;
            var lockCount = 0;
            for (var i = 0; i < cells.Count; i++)
            {
                var shooters = ShootersOf(cells[i]);
                for (var k = 0; k < shooters.Count; k++)
                {
                    if (shooters[k].IsLocked)
                    {
                        lockCount++;
                    }
                }
            }

            if (keyCount != lockCount)
            {
                errors.Add(new ValidationError(KeyLockCountMismatch,
                    Invariant($"The board has {keyCount} keys but the queue has {lockCount} locked shooters; they must be equal.")));
            }

            // A Hammer's flags are HammerFlagsInvalid (D56).
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (!cell.IsHammer && cell.Shooter.IsLocked && cell.Shooter.Hidden)
                {
                    errors.Add(new ValidationError(LockedHidden,
                        Invariant($"Queue cell (column {cell.Column}, row {cell.Row}) is both locked and hidden; a locked shooter cannot be a surprise shooter."),
                        color: cell.Shooter.Color, column: cell.Column, row: cell.Row));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (!cell.IsHammer && cell.Shooter.IsLocked && cell.LinkId.HasValue)
                {
                    errors.Add(new ValidationError(LockedLinked,
                        Invariant($"Queue cell (column {cell.Column}, row {cell.Row}) is locked and in link {cell.LinkId.Value}; a locked shooter cannot be linked."),
                        color: cell.Shooter.Color, column: cell.Column, row: cell.Row, linkId: cell.LinkId));
                }
            }
        }

        // D45: a Tube holds at least 2 Shooters, and neither the cell nor any of
        // its Shooters is linked, Locked or hidden. One error per cell and rule,
        // rules in this order, cells by column then row.
        private static void AddTubeErrors(LevelData level, List<ValidationError> errors)
        {
            var cells = level.Queue.Cells;
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (cell.IsTube && cell.TubeContents.Count < MinTubeSize)
                {
                    errors.Add(new ValidationError(TubeTooShort,
                        Invariant($"Tube at queue cell (column {cell.Column}, row {cell.Row}) holds {cell.TubeContents.Count} Shooter; a Tube needs at least {MinTubeSize}."),
                        color: cell.Shooter.Color, column: cell.Column, row: cell.Row));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                if (cell.IsTube && cell.LinkId.HasValue)
                {
                    errors.Add(new ValidationError(TubeLinked,
                        Invariant($"Tube at queue cell (column {cell.Column}, row {cell.Row}) is in link {cell.LinkId.Value}; a Tube cannot be linked."),
                        color: cell.Shooter.Color, column: cell.Column, row: cell.Row, linkId: cell.LinkId));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var member = IndexOf(cell.TubeContents, isLocked: true);
                if (member >= 0)
                {
                    errors.Add(new ValidationError(TubeLocked,
                        Invariant($"Tube at queue cell (column {cell.Column}, row {cell.Row}) has a locked Shooter (member {member}); a Tube cannot be locked."),
                        color: cell.TubeContents[member].Color, column: cell.Column, row: cell.Row));
                }
            }

            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var member = IndexOf(cell.TubeContents, isLocked: false);
                if (member >= 0)
                {
                    errors.Add(new ValidationError(TubeHidden,
                        Invariant($"Tube at queue cell (column {cell.Column}, row {cell.Row}) has a hidden Shooter (member {member}); a Tube cannot hold surprise shooters."),
                        color: cell.TubeContents[member].Color, column: cell.Column, row: cell.Row));
                }
            }
        }

        // The first member that is Locked (isLocked) or Hidden (otherwise), or -1.
        private static int IndexOf(IReadOnlyList<ShooterDef> tube, bool isLocked)
        {
            for (var k = 0; k < tube.Count; k++)
            {
                if (isLocked ? tube[k].IsLocked : tube[k].Hidden)
                {
                    return k;
                }
            }

            return -1;
        }

        // The Shooters of a cell: a Tube's members in order, or the one Shooter.
        // Hammers are not Shooters (D56): they carry no Ammo and their Color 0 is
        // a placeholder, so they never count for I1, I1a, Locks or a used Color.
        private static IReadOnlyList<ShooterDef> ShootersOf(QueueCell cell)
        {
            if (!cell.IsTube)
            {
                return cell.IsHammer ? Array.Empty<ShooterDef>() : new[] { cell.Shooter };
            }

            var tube = cell.TubeContents;
            var hasHammer = false;
            for (var k = 0; k < tube.Count; k++)
            {
                hasHammer |= tube[k].IsHammer;
            }

            if (!hasHammer)
            {
                return tube;
            }

            var shooters = new List<ShooterDef>(tube.Count);
            for (var k = 0; k < tube.Count; k++)
            {
                if (!tube[k].IsHammer)
                {
                    shooters.Add(tube[k]);
                }
            }

            return shooters;
        }

        // D56: at most one Plank; it covers Cubes and empty Cells only, never an
        // element or Ice, and at least one Cube. One error per Plank and rule.
        private static void AddPlankErrors(LevelData level, List<ValidationError> errors)
        {
            var board = level.Board;
            var elements = level.Elements;
            var plankCount = 0;
            foreach (var plank in elements)
            {
                if (plank.Type != ElementType.Plank)
                {
                    continue;
                }

                plankCount++;
                if (plankCount > MaxPlankCount)
                {
                    errors.Add(new ValidationError(TooManyPlanks,
                        Invariant($"Element {plank.Id} (Plank) is Plank number {plankCount}; a level has at most {MaxPlankCount}."),
                        cell: plank.Cells[0]));
                }

                BoardElement under = null;
                Coord underCell = default;
                foreach (var other in elements)
                {
                    // Two Planks are TooManyPlanks, not an overlap.
                    if (other.Id == plank.Id || other.Type == ElementType.Plank)
                    {
                        continue;
                    }

                    foreach (var cell in other.Cells)
                    {
                        if (plank.Covers(cell))
                        {
                            under = other;
                            underCell = cell;
                            break;
                        }
                    }

                    if (under != null)
                    {
                        break;
                    }
                }

                if (under != null)
                {
                    errors.Add(new ValidationError(PlankOverElement,
                        Invariant($"Element {plank.Id} (Plank) covers {underCell} of element {under.Id} ({under.Type}); a Plank may cover only cubes and empty cells."),
                        cell: underCell));
                }

                var hasCube = false;
                foreach (var cell in plank.Cells)
                {
                    if (board.IsInside(cell) && board[cell].HasValue)
                    {
                        hasCube = true;
                        break;
                    }
                }

                if (!hasCube)
                {
                    errors.Add(new ValidationError(PlankWithoutCubes,
                        Invariant($"Element {plank.Id} (Plank) covers no cube; a Plank must cover at least one cube."),
                        cell: plank.Cells[0]));
                }
            }
        }

        // D56: the Hammers in the Queue equal the Plank's count (0 without a
        // Plank); a Hammer is never Hidden, Locked, Linked or in a Tube. One
        // HammerFlagsInvalid per cell, cells by column then row.
        private static void AddHammerErrors(LevelData level, List<ValidationError> errors)
        {
            var plankCount = 0;
            var hasPlank = false;
            foreach (var element in level.Elements)
            {
                if (element.Type == ElementType.Plank && !hasPlank)
                {
                    hasPlank = true;
                    plankCount = element.HitCount;
                }
            }

            var cells = level.Queue.Cells;
            var hammerCount = 0;
            for (var i = 0; i < cells.Count; i++)
            {
                var cell = cells[i];
                var isInTube = false;
                var tube = cell.TubeContents;
                for (var k = 0; k < tube.Count; k++)
                {
                    isInTube |= tube[k].IsHammer;
                }

                if (!cell.IsHammer && !isInTube)
                {
                    continue;
                }

                hammerCount++;
                string flag = null;
                if (isInTube)
                {
                    flag = "is in a Tube";
                }
                else if (cell.Shooter.Hidden)
                {
                    flag = "is hidden";
                }
                else if (cell.Shooter.IsLocked)
                {
                    flag = "is locked";
                }
                else if (cell.LinkId.HasValue)
                {
                    flag = Invariant($"is in link {cell.LinkId.Value}");
                }

                if (flag != null)
                {
                    errors.Add(new ValidationError(HammerFlagsInvalid,
                        Invariant($"The Hammer at queue cell (column {cell.Column}, row {cell.Row}) {flag}; a Hammer is never hidden, locked, linked or in a Tube."),
                        column: cell.Column, row: cell.Row, linkId: cell.LinkId));
                }
            }

            if (hammerCount != plankCount || (hammerCount > 0 && !hasPlank))
            {
                var plank = hasPlank ? Invariant($"the Plank's count is {plankCount}") : "there is no Plank";
                errors.Add(new ValidationError(HammerCountMismatch,
                    Invariant($"The queue has {hammerCount} Hammers but {plank}; they must be equal.")));
            }
        }

        // Element rules in code order, each element by id; one error per element and rule.
        private static void AddElementErrors(LevelData level, List<ValidationError> errors)
        {
            var board = level.Board;
            var elements = level.Elements;
            foreach (var element in elements)
            {
                foreach (var cell in element.Cells)
                {
                    if (!board.IsInside(cell))
                    {
                        errors.Add(new ValidationError(ElementOutOfBounds,
                            Invariant($"Element {element.Id} ({element.Type}) covers {cell}, outside the {board.Width}x{board.Height} board."),
                            cell: cell));
                        break;
                    }
                }
            }

            var owner = new int[board.Width, board.Height];
            for (var y = 0; y < board.Height; y++)
            {
                for (var x = 0; x < board.Width; x++)
                {
                    owner[x, y] = -1;
                }
            }

            foreach (var element in elements)
            {
                // Ice lies over the Cube grid and takes no Cell; elements under it are IceOverElement (D46).
                if (ElementRules.SharesCellsWithCubes(element.Type))
                {
                    continue;
                }

                string overlap = null;
                Coord overlapCell = default;
                foreach (var cell in element.Cells)
                {
                    if (!board.IsInside(cell))
                    {
                        continue;
                    }

                    if (overlap == null && board[cell].HasValue)
                    {
                        overlap = "a cube";
                        overlapCell = cell;
                    }
                    // A Snake passing its own Cell again is SnakeSelfOverlap, not an overlap.
                    else if (overlap == null && owner[cell.X, cell.Y] >= 0 && owner[cell.X, cell.Y] != element.Id)
                    {
                        overlap = Invariant($"element {owner[cell.X, cell.Y]}");
                        overlapCell = cell;
                    }

                    if (owner[cell.X, cell.Y] < 0)
                    {
                        owner[cell.X, cell.Y] = element.Id;
                    }
                }

                if (overlap != null)
                {
                    errors.Add(new ValidationError(ElementOverlap,
                        Invariant($"Element {element.Id} ({element.Type}) shares {overlapCell} with {overlap}."),
                        cell: overlapCell));
                }
            }

            // Types without a Color (Keys, Walls) are not checked for one; a chain's
            // stages are checked by PipeStageInvalid, so each fault is reported once.
            foreach (var element in elements)
            {
                if (!ElementRules.HasColor(element.Type) || IsChain(element))
                {
                    continue;
                }

                if (!element.Color.HasValue)
                {
                    errors.Add(new ValidationError(ElementColorNotInPalette,
                        Invariant($"Element {element.Id} ({element.Type}) has no color; it needs a palette color."),
                        cell: element.Cells[0]));
                }
                else if (element.Color.Value.Value >= level.Palette.Count)
                {
                    errors.Add(new ValidationError(ElementColorNotInPalette,
                        Invariant($"Element {element.Id} ({element.Type}) uses {element.Color.Value}, which is not in the {level.Palette.Count}-entry palette."),
                        cell: element.Cells[0]));
                }
            }

            foreach (var element in elements)
            {
                // A Snake's hits are its path length, never stored (D44).
                if (ElementRules.HasStoredHitCount(element.Type) && !IsChain(element) && element.HitCount < 1)
                {
                    errors.Add(new ValidationError(ElementHitCountInvalid,
                        Invariant($"Element {element.Id} ({element.Type}) has hit count {element.HitCount}; it must be at least 1."),
                        cell: element.Cells[0]));
                }
            }
        }

        private static string Describe(Palette palette, ColorId color) => $"Color '{palette[color].Name}' ({color})";
    }
}
