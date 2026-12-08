using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    // Module 50: the free play result card's texts and buttons.
    public sealed class FreePlayResultPresenterTests
    {
        private const int LevelCount = 50;

        [Test]
        public void Won_TextsAndNextLevel()
        {
            var card = FreePlayResultPresenter.Won(12, LevelCount);

            Assert.IsTrue(card.IsWon);
            Assert.AreEqual("Level 12", card.TitleText);
            Assert.AreEqual("Level complete", card.SubtitleText);
            Assert.AreEqual("Free play: no rewards", card.NoteText);
            Assert.AreEqual("Next level", card.MainLabel);
            Assert.AreEqual("Level Select", FreePlayResultPresenter.LevelSelectLabel);
            Assert.IsTrue(card.HasMain);
            Assert.AreEqual(13, card.NextLevel);
        }

        [Test]
        public void Won_LastLevel_NoNextLevel()
        {
            Assert.IsFalse(FreePlayResultPresenter.Won(LevelCount, LevelCount).HasMain, "Level Select alone after the last level");
        }

        [Test]
        public void Lost_TextsAndTryAgain()
        {
            var card = FreePlayResultPresenter.Lost(LevelCount, LevelCount);

            Assert.IsFalse(card.IsWon);
            Assert.AreEqual("Level 50", card.TitleText);
            Assert.AreEqual("Level failed", card.SubtitleText);
            Assert.AreEqual("Free play: nothing was lost", card.NoteText);
            Assert.AreEqual("Try again", card.MainLabel);
            Assert.IsTrue(card.HasMain, "Try again shows on every level, the last one too");
        }

        [TestCase(0)]
        [TestCase(51)]
        public void OutsideTheCampaign_Throws(int level)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => FreePlayResultPresenter.Won(level, LevelCount));
            Assert.Throws<ArgumentOutOfRangeException>(() => FreePlayResultPresenter.Lost(level, LevelCount));
        }
    }
}
