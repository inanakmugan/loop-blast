using System;
using LoopBlast.Platform;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LossWarningPresenterTests
    {
        // The three openers: declining the continue, the pause panel's Restart and its Return to map.
        private static LossAction[] Openers => new[] { LossAction.GiveUp, LossAction.Restart, LossAction.Leave };

        // A player whose current level is <paramref name="level"/>, in an attempt of it.
        private static MetaSession InLevel(UiTestSession t, int level)
        {
            t.WinLevels(level - 1);
            Assert.IsTrue(t.Session.TryStartLevel(level));
            return t.Session;
        }

        // The same player with unlimited hearts running, as the next launch loads them.
        private static MetaSession WithUnlimited(UiTestSession t)
        {
            var state = t.Session.State;
            t.Store.Save(state.WithHearts(state.Hearts.GrantUnlimited(t.Clock.UtcNow, TimeSpan.FromMinutes(15))));
            return t.NewSession();
        }

        [Test]
        public void Level4_EveryOpener_ListsTheHeartAndShows()
        {
            var session = InLevel(new UiTestSession(), 4);
            foreach (var action in Openers)
            {
                var warning = new LossWarningPresenter(session, 4, action);

                Assert.IsFalse(warning.IsSkipped, action.ToString());
                Assert.AreEqual(1, warning.Lines.Count, action.ToString());
                Assert.IsTrue(warning.Lines[0].Item.IsHeart);
                Assert.AreEqual(5, warning.Lines[0].Item.Before);
                Assert.AreEqual(4, warning.Lines[0].Item.After);
                Assert.AreEqual("You lose 1 heart: 5 -> 4", warning.Lines[0].Text);
            }
        }

        // D65, Module 32, owner answer 3: levels 1 to 3 cost nothing, so the warning is skipped from every opener.
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void FreeLevel_EveryOpener_Skipped(int level)
        {
            var session = InLevel(new UiTestSession(), level);
            foreach (var action in Openers)
            {
                Assert.IsTrue(new LossWarningPresenter(session, level, action).IsSkipped, action.ToString());
            }
        }

        [Test]
        public void UnlimitedHearts_EveryOpener_Skipped()
        {
            var t = new UiTestSession();
            InLevel(t, 6);
            var session = WithUnlimited(t);
            foreach (var action in Openers)
            {
                Assert.IsTrue(new LossWarningPresenter(session, 6, action).IsSkipped, action.ToString());
            }
        }

        [Test]
        public void TitleAndAction_PerOpener()
        {
            var session = InLevel(new UiTestSession(), 5);

            Assert.AreEqual(LossWarningPresenter.GiveUpLabel, new LossWarningPresenter(session, 5, LossAction.GiveUp).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.RestartLabel, new LossWarningPresenter(session, 5, LossAction.Restart).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.LeaveLabel, new LossWarningPresenter(session, 5, LossAction.Leave).ActionLabel);
            Assert.AreEqual(LossWarningPresenter.GiveUpTitle, new LossWarningPresenter(session, 5, LossAction.GiveUp).Title);
            Assert.AreEqual(LossWarningPresenter.RestartTitle, new LossWarningPresenter(session, 5, LossAction.Restart).Title);
            Assert.AreEqual(LossWarningPresenter.LeaveTitle, new LossWarningPresenter(session, 5, LossAction.Leave).Title);
        }

        [Test]
        public void Constructor_NullSession_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new LossWarningPresenter(null, 4, LossAction.GiveUp));
        }
    }
}
