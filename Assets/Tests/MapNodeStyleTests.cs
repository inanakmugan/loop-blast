using LoopBlast.Runtime;
using LoopBlast.UI;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 39 (D73): won nodes green with a check, the current node in its tier colour with a ring, locked nodes grey.</summary>
    public sealed class MapNodeStyleTests
    {
        private static readonly Color Hard = new Color(0.9f, 0.3f, 0.4f, 1f);
        private static readonly Color Won = new Color(0.35f, 0.78f, 0.42f, 1f);
        private static readonly Color Locked = new Color(0.72f, 0.7f, 0.78f, 1f);

        // Won and locked colours apply whatever the tier.
        [Test]
        public void PadColor_WonGreenLockedGrey_CurrentKeepsTheTier()
        {
            Assert.AreEqual(Won, MapNodeStyle.PadColor(MapNodeState.Won, Hard, Won, Locked));
            Assert.AreEqual(Locked, MapNodeStyle.PadColor(MapNodeState.Locked, Hard, Won, Locked));
            Assert.AreEqual(Hard, MapNodeStyle.PadColor(MapNodeState.Current, Hard, Won, Locked));
        }

        [Test]
        public void Marks_CheckOnWon_RingOnCurrent_NumberElsewhere()
        {
            Assert.IsTrue(MapNodeStyle.HasCheck(MapNodeState.Won));
            Assert.IsFalse(MapNodeStyle.HasCheck(MapNodeState.Current));
            Assert.IsFalse(MapNodeStyle.HasCheck(MapNodeState.Locked));
            Assert.IsTrue(MapNodeStyle.HasRing(MapNodeState.Current));
            Assert.IsFalse(MapNodeStyle.HasRing(MapNodeState.Won));
            Assert.IsFalse(MapNodeStyle.HasRing(MapNodeState.Locked));
            Assert.IsFalse(MapNodeStyle.IsNumberShown(MapNodeState.Won));
            Assert.IsTrue(MapNodeStyle.IsNumberShown(MapNodeState.Current));
            Assert.IsTrue(MapNodeStyle.IsNumberShown(MapNodeState.Locked));
        }

        [Test]
        public void NumberAlpha_DimmedOnlyWhenLocked()
        {
            Assert.AreEqual(0.55f, MapNodeStyle.NumberAlpha(MapNodeState.Locked, 0.45f), 1e-5f);
            Assert.AreEqual(1f, MapNodeStyle.NumberAlpha(MapNodeState.Current, 0.45f));
        }

        // Hard and Very Hard labels stay in the tier colour on every state.
        [Test]
        public void LabelColor_TheTierColour()
        {
            Assert.AreEqual(Hard, MapNodeStyle.LabelColor(Hard));
        }

        [Test]
        public void RingSide_PastThePadOnEachSide()
        {
            Assert.AreEqual(2.4f + 2f * 0.22f, MapNodeStyle.RingSide(2.4f, 0.22f), 1e-5f);
        }
    }
}
