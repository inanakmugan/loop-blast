using LoopBlast.Meta;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MapPresenterTests
    {
        [Test]
        public void Nodes_NewPlayer_FirstCurrentRestLocked()
        {
            var t = new UiTestSession();
            var nodes = new MapPresenter(t.Session).Nodes();

            Assert.AreEqual(LevelTierTable.Default.LevelCount, nodes.Count);
            Assert.AreEqual(MapNodeState.Current, nodes[0].State);
            for (var i = 1; i < nodes.Count; i++)
            {
                Assert.AreEqual(MapNodeState.Locked, nodes[i].State, $"level {i + 1}");
            }
        }

        [Test]
        public void Nodes_ThreeWon_WonCurrentLocked()
        {
            var t = new UiTestSession();
            t.WinLevels(3);
            var presenter = new MapPresenter(t.Session);

            Assert.AreEqual(MapNodeState.Won, presenter.NodeOf(1).State);
            Assert.AreEqual(MapNodeState.Won, presenter.NodeOf(3).State);
            Assert.AreEqual(MapNodeState.Current, presenter.NodeOf(4).State);
            Assert.AreEqual(MapNodeState.Locked, presenter.NodeOf(5).State);
        }

        [Test]
        public void Nodes_TierLabels_HardAndVeryHardOnly()
        {
            var t = new UiTestSession();
            var presenter = new MapPresenter(t.Session);

            Assert.AreEqual(DifficultyTier.Hard, presenter.NodeOf(10).Tier);
            Assert.AreEqual(MapPresenter.HardLabel, presenter.NodeOf(10).TierLabel);
            Assert.AreEqual(DifficultyTier.VeryHard, presenter.NodeOf(28).Tier);
            Assert.AreEqual(MapPresenter.VeryHardLabel, presenter.NodeOf(28).TierLabel);
            Assert.AreEqual(DifficultyTier.Normal, presenter.NodeOf(9).Tier);
            Assert.AreEqual(string.Empty, presenter.NodeOf(9).TierLabel);
        }

        [Test]
        public void Nodes_LevelsFortyOneToFifty_TiersOfD60WithModule38Moves()
        {
            var presenter = new MapPresenter(new UiTestSession().Session);

            // D72: 045 Hard to Very Hard, 048 Very Hard to Hard; 043 stays Normal.
            foreach (var level in new[] { 42, 47, 48, 49 })
            {
                Assert.AreEqual(MapPresenter.HardLabel, presenter.NodeOf(level).TierLabel, $"level {level}");
            }

            foreach (var level in new[] { 44, 45, 50 })
            {
                Assert.AreEqual(MapPresenter.VeryHardLabel, presenter.NodeOf(level).TierLabel, $"level {level}");
            }

            foreach (var level in new[] { 41, 43, 46 })
            {
                Assert.AreEqual(string.Empty, presenter.NodeOf(level).TierLabel, $"level {level}");
            }
        }

        // Module 40 follow-up: the current node starts the level (Module 43: as the Play button does too).
        [Test]
        public void TryPick_CurrentNode_PlaysTheCurrentLevel()
        {
            var t = new UiTestSession();
            t.WinLevels(6);
            var presenter = new MapPresenter(t.Session);

            Assert.IsTrue(presenter.TryPick(presenter.CurrentLevel, out var level));
            Assert.AreEqual(7, level);
        }

        [Test]
        public void Opening_PlainOpen_ScrolledToCurrentNoMove()
        {
            var t = new UiTestSession();
            t.WinLevels(4);
            var presenter = new MapPresenter(t.Session);

            var opening = presenter.Opening(presenter.CurrentLevel);

            Assert.AreEqual(5, opening.ScrollLevel);
            Assert.IsFalse(opening.IsMarkerMoving);
        }

        [Test]
        public void Opening_AfterAWin_OnWonNodeMarkerMovesToNext()
        {
            var t = new UiTestSession();
            t.WinLevels(4);
            var presenter = new MapPresenter(t.Session);
            var before = presenter.CurrentLevel;
            t.WinLevels(1);

            var opening = presenter.Opening(before);

            Assert.AreEqual(5, opening.ScrollLevel, "opens on the previous node");
            Assert.AreEqual(5, opening.MarkerFrom);
            Assert.AreEqual(6, opening.MarkerTo);
            Assert.IsTrue(opening.IsMarkerMoving);
        }

        [Test]
        public void Opening_AfterALoss_NoMove()
        {
            var t = new UiTestSession();
            var presenter = new MapPresenter(t.Session);
            var before = presenter.CurrentLevel;
            t.LoseLevel(1, 1);

            Assert.IsFalse(presenter.Opening(before).IsMarkerMoving);
        }

        [Test]
        public void TryPick_WonAndCurrentPlay_LockedDoesNothing()
        {
            var t = new UiTestSession();
            t.WinLevels(2);
            var presenter = new MapPresenter(t.Session);

            Assert.IsTrue(presenter.TryPick(1, out var replay));
            Assert.AreEqual(1, replay);
            Assert.IsTrue(presenter.TryPick(3, out var current));
            Assert.AreEqual(3, current);
            Assert.IsFalse(presenter.TryPick(4, out _));
            Assert.IsFalse(presenter.TryPick(0, out _));
            Assert.IsFalse(presenter.TryPick(51, out _));
        }

        [Test]
        public void Nodes_CampaignComplete_AllWonNoCurrent()
        {
            var t = new UiTestSession(LevelTierTable.Build(3, new int[0], new int[0]));
            t.WinLevels(3);
            var presenter = new MapPresenter(t.Session);

            foreach (var node in presenter.Nodes())
            {
                Assert.AreEqual(MapNodeState.Won, node.State);
            }

            Assert.IsFalse(presenter.Opening(3).IsMarkerMoving);
        }

        // Module 43 (D78): the Play button starts the same level a tap on the current node starts.
        [Test]
        public void TryPickCurrent_SameLevelAsATapOnTheCurrentNode()
        {
            var t = new UiTestSession();
            t.WinLevels(6);
            var presenter = new MapPresenter(t.Session);

            Assert.IsTrue(presenter.TryPickCurrent(out var played));
            Assert.IsTrue(presenter.TryPick(presenter.CurrentLevel, out var tapped));
            Assert.AreEqual(tapped, played);
            Assert.AreEqual(7, played);
        }

        [Test]
        public void TryPickCurrent_NewPlayer_LevelOne()
        {
            var presenter = new MapPresenter(new UiTestSession().Session);

            Assert.IsTrue(presenter.TryPickCurrent(out var level));
            Assert.AreEqual(1, level);
        }

        // Module 43: with every level won there is no current node, so the Play button is hidden and takes nothing.
        [Test]
        public void TryPickCurrent_CampaignComplete_FalseAndPlayButtonHidden()
        {
            var t = new UiTestSession(LevelTierTable.Build(3, new int[0], new int[0]));
            t.WinLevels(3);
            var presenter = new MapPresenter(t.Session);

            Assert.IsFalse(presenter.TryPickCurrent(out var level));
            Assert.AreEqual(0, level);
        }

        [Test]
        public void Labels_PlayAndDaily()
        {
            Assert.AreEqual("Play", MapPresenter.PlayLabel, "STRINGS play_map");
            Assert.AreEqual("Daily", MapPresenter.DailyLabel);
        }
    }
}
