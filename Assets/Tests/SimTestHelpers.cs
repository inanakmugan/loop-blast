using System;
using System.Collections.Generic;
using System.Globalization;
using LoopBlast.Core;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Fixtures, a runner and scripted policies for the simulation tests. Levels
    /// are written as text: board rows with one symbol per cell ('.' empty), and
    /// one string per Queue column such as "A10 ?B20 !A10" ('?' marks hidden,
    /// '!' marks Locked).
    /// The palette is made from the symbols used, in alphabetical order.
    /// </summary>
    public static class SimTestHelpers
    {
        /// <summary>Chooses the inputs for the tick about to be processed.</summary>
        public delegate IReadOnlyList<SimInput> Policy(SimState state);

        private static readonly IReadOnlyList<SimInput> NoInputs = Array.AsReadOnly(new SimInput[0]);

        /// <summary>Never taps.</summary>
        public static readonly Policy Idle = state => NoInputs;

        /// <summary>
        /// At most one tap per tick, only when a Tray is free: relaunch the
        /// lowest relaunchable Slot, else launch the leftmost launchable front
        /// group that fits on the free Trays. Delegates to the solver's
        /// <see cref="FrontFirstPolicy"/> so the two never drift.
        /// </summary>
        public static readonly Policy GreedyFront = new FrontFirstPolicy().Decide;

        /// <summary>The default configuration.</summary>
        public static SimConfigData Config => SimConfigData.Default;

        /// <summary>Ticks a follower trails its leader by at normal speed: TrayGapUnits / UnitsPerTick.</summary>
        public static int GapTicks => Config.TrayGapUnits / LapGeometry.UnitsPerTick;

        /// <summary>A copy of the default configuration with some values replaced.</summary>
        public static SimConfigData ConfigWith(
            double? lapDurationSeconds = null,
            double? finaleSpeedMultiplier = null,
            double? parkDelaySeconds = null,
            FinaleTriggerRule? finaleTrigger = null,
            double? cornerWeightCells = null,
            double? gateWeightCells = null,
            int? trayGapUnits = null,
            double? stallCheckLaps = null,
            double? keyFlightSeconds = null,
            double? hammerFlightSeconds = null)
        {
            var d = SimConfigData.Default;
            return new SimConfigData(
                d.TicksPerSecond,
                lapDurationSeconds ?? d.LapDurationSeconds,
                finaleSpeedMultiplier ?? d.FinaleSpeedMultiplier,
                parkDelaySeconds ?? d.ParkDelaySeconds,
                d.TrayCount,
                d.SlotCount,
                finaleTrigger ?? d.FinaleTrigger,
                cornerWeightCells ?? d.CornerWeightCells,
                gateWeightCells ?? d.GateWeightCells,
                trayGapUnits ?? d.TrayGapUnits,
                stallCheckLaps ?? d.StallCheckLaps,
                keyFlightSeconds ?? d.KeyFlightSeconds,
                hammerFlightSeconds ?? d.HammerFlightSeconds);
        }

        /// <summary>Joins the Shooters of a Tube token in a queue column string, e.g. "A10+B20" (Module 18).</summary>
        public const char TubeSeparator = '+';

        /// <summary>A queue column token that is a Hammer (D56), e.g. "A10 # B10" (Module 25).</summary>
        public const string HammerToken = "#";

        private const char HammerSymbol = '#';

        /// <summary>
        /// Builds a level from text. Each link is a list of (column, row) cells;
        /// link ids are the list positions. Core constructors validate structure.
        /// A token such as "A10+B20+A10" is a Tube, its first member shown.
        /// Slots default to the Tray count, so a fixture with few Trays stays
        /// valid under SlotsExceedTrays (D19); every fixture below does the same.
        /// </summary>
        public static LevelData Level(
            string[] rows,
            string[] queueColumns,
            int trays = 5,
            int? slots = null,
            params (int Column, int Row)[][] links)
        {
            var symbols = new SortedSet<char>();
            foreach (var row in rows)
            {
                foreach (var c in row)
                {
                    if (c != Board.EmptySymbol)
                    {
                        symbols.Add(c);
                    }
                }
            }

            var parsed = new List<(int Column, int Row, char Symbol, int Ammo, bool Hidden, bool Locked)>();
            var tubes = new Dictionary<(int, int), List<(char Symbol, int Ammo)>>();
            for (var column = 0; column < queueColumns.Length; column++)
            {
                var tokens = queueColumns[column].Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                for (var row = 0; row < tokens.Length; row++)
                {
                    var token = tokens[row];
                    if (token == HammerToken)
                    {
                        // A Hammer (D56): no Color, no Ammo.
                        parsed.Add((column, row, HammerSymbol, 0, false, false));
                        continue;
                    }

                    var members = token.Split(TubeSeparator);
                    if (members.Length > 1)
                    {
                        // A Tube (D41): "A10+B20", the first member shown; never hidden or Locked.
                        var tube = new List<(char, int)>();
                        foreach (var member in members)
                        {
                            symbols.Add(member[0]);
                            tube.Add((member[0], int.Parse(member.Substring(1))));
                        }

                        tubes.Add((column, row), tube);
                        token = members[0];
                    }
                    var isHidden = token[0] == '?';
                    var isLocked = token[0] == '!';
                    if (isHidden || isLocked)
                    {
                        token = token.Substring(1);
                    }

                    symbols.Add(token[0]);
                    parsed.Add((column, row, token[0], int.Parse(token.Substring(1)), isHidden, isLocked));
                }
            }

            var entries = new List<PaletteEntry>();
            foreach (var symbol in symbols)
            {
                // A distinct grey per entry: the validator rejects two Colors with one hex (DuplicatePaletteHex).
                entries.Add(new PaletteEntry(new ColorId(entries.Count), "color_" + symbol, symbol,
                    string.Format(CultureInfo.InvariantCulture, "#8080{0:X2}", entries.Count)));
            }

            var palette = new Palette(entries);
            var linkOf = new Dictionary<(int, int), int>();
            for (var id = 0; id < links.Length; id++)
            {
                foreach (var member in links[id])
                {
                    linkOf[member] = id;
                }
            }

            var cells = new List<QueueCell>();
            foreach (var p in parsed)
            {
                int? linkId = linkOf.TryGetValue((p.Column, p.Row), out var found) ? found : (int?)null;
                if (p.Symbol == HammerSymbol)
                {
                    cells.Add(new QueueCell(p.Column, p.Row, ShooterDef.Hammer(), linkId));
                    continue;
                }

                palette.TryGetBySymbol(p.Symbol, out var entry);
                if (tubes.TryGetValue((p.Column, p.Row), out var tube))
                {
                    var defs = new List<ShooterDef>();
                    foreach (var member in tube)
                    {
                        palette.TryGetBySymbol(member.Symbol, out var memberEntry);
                        defs.Add(new ShooterDef(memberEntry.Id, member.Ammo, false));
                    }

                    cells.Add(new QueueCell(p.Column, p.Row, defs, linkId));
                    continue;
                }

                cells.Add(new QueueCell(p.Column, p.Row, new ShooterDef(entry.Id, p.Ammo, p.Hidden, p.Locked), linkId));
            }

            return new LevelData(
                "sim_test",
                "Sim Test",
                palette,
                Board.FromRows(rows, palette),
                new QueueLayout(Math.Max(1, queueColumns.Length), cells),
                trays,
                slots ?? trays);
        }

        /// <summary>The Level 1 reference data from Resources/Levels/level_001.json.</summary>
        public static LevelData Level001() => LevelMapper.ToModel(LevelJson.Read(Level001Json()));

        /// <summary>The raw JSON text of Level 1, for serialization tests.</summary>
        public static string Level001Json() => LevelJsonText("level_001");

        /// <summary>The link test level from Resources/Levels/dev_links.json (vertical and diagonal pairs, D20).</summary>
        public static LevelData DevLinks() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_links")));

        /// <summary>The Module 10 Hard Pixel test level, Resources/Levels/dev_hard.json.</summary>
        public static LevelData DevHard() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_hard")));

        /// <summary>The Module 12 Key and Lock test level, Resources/Levels/dev_keys.json.</summary>
        public static LevelData DevKeys() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_keys")));

        /// <summary>The Module 13 Door test level, Resources/Levels/dev_doors.json.</summary>
        public static LevelData DevDoors() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_doors")));

        /// <summary>The Module 14 Pipe test level, Resources/Levels/dev_pipes.json.</summary>
        public static LevelData DevPipes() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_pipes")));

        /// <summary>The Module 15 Surprise Pixel test level, Resources/Levels/dev_surprise.json.</summary>
        public static LevelData DevSurprise() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_surprise")));

        /// <summary>The Module 15 Wall test level, Resources/Levels/dev_walls.json.</summary>
        public static LevelData DevWalls() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_walls")));

        /// <summary>The Module 17 Snake test level, Resources/Levels/dev_snake.json.</summary>
        public static LevelData DevSnake() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_snake")));

        /// <summary>The Module 18 Shooter Tube test level, Resources/Levels/dev_tube.json.</summary>
        public static LevelData DevTube() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_tube")));

        /// <summary>The Module 19 Ice Block test level, Resources/Levels/dev_ice.json.</summary>
        public static LevelData DevIce() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_ice")));

        /// <summary>The Module 20 Pipe colour chain test level, Resources/Levels/dev_pipe_chain.json.</summary>
        public static LevelData DevPipeChain() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_pipe_chain")));

        /// <summary>The Module 24 WebGL performance level, Resources/Levels/dev_perf.json.</summary>
        public static LevelData DevPerf() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_perf")));

        /// <summary>A Snake along <paramref name="path"/>, head first, nest last (D44).</summary>
        public static BoardElement Snake(int id, ColorId color, params (int X, int Y)[] path)
        {
            var cells = new Coord[path.Length];
            for (var i = 0; i < path.Length; i++)
            {
                cells[i] = new Coord(path[i].X, path[i].Y);
            }

            return BoardElement.Snake(id, color, cells);
        }

        /// <summary>A Wall covering (x, y, width, height) (D39).</summary>
        public static BoardElement Wall(int id, int x, int y, int width = 1, int height = 1) =>
            new BoardElement(id, ElementType.Wall, null, x, y, width, height, 0);

        /// <summary><paramref name="level"/> with exactly the Surprise Cells <paramref name="cells"/>; everything else unchanged.</summary>
        public static LevelData WithSurprise(LevelData level, params Coord[] cells) =>
            new LevelData(level.Id, level.Name, level.Palette, level.Board.WithSurprise(cells), level.Queue, level.TrayCount, level.SlotCount, level.Elements);

        /// <summary>A 3x3 Pipe with (x, y) as its top-left corner and <paramref name="capacity"/> (D38).</summary>
        public static BoardElement Pipe(int id, ColorId color, int x, int y, int capacity) =>
            new BoardElement(id, ElementType.Pipe, color, x, y, ElementRules.PipeSize, ElementRules.PipeSize, capacity);

        /// <summary>A 3x3 Pipe chain with (x, y) as its top-left corner and <paramref name="stages"/> in order (D47).</summary>
        public static BoardElement PipeChain(int id, int x, int y, params (ColorId Color, int Capacity)[] stages)
        {
            var list = new PipeStage[stages.Length];
            for (var i = 0; i < list.Length; i++)
            {
                list[i] = new PipeStage(stages[i].Color, stages[i].Capacity);
            }

            return BoardElement.Pipe(id, x, y, ElementRules.PipeSize, ElementRules.PipeSize, list);
        }

        /// <summary>A Door covering (x, y, width, height) with its housing at the left or top end when <paramref name="housingAtStart"/>.</summary>
        public static BoardElement Door(int id, ColorId color, int x, int y, int width, int height, int hitCount, bool housingAtStart) =>
            new BoardElement(id, ElementType.Door, color, x, y, width, height, hitCount, housingAtStart);

        /// <summary>A Plank covering (x, y, width, height) with <paramref name="count"/> (D56).</summary>
        public static BoardElement Plank(int id, int x, int y, int width, int height, int count) =>
            new BoardElement(id, ElementType.Plank, null, x, y, width, height, count);

        /// <summary>The Plank and Hammer test level from Resources/Levels/dev_planks.json (Module 25).</summary>
        public static LevelData DevPlanks() => LevelMapper.ToModel(LevelJson.Read(LevelJsonText("dev_planks")));

        /// <summary>An Ice Block covering (x, y, width, height) with <paramref name="count"/> (D42).</summary>
        public static BoardElement Ice(int id, int x, int y, int width, int height, int count) =>
            new BoardElement(id, ElementType.Ice, null, x, y, width, height, count);

        /// <summary>A 1x1 Key at (x, y).</summary>
        public static BoardElement Key(int id, int x, int y) => new BoardElement(id, ElementType.Key, null, x, y, 1, 1, 0);

        /// <summary>A Hard Pixel covering (x, y, width, height).</summary>
        public static BoardElement HardPixel(int id, ColorId color, int x, int y, int width, int height, int hitCount) =>
            new BoardElement(id, ElementType.HardPixel, color, x, y, width, height, hitCount);

        /// <summary><paramref name="level"/> with <paramref name="elements"/> as its Board Elements; everything else unchanged.</summary>
        public static LevelData WithElements(LevelData level, params BoardElement[] elements) =>
            new LevelData(level.Id, level.Name, level.Palette, level.Board, level.Queue, level.TrayCount, level.SlotCount, elements);

        private static string LevelJsonText(string name)
        {
            var asset = Resources.Load<TextAsset>("Levels/" + name);
            Assert.IsNotNull(asset, $"Resources/Levels/{name}.json not found.");
            return asset.text;
        }

        /// <summary>The ColorId a level gave to a board or queue symbol.</summary>
        public static ColorId ColorOf(LevelData level, char symbol)
        {
            Assert.IsTrue(level.Palette.TryGetBySymbol(symbol, out var entry), $"Symbol '{symbol}' is not in the palette.");
            return entry.Id;
        }

        /// <summary>5x2 board of A (10 Cubes); Queue column 0: A10.</summary>
        public static LevelData TinyLevel(int trays = 5, int? slots = null) => Level(
            new[] { "AAAAA", "AAAAA" },
            new[] { "A10" },
            trays,
            slots);

        /// <summary>10x4 board, top two rows A and bottom two rows B (20 each); columns A10 B10 and B10 A10. Neither color is hidden.</summary>
        public static LevelData TwoColorLevel(int trays = 5, int? slots = null) => Level(
            new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
            new[] { "A10 B10", "B10 A10" },
            trays,
            slots);

        /// <summary>
        /// 12x5 board: a ring of A (30) around a 10x3 block of B (30), so B is
        /// hidden from every edge until A is cleared. Queue column 0:
        /// B10 B20 A10 A10 A10. One Tray and one Slot by default.
        /// </summary>
        public static LevelData RingLevel(int trays = 1, int? slots = null) => Level(
            new[]
            {
                "AAAAAAAAAAAA",
                "ABBBBBBBBBBA",
                "ABBBBBBBBBBA",
                "ABBBBBBBBBBA",
                "AAAAAAAAAAAA"
            },
            new[] { "B10 B20 A10 A10 A10" },
            trays,
            slots);

        /// <summary>
        /// 3x10 board, every row "BAB": a column of A (10) between two columns of
        /// B (20). A is reachable only from the bottom and top of column 1, so an
        /// A10 Shooter hits twice per lap and parks with 8. Columns: A10 and B20.
        /// The lap is 100 units per cell at defaults.
        /// </summary>
        public static LevelData ColumnLevel(int trays = 5, int? slots = null) => Level(
            Repeat("BAB", 10),
            new[] { "A10", "B20" },
            trays,
            slots);

        /// <summary>
        /// 4x10 board, every row "BAAB": A (20) in the middle two columns, B (20)
        /// outside. An A10 Shooter alone hits four times per lap. Columns:
        /// A10 B10 and A10 B10; pass linked = true to link the two front A10s.
        /// </summary>
        public static LevelData PairLevel(int trays = 5, int? slots = null, bool linked = false) => linked
            ? Level(Repeat("BAAB", 10), new[] { "A10 B10", "A10 B10" }, trays, slots, new[] { (0, 0), (1, 0) })
            : Level(Repeat("BAAB", 10), new[] { "A10 B10", "A10 B10" }, trays, slots);

        private static string[] Repeat(string row, int count)
        {
            var rows = new string[count];
            for (var i = 0; i < count; i++)
            {
                rows[i] = row;
            }

            return rows;
        }

        /// <summary>A policy that replays recorded inputs per tick and is idle otherwise.</summary>
        public static Policy Replay(IReadOnlyList<IReadOnlyList<SimInput>> log) =>
            state => state.Tick < log.Count ? log[state.Tick] : NoInputs;

        /// <summary>A policy that taps the given inputs at the given ticks and is idle otherwise.</summary>
        public static Policy At(params (int Tick, SimInput Input)[] taps) => state =>
        {
            var inputs = new List<SimInput>();
            foreach (var tap in taps)
            {
                if (tap.Tick == state.Tick)
                {
                    inputs.Add(tap.Input);
                }
            }

            return inputs;
        };

        /// <summary>
        /// Steps until Won, Lost or maxTicks steps. Events include
        /// <see cref="Sim.InitialEvents"/> first; inputs are recorded per tick.
        /// </summary>
        public static RunResult Run(Sim sim, Policy policy, int maxTicks)
        {
            var result = new RunResult();
            result.Events.AddRange(sim.InitialEvents);
            for (var i = 0; i < maxTicks; i++)
            {
                if (sim.State.Phase == SimPhase.Won || sim.State.Phase == SimPhase.Lost)
                {
                    break;
                }

                var inputs = new List<SimInput>(policy(sim.State));
                result.Inputs.Add(inputs);
                result.Events.AddRange(sim.Step(inputs));
            }

            return result;
        }

        /// <summary>Steps <paramref name="ticks"/> times with no input; returns all events.</summary>
        public static List<SimEvent> StepIdle(Sim sim, int ticks)
        {
            var events = new List<SimEvent>();
            for (var i = 0; i < ticks; i++)
            {
                events.AddRange(sim.Step(null));
            }

            return events;
        }

        /// <summary>Steps once with the given inputs; returns a copy of the events.</summary>
        public static List<SimEvent> StepWith(Sim sim, params SimInput[] inputs) => new List<SimEvent>(sim.Step(inputs));

        /// <summary>Steps with no input until <paramref name="until"/> holds or maxTicks; returns all events.</summary>
        public static List<SimEvent> StepUntil(Sim sim, Func<SimState, bool> until, int maxTicks)
        {
            var events = new List<SimEvent>();
            for (var i = 0; i < maxTicks && !until(sim.State); i++)
            {
                events.AddRange(sim.Step(null));
            }

            Assert.IsTrue(until(sim.State), $"Condition not reached within {maxTicks} ticks.");
            return events;
        }

        /// <summary>Events of one type, in order.</summary>
        public static List<T> OfType<T>(IEnumerable<SimEvent> events) where T : SimEvent
        {
            var list = new List<T>();
            foreach (var e in events)
            {
                if (e is T typed)
                {
                    list.Add(typed);
                }
            }

            return list;
        }

        /// <summary>What a <see cref="Run"/> produced.</summary>
        public sealed class RunResult
        {
            public List<SimEvent> Events { get; } = new List<SimEvent>();

            public List<IReadOnlyList<SimInput>> Inputs { get; } = new List<IReadOnlyList<SimInput>>();

            public int Ticks => Inputs.Count;
        }
    }
}
