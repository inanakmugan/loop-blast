using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ShooterPopupModelTests
    {
        [Test]
        public void AmmoChoices_Always_TenToFiftyInAmmoUnits()
        {
            CollectionAssert.AreEqual(new[] { 10, 20, 30, 40, 50 }, ShooterPopupModel.AmmoChoices);
            foreach (var ammo in ShooterPopupModel.AmmoChoices)
            {
                Assert.AreEqual(0, ammo % LevelValidator.AmmoUnit);
            }
        }

        [Test]
        public void Constructor_ColorAndAmmoInRange_Preselected()
        {
            var model = new ShooterPopupModel(3, 2, 40);

            Assert.AreEqual(2, model.Color);
            Assert.AreEqual(40, model.Ammo);
        }

        [Test]
        public void Constructor_ColorOutOfRangeAndAmmoNotAChoice_ClampedAndFirstChoice()
        {
            var model = new ShooterPopupModel(3, 7, 60);

            Assert.AreEqual(2, model.Color);
            Assert.AreEqual(10, model.Ammo);
        }

        [Test]
        public void TryChoose_ColorSelected_YieldsColorAndAmmoAndRemembersAmmo()
        {
            var model = new ShooterPopupModel(3, 0, 10);
            model.SelectColor(1);

            var chosen = model.TryChoose(30, out var color, out var ammo);

            Assert.IsTrue(chosen);
            Assert.AreEqual((1, 30), (color, ammo));
            Assert.AreEqual(30, model.Ammo);
        }

        [Test]
        public void TryChoose_EmptyPalette_NothingChosen()
        {
            var model = new ShooterPopupModel(0, 0, 10);

            Assert.AreEqual(-1, model.Color);
            Assert.IsFalse(model.TryChoose(10, out _, out _));
        }

        [Test]
        public void TryChoose_AmmoNotAChoice_NothingChosen()
        {
            var model = new ShooterPopupModel(2, 0, 10);

            Assert.IsFalse(model.TryChoose(25, out _, out _));
            Assert.AreEqual(10, model.Ammo);
        }

        [Test]
        public void SelectColor_OutOfRange_Ignored()
        {
            var model = new ShooterPopupModel(2, 1, 10);

            model.SelectColor(5);
            model.SelectColor(-1);

            Assert.AreEqual(1, model.Color);
        }

        // Module 12: the edit popup shows a Locked toggle; the add popup does not.
        [Test]
        public void Constructor_EditWithLockState_HasToggleStartingThere()
        {
            var model = new ShooterPopupModel(2, 0, 10, true);

            Assert.IsTrue(model.HasLockToggle);
            Assert.IsTrue(model.IsLocked);
            model.SetLocked(false);
            Assert.IsFalse(model.IsLocked);
        }

        [Test]
        public void Constructor_Add_NoToggleSetLockedIgnored()
        {
            var model = new ShooterPopupModel(2, 0, 10);

            model.SetLocked(true);

            Assert.IsFalse(model.HasLockToggle);
            Assert.IsFalse(model.IsLocked);
        }

        [Test]
        public void Constructor_NegativePaletteCount_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new ShooterPopupModel(-1, 0, 10));
        }
    }
}
