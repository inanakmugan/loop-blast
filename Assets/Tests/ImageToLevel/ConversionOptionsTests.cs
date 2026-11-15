using LoopBlast.ImageToLevel;
using NUnit.Framework;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class ConversionOptionsTests
    {
        [Test]
        public void Defaults_AreValid()
        {
            CollectionAssert.IsEmpty(ConversionOptions.Defaults(ImageToLevelSettings.Default).Validate(ImageToLevelSettings.Default));
        }

        [Test]
        public void Validate_SideOutsideLimits_Rejected()
        {
            Assert.AreEqual(1, new ConversionOptions(41, 4, 6, TargetTier.Normal).Validate(ImageToLevelSettings.Default).Count);
            Assert.AreEqual(2, new ConversionOptions(20, 4, 6, TargetTier.Normal, overrideSize: true, width: 9, height: 41).Validate(ImageToLevelSettings.Default).Count);
        }

        [Test]
        public void Validate_ColourRange_MustBeInsideAndOrdered()
        {
            Assert.AreEqual(1, new ConversionOptions(20, 6, 4, TargetTier.Normal).Validate(ImageToLevelSettings.Default).Count);
            Assert.AreEqual(1, new ConversionOptions(20, 2, 4, TargetTier.Normal).Validate(ImageToLevelSettings.Default).Count);
            Assert.AreEqual(1, new ConversionOptions(20, 4, 9, TargetTier.Normal).Validate(ImageToLevelSettings.Default).Count);
        }

        [Test]
        public void Describe_NamesEverySetting()
        {
            Assert.AreEqual(
                "long side 20, colours 4..6, tier Very Hard, master palette on, background removal off, outlines merged",
                new ConversionOptions(20, 4, 6, TargetTier.VeryHard, true, false).Describe());
            StringAssert.EndsWith("outlines kept", new ConversionOptions(20, 4, 6, TargetTier.Normal, keepOutlines: true).Describe());
        }
    }
}
