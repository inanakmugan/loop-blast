using System.Collections.Generic;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelValidatorTests
    {
        private static ValidationError Single(IReadOnlyList<ValidationError> errors, string code)
        {
            ValidationError found = null;
            foreach (var error in errors)
            {
                if (error.Code != code)
                {
                    continue;
                }

                Assert.IsNull(found, $"More than one {code} error.");
                found = error;
            }

            Assert.IsNotNull(found, $"No {code} error in: {string.Join("; ", errors)}");
            return found;
        }

        private static bool HasCode(IReadOnlyList<ValidationError> errors, string code)
        {
            foreach (var error in errors)
            {
                if (error.Code == code)
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void Validate_ValidLevel_NoErrors()
        {
            var errors = LevelValidator.Validate(new LevelBuilder().Build());

            CollectionAssert.IsEmpty(errors);
        }

        // I1 / D21: per color, total queue ammo equals Hit Demand (the cube count today).
        [Test]
        public void Validate_AmmoExceedsCubes_ReportsAmmoMismatchForThatColor()
        {
            var level = new LevelBuilder().WithAmmo(0, 0, 20).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.AmmoMismatch);

            Assert.AreEqual(LevelBuilder.A, error.Color);
            StringAssert.Contains("40", error.Message);
            StringAssert.Contains("30", error.Message);
        }

        // I1a / D21: Hit Demand per color is a multiple of 10.
        [Test]
        public void Validate_HitDemandNotMultipleOf10_ReportsColor()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.HitDemandNotMultipleOf10);

            Assert.AreEqual(LevelBuilder.A, error.Color);
            StringAssert.Contains("29", error.Message);
        }

        [Test]
        public void Validate_AmmoNotMultipleOf10_ReportsQueueCell()
        {
            var level = new LevelBuilder().WithAmmo(2, 1, 15).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.AmmoNotMultipleOf10);

            Assert.AreEqual(2, error.Column);
            Assert.AreEqual(1, error.Row);
            Assert.AreEqual(LevelBuilder.B, error.Color);
        }

        [Test]
        public void Validate_PaletteColorWithoutCubesOrShooters_ReportsUnusedColor()
        {
            var level = new LevelBuilder().WithExtraColor("gamma", 'G').Build();

            var errors = LevelValidator.Validate(level);

            var error = Single(errors, LevelValidator.UnusedColor);
            Assert.AreEqual(new ColorId(2), error.Color);
            Assert.AreEqual(1, errors.Count);
        }

        // Module 10: I1 holds through HitDemand, so a Hard Pixel replacing a Cube with hit count 1 keeps the level valid.
        [Test]
        public void Validate_HardPixelReplacingOneCube_NoErrors()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        [Test]
        public void Validate_ElementPartlyOffBoard_ReportsElementOutOfBounds()
        {
            var level = new LevelBuilder().WithCell(5, 9, '.').WithHardPixel(LevelBuilder.A, 5, 9, 2, 1, 1).Build();

            var errors = LevelValidator.Validate(level);

            var error = Single(errors, LevelValidator.ElementOutOfBounds);
            Assert.AreEqual(new Coord(6, 9), error.Cell);
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementOverlap));
        }

        [Test]
        public void Validate_ElementOnCube_ReportsElementOverlap()
        {
            var level = new LevelBuilder().WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementOverlap);

            Assert.AreEqual(new Coord(0, 0), error.Cell);
            StringAssert.Contains("a cube", error.Message);
        }

        [Test]
        public void Validate_TwoElementsShareCell_ReportsOverlapOnTheLaterOne()
        {
            var level = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.')
                .WithHardPixel(LevelBuilder.A, 0, 0, 2, 1, 1)
                .WithHardPixel(LevelBuilder.B, 1, 0, 1, 1, 1)
                .Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementOverlap);

            Assert.AreEqual(new Coord(1, 0), error.Cell);
            StringAssert.Contains("Element 1", error.Message);
            StringAssert.Contains("element 0", error.Message);
        }

        [Test]
        public void Validate_ElementColorOutsidePalette_ReportsElementColorNotInPalette()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(new ColorId(5), 0, 0, 1, 1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementColorNotInPalette);

            Assert.AreEqual(new Coord(0, 0), error.Cell);
            StringAssert.Contains("Color5", error.Message);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Validate_HitCountBelowOne_ReportsElementHitCountInvalid(int hitCount)
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, hitCount).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementHitCountInvalid);

            Assert.AreEqual(new Coord(0, 0), error.Cell);
        }

        // EmptyBoard counts elements: a board of Hard Pixels alone is not empty.
        [Test]
        public void Validate_ElementsOnly_NoEmptyBoard()
        {
            var level = new LevelBuilder().WithEmptyBoard()
                .WithHardPixel(LevelBuilder.A, 0, 0, 3, 1, 30)
                .WithHardPixel(LevelBuilder.B, 3, 0, 3, 1, 30)
                .Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // UnusedColor counts elements: a Color used only by a Hard Pixel is used.
        [Test]
        public void Validate_ColorUsedOnlyByElement_NoUnusedColor()
        {
            var level = new LevelBuilder().WithExtraColor("gamma", 'G').WithCell(0, 0, '.').WithHardPixel(new ColorId(2), 0, 0, 1, 1, 1).Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.UnusedColor));
        }

        [Test]
        public void Validate_NoCubes_ReportsEmptyBoard()
        {
            var level = new LevelBuilder().WithEmptyBoard().Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.EmptyBoard);

            Assert.IsNull(error.Color);
            Assert.IsNull(error.Cell);
        }

        [Test]
        public void Validate_TrayCountAboveMax_ReportsTrayCountOutOfRange()
        {
            var level = new LevelBuilder().WithTrayCount(LevelValidator.MaxTrayCount + 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TrayCountOutOfRange);

            StringAssert.Contains("11", error.Message);
        }

        [Test]
        public void Validate_SlotCountAboveMax_ReportsSlotCountOutOfRange()
        {
            var level = new LevelBuilder().WithSlotCount(LevelValidator.MaxSlotCount + 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.SlotCountOutOfRange);

            StringAssert.Contains("11", error.Message);
        }

        // MECHANICS 5.2: links can be horizontal, vertical or diagonal.
        [Test]
        public void Validate_HorizontalLinkPair_NoErrors()
        {
            var level = new LevelBuilder().WithLink(1, (0, 0), (1, 0)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        [Test]
        public void Validate_DiagonalLinkPair_NoErrors()
        {
            var level = new LevelBuilder().WithLink(1, (0, 0), (1, 1)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D20: members need not be neighbours; the adjacent-chain check is gone.
        [Test]
        public void Validate_NonAdjacentLinkPair_NoErrors()
        {
            var level = new LevelBuilder().WithLink(4, (0, 0), (2, 0)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        [Test]
        public void Validate_LShapedLinkTriple_NoErrors()
        {
            var level = new LevelBuilder().WithLink(1, (0, 0), (1, 0), (1, 1)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D20: a triple with no member between two of its cells is still a valid link.
        [Test]
        public void Validate_LinkTripleMissingMiddle_NoErrors()
        {
            var level = new LevelBuilder().WithLink(2, (0, 0), (2, 0), (2, 1)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D19: Slots must not exceed Trays.
        [Test]
        public void Validate_SlotsExceedTrays_ReportsBothCounts()
        {
            var level = new LevelBuilder().WithTrayCount(4).WithSlotCount(5).Build();

            var errors = LevelValidator.Validate(level);

            var error = Single(errors, LevelValidator.SlotsExceedTrays);
            StringAssert.Contains("SlotCount 5", error.Message);
            StringAssert.Contains("TrayCount 4", error.Message);
            Assert.AreEqual(1, errors.Count);
        }

        [Test]
        public void Validate_SlotsEqualTrays_NoSlotsExceedTrays()
        {
            var level = new LevelBuilder().WithTrayCount(3).WithSlotCount(3).Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.SlotsExceedTrays));
        }

        // Two entries with one hex look identical but are different Colors: an error naming both.
        [Test]
        public void Validate_TwoEntriesSameHexOtherCase_ReportsDuplicatePaletteHexNamingBoth()
        {
            var level = new LevelBuilder().WithExtraColor("red again", 'R', "#ff0000").Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.DuplicatePaletteHex);

            Assert.AreEqual(new ColorId(2), error.Color);
            StringAssert.Contains("alpha", error.Message);
            StringAssert.Contains("red again", error.Message);
        }

        [Test]
        public void Validate_DistinctHexes_NoDuplicatePaletteHex()
        {
            var level = new LevelBuilder().WithExtraColor("gamma", 'G', "#00FF00").Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.DuplicatePaletteHex));
        }

        // Every shipped and dev level stays valid with the duplicate-hex rule (and every other rule).
        [Test]
        public void Validate_EveryLevelInResources_NoErrors()
        {
            var folder = System.IO.Path.Combine("Assets", "Resources", "Levels");
            var files = System.IO.Directory.GetFiles(folder, "*.json");
            Assert.IsNotEmpty(files);
            foreach (var file in files)
            {
                var level = Serialization.LevelMapper.ToModel(Serialization.LevelJson.Read(System.IO.File.ReadAllText(file)));

                CollectionAssert.IsEmpty(LevelValidator.Validate(level), file);
            }
        }

        // D35: a Key free at the start is a valid puzzle; one Key, one Lock.
        [Test]
        public void Validate_KeyFreeAtStartWithOneLock_NoErrors()
        {
            var level = SimTestHelpers.WithElements(
                SimTestHelpers.Level(new[] { "..........", "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "!B10" }),
                SimTestHelpers.Key(0, 0, 0));

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // MECHANICS 3.1 (VERIFIED): Keys and Locks are equal in number.
        [Test]
        public void Validate_KeyWithoutLock_ReportsKeyLockCountMismatch()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.KeyLockCountMismatch);

            StringAssert.Contains("1 keys", error.Message);
            StringAssert.Contains("0 locked", error.Message);
        }

        [Test]
        public void Validate_LockWithoutKey_ReportsKeyLockCountMismatch()
        {
            var level = new LevelBuilder().WithLocked(1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.KeyLockCountMismatch);

            StringAssert.Contains("0 keys", error.Message);
            StringAssert.Contains("1 locked", error.Message);
        }

        [Test]
        public void Validate_OneKeyOneLock_NoKeyLockCountMismatch()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).WithLocked(1, 1).Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.KeyLockCountMismatch));
        }

        // D35: a Locked Shooter is never a Surprise Shooter.
        [Test]
        public void Validate_LockedAndHidden_ReportsLockedHiddenAtThatCell()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).WithLocked(1, 1).WithHidden(1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.LockedHidden);

            Assert.AreEqual(1, error.Column);
            Assert.AreEqual(1, error.Row);
        }

        // D35: a Locked Shooter is never a link member.
        [Test]
        public void Validate_LockedAndLinked_ReportsLockedLinkedWithLink()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).WithLocked(0, 0).WithLink(4, (0, 0), (1, 0)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.LockedLinked);

            Assert.AreEqual(0, error.Column);
            Assert.AreEqual(0, error.Row);
            Assert.AreEqual(4, error.LinkId);
        }

        // Module 18: column 0 becomes one Tube of A10 then B10, so the Ammo per Color is unchanged.
        private static LevelBuilder WithBalancedTube() =>
            new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 10), (LevelBuilder.B, 10)).WithoutShooter(0, 1);

        [Test]
        public void Validate_TubeOfTwoBalanced_NoErrors()
        {
            CollectionAssert.IsEmpty(LevelValidator.Validate(WithBalancedTube().Build()));
        }

        // D45: a Tube holds at least 2 Shooters.
        [Test]
        public void Validate_TubeOfOne_ReportsTubeTooShortAtThatCell()
        {
            var level = new LevelBuilder().WithTube(2, 1, (LevelBuilder.B, 10)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TubeTooShort);

            Assert.AreEqual(2, error.Column);
            Assert.AreEqual(1, error.Row);
        }

        // D41, D45: a Tube is never linked, Locked or hidden.
        [Test]
        public void Validate_TubeLinked_ReportsTubeLinkedWithLink()
        {
            var level = WithBalancedTube().WithLink(2, (0, 0), (1, 0)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TubeLinked);

            Assert.AreEqual(0, error.Column);
            Assert.AreEqual(0, error.Row);
            Assert.AreEqual(2, error.LinkId);
        }

        [Test]
        public void Validate_TubeLocked_ReportsTubeLocked()
        {
            var level = WithBalancedTube().WithLocked(0, 0).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TubeLocked);

            Assert.AreEqual(0, error.Column);
            Assert.AreEqual(0, error.Row);
        }

        [Test]
        public void Validate_TubeHidden_ReportsTubeHidden()
        {
            var level = WithBalancedTube().WithHidden(0, 0).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TubeHidden);

            Assert.AreEqual(0, error.Column);
            Assert.AreEqual(0, error.Row);
        }

        [Test]
        public void Validate_TubeHiddenMemberInside_ReportsTubeHiddenNamingMember()
        {
            var a = LevelBuilder.A;
            var level = WithBalancedTube().Build();
            var cells = new List<QueueCell>();
            foreach (var cell in level.Queue.Cells)
            {
                cells.Add(cell.IsTube
                    ? new QueueCell(cell.Column, cell.Row, new[] { cell.TubeContents[0], new ShooterDef(a, 10, true) }, null)
                    : cell);
            }

            var withHidden = new LevelData(level.Id, level.Name, level.Palette, level.Board, new QueueLayout(level.Queue.ColumnCount, cells),
                level.TrayCount, level.SlotCount, level.Elements);

            StringAssert.Contains("member 1", Single(LevelValidator.Validate(withHidden), LevelValidator.TubeHidden).Message);
        }

        // D45, I1: every Shooter of a Tube counts; one B10 too many inside shows as B's delta.
        [Test]
        public void Validate_TubeMemberUnbalanced_AmmoMismatchForItsColor()
        {
            var level = new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 10), (LevelBuilder.B, 10)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.AmmoMismatch);

            Assert.AreEqual(LevelBuilder.B, error.Color);
            StringAssert.Contains("delta +10", error.Message);
        }

        // I1a applies to each Tube Shooter.
        [Test]
        public void Validate_TubeMemberNotMultipleOf10_ReportsItWithMemberIndex()
        {
            var level = new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 5), (LevelBuilder.B, 15)).WithoutShooter(0, 1).WithAmmo(2, 0, 15).Build();

            var errors = LevelValidator.Validate(level);

            var count = 0;
            foreach (var error in errors)
            {
                if (error.Code == LevelValidator.AmmoNotMultipleOf10 && error.Column == 0)
                {
                    count++;
                    StringAssert.Contains("Tube member", error.Message);
                }
            }

            Assert.AreEqual(2, count);
        }

        // D35: a Key is 1x1.
        [Test]
        public void Validate_KeyTwoWide_ReportsKeySize()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithCell(1, 0, '.').WithKey(0, 0, 2, 1).WithLocked(1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.KeySize);

            StringAssert.Contains("2x1", error.Message);
            Assert.AreEqual(new Coord(0, 0), error.Cell);
        }

        // D37: a Door is a straight 1-Cell-thick line.
        [Test]
        public void Validate_DoorTwoByTwo_ReportsDoorShape()
        {
            var level = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(0, 1, '.').WithCell(1, 1, '.')
                .WithDoor(LevelBuilder.A, 0, 0, 2, 2, 4, true)
                .Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.DoorShape);

            StringAssert.Contains("2x2", error.Message);
            Assert.AreEqual(new Coord(0, 0), error.Cell);
        }

        [TestCase(3, 1, TestName = "Validate_DoorHorizontal_NoDoorShape")]
        [TestCase(1, 3, TestName = "Validate_DoorVertical_NoDoorShape")]
        [TestCase(1, 1, TestName = "Validate_DoorOneByOne_NoDoorShape")]
        public void Validate_DoorLine_NoDoorShape(int width, int height)
        {
            var builder = new LevelBuilder();
            for (var y = 0; y < height; y++)
            {
                for (var x = 0; x < width; x++)
                {
                    builder.WithCell(x, y, '.');
                }
            }

            var errors = LevelValidator.Validate(builder.WithDoor(LevelBuilder.A, 0, 0, width, height, 2, false).Build());

            Assert.IsFalse(HasCode(errors, LevelValidator.DoorShape));
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementOverlap));
        }

        // D37: a Door's hit count is at least 1; the existing code reports it.
        [Test]
        public void Validate_DoorHitCountZero_ReportsElementHitCountInvalid()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithDoor(LevelBuilder.A, 0, 0, 1, 1, 0, true).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementHitCountInvalid);

            StringAssert.Contains("Door", error.Message);
        }

        // D38: a 3x3 Pipe whose capacity makes up the Cubes it covered keeps I1; the level is valid.
        [Test]
        public void Validate_PipeOfA_NoErrors()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 9).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D38: a Pipe is always 3x3.
        [Test]
        public void Validate_PipeTwoByThree_ReportsPipeShape()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 6, 2, 3).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.PipeShape);

            StringAssert.Contains("2x3", error.Message);
            Assert.AreEqual(new Coord(0, 0), error.Cell);
        }

        // D47 drops D38's one Pipe per Color: two Pipes of one Color are valid.
        [Test]
        public void Validate_TwoPipesOfOneColor_NoPipeErrors()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 9).WithPipe(LevelBuilder.A, 0, 3, 9).Build();

            var errors = LevelValidator.Validate(level);

            Assert.IsFalse(HasCode(errors, LevelValidator.PipeWithoutCubes));
            Assert.IsFalse(HasCode(errors, LevelValidator.PipeStageInvalid));
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementOverlap));
        }

        // D38: a Pipe of a Color without Cubes could never refill anything.
        [Test]
        public void Validate_PipeOfColorWithoutCubes_ReportsPipeWithoutCubes()
        {
            var c = new ColorId(2);
            var level = new LevelBuilder().WithExtraColor("gamma", 'C').WithPipe(c, 0, 0, 10).Build();

            var errors = LevelValidator.Validate(level);
            var error = Single(errors, LevelValidator.PipeWithoutCubes);

            Assert.AreEqual(c, error.Color);
        }

        // D38: capacity is the hit count; below 1 the existing code reports it.
        [Test]
        public void Validate_PipeCapacityZero_ReportsElementHitCountInvalid()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 0).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementHitCountInvalid);

            StringAssert.Contains("Pipe", error.Message);
        }

        // A Key has no Color and no hit count; neither is reported for it.
        [Test]
        public void Validate_Key_NoElementColorOrHitCountErrors()
        {
            var errors = LevelValidator.Validate(new LevelBuilder().WithCell(0, 0, '.').WithKey(0, 0).WithLocked(1, 1).Build());

            Assert.IsFalse(HasCode(errors, LevelValidator.ElementColorNotInPalette));
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementHitCountInvalid));
        }

        // A Hard Pixel still needs a palette Color; a null one is reported, not thrown.
        [Test]
        public void Validate_HardPixelWithoutColor_ReportsElementColorNotInPalette()
        {
            var level = SimTestHelpers.WithElements(
                new LevelBuilder().WithCell(0, 0, '.').Build(),
                new BoardElement(0, ElementType.HardPixel, null, 0, 0, 1, 1, 1));

            var error = Single(LevelValidator.Validate(level), LevelValidator.ElementColorNotInPalette);

            StringAssert.Contains("no color", error.Message);
        }

        // D39: the Surprise flag belongs on a Cube.
        [Test]
        public void Validate_SurpriseOnEmptyCell_ReportsSurpriseOnEmptyAtThatCell()
        {
            var level = new LevelBuilder().WithCell(2, 3, '.').WithSurprise(2, 3).WithSurprise(0, 0).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.SurpriseOnEmpty);

            Assert.AreEqual(new Coord(2, 3), error.Cell);
        }

        [Test]
        public void Validate_SurpriseOnCubes_NoErrors()
        {
            var level = new LevelBuilder().WithSurprise(0, 0).WithSurprise(5, 9).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // An element Cell holds no Cube, so a flag there is SurpriseOnEmpty too.
        [Test]
        public void Validate_SurpriseOnElementCell_ReportsSurpriseOnEmpty()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).WithSurprise(0, 0).Build();

            Single(LevelValidator.Validate(level), LevelValidator.SurpriseOnEmpty);
        }

        // Four 1x1 Walls around (1, 1) close every line from it to an edge (D39).
        private static LevelBuilder WalledInAt11() =>
            new LevelBuilder().WithWall(1, 0).WithWall(0, 1).WithWall(2, 1).WithWall(1, 2);

        [Test]
        public void Validate_CubeWalledIn_ReportsUnreachableBehindWallsAtThatCell()
        {
            var error = Single(LevelValidator.Validate(WalledInAt11().Build()), LevelValidator.UnreachableBehindWalls);

            Assert.AreEqual(new Coord(1, 1), error.Cell);
            Assert.AreEqual(LevelBuilder.A, error.Color);
        }

        [Test]
        public void Validate_HardPixelWalledIn_ReportsUnreachableBehindWalls()
        {
            var level = WalledInAt11().WithCell(1, 1, '.').WithHardPixel(LevelBuilder.A, 1, 1, 1, 1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.UnreachableBehindWalls);

            StringAssert.Contains("HardPixel", error.Message);
        }

        // Keys included: a walled-in Key could never be released.
        [Test]
        public void Validate_KeyWalledIn_ReportsUnreachableBehindWalls()
        {
            var level = WalledInAt11().WithCell(1, 1, '.').WithKey(1, 1).WithLocked(0, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.UnreachableBehindWalls);

            StringAssert.Contains("Key", error.Message);
        }

        [Test]
        public void Validate_GapInWalls_NoUnreachableBehindWalls()
        {
            var level = new LevelBuilder().WithWall(1, 0).WithWall(0, 1).WithWall(2, 1).Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.UnreachableBehindWalls));
        }

        // Only Walls count: a Cube surrounded by other Cubes is fine, they can be removed.
        [Test]
        public void Validate_CubeBehindCubes_NoUnreachableBehindWalls()
        {
            Assert.IsFalse(HasCode(LevelValidator.Validate(new LevelBuilder().WithWall(5, 9).Build()), LevelValidator.UnreachableBehindWalls));
        }

        // A multi-Cell element is reachable when any of its Cells has an open line.
        [Test]
        public void Validate_HardPixelPartlyWalledIn_NoUnreachableBehindWalls()
        {
            var level = WalledInAt11().WithCell(1, 1, '.').WithCell(1, 2, '.').Build();
            var walls = new System.Collections.Generic.List<BoardElement>();
            foreach (var element in level.Elements)
            {
                if (!(element.X == 1 && element.Y == 2))
                {
                    walls.Add(new BoardElement(walls.Count, element.Type, element.Color, element.X, element.Y, element.Width, element.Height, element.HitCount));
                }
            }

            walls.Add(new BoardElement(walls.Count, ElementType.HardPixel, LevelBuilder.A, 1, 1, 1, 2, 2));
            var withTallHardPixel = SimTestHelpers.WithElements(level, walls.ToArray());

            Assert.IsFalse(HasCode(LevelValidator.Validate(withTallHardPixel), LevelValidator.UnreachableBehindWalls));
        }

        // Q8 answer: a Pipe is never hit and empties through refills, so it is not checked.
        [Test]
        public void Validate_PipeWalledIn_NoUnreachableBehindWalls()
        {
            var level = new LevelBuilder()
                .WithPipe(LevelBuilder.A, 1, 1, 6)
                .WithWall(1, 0, 3, 1).WithWall(1, 4, 3, 1).WithWall(0, 1, 1, 3).WithWall(4, 1, 1, 3)
                .Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.UnreachableBehindWalls));
        }

        // D39: a Wall has no Color and no hit count, so neither is checked.
        [Test]
        public void Validate_Wall_NoElementColorOrHitCountErrors()
        {
            var errors = LevelValidator.Validate(new LevelBuilder().WithWall(0, 0, 2, 3).Build());

            Assert.IsFalse(HasCode(errors, LevelValidator.ElementColorNotInPalette));
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementHitCountInvalid));
        }

        // D20: the Queue column limit is raised above 4 (5 seen in the reference).
        [Test]
        public void Validate_FiveColumnQueue_NoErrors()
        {
            var level = SimTestHelpers.Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA", "BBBBBBBBBB", "AAAAAAAAAA" },
                new[] { "A10", "B10", "A10", "B10", "A10" });

            Assert.AreEqual(5, level.Queue.ColumnCount);
            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // A valid 10-Cell A Snake with two bends in place of ten A Cubes: I1 still holds.
        private static LevelBuilder WithValidSnake() => new LevelBuilder()
            .WithSnake(LevelBuilder.A, (0, 0), (1, 0), (2, 0), (2, 1), (2, 2), (1, 2), (0, 2), (0, 3), (1, 3), (2, 3));

        private static List<string> Codes(LevelData level)
        {
            var codes = new List<string>();
            foreach (var error in LevelValidator.Validate(level))
            {
                codes.Add(error.Code);
            }

            return codes;
        }

        [Test]
        public void Validate_BentSnake_NoErrors()
        {
            CollectionAssert.IsEmpty(LevelValidator.Validate(WithValidSnake().Build()));
        }

        // D44: a head and a nest at least.
        [Test]
        public void Validate_OneCellSnake_SnakeTooShort()
        {
            var level = new LevelBuilder().WithSnake(LevelBuilder.A, (0, 9)).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.SnakeTooShort }, Codes(level));
            Assert.AreEqual(new Coord(0, 9), LevelValidator.Validate(level)[0].Cell);
        }

        // D44: each Cell orthogonally next to the one before; one error per Snake, at the first broken step.
        [Test]
        public void Validate_DiagonalAndJumpSteps_OneSnakePathBrokenAtFirst()
        {
            var level = new LevelBuilder()
                .WithSnake(LevelBuilder.A, (0, 0), (1, 0), (2, 1), (2, 2), (2, 3), (2, 4), (2, 5), (2, 6), (2, 7), (0, 7)).Build();

            var errors = LevelValidator.Validate(level);

            CollectionAssert.AreEqual(new[] { LevelValidator.SnakePathBroken }, Codes(level));
            Assert.AreEqual(new Coord(2, 1), errors[0].Cell);
        }

        // D44: a Snake never crosses itself; a repeated Cell is SnakeSelfOverlap, not an ElementOverlap with itself.
        [Test]
        public void Validate_PathPassesCellTwice_SnakeSelfOverlapOnly()
        {
            var level = new LevelBuilder()
                .WithSnake(LevelBuilder.A, (0, 0), (1, 0), (1, 1), (0, 1), (0, 0), (0, 2), (1, 2), (2, 2), (2, 3), (1, 3), (0, 3)).Build();

            var codes = Codes(level);

            Assert.Contains(LevelValidator.SnakeSelfOverlap, codes);
            CollectionAssert.DoesNotContain(codes, LevelValidator.ElementOverlap);
            Assert.AreEqual(new Coord(0, 0), LevelValidator.Validate(level)[codes.IndexOf(LevelValidator.SnakeSelfOverlap)].Cell);
        }

        // Bounds and overlap use the existing codes, Cell by Cell along the path.
        [Test]
        public void Validate_SnakeOnCubeOrOffBoard_ExistingCodes()
        {
            var onCube = WithValidSnake().WithCell(1, 3, 'A').Build();
            var offBoard = new LevelBuilder().WithSnake(LevelBuilder.A, (5, 9), (5, 10)).Build();

            Assert.Contains(LevelValidator.ElementOverlap, Codes(onCube));
            Assert.Contains(LevelValidator.ElementOutOfBounds, Codes(offBoard));
        }

        // A Snake inside another element's rectangle overlaps only where it shares a Cell; a Hard Pixel inside the
        // Snake's bounding rectangle but off its path is fine.
        [Test]
        public void Validate_HardPixelInsideSnakeRectangleOffPath_NoOverlap()
        {
            var level = WithValidSnake().WithCell(1, 1, '.').WithHardPixel(LevelBuilder.A, 1, 1, 1, 1, 1).Build();

            CollectionAssert.DoesNotContain(Codes(level), LevelValidator.ElementOverlap);
        }

        // D44: a Snake stores no hit count, so ElementHitCountInvalid never fires for it.
        [Test]
        public void Validate_Snake_NoHitCountError()
        {
            CollectionAssert.DoesNotContain(Codes(WithValidSnake().Build()), LevelValidator.ElementHitCountInvalid);
        }

        // D46: Ice lies over Cubes, which keep their place and Hit Demand; no Color is needed.
        [Test]
        public void Validate_IceOverCubes_NoErrors()
        {
            var level = new LevelBuilder().WithIce(0, 0, 2, 2, 20).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D46: Surprise Cubes may lie under Ice.
        [Test]
        public void Validate_IceOverSurpriseCube_NoErrors()
        {
            var level = new LevelBuilder().WithSurprise(0, 0).WithIce(0, 0, 2, 2, 5).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        // D46: no element under or across Ice; reported as IceOverElement, not ElementOverlap.
        [Test]
        public void Validate_IceAcrossHardPixel_IceOverElementOnly()
        {
            var level = new LevelBuilder().WithCell(1, 1, '.').WithHardPixel(LevelBuilder.A, 1, 1, 1, 1, 1).WithIce(0, 0, 3, 3, 5).Build();

            var errors = LevelValidator.Validate(level);

            CollectionAssert.AreEqual(new[] { LevelValidator.IceOverElement }, Codes(level));
            Assert.AreEqual(new Coord(1, 1), errors[0].Cell);
        }

        // Module 19: of two overlapping Ice Blocks the later one is reported, once.
        [Test]
        public void Validate_OverlappingIce_IceOverElementOnTheLaterOne()
        {
            var level = new LevelBuilder().WithIce(0, 0, 2, 2, 5).WithIce(1, 1, 2, 2, 5).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.IceOverElement);

            StringAssert.StartsWith("Element 1 (Ice)", error.Message);
            Assert.AreEqual(new Coord(1, 1), error.Cell);
        }

        // D46: the Cubes outside all Ice (6 in the bottom row) must reach the count.
        [TestCase(6, false)]
        [TestCase(7, true)]
        public void Validate_IceCountAgainstCubesOutside_IceUnbreakableAboveThem(int count, bool isUnbreakable)
        {
            var level = new LevelBuilder().WithIce(0, 0, 6, 9, count).Build();

            Assert.AreEqual(isUnbreakable, Codes(level).Contains(LevelValidator.IceUnbreakable));
        }

        // D46: a small Ice (6 Cubes under it, count 6) breaks first on the 6 Cubes outside and frees its Cubes for a
        // larger one, which then needs at most 12.
        [TestCase(12, false)]
        [TestCase(13, true)]
        public void Validate_SmallIceBreaksFirst_LargerReachableThroughItsCubes(int largeCount, bool isUnbreakable)
        {
            var level = new LevelBuilder().WithIce(0, 1, 6, 8, largeCount).WithIce(0, 0, 6, 1, 6).Build();

            var errors = LevelValidator.Validate(level);

            if (isUnbreakable)
            {
                StringAssert.StartsWith("Element 0 (Ice)", Single(errors, LevelValidator.IceUnbreakable).Message);
            }
            else
            {
                CollectionAssert.IsEmpty(errors);
            }
        }

        // D46: every refill of a Pipe is one more destruction, so its capacity counts toward the Ice.
        [TestCase(10, false)]
        [TestCase(11, true)]
        public void Validate_PipeCapacity_CountsTowardTheIce(int count, bool isUnbreakable)
        {
            var cubes = SimTestHelpers.Level(
                new[] { "AAAAAAAAAA", "BBBBB.....", "..........", "..........", ".........." }, new[] { "A10", "B10" });
            var level = SimTestHelpers.WithElements(
                cubes, SimTestHelpers.Ice(0, 0, 0, 10, 1, count), SimTestHelpers.Pipe(1, SimTestHelpers.ColorOf(cubes, 'B'), 5, 2, 5));

            var codes = Codes(level);

            Assert.AreEqual(isUnbreakable, codes.Contains(LevelValidator.IceUnbreakable));
            Assert.AreEqual(isUnbreakable ? 1 : 0, codes.Count);
        }

        // D46 with D47: a chain counts its total capacity over all stages toward the Ice.
        [TestCase(10, false)]
        [TestCase(11, true)]
        public void Validate_PipeChainTotal_CountsTowardTheIce(int count, bool isUnbreakable)
        {
            var cubes = SimTestHelpers.Level(
                new[] { "AAAAAAAAAA", "BBBBB.....", "..........", "..........", ".........." }, new[] { "A10", "B10" });
            var b = SimTestHelpers.ColorOf(cubes, 'B');
            var level = SimTestHelpers.WithElements(
                cubes, SimTestHelpers.Ice(0, 0, 0, 10, 1, count), SimTestHelpers.PipeChain(1, 5, 2, (b, 2), (b, 3)));

            var codes = Codes(level);

            Assert.AreEqual(isUnbreakable, codes.Contains(LevelValidator.IceUnbreakable));
            Assert.AreEqual(isUnbreakable ? 1 : 0, codes.Count);
        }

        // D47: a chain stage with capacity below 1 is PipeStageInvalid, once, naming the stage; the shared hit
        // count code is not reported for a chain.
        [Test]
        public void Validate_ChainStageCapacityZero_PipeStageInvalidOnly()
        {
            var level = new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.A, 5), (LevelBuilder.B, 0)).Build();

            var errors = LevelValidator.Validate(level);
            var error = Single(errors, LevelValidator.PipeStageInvalid);

            StringAssert.Contains("stage 1", error.Message);
            StringAssert.Contains("capacity 0", error.Message);
            Assert.AreEqual(LevelBuilder.B, error.Color);
            Assert.AreEqual(new Coord(0, 0), error.Cell);
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementHitCountInvalid));
        }

        // D47: a chain stage whose Color is not in the palette is PipeStageInvalid, first stage included; the
        // shared palette code is not reported for a chain.
        [TestCase(0)]
        [TestCase(1)]
        public void Validate_ChainStageColorNotInPalette_PipeStageInvalidOnly(int stage)
        {
            var stages = new[] { (LevelBuilder.A, 5), (LevelBuilder.B, 5) };
            stages[stage] = (new ColorId(7), 5);
            var level = new LevelBuilder().WithPipeChain(0, 0, stages).Build();

            var errors = LevelValidator.Validate(level);
            var error = Single(errors, LevelValidator.PipeStageInvalid);

            StringAssert.Contains($"stage {stage}", error.Message);
            StringAssert.Contains("not in the 2-entry palette", error.Message);
            Assert.IsNull(error.Color);
            Assert.IsFalse(HasCode(errors, LevelValidator.ElementColorNotInPalette));
        }

        // D47: a one-stage Pipe keeps today's codes and never reports PipeStageInvalid.
        [Test]
        public void Validate_OneStagePipeColorNotInPalette_ElementColorNotInPaletteNotPipeStageInvalid()
        {
            var level = new LevelBuilder().WithPipe(new ColorId(7), 0, 0, 5).Build();

            var errors = LevelValidator.Validate(level);

            Assert.IsTrue(HasCode(errors, LevelValidator.ElementColorNotInPalette));
            Assert.IsFalse(HasCode(errors, LevelValidator.PipeStageInvalid));
        }

        // D47: PipeWithoutCubes is checked per stage, once per Pipe and Color.
        [Test]
        public void Validate_ChainStageColorWithoutCubes_PipeWithoutCubesOncePerColor()
        {
            var c = new ColorId(2);
            var level = new LevelBuilder().WithExtraColor("gamma", 'C').WithPipeChain(0, 0, (LevelBuilder.A, 5), (c, 5), (c, 3)).Build();

            var errors = LevelValidator.Validate(level);
            var error = Single(errors, LevelValidator.PipeWithoutCubes);

            Assert.AreEqual(c, error.Color);
            Assert.IsFalse(HasCode(errors, LevelValidator.UnusedColor), "a stage Color is used by the Pipe");
        }

        // D47: every stage Color is checked, not only the first.
        [Test]
        public void Validate_ChainEveryStageColorHasCubes_NoPipeWithoutCubes()
        {
            var level = new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.A, 5), (LevelBuilder.B, 5), (LevelBuilder.A, 4)).Build();

            Assert.IsFalse(HasCode(LevelValidator.Validate(level), LevelValidator.PipeWithoutCubes));
        }

        // Module 19: a count below 1 uses the shared hit count code.
        [Test]
        public void Validate_IceCountZero_ElementHitCountInvalid()
        {
            var level = new LevelBuilder().WithIce(0, 0, 2, 2, 0).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.ElementHitCountInvalid }, Codes(level));
        }

        // Module 19: an Ice over empty Cells only would stay after the win.
        [Test]
        public void Validate_IceOverEmptyCellsOnly_IceWithoutCubes()
        {
            var cubes = SimTestHelpers.Level(new[] { "..........", "AAAAAAAAAA" }, new[] { "A10" });
            var level = SimTestHelpers.WithElements(cubes, SimTestHelpers.Ice(0, 0, 0, 2, 1, 1));

            var error = Single(LevelValidator.Validate(level), LevelValidator.IceWithoutCubes);

            Assert.AreEqual(new Coord(0, 0), error.Cell);
            Assert.AreEqual(1, Codes(level).Count);
        }

        // D21: the Cubes under Ice keep their own Hit Demand; Ice adds none.
        [Test]
        public void HitDemand_CubesUnderIce_StillCounted()
        {
            var level = new LevelBuilder().WithIce(0, 0, 6, 2, 5).Build();

            CollectionAssert.AreEqual(new[] { 30, 30 }, HitDemand.PerColor(level));
        }

        // D56: a Plank of 2 over Cubes with two Hammers (column 0 row 2, column 1 row 2) is valid.
        private static LevelBuilder WithValidPlank() => new LevelBuilder().WithPlank(0, 0, 2, 2, 2).WithHammer(0, 2).WithHammer(1, 2);

        [Test]
        public void Validate_PlankWithMatchingHammers_NoErrors()
        {
            CollectionAssert.IsEmpty(Codes(WithValidPlank().Build()));
        }

        // D56, D21: Hammers carry no Ammo and the Cubes under the Plank keep their own Hit Demand; I1 is unchanged.
        [Test]
        public void HitDemand_CubesUnderPlank_StillCountedHammersAddNoAmmo()
        {
            var level = WithValidPlank().Build();

            CollectionAssert.AreEqual(new[] { 30, 30 }, HitDemand.PerColor(level));
            CollectionAssert.DoesNotContain(Codes(level), LevelValidator.AmmoMismatch);
        }

        // Module 25: the Hammers' Color 0 placeholder never counts as a used palette Color.
        [Test]
        public void Validate_HammersOnlyPlaceholderColor_UnusedColorStillReported()
        {
            // Color A (id 0) has no Cube and no Shooter; only the Hammer carries Color 0 as a placeholder.
            var builder = new LevelBuilder().WithEmptyBoard();
            for (var x = 0; x < 6; x++)
            {
                builder.WithCell(x, 0, 'B');
            }

            for (var x = 0; x < 4; x++)
            {
                builder.WithCell(x, 1, 'B');
            }

            builder.WithoutShooter(0, 0).WithoutShooter(1, 0).WithoutShooter(2, 0).WithoutShooter(0, 1).WithoutShooter(1, 1).WithoutShooter(2, 1)
                .WithHammer(0, 0).WithShooter(0, 1, LevelBuilder.B, 10).WithPlank(0, 0, 1, 1, 1);
            var level = builder.Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.UnusedColor);

            Assert.AreEqual(LevelBuilder.A, error.Color);
            CollectionAssert.AreEqual(new[] { LevelValidator.UnusedColor }, Codes(level));
        }

        [Test]
        public void Validate_HammerCountDiffersFromPlank_HammerCountMismatch()
        {
            var level = new LevelBuilder().WithPlank(0, 0, 2, 2, 3).WithHammer(0, 2).WithHammer(1, 2).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.HammerCountMismatch }, Codes(level));
        }

        [Test]
        public void Validate_HammersWithoutPlank_HammerCountMismatch()
        {
            var level = new LevelBuilder().WithHammer(0, 2).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.HammerCountMismatch);

            StringAssert.Contains("no Plank", error.Message);
        }

        [Test]
        public void Validate_PlankWithoutHammers_HammerCountMismatch()
        {
            var level = new LevelBuilder().WithPlank(0, 0, 2, 2, 1).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.HammerCountMismatch }, Codes(level));
        }

        // D56: a count below 1 is ElementHitCountInvalid, as for Ice.
        [TestCase(0)]
        [TestCase(-1)]
        public void Validate_PlankCountBelowOne_ElementHitCountInvalid(int count)
        {
            var level = new LevelBuilder().WithPlank(0, 0, 2, 2, count).Build();

            CollectionAssert.Contains(Codes(level), LevelValidator.ElementHitCountInvalid);
        }

        [Test]
        public void Validate_TwoPlanks_TooManyPlanksOnTheSecond()
        {
            var level = new LevelBuilder().WithPlank(0, 0, 2, 2, 1).WithPlank(3, 3, 2, 2, 1).WithHammer(0, 2).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.TooManyPlanks);

            StringAssert.StartsWith("Element 1 (Plank)", error.Message);
            CollectionAssert.AreEqual(new[] { LevelValidator.TooManyPlanks }, Codes(level));
        }

        // D56: no element under or across the Plank; reported as PlankOverElement, not ElementOverlap.
        [Test]
        public void Validate_PlankAcrossHardPixel_PlankOverElementOnly()
        {
            var level = WithValidPlank().WithCell(1, 1, '.').WithHardPixel(LevelBuilder.A, 1, 1, 1, 1, 1).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.PlankOverElement);

            Assert.AreEqual(new Coord(1, 1), error.Cell);
            CollectionAssert.AreEqual(new[] { LevelValidator.PlankOverElement }, Codes(level));
        }

        // D56: Ice and a Plank never overlap; reported once, on the Plank, whichever came first.
        [TestCase(true)]
        [TestCase(false)]
        public void Validate_PlankOverlapsIce_PlankOverElementOnPlankOnly(bool isIceFirst)
        {
            var builder = new LevelBuilder();
            builder = isIceFirst
                ? builder.WithIce(1, 1, 2, 2, 1).WithPlank(0, 0, 2, 2, 2)
                : builder.WithPlank(0, 0, 2, 2, 2).WithIce(1, 1, 2, 2, 1);
            var level = builder.WithHammer(0, 2).WithHammer(1, 2).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.PlankOverElement);

            StringAssert.Contains("(Plank)", error.Message);
            CollectionAssert.AreEqual(new[] { LevelValidator.PlankOverElement }, Codes(level));
        }

        [Test]
        public void Validate_PlankOverEmptyCellsOnly_PlankWithoutCubes()
        {
            var level = WithValidPlank().WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(0, 1, '.').WithCell(1, 1, '.').Build();

            CollectionAssert.Contains(Codes(level), LevelValidator.PlankWithoutCubes);
        }

        // D56: Surprise Cubes may lie under the Plank.
        [Test]
        public void Validate_SurpriseUnderPlank_NoErrors()
        {
            CollectionAssert.IsEmpty(Codes(WithValidPlank().WithSurprise(1, 1).Build()));
        }

        // D56: a Hammer is never Hidden, Locked, Linked or inside a Tube; only HammerFlagsInvalid is reported.
        [Test]
        public void Validate_HiddenHammer_HammerFlagsInvalid()
        {
            var level = WithValidPlank().WithHidden(0, 2).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.HammerFlagsInvalid }, Codes(level));
        }

        [Test]
        public void Validate_LockedHammer_HammerFlagsInvalidNotKeyLockMismatch()
        {
            var level = WithValidPlank().WithLocked(0, 2).Build();

            CollectionAssert.AreEqual(new[] { LevelValidator.HammerFlagsInvalid }, Codes(level));
        }

        [Test]
        public void Validate_LinkedHammer_HammerFlagsInvalid()
        {
            var level = WithValidPlank().WithLink(0, (0, 2), (1, 2)).Build();

            var errors = LevelValidator.Validate(level);

            Assert.AreEqual(2, errors.Count);
            Assert.IsTrue(HasCode(errors, LevelValidator.HammerFlagsInvalid));
            Assert.AreEqual(0, errors[0].LinkId);
        }

        [Test]
        public void Validate_HammerInTube_HammerFlagsInvalid()
        {
            var plain = WithValidPlank().Build();
            var cells = new List<QueueCell>();
            foreach (var cell in plain.Queue.Cells)
            {
                cells.Add(cell.Column == 0 && cell.Row == 2
                    ? new QueueCell(0, 2, new[] { ShooterDef.Hammer(), new ShooterDef(LevelBuilder.A, 10, false) }, null)
                    : cell);
            }

            var level = new LevelData(plain.Id, plain.Name, plain.Palette, plain.Board, new QueueLayout(plain.Queue.ColumnCount, cells),
                plain.TrayCount, plain.SlotCount, plain.Elements);

            CollectionAssert.Contains(Codes(level), LevelValidator.HammerFlagsInvalid);
        }

        // Module 25: the Cubes under a Plank count as outside Ice for IceUnbreakable (Hammers open it without destructions).
        [Test]
        public void Validate_IceCountNeedsCubesUnderPlank_NotUnbreakable()
        {
            // Ice over rows 0..8; the only 6 Cubes outside it, row 9, are all under the Plank and still reach the Ice's count of 6.
            var level = new LevelBuilder().WithIce(0, 0, 6, 9, 6).WithPlank(0, 9, 6, 1, 2).WithHammer(0, 2).WithHammer(1, 2).Build();

            CollectionAssert.IsEmpty(Codes(level));
        }

        // D63, H3a: a group needs one Tray per member at once and parks whole, so it must fit both counts.
        [Test]
        public void Validate_LinkOfThreeOnTwoTraysAndTwoSlots_LargerThanTraysAndSlots()
        {
            var level = new LevelBuilder().WithLink(0, (0, 0), (1, 0), (2, 0)).WithTrayCount(2).WithSlotCount(2).Build();

            var errors = LevelValidator.Validate(level);

            var trays = Single(errors, LevelValidator.LinkGroupLargerThanTrays);
            Assert.AreEqual(0, trays.LinkId);
            StringAssert.Contains("3 members", trays.Message);
            StringAssert.Contains("2 Trays", trays.Message);
            Assert.AreEqual(0, Single(errors, LevelValidator.LinkGroupLargerThanSlots).LinkId);
        }

        // D63: more members than Slots alone is its own error; it could never park.
        [Test]
        public void Validate_LinkOfThreeOnFiveTraysAndTwoSlots_OnlyLargerThanSlots()
        {
            var level = new LevelBuilder().WithLink(0, (0, 0), (1, 0), (2, 0)).WithSlotCount(2).Build();

            var codes = Codes(level);

            CollectionAssert.AreEqual(new[] { LevelValidator.LinkGroupLargerThanSlots }, codes);
        }

        // D63: a group that fits exactly is fine.
        [Test]
        public void Validate_LinkOfThreeOnThreeTraysAndSlots_NoLinkError()
        {
            var level = new LevelBuilder().WithLink(0, (0, 0), (1, 0), (2, 0)).WithTrayCount(3).WithSlotCount(3).Build();

            CollectionAssert.IsEmpty(Codes(level));
        }

        // D63, H3b: interlocked diagonal links wait for each other's columns; both groups are reported.
        [Test]
        public void Validate_InterlockedLinks_LinkDeadlockPerGroup()
        {
            var level = new LevelBuilder().WithLink(0, (0, 0), (1, 1)).WithLink(1, (1, 0), (0, 1)).Build();

            var errors = LevelValidator.Validate(level);

            var deadlocks = new List<int?>();
            foreach (var error in errors)
            {
                if (error.Code == LevelValidator.LinkDeadlock)
                {
                    deadlocks.Add(error.LinkId);
                }
            }

            CollectionAssert.AreEqual(new int?[] { 0, 1 }, deadlocks);
        }

        // D20: a diagonal link alone opens once the other column advances; no deadlock.
        [Test]
        public void Validate_DiagonalLinkBehindUnlinkedFront_NoDeadlock()
        {
            var level = new LevelBuilder().WithLink(0, (0, 0), (1, 1)).Build();

            CollectionAssert.DoesNotContain(Codes(level), LevelValidator.LinkDeadlock);
        }

        // Module 29: the stall check follows at most MaxLockCount Locks (64, one bit each).
        [TestCase(64, false)]
        [TestCase(65, true)]
        public void Validate_LockCount_TooManyLocksAboveTheLimit(int locks, bool isRejected)
        {
            Assert.AreEqual(64, LevelValidator.MaxLockCount);
            var builder = new LevelBuilder().WithColumnCount(6);
            var placed = 0;
            for (var row = 0; placed < locks; row++)
            {
                for (var column = 0; column < 6 && placed < locks; column++)
                {
                    builder.WithShooter(column, row, LevelBuilder.A, 10).WithLocked(column, row);
                    placed++;
                }
            }

            var codes = Codes(builder.Build());

            Assert.AreEqual(isRejected, codes.Contains(LevelValidator.TooManyLocks));
        }

        // D59 (owner, Module 29): a later chain stage whose Colour has no Cube is PipeWithoutCubes, as for the first stage.
        [Test]
        public void Validate_ChainLaterStageColourWithoutCubes_PipeWithoutCubes()
        {
            var builder = new LevelBuilder().WithExtraColor("gamma", 'C');
            var level = builder.WithPipeChain(0, 0, (LevelBuilder.A, 3), (new ColorId(2), 4)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.PipeWithoutCubes);

            Assert.AreEqual(new ColorId(2), error.Color);
        }
    }
}
