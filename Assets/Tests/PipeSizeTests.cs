using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Pipes of any square size from 3 to 8 Cells (D62, Module 28): validator, refill and break, exposure, stall check, nearest Pipe.</summary>
    public sealed class PipeSizeTests
    {
        private const int MaxTicks = 20000;

        // A 10 x 11 Board: the Pipe of A (capacity 10) at the top-left, ten A Cubes on the bottom row. Columns A10 A10.
        private static LevelData PipeOfShape(int width, int height)
        {
            var rows = new string[11];
            for (var y = 0; y < 10; y++)
            {
                rows[y] = "..........";
            }

            rows[10] = "AAAAAAAAAA";
            var cubes = Level(rows, new[] { "A10", "A10" });
            return WithElements(cubes, new BoardElement(0, ElementType.Pipe, ColorOf(cubes, 'A'), 0, 0, width, height, 10));
        }

        // D62: every square from 3 to 8 Cells is a valid Pipe.
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        public void Validate_SquarePipe3To8_NoErrors(int side)
        {
            CollectionAssert.IsEmpty(LevelValidator.Validate(PipeOfShape(side, side)));
        }

        // D62: sides of 2 and 9 and rectangles are rejected with PipeShape, naming the shape.
        [TestCase(2, 2)]
        [TestCase(9, 9)]
        [TestCase(3, 4)]
        [TestCase(6, 5)]
        public void Validate_PipeNotASquareOf3To8_ReportsPipeShape(int width, int height)
        {
            var errors = LevelValidator.Validate(PipeOfShape(width, height));

            var shape = new List<ValidationError>();
            foreach (var error in errors)
            {
                if (error.Code == LevelValidator.PipeShape)
                {
                    shape.Add(error);
                }
            }

            Assert.AreEqual(1, shape.Count);
            StringAssert.Contains($"{width}x{height}", shape[0].Message);
            StringAssert.Contains("3 to 8", shape[0].Message);
        }

        // An N x N Pipe of A with capacity 9 at the top, one A Cube in the row below it at (0, N). Column A10.
        private static LevelData LoneBigPipe(int side)
        {
            var rows = new string[side + 1];
            for (var y = 0; y < side; y++)
            {
                rows[y] = new string('.', side);
            }

            rows[side] = "A" + new string('.', side - 1);
            var cubes = Level(rows, new[] { "A10" });
            return WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 0, 0, 9, side));
        }

        // D38 with D62: a 6x6 and an 8x8 Pipe refill and break like a 3x3; the level is won only after the Pipe is gone.
        [TestCase(6)]
        [TestCase(8)]
        public void Run_BigPipe_RefillsNineTimesBreaksThenWon(int side)
        {
            var level = LoneBigPipe(side);
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);

            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            var refills = OfType<CubeRefilled>(result.Events);
            Assert.AreEqual(9, refills.Count);
            foreach (var refill in refills)
            {
                Assert.AreEqual(new Coord(0, side), refill.Cell);
            }

            var removed = OfType<ElementRemoved>(result.Events);
            Assert.AreEqual(1, removed.Count);
            Assert.Less(result.Events.IndexOf(removed[0]), result.Events.IndexOf(OfType<Won>(result.Events)[0]));
            Assert.AreEqual(HitDemand.Total(level), OfType<CubeDestroyed>(result.Events).Count);
        }

        // Pipe 0 (3x3 of A at (6, 0), centre (7, 1)), Pipe 1 (4x4 of A at (0, 0), true centre (1.5, 1.5)) and an A Cube at (4, 1).
        private static LevelData EvenAndOddPipes()
        {
            var cubes = Level(new[] { ".........", "....A....", ".........", "........." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            return WithElements(cubes, Pipe(0, a, 6, 0, 4), Pipe(1, a, 0, 0, 5, 4));
        }

        // Module 28 plan answer E: an even-sided Pipe is measured from its true centre in doubled coordinates.
        // From (4, 1) both centre Cells were 3 Cells away (a tie to the lower id, Pipe 0); the true centre of the
        // 4x4 is nearer (2.5 against 3 squared-distance units of 9), so Pipe 1 refills.
        [Test]
        public void NearestLivePipe_EvenSidedPipe_MeasuredFromItsTrueCentre()
        {
            var level = EvenAndOddPipes();
            var board = new BoardView(level.Board, level.Elements);

            Assert.AreEqual(1, board.NearestLivePipe(ColorOf(level, 'A'), new Coord(4, 1)));
            Assert.AreEqual(0, OldNearest(level.Elements, new Coord(4, 1)), "the centre-Cell rule picked Pipe 0");
        }

        // Odd-sided Pipes give the same Pipe as the centre-Cell rule before Module 28, for every Cell of the Board.
        [Test]
        public void NearestLivePipe_OddSidedPipes_SameAsTheCentreCellRule()
        {
            var cubes = Level(new[] { "..........", "..........", "..........", "..........", "..........", "..........", "..........", ".........A" }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Pipe(0, a, 0, 0, 3), Pipe(1, a, 5, 0, 3, 5), Pipe(2, a, 3, 5, 3));
            var board = new BoardView(level.Board, level.Elements);

            for (var y = 0; y < level.Board.Height; y++)
            {
                for (var x = 0; x < level.Board.Width; x++)
                {
                    var cell = new Coord(x, y);
                    Assert.AreEqual(OldNearest(level.Elements, cell), board.NearestLivePipe(a, cell), $"cell {cell}");
                }
            }
        }

        // Every shipped level refills from the same Pipe as before Module 28, so its Solver result is unchanged:
        // for every Cell and every Pipe Colour, the doubled-coordinate rule agrees with the centre-Cell rule.
        [Test]
        public void NearestLivePipe_EveryLevelInResources_SameAsTheCentreCellRule()
        {
            var folder = LevelsFolder();
            var files = System.IO.Directory.GetFiles(folder, "*.json");
            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                var level = Serialization.LevelMapper.ToModel(Serialization.LevelJson.Read(System.IO.File.ReadAllText(file)));
                var board = new BoardView(level.Board, level.Elements);
                for (var c = 0; c < level.Palette.Count; c++)
                {
                    var color = new ColorId(c);
                    var pipes = new List<BoardElement>();
                    foreach (var id in board.LivePipesOf(color))
                    {
                        pipes.Add(level.Elements[id]);
                    }

                    for (var y = 0; y < level.Board.Height; y++)
                    {
                        for (var x = 0; x < level.Board.Width; x++)
                        {
                            var cell = new Coord(x, y);
                            Assert.AreEqual(OldNearest(pipes, cell), board.NearestLivePipe(color, cell), $"{file} {color} {cell}");
                        }
                    }
                }
            }
        }

        // A 9 x 10 Board: an 8x8 Pipe of A (capacity 4) in the top-right corner, B down column 0, A in rows 8 and 9.
        private static LevelData CornerPipe()
        {
            var cubes = Level(
                new[] { "B........", "B........", "B........", "B........", "B........", "B........", "B........", "B........", "BAAAAAAAA", "BAAAAAAAA" },
                new[] { "A10", "A10", "B10" });
            return WithElements(cubes, Pipe(0, ColorOf(cubes, 'A'), 1, 0, 4, 8));
        }

        // D62: an 8x8 Pipe blocks the top rays over its 8 columns and the right rays over its 8 rows; its Cells never
        // count as Cells of a Colour, and the Cubes behind it are exposed from the far edges.
        [Test]
        public void ExposureAndStaticMetrics_EightByEightPipe_BlocksItsLinesOnly()
        {
            var level = CornerPipe();
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');

            var exposure = ExposureMap.Compute(new BoardView(level.Board, level.Elements));
            var metrics = StaticMetrics.Compute(level);

            CollectionAssert.AreEquivalent(new[] { a, b }, exposure.ExposedColors);
            Assert.AreEqual(9, metrics.Colors[a.Value].ExposedAtStart, "row 9 from the bottom and (8, 8) from the right");
            Assert.AreEqual(16, metrics.Colors[a.Value].CubeCount, "the 64 Pipe Cells are not Cubes of A");
            Assert.AreEqual(10, metrics.Colors[b.Value].ExposedAtStart, "column 0 from the left");
        }

        // D15 with D62: the stall check sees the 8x8 Pipe's Cells like any element: not stalled, and won by the policies.
        [Test]
        public void StallCheck_EightByEightPipe_NotStalledAndWon()
        {
            var level = CornerPipe();
            var sim = new Sim(level, Config);

            Assert.IsFalse(StallDetector.IsStalled(sim.State));
            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(4, OfType<CubeRefilled>(result.Events).Count);
        }

        // The refill rule before Module 28 (D47): squared distance to the centre Cell X + (W - 1) / 2, ties to the lower id.
        private static int OldNearest(IReadOnlyList<BoardElement> pipes, Coord cell)
        {
            var nearest = -1;
            var nearestDistance = long.MaxValue;
            foreach (var pipe in pipes)
            {
                if (pipe.Type != ElementType.Pipe)
                {
                    continue;
                }

                long dx = cell.X - (pipe.X + (pipe.Width - 1) / 2);
                long dy = cell.Y - (pipe.Y + (pipe.Height - 1) / 2);
                var distance = dx * dx + dy * dy;
                if (distance < nearestDistance)
                {
                    nearest = pipe.Id;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }

        // Unity runs tests from the project root; the Unity-free CI project runs them from its build folder.
        // Walk up from both until Assets/Resources/Levels is found.
        private static string LevelsFolder()
        {
            foreach (var start in new[] { System.IO.Directory.GetCurrentDirectory(), TestContext.CurrentContext.TestDirectory })
            {
                for (var dir = new System.IO.DirectoryInfo(start); dir != null; dir = dir.Parent)
                {
                    var candidate = System.IO.Path.Combine(dir.FullName, "Assets", "Resources", "Levels");
                    if (System.IO.Directory.Exists(candidate))
                    {
                        return candidate;
                    }
                }
            }

            Assert.Fail("Assets/Resources/Levels not found.");
            return null;
        }
    }
}
