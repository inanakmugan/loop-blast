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

        // I1: per color, total queue ammo equals cube count.
        [Test]
        public void Validate_AmmoExceedsCubes_ReportsAmmoMismatchForThatColor()
        {
            var level = new LevelBuilder().WithAmmo(0, 0, 20).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.AmmoMismatch);

            Assert.AreEqual(LevelBuilder.A, error.Color);
            StringAssert.Contains("40", error.Message);
            StringAssert.Contains("30", error.Message);
        }

        // I1a: cube count per color is a multiple of 10.
        [Test]
        public void Validate_CubeCountNotMultipleOf10_ReportsColor()
        {
            var level = new LevelBuilder().WithCell(0, 0, '.').Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.CubeCountNotMultipleOf10);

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

        [Test]
        public void Validate_LinkPairWithGap_ReportsLinkNotChain()
        {
            var level = new LevelBuilder().WithLink(4, (0, 0), (2, 0)).Build();

            var error = Single(LevelValidator.Validate(level), LevelValidator.LinkNotChain);

            Assert.AreEqual(4, error.LinkId);
            Assert.AreEqual(0, error.Column);
            Assert.AreEqual(0, error.Row);
            StringAssert.Contains("(column 2, row 0)", error.Message);
        }

        [Test]
        public void Validate_LShapedLinkTriple_NoErrors()
        {
            var level = new LevelBuilder().WithLink(1, (0, 0), (1, 0), (1, 1)).Build();

            CollectionAssert.IsEmpty(LevelValidator.Validate(level));
        }

        [Test]
        public void Validate_LinkTripleMissingMiddle_ReportsLinkNotChain()
        {
            var level = new LevelBuilder().WithLink(2, (0, 0), (2, 0), (2, 1)).Build();

            var errors = LevelValidator.Validate(level);

            var error = Single(errors, LevelValidator.LinkNotChain);
            Assert.AreEqual(2, error.LinkId);
            Assert.IsFalse(HasCode(errors, LevelValidator.AmmoMismatch));
        }
    }
}
