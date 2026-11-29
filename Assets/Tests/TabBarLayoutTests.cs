using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 39 (D73): a tab shows its icon with a small label under it; the current tab's icon is larger.</summary>
    public sealed class TabBarLayoutTests
    {
        private const float Epsilon = 1e-4f;

        // UiConfig's defaults.
        private const float IconSize = 1.8f;
        private const float CurrentScale = 1.2f;
        private const float Lift = 0.55f;
        private const float Drop = 0.73f;
        private const float FontSize = 4.2f;

        [Test]
        public void IconSide_CurrentLarger()
        {
            Assert.AreEqual(IconSize, TabBarLayout.IconSide(IconSize, CurrentScale, false), Epsilon);
            Assert.AreEqual(IconSize * CurrentScale, TabBarLayout.IconSide(IconSize, CurrentScale, true), Epsilon);
        }

        // The current icon grows upward from the same bottom edge, so it is raised and never reaches the label.
        [Test]
        public void IconCenter_CurrentRaised_BottomEdgeKept()
        {
            var flat = TabBarLayout.IconCenter(IconSize, CurrentScale, Lift, false);
            var current = TabBarLayout.IconCenter(IconSize, CurrentScale, Lift, true);

            Assert.Greater(current.y, flat.y);
            Assert.AreEqual(flat.y - IconSize / 2f, current.y - IconSize * CurrentScale / 2f, Epsilon);
            Assert.AreEqual(TabBarLayout.IconBottom(IconSize, Lift), flat.y - IconSize / 2f, Epsilon);
        }

        [Test]
        public void Label_UnderTheIcon()
        {
            Assert.Less(TabBarLayout.LabelCenter(Drop).y, TabBarLayout.IconCenter(IconSize, CurrentScale, Lift, false).y);
            Assert.IsTrue(TabBarLayout.LabelClearsIcon(IconSize, Lift, Drop, FontSize));
            Assert.LessOrEqual(TabBarLayout.LabelTop(Drop, FontSize), TabBarLayout.IconBottom(IconSize, Lift));
        }

        [Test]
        public void LabelClearsIcon_LabelTooHigh_False()
        {
            Assert.IsFalse(TabBarLayout.LabelClearsIcon(IconSize, Lift, 0f, FontSize));
        }

        // The label of the default font fits inside the default 2.2-tall button.
        [Test]
        public void Label_InsideTheButton()
        {
            var bottom = -Drop - UiLayout.LineHeight(FontSize) / 2f;

            Assert.GreaterOrEqual(bottom, -2.2f / 2f);
        }
    }
}
