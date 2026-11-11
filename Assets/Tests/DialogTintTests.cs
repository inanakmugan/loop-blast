using LoopBlast.Meta;
using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 33 follow-up (D65): the tier tint rule of every level dialog. Only the panel's frame and the title take
    /// the tier colour; the inner panel, text and every button keep their normal colours; Normal changes nothing.
    /// </summary>
    public sealed class DialogTintTests
    {
        private static DialogElement[] AllElements => (DialogElement[])System.Enum.GetValues(typeof(DialogElement));

        private static DifficultyTier[] AllTiers => (DifficultyTier[])System.Enum.GetValues(typeof(DifficultyTier));

        private UiConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<UiConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void TakesTierTint_FrameAndTitleOnly()
        {
            foreach (var element in AllElements)
            {
                var expected = element == DialogElement.Frame || element == DialogElement.Title;
                Assert.AreEqual(expected, DialogTint.TakesTierTint(element), element.ToString());
            }
        }

        [Test]
        public void ColorOf_EveryTierAndElement_TintOnlyWhereTheRuleSays()
        {
            foreach (var tier in AllTiers)
            {
                foreach (var element in AllElements)
                {
                    var normal = DialogTint.ColorOf(config, DifficultyTier.Normal, element);
                    var shown = DialogTint.ColorOf(config, tier, element);
                    var label = $"{tier} {element}";
                    if (tier != DifficultyTier.Normal && DialogTint.TakesTierTint(element))
                    {
                        Assert.AreNotEqual(normal, shown, label);
                        Assert.AreEqual(config.Tinted(normal, tier), shown, label);
                    }
                    else
                    {
                        Assert.AreEqual(normal, shown, label);
                    }
                }
            }
        }

        // Buttons never take the tint: main actions stay green, secondary (and ad) actions the secondary colour.
        [TestCase(DifficultyTier.Hard)]
        [TestCase(DifficultyTier.VeryHard)]
        public void ColorOf_ButtonsOnTieredLevel_NormalButtonColours(DifficultyTier tier)
        {
            Assert.AreEqual(config.ButtonColor, DialogTint.ColorOf(config, tier, DialogElement.PrimaryButton));
            Assert.AreEqual(config.ButtonShadowColor, DialogTint.ColorOf(config, tier, DialogElement.PrimaryButtonShadow));
            Assert.AreEqual(config.SecondaryButtonColor, DialogTint.ColorOf(config, tier, DialogElement.SecondaryButton));
            Assert.AreEqual(config.SecondaryButtonShadowColor, DialogTint.ColorOf(config, tier, DialogElement.SecondaryButtonShadow));
            Assert.AreEqual(config.PanelInnerColor, DialogTint.ColorOf(config, tier, DialogElement.Inner), "the inner panel stays light");
        }
    }
}
