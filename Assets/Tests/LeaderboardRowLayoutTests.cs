using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 42 (D76): the leaderboard's medal rows and the header's "Demo" label.</summary>
    public sealed class LeaderboardRowLayoutTests
    {
        private const float Tolerance = 0.0001f;

        [TestCase(1, true)]
        [TestCase(2, true)]
        [TestCase(3, true)]
        [TestCase(4, false)]
        [TestCase(0, false)]
        [TestCase(50, false)]
        public void HasMedal_GoldSilverBronzeOnly(int rank, bool expected) => Assert.AreEqual(expected, LeaderboardRowLayout.HasMedal(rank));

        [Test]
        public void RankX_AFractionAcrossFromTheLeftEdge()
        {
            Assert.AreEqual(-8f + 16f * 0.07f, LeaderboardRowLayout.RankX(16f, 0.07f), Tolerance);
        }

        [Test]
        public void MedalHeight_AShareOfThePitch_RowsDoNotGrow()
        {
            Assert.AreEqual(1.7f, LeaderboardRowLayout.MedalHeight(1.7f, 1f), Tolerance);
            Assert.AreEqual(0.85f, LeaderboardRowLayout.MedalHeight(1.7f, 0.5f), Tolerance);
        }

        [Test]
        public void NumberCenter_OnTheFaceBelowTheMedalsCentre()
        {
            var center = new Vector2(-6.88f, 0f);

            var number = LeaderboardRowLayout.NumberCenter(center, 1.7f, 0.34f);

            Assert.AreEqual(center.x, number.x, Tolerance);
            Assert.AreEqual(-0.5f * 1.7f + 0.34f * 1.7f, number.y, Tolerance);
            Assert.Less(number.y, center.y, "the ribbon is on top, so the face is below the picture's centre");
            Assert.AreEqual(center, LeaderboardRowLayout.NumberCenter(center, 1.7f, 0.5f));
        }

        [Test]
        public void DemoLeft_AGapRightOfTheRibbon()
        {
            Assert.AreEqual(4.8f, LeaderboardRowLayout.DemoLeft(9f, 0.3f), Tolerance);
        }
    }
}
