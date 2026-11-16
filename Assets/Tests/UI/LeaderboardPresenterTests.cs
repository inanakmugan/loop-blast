using System;
using System.Linq;
using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 36 (D70): the leaderboard rows and the player's place for several progressions.</summary>
    public sealed class LeaderboardPresenterTests
    {
        private static readonly string[] First = { "Sunny", "Mint", "Turbo", "Lucky", "Fuzzy", "Brave", "Jolly", "Swift" };
        private static readonly string[] Second = { "Otter", "Comet", "Panda", "Rocket", "Pebble", "Falcon", "Muffin", "Tiger" };

        private static LeaderboardRoster Roster() =>
            LeaderboardRoster.Generate(new LeaderboardSettings(3636, 49, 0, 50, First, Second, "You"), LevelTierTable.Default.LevelCount);

        private static (UiTestSession Test, LeaderboardPresenter Board) WithWins(int wins)
        {
            var test = new UiTestSession();
            test.WinLevels(wins);
            return (test, new LeaderboardPresenter(Roster(), test.Session));
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(20)]
        public void Rows_PlayerOncePlacedByLevelsCompleted(int wins)
        {
            var (_, board) = WithWins(wins);

            var rows = board.Rows();

            Assert.AreEqual(50, rows.Count);
            Assert.AreEqual(50, board.RowCount);
            Assert.AreEqual(1, rows.Count(r => r.Entry.IsPlayer));
            var player = rows[board.PlayerIndex];
            Assert.IsTrue(player.Entry.IsPlayer);
            Assert.AreEqual(wins, player.Entry.LevelsCompleted);
            Assert.IsTrue(rows.Take(board.PlayerIndex).All(r => r.Entry.LevelsCompleted > wins), "everyone above has more");
            Assert.IsTrue(rows.Skip(board.PlayerIndex + 1).All(r => r.Entry.LevelsCompleted <= wins), "ties sit below the player");
        }

        [Test]
        public void MoreWins_PlaceRises()
        {
            var (test, board) = WithWins(2);
            var before = board.PlayerIndex;

            test.WinLevels(20);

            Assert.Less(board.PlayerIndex, before);
        }

        [Test]
        public void Rows_RanksAreOneBasedInOrder()
        {
            var (_, board) = WithWins(3);

            var rows = board.Rows();

            for (var i = 0; i < rows.Count; i++)
            {
                Assert.AreEqual(i + 1, rows[i].Rank);
            }

            Assert.AreEqual("1", rows[0].RankText);
        }

        [Test]
        public void LevelsText_SingularAndPlural()
        {
            Assert.AreEqual("1 level", new LeaderboardRow(1, new LeaderboardEntry("A", 1, false)).LevelsText);
            Assert.AreEqual("12 levels", new LeaderboardRow(1, new LeaderboardEntry("A", 12, false)).LevelsText);
            Assert.AreEqual("0 levels", new LeaderboardRow(1, new LeaderboardEntry("A", 0, false)).LevelsText);
        }

        [Test]
        public void ScrollFor_MiddleRow_Centred()
        {
            // 50 rows of 2 in a page of 10: row 20 spans 40..42, its centre 41 sits at 5 below the top.
            Assert.AreEqual(36f, LeaderboardPresenter.ScrollFor(20, 50, 2f, 10f), 1e-4f);
        }

        [Test]
        public void ScrollFor_TopRows_StaysAtTheStart()
        {
            Assert.AreEqual(0f, LeaderboardPresenter.ScrollFor(1, 50, 2f, 10f));
        }

        [Test]
        public void ScrollFor_LastRow_StaysAtTheEnd()
        {
            Assert.AreEqual(90f, LeaderboardPresenter.ScrollFor(49, 50, 2f, 10f), 1e-4f);
            Assert.AreEqual(90f, LeaderboardPresenter.MaxScroll(50, 2f, 10f), 1e-4f);
        }

        [Test]
        public void ScrollFor_AllRowsFit_Zero()
        {
            Assert.AreEqual(0f, LeaderboardPresenter.ScrollFor(3, 4, 2f, 10f));
        }

        [Test]
        public void ScrollFor_NoRowHeight_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => LeaderboardPresenter.ScrollFor(0, 5, 0f, 10f));
        }

        [Test]
        public void Labels_DemoAndTitle()
        {
            Assert.AreEqual("Demo", LeaderboardPresenter.DemoLabel);
            Assert.AreEqual("Leaderboard", LeaderboardPresenter.Title);
        }
    }
}
