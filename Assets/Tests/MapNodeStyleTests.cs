using LoopBlast.Meta;
using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 40 (D74): won nodes show a check, the others their number; the tier's image in every state; the PLAY pill on the current node.</summary>
    public sealed class MapNodeStyleTests
    {
        private static readonly Color Hard = new Color(1f, 0.7f, 0.2f, 1f);
        private static readonly Color VeryHard = new Color(1f, 0.4f, 0.4f, 1f);

        [Test]
        public void Marks_CheckOnWon_NumberElsewhere()
        {
            Assert.IsTrue(MapNodeStyle.HasCheck(MapNodeState.Won));
            Assert.IsFalse(MapNodeStyle.HasCheck(MapNodeState.Current));
            Assert.IsFalse(MapNodeStyle.HasCheck(MapNodeState.Locked));
            Assert.IsFalse(MapNodeStyle.IsNumberShown(MapNodeState.Won));
            Assert.IsTrue(MapNodeStyle.IsNumberShown(MapNodeState.Current));
            Assert.IsTrue(MapNodeStyle.IsNumberShown(MapNodeState.Locked));
        }

        [Test]
        public void NumberAlpha_DimmedOnlyWhenLocked()
        {
            Assert.AreEqual(0.85f, MapNodeStyle.NumberAlpha(MapNodeState.Locked, 0.15f), 1e-5f);
            Assert.AreEqual(1f, MapNodeStyle.NumberAlpha(MapNodeState.Current, 0.15f));
        }

        // A Hard or Very Hard level has its tier's image in every state; the check marks it won.
        [TestCase(MapNodeState.Current, DifficultyTier.Normal, MapNodeImage.Current)]
        [TestCase(MapNodeState.Locked, DifficultyTier.Normal, MapNodeImage.Locked)]
        [TestCase(MapNodeState.Won, DifficultyTier.Normal, MapNodeImage.Won)]
        [TestCase(MapNodeState.Current, DifficultyTier.Hard, MapNodeImage.Hard)]
        [TestCase(MapNodeState.Locked, DifficultyTier.Hard, MapNodeImage.Hard)]
        [TestCase(MapNodeState.Won, DifficultyTier.Hard, MapNodeImage.Hard)]
        [TestCase(MapNodeState.Current, DifficultyTier.VeryHard, MapNodeImage.VeryHard)]
        [TestCase(MapNodeState.Locked, DifficultyTier.VeryHard, MapNodeImage.VeryHard)]
        [TestCase(MapNodeState.Won, DifficultyTier.VeryHard, MapNodeImage.VeryHard)]
        public void ImageOf_StateAndTier(MapNodeState state, DifficultyTier tier, MapNodeImage expected)
        {
            Assert.AreEqual(expected, MapNodeStyle.ImageOf(state, tier));
        }

        [Test]
        public void PlayPill_CurrentOnly_TierLabelMovesBelowIt()
        {
            Assert.IsTrue(MapNodeStyle.HasPlayPill(MapNodeState.Current));
            Assert.IsFalse(MapNodeStyle.HasPlayPill(MapNodeState.Won));
            Assert.IsFalse(MapNodeStyle.HasPlayPill(MapNodeState.Locked));
            Assert.AreEqual(2.7f, MapNodeStyle.LabelDrop(MapNodeState.Current, 1.75f, 2.7f));
            Assert.AreEqual(1.75f, MapNodeStyle.LabelDrop(MapNodeState.Locked, 1.75f, 2.7f));
            Assert.AreEqual(1.75f, MapNodeStyle.LabelDrop(MapNodeState.Won, 1.75f, 2.7f));
        }

        // Gold up to the current node, cream beyond it.
        [Test]
        public void IsPathWalked_UpToTheCurrentNode()
        {
            Assert.IsTrue(MapNodeStyle.IsPathWalked(MapNodeState.Won));
            Assert.IsTrue(MapNodeStyle.IsPathWalked(MapNodeState.Current));
            Assert.IsFalse(MapNodeStyle.IsPathWalked(MapNodeState.Locked));
        }

        [Test]
        public void LabelColor_ByTier()
        {
            Assert.AreEqual(Hard, MapNodeStyle.LabelColor(DifficultyTier.Hard, Hard, VeryHard));
            Assert.AreEqual(VeryHard, MapNodeStyle.LabelColor(DifficultyTier.VeryHard, Hard, VeryHard));
        }
    }
}
