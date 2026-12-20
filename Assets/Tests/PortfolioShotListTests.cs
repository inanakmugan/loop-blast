using System.Linq;
using LoopBlast.EditorTools.Capture;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 51: the images of Portfolio Shots.</summary>
    public sealed class PortfolioShotListTests
    {
        private const int ShowcaseLevel = 39;

        [Test]
        public void Shots_SixNamesInOrder()
        {
            CollectionAssert.AreEqual(
                new[] { "01_map.png", "02_level.png", "03_finale.png", "04_super_bot.png", "05_profile.png", "06_level_select.png" },
                new PortfolioShotList(ShowcaseLevel).Shots.Select(shot => shot.FileName).ToArray());
        }

        [Test]
        public void Shots_EveryOneOnTheShowcaseLevel()
        {
            Assert.IsTrue(new PortfolioShotList(ShowcaseLevel).Shots.All(shot => shot.Level == ShowcaseLevel));
        }

        [Test]
        public void ResolutionAndFolder_AreTheSpecs()
        {
            Assert.AreEqual(1080, PortfolioShotList.Width);
            Assert.AreEqual(1920, PortfolioShotList.Height);
            Assert.AreEqual("media/screens", PortfolioShotList.Folder);
        }

        [Test]
        public void MenuPath_IsTheSpecs()
        {
            Assert.AreEqual("Loop Blast/Capture/Portfolio Shots", PortfolioShots.MenuPath);
        }
    }
}
