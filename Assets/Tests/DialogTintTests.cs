using LoopBlast.Meta;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The tier rule of every level dialog (Module 33 follow-up, D65; Module 41 on the kit; Module 45 on the toy kit, D80):
    /// only the panel and the title plate take the tier's look; the title's text, cards, body text and every button keep
    /// theirs; Normal changes nothing.
    /// </summary>
    public sealed class DialogTintTests
    {
        private static DialogElement[] AllElements => (DialogElement[])System.Enum.GetValues(typeof(DialogElement));

        private static DifficultyTier[] AllTiers => (DifficultyTier[])System.Enum.GetValues(typeof(DifficultyTier));

        [Test]
        public void TakesTierTint_FrameAndTitlePlateOnly()
        {
            foreach (var element in AllElements)
            {
                var expected = element == DialogElement.Frame || element == DialogElement.TitlePlate;
                Assert.AreEqual(expected, DialogTint.TakesTierTint(element), element.ToString());
            }
        }

        [Test]
        public void TierOf_EveryTierAndElement_TierOnlyWhereTheRuleSays()
        {
            foreach (var tier in AllTiers)
            {
                foreach (var element in AllElements)
                {
                    var expected = DialogTint.TakesTierTint(element) ? tier : DifficultyTier.Normal;
                    Assert.AreEqual(expected, DialogTint.TierOf(element, tier), $"{tier} {element}");
                }
            }
        }

        // Buttons never take the tier: the main action stays yellow, the second blue (D80).
        [TestCase(DifficultyTier.Hard)]
        [TestCase(DifficultyTier.VeryHard)]
        public void TierOf_ButtonsAndCardsOnTieredLevel_Normal(DifficultyTier tier)
        {
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Button, tier));
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Card, tier));
        }

        // D80: the title text stays white on every tier; only its plate takes the colour.
        [TestCase(DifficultyTier.Hard)]
        [TestCase(DifficultyTier.VeryHard)]
        public void TierOf_TieredLevel_PanelAndPlateTakeTierTitleTextDoesNot(DifficultyTier tier)
        {
            Assert.AreEqual(tier, DialogTint.TierOf(DialogElement.Frame, tier));
            Assert.AreEqual(tier, DialogTint.TierOf(DialogElement.TitlePlate, tier));
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Title, tier));
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Text, tier));
        }
    }
}
