using LoopBlast.Meta;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The tier rule of every level dialog (Module 33 follow-up, D65; Module 41 on the kit): only the frame and the
    /// ribbon take the tier's look; the title's text, cards, body text and every button keep theirs; Normal changes nothing.
    /// </summary>
    public sealed class DialogTintTests
    {
        private static DialogElement[] AllElements => (DialogElement[])System.Enum.GetValues(typeof(DialogElement));

        private static DifficultyTier[] AllTiers => (DifficultyTier[])System.Enum.GetValues(typeof(DifficultyTier));

        [Test]
        public void TakesTierTint_FrameAndRibbonOnly()
        {
            foreach (var element in AllElements)
            {
                var expected = element == DialogElement.Frame || element == DialogElement.Ribbon;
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

        // Buttons never take the tier: main actions stay green, second and ad actions blue.
        [TestCase(DifficultyTier.Hard)]
        [TestCase(DifficultyTier.VeryHard)]
        public void TierOf_ButtonsAndCardsOnTieredLevel_Normal(DifficultyTier tier)
        {
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Button, tier));
            Assert.AreEqual(DifficultyTier.Normal, DialogTint.TierOf(DialogElement.Card, tier));
        }
    }
}
