using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class StaticMetricsTests
    {
        // MECHANICS 4: rays stop at the first Cube, so B inside the A ring is
        // one layer deep from every side.
        [Test]
        public void Compute_RingLevel_InnerColorOneLayerDeep()
        {
            var metrics = StaticMetrics.Compute(RingLevel());
            var a = metrics.Colors[0];
            var b = metrics.Colors[1];

            Assert.AreEqual(0, a.LayerDepth);
            Assert.AreEqual(30, a.ExposedAtStart);
            Assert.AreEqual(30, a.FreeCubes);
            Assert.AreEqual(1, b.LayerDepth);
            Assert.AreEqual(0, b.ExposedAtStart);
            Assert.AreEqual(0, b.FreeCubes);
            Assert.AreEqual(1, b.MaxLayerDepth);
            Assert.AreEqual(10, b.FrontAmmo);
            Assert.AreEqual(10, b.TrappedRemainder);
            Assert.AreEqual(1, b.TrappedDepth);
        }

        // The board-only entry point the level editor's queue generator orders by (Module 07).
        [Test]
        public void LayerDepthPerColor_RingAndLevel001_MatchesCompute()
        {
            foreach (var level in new[] { RingLevel(), Level001() })
            {
                var metrics = StaticMetrics.Compute(level);

                var depths = StaticMetrics.LayerDepthPerColor(level.Board, level.Elements, level.Palette.Count);

                Assert.AreEqual(metrics.Colors.Count, depths.Length);
                for (var c = 0; c < depths.Length; c++)
                {
                    Assert.AreEqual(metrics.Colors[c].LayerDepth, depths[c], level.Id + " color " + c);
                }
            }
        }

        [Test]
        public void LayerDepthPerColor_ColorOutsideCount_Throws()
        {
            var level = RingLevel();

            Assert.Throws<System.ArgumentException>(() => StaticMetrics.LayerDepthPerColor(level.Board, level.Elements, 1));
        }

        // Module 10: an element Cell counts as a Cell of its Color for depth, and blocks the Cells behind it.
        [Test]
        public void Compute_HardPixel_CountsAsCellOfItsColor()
        {
            // C has one other-Color Cube in front from the top, bottom and right, and the 3-wide A Hard Pixel from
            // the left; without the element the left ray would reach it with nothing in front.
            var cubes = Level(new[] { ".AAAA", "...CB", ".BBBB" }, new[] { "A10 B10 C10" });
            var level = WithElements(cubes, HardPixel(0, ColorOf(cubes, 'A'), 0, 1, 3, 1, 6));
            var a = ColorOf(level, 'A').Value;
            var c = ColorOf(level, 'C').Value;

            var metrics = StaticMetrics.Compute(level);
            var depths = StaticMetrics.LayerDepthPerColor(level.Board, level.Elements, level.Palette.Count);

            Assert.AreEqual(1, depths[c], "the Hard Pixel blocks the left ray");
            Assert.AreEqual(1, metrics.Colors[c].LayerDepth);
            Assert.AreEqual(5, metrics.Colors[a].ExposedAtStart, "4 Cubes from the top plus Hard Pixel Cell (0, 1)");
        }

        // Module 14: Pipe Cells block like any element but are never Cells of a Color, not even the Pipe's own (D38).
        [Test]
        public void Compute_Pipe_BlocksAndAddsNoCellsOfItsColor()
        {
            // An A Pipe in the top-right 3x3; A Cubes at (0, 0), (0, 2) and along the bottom row; C at (0, 1).
            var cubes = Level(new[] { "A...", "C...", "A...", "AAAA" }, new[] { "A10 C10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Pipe(0, a, 1, 0, 9));
            var c = ColorOf(level, 'C').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(6, metrics.Colors[a.Value].ExposedAtStart, "the six A Cubes; the nine Pipe Cells do not count");
            Assert.AreEqual(6, metrics.Colors[a.Value].CubeCount);
            Assert.AreEqual(0, metrics.Colors[c].LayerDepth, "C is free from the left edge");
            Assert.AreEqual(1, metrics.Colors[c].ExposedAtStart);
        }

        [Test]
        public void Compute_Level001_BothColorsFreeFromTheirOwnSide()
        {
            var metrics = StaticMetrics.Compute(Level001());

            Assert.AreEqual(2, metrics.Colors.Count);
            foreach (var color in metrics.Colors)
            {
                // 8 from the top, 8 from the bottom, 13 more from the near side.
                Assert.AreEqual(29, color.ExposedAtStart, color.Name);
                Assert.AreEqual(90, color.FreeCubes, color.Name);
                Assert.AreEqual(0, color.LayerDepth, color.Name);
                Assert.AreEqual(0, color.MaxLayerDepth, color.Name);
                Assert.AreEqual(40, color.FrontAmmo, color.Name);
                Assert.AreEqual(0, color.TrappedRemainder, color.Name);
                Assert.AreEqual(0, color.TrappedDepth, color.Name);
                Assert.AreEqual(90, color.CubeCount, color.Name);
                Assert.AreEqual(90, color.AmmoTotal, color.Name);
                Assert.AreEqual(3, color.ShooterCount, color.Name);
            }

            Assert.AreEqual("pink", metrics.Colors[0].Name);
            Assert.AreEqual("cyan", metrics.Colors[1].Name);
        }

        [Test]
        public void Compute_Level001_BoardLevelNumbers()
        {
            var metrics = StaticMetrics.Compute(Level001());

            Assert.AreEqual(16, metrics.Width);
            Assert.AreEqual(15, metrics.Height);
            Assert.AreEqual(180, metrics.TotalCubes);
            Assert.AreEqual(2, metrics.ColorCount);
            Assert.AreEqual(2, metrics.QueueColumns);
            Assert.AreEqual(0, metrics.HiddenCount);
            Assert.AreEqual(0, metrics.LinkCount);
            Assert.AreEqual(5, metrics.TrayCount);
            Assert.AreEqual(5, metrics.SlotCount);
        }

        [Test]
        public void Compute_SingleDeepCube_MaxLayerDepthIsNearestSideDistance()
        {
            // One B at (2, 3) of a 9x7 A field: 2 A Cubes to its left, 6 to its
            // right, 3 above and 3 below. Metrics do not need a valid level.
            var level = Level(
                new[]
                {
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AABAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA",
                    "AAAAAAAAA"
                },
                new[] { "A10", "B10" });

            var b = StaticMetrics.Compute(level).Colors[1];

            Assert.AreEqual(2, b.MaxLayerDepth);
            Assert.AreEqual(2, b.LayerDepth);
            Assert.AreEqual(2, b.TrappedDepth);
            Assert.AreEqual(0, b.ExposedAtStart);
        }

        [Test]
        public void Compute_SameColorInFront_DoesNotCountTowardDepth()
        {
            // B behind a B and an A from the left, but behind only B Cubes from
            // the top: depth 0 by its easiest side.
            var level = Level(
                new[]
                {
                    "AB.",
                    "ABB",
                    "AAA"
                },
                new[] { "A10" });

            var b = StaticMetrics.Compute(level).Colors[1];

            Assert.AreEqual(0, b.MaxLayerDepth);
            Assert.AreEqual(3, b.FreeCubes);
        }

        [Test]
        public void Compute_FrontAmmo_LowestRowThenLowestColumn()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "A10 B20", "B30 A20" });

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(10, metrics.Colors[0].FrontAmmo);
            Assert.AreEqual(30, metrics.Colors[1].FrontAmmo);
            Assert.AreEqual(2, metrics.Colors[1].ShooterCount);
            Assert.AreEqual(50, metrics.Colors[1].AmmoTotal);
        }

        // Module 18 plan answer: Tube Shooters count in Ammo total and Shooter count; only the shown one can be
        // front-most. B's only front-row Shooter is inside the Tube, so B's front-most is the B30 in row 1.
        [Test]
        public void Compute_Tube_MembersCountOnlyShownCanBeFront()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "A10+B20", "A10 B30" });

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(10, metrics.Colors[0].FrontAmmo);
            Assert.AreEqual(2, metrics.Colors[0].ShooterCount);
            Assert.AreEqual(30, metrics.Colors[1].FrontAmmo);
            Assert.AreEqual(2, metrics.Colors[1].ShooterCount);
            Assert.AreEqual(50, metrics.Colors[1].AmmoTotal);
        }

        [Test]
        public void Compute_TrappedRemainder_NeverNegative()
        {
            // RingLevel's A10 front Shooter faces 30 free A Cubes.
            var a = StaticMetrics.Compute(RingLevel()).Colors[0];

            Assert.AreEqual(10, a.FrontAmmo);
            Assert.AreEqual(0, a.TrappedRemainder);
        }

        [Test]
        public void Compute_HiddenAndLinked_Counted()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 ?B10", "A10 B10" },
                5,
                5,
                new[] { (0, 0), (1, 0) });

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(1, metrics.HiddenCount);
            Assert.AreEqual(1, metrics.LinkCount);
        }

        // Module 15 (Q4 answer): a ray that meets a Wall gives no depth for that direction, since a Wall never goes.
        // B at (1, 2) has a Wall on its left; up and down are 2 deep, right 3, so its depth is 2, not 1 through the Wall.
        [Test]
        public void Compute_WallOnCheapestSide_ImpassableForDepth()
        {
            var cubes = Level(new[] { "AAAAA", "AAAAA", ".BAAA", "AAAAA", "AAAAA" }, new[] { "A10 B10" });
            var level = WithElements(cubes, Wall(0, 0, 2));
            var b = ColorOf(level, 'B').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(2, metrics.Colors[b].LayerDepth);
            Assert.AreEqual(new[] { 0, 2 }, StaticMetrics.LayerDepthPerColor(level.Board, level.Elements, level.Palette.Count));
        }

        // An invalid draft (UnreachableBehindWalls) still reads sensibly: a walled-in Cube gets depth 0, not an overflow.
        [Test]
        public void Compute_CubeWalledInOnAllSides_DepthZero()
        {
            var cubes = Level(new[] { "A.A", ".B.", "A.A" }, new[] { "A10 B10" });
            var level = WithElements(cubes, Wall(0, 1, 0), Wall(1, 0, 1), Wall(2, 2, 1), Wall(3, 1, 2));
            var b = ColorOf(level, 'B').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(0, metrics.Colors[b].LayerDepth);
            Assert.AreEqual(0, metrics.Colors[b].MaxLayerDepth);
        }

        // Module 19: a Cube under Ice counts as its Color one layer behind the Ice; it is never exposed or free.
        // B at the centre has one A in front from every side, plus its own Ice: depth 2.
        [Test]
        public void Compute_CubeUnderIce_ItsColorBehindTheIce()
        {
            var cubes = Level(new[] { "AAA", "ABA", "AAA" }, new[] { "A10 B10" });
            var level = WithElements(cubes, Ice(0, 1, 1, 1, 1, 5));
            var b = ColorOf(level, 'B').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(9, metrics.TotalCubes);
            Assert.AreEqual(1, metrics.Colors[b].CubeCount);
            Assert.AreEqual(2, metrics.Colors[b].LayerDepth);
            Assert.AreEqual(0, metrics.Colors[b].ExposedAtStart);
            Assert.AreEqual(0, metrics.Colors[b].FreeCubes);
            CollectionAssert.AreEqual(new[] { 0, 2 }, StaticMetrics.LayerDepthPerColor(level.Board, level.Elements, level.Palette.Count));
        }

        // Module 19: a covered Cell blocks like an element Cell for the Cells behind it, even a Cube of the same
        // Color, which cannot be peeled while the Ice is there. The A at (1, 2) sees the covered A at (1, 1) and the
        // B at (1, 0) above it: depth 2 from the top, and 1 from the left, right and bottom through B Cubes.
        [Test]
        public void Compute_SameColorUnderIceInFront_CountsAsBlocking()
        {
            var cubes = Level(new[] { "BBB", "BAB", "BAB", "BBB" }, new[] { "A10 B10" });
            var level = WithElements(cubes, Ice(0, 1, 1, 1, 1, 5));
            var a = ColorOf(level, 'A').Value;

            var metrics = StaticMetrics.Compute(level);

            // (1, 1): own Ice + one B from the top = 2, from the left and right = 2; (1, 2): one B from the left,
            // right or bottom = 1.
            Assert.AreEqual(1, metrics.Colors[a].LayerDepth);
            Assert.AreEqual(2, metrics.Colors[a].MaxLayerDepth);
        }

        // Module 25: a Plank blocks like Ice for layer depth: a Cube under it is one layer behind the Plank.
        [Test]
        public void Compute_CubeUnderPlank_ItsColorBehindThePlank()
        {
            var cubes = Level(new[] { "AAA", "ABA", "AAA" }, new[] { "A10 B10 #" });
            var level = WithElements(cubes, Plank(0, 1, 1, 1, 1, 1));
            var b = ColorOf(level, 'B').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(2, metrics.Colors[b].LayerDepth);
            Assert.AreEqual(0, metrics.Colors[b].ExposedAtStart);
            Assert.AreEqual(0, metrics.Colors[b].FreeCubes);
        }

        // Module 25: a Hammer is not a Shooter; its Color 0 placeholder adds no Ammo, no Shooter and no front-most entry.
        [Test]
        public void Compute_HammerInQueue_NotCountedAsShooter()
        {
            var cubes = Level(new[] { "AAA", "ABA", "AAA" }, new[] { "# A10 B10" });
            var level = WithElements(cubes, Plank(0, 1, 1, 1, 1, 1));
            var a = ColorOf(level, 'A').Value;

            var metrics = StaticMetrics.Compute(level);

            Assert.AreEqual(0, a);
            Assert.AreEqual(10, metrics.Colors[a].AmmoTotal);
            Assert.AreEqual(1, metrics.Colors[a].ShooterCount);
            Assert.AreEqual(10, metrics.Colors[a].FrontAmmo);
            Assert.AreEqual(0, metrics.HiddenCount);
        }

        // Module 17: Snake Cells count as Cells of its Color at full length, so a ring of A Snake around a B Cube
        // puts B one layer deep, exactly as a ring of A Cubes would.
        [Test]
        public void LayerDepthPerColor_SnakeRingAroundCube_SnakeCellsCountAsItsColor()
        {
            var cubes = Level(new[] { "...", ".B.", "..." }, new[] { "A10 B10" });
            var a = ColorOf(cubes, 'A');
            var snake = Snake(0, a, (0, 0), (1, 0), (2, 0), (2, 1), (2, 2), (1, 2), (0, 2), (0, 1));
            var ring = Level(new[] { "AAA", "ABA", "AAA" }, new[] { "A10 B10" });

            var withSnake = StaticMetrics.LayerDepthPerColor(cubes.Board, new[] { snake }, 2);
            var withCubes = StaticMetrics.LayerDepthPerColor(ring.Board, new LoopBlast.Core.BoardElement[0], 2);

            CollectionAssert.AreEqual(withCubes, withSnake);
            Assert.AreEqual(0, withSnake[a.Value]);
            Assert.AreEqual(1, withSnake[ColorOf(cubes, 'B').Value]);
        }

        // Module 29: a free Hard Pixel counts by its hit count for the trapped remainder, not as one Cell.
        // "A.A" with a 5-hit A Hard Pixel in the middle and one A10: 2 free Cubes + 5 hits leave 3.
        [Test]
        public void Compute_FreeHardPixel_TrappedRemainderCountsItsHits()
        {
            var cubes = Level(new[] { "A.A" }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, HardPixel(0, a, 1, 0, 1, 1, 5));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(3, metrics.FreeCubes, "FreeCubes still counts Cells");
            Assert.AreEqual(3, metrics.TrappedRemainder);
        }

        // Module 29: a Hard Pixel with no free Cell adds nothing beyond the free Cells.
        [Test]
        public void Compute_BuriedHardPixel_AddsNoHits()
        {
            var cubes = Level(new[] { "BBB", "B.B", "BBB" }, new[] { "A10", "B10" });
            var level = WithElements(cubes, HardPixel(0, ColorOf(cubes, 'A'), 1, 1, 1, 1, 5));

            var metrics = StaticMetrics.Compute(level).Colors[ColorOf(cubes, 'A').Value];

            Assert.AreEqual(0, metrics.FreeCubes);
            Assert.AreEqual(10, metrics.TrappedRemainder);
        }

        // Module 38 (D72): a free Door counts by its hit count, not by its Cells. Three free A Cubes on top, a 3-Cell A
        // Door of 7 hits along the bottom edge and one A20: 3 + 7 free hits leave 10 (one per Cell would leave 14).
        [Test]
        public void Compute_FreeDoor_TrappedRemainderCountsItsHitCount()
        {
            var cubes = Level(new[] { "AAA", "...", "..." }, new[] { "A20" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Door(0, a, 0, 2, 3, 1, 7, true));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(6, metrics.FreeCubes, "FreeCubes still counts Cells");
            Assert.AreEqual(10, metrics.TrappedRemainder);
        }

        // Module 38 (D72), exact replacement: a Door with fewer hits than free Cells counts its hits. The same Board with
        // a 2-hit Door and one A10: 3 + 2 free hits leave 5 (its 3 Cells would leave 4).
        [Test]
        public void Compute_DoorShorterCountThanLength_CountsHitCountNotCells()
        {
            var cubes = Level(new[] { "AAA", "...", "..." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Door(0, a, 0, 2, 3, 1, 2, true));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(5, metrics.TrappedRemainder);
        }

        // Module 38 (D72), exact replacement applies to Hard Pixels too: a free 3x1 A Hard Pixel of 2 hits and one A10
        // leave 8, not 7.
        [Test]
        public void Compute_HardPixelFewerHitsThanCells_CountsHitCountNotCells()
        {
            var cubes = Level(new[] { "..." }, new[] { "A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, HardPixel(0, a, 0, 0, 3, 1, 2));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(3, metrics.FreeCubes);
            Assert.AreEqual(8, metrics.TrappedRemainder);
        }

        // Module 38 (D72): a Door with no free Cell adds nothing.
        [Test]
        public void Compute_BuriedDoor_AddsNoHits()
        {
            var cubes = Level(new[] { "BBB", "B.B", "BBB" }, new[] { "A10", "B10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Door(0, a, 1, 1, 1, 1, 5, true));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(0, metrics.FreeCubes);
            Assert.AreEqual(10, metrics.TrappedRemainder);
        }

        // Module 38 (D72): a Snake with one free Cell counts its whole length (its Hit Demand, D44). The A Snake runs
        // (2, 0) -> (2, 1) -> (1, 1); (1, 1) sits behind B on every ray, so two Cells are free, and one A10 leaves 7
        // (one per free Cell would leave 8).
        [Test]
        public void Compute_FreeSnake_TrappedRemainderCountsItsLength()
        {
            var cubes = Level(new[] { "BB.B", "B..B", "BBBB" }, new[] { "A10", "B10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Snake(0, a, (2, 0), (2, 1), (1, 1)));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(2, metrics.FreeCubes);
            Assert.AreEqual(7, metrics.TrappedRemainder);
        }

        // Module 38 (D72): a Snake with no free Cell adds nothing.
        [Test]
        public void Compute_BuriedSnake_AddsNoHits()
        {
            var cubes = Level(new[] { "BBBB", "B..B", "BBBB" }, new[] { "A10", "B10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, Snake(0, a, (1, 1), (2, 1)));

            var metrics = StaticMetrics.Compute(level).Colors[a.Value];

            Assert.AreEqual(0, metrics.FreeCubes);
            Assert.AreEqual(10, metrics.TrappedRemainder);
        }
    }
}
