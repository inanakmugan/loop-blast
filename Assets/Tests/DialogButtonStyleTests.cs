using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// The button kind to toy image map of the dialogs (Module 45, D80): Main and Special yellow (a paid action keeps its
    /// price but is the yellow main action), Second blue, Leave red, every kind grey while disabled.
    /// </summary>
    public sealed class DialogButtonStyleTests
    {
        [TestCase(UiButtonKind.Main, DialogButtonImage.Yellow)]
        [TestCase(UiButtonKind.Special, DialogButtonImage.Yellow)]
        [TestCase(UiButtonKind.Second, DialogButtonImage.Blue)]
        [TestCase(UiButtonKind.Leave, DialogButtonImage.Red)]
        [TestCase(UiButtonKind.Cancel, DialogButtonImage.Red)]
        public void ImageOf_Enabled_KindsImage(UiButtonKind kind, DialogButtonImage expected)
        {
            Assert.AreEqual(expected, DialogButtonStyle.ImageOf(kind, true));
        }

        [Test]
        public void ImageOf_DisabledAnyKind_Grey()
        {
            foreach (UiButtonKind kind in System.Enum.GetValues(typeof(UiButtonKind)))
            {
                Assert.AreEqual(DialogButtonImage.Grey, DialogButtonStyle.ImageOf(kind, false), kind.ToString());
            }
        }

        [Test]
        public void ImageOf_EveryEnabledKind_NeverGrey()
        {
            foreach (UiButtonKind kind in System.Enum.GetValues(typeof(UiButtonKind)))
            {
                Assert.AreNotEqual(DialogButtonImage.Grey, DialogButtonStyle.ImageOf(kind, true), kind.ToString());
            }
        }
    }
}
