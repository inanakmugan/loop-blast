using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 50 device fixes: the "Your name" dialog is centred as every dialog, and sits at the top of the safe rect
    /// while the phone keyboard is open, so Save, Cancel and the typed name stay above the keyboard; the config checks
    /// that the gap and the dialog fit the share of the screen a keyboard leaves free.
    /// </summary>
    public sealed class NameEditPlacementTests
    {
        private const float Tolerance = 1e-4f;
        private static readonly Rect Safe = new Rect(-9f, -16f, 18f, 32f);

        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Center_KeyboardClosed_SafeCentre()
        {
            Assert.AreEqual(Safe.center, NameEditPlacement.Center(Safe, 8f, 1f, false));
        }

        [Test]
        public void Center_KeyboardOpen_TopOneGapBelowTheSafeTop()
        {
            const float height = 8f;
            const float gap = 1f;

            var center = NameEditPlacement.Center(Safe, height, gap, true);

            Assert.AreEqual(Safe.center.x, center.x, Tolerance);
            Assert.AreEqual(Safe.yMax - gap, center.y + height / 2f, Tolerance, "the panel's top edge");
        }

        [Test]
        public void Defaults_DialogFitsAboveHalfTheScreen()
        {
            var height = NameEditLayout.From(config.NameEditSizes).Height;

            Assert.IsTrue(NameEditPlacement.FitsAboveKeyboard(height, config.NameKeyboardTopGap, 2f * Layout.ReferenceHalfHeight,
                config.NameKeyboardFreeShare));
            CollectionAssert.IsEmpty(config.Validate());
        }

        [TestCase(7f, 1f, 32f, 0.25f, true)]
        [TestCase(7.1f, 1f, 32f, 0.25f, false)]
        public void FitsAboveKeyboard_GapPlusHeightAgainstTheFreeShare(float height, float gap, float screen, float share, bool fits)
        {
            Assert.AreEqual(fits, NameEditPlacement.FitsAboveKeyboard(height, gap, screen, share));
        }

        [Test]
        public void Validate_GapUnderThePlateOrDialogTooTallForTheShare_Named()
        {
            var serialized = new UnityEditor.SerializedObject(config);
            serialized.FindProperty("nameKeyboardTopGap").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("nameKeyboardTopGap 0 is less than", string.Join(" ", config.Validate()));

            serialized.FindProperty("nameKeyboardTopGap").floatValue = 1f;
            serialized.FindProperty("nameKeyboardFreeShare").floatValue = 0.1f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("does not fit the top nameKeyboardFreeShare", string.Join(" ", config.Validate()));
        }
    }
}
