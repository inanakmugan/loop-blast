using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 (D81): the Leaderboard avatar slot's colour pick (a stable 32-bit FNV-1a hash of the name, no Random, no
    /// string.GetHashCode) and the initial shown on the disc.
    /// </summary>
    public sealed class AvatarBadgeTests
    {
        private const int Colors = 7;

        private static readonly string[] First = { "Sunny", "Mint", "Turbo", "Lucky", "Fuzzy", "Brave", "Jolly", "Swift" };
        private static readonly string[] Second = { "Otter", "Comet", "Panda", "Rocket", "Pebble", "Falcon", "Muffin", "Tiger" };

        // The standard FNV-1a values, so the hash can never drift between runs, platforms or builds.
        [TestCase("", 2166136261u)]
        [TestCase("a", 3826002220u)]
        [TestCase("You", 3049115964u)]
        [TestCase("Brave Rocket", 862768315u)]
        public void Hash_FnvOneA_KnownValues(string name, uint expected)
        {
            Assert.AreEqual(expected, AvatarBadge.Hash(name));
        }

        [TestCase("You", 6)]
        [TestCase("Brave Rocket", 3)]
        [TestCase("Mint Gecko", 0)]
        [TestCase("", 2)]
        public void ColorIndex_SameNameSameColour(string name, int expected)
        {
            Assert.AreEqual(expected, AvatarBadge.ColorIndex(name, Colors));
            Assert.AreEqual(AvatarBadge.ColorIndex(name, Colors), AvatarBadge.ColorIndex(new string(name.ToCharArray()), Colors), "a new string of the same name");
        }

        [Test]
        public void ColorIndex_NullIsTheEmptyName_EmptyListThrows()
        {
            Assert.AreEqual(AvatarBadge.ColorIndex(string.Empty, Colors), AvatarBadge.ColorIndex(null, Colors));
            Assert.Throws<ArgumentOutOfRangeException>(() => AvatarBadge.ColorIndex("You", 0));
        }

        // The roster's names spread over the list: every colour is used and none takes half of the names.
        [Test]
        public void ColorIndex_RosterNames_SpreadOverTheList()
        {
            var counts = new int[Colors];
            var total = 0;
            foreach (var first in First)
            {
                foreach (var second in Second)
                {
                    var index = AvatarBadge.ColorIndex(first + " " + second, Colors);
                    Assert.That(index, Is.InRange(0, Colors - 1));
                    counts[index]++;
                    total++;
                }
            }

            for (var i = 0; i < Colors; i++)
            {
                Assert.Greater(counts[i], 0, $"colour {i} is used");
                Assert.Less(counts[i], total / 2, $"colour {i} holds less than half of the names");
            }
        }

        [TestCase("maple", "M")]
        [TestCase("Brave Rocket", "B")]
        [TestCase("7even", "7")]
        [TestCase("  _jolly", "J")]
        public void Initial_FirstLetterOrDigitUpperCase(string name, string expected)
        {
            Assert.AreEqual(expected, AvatarBadge.Initial(name));
        }

        [TestCase("")]
        [TestCase(null)]
        [TestCase("   ")]
        [TestCase("-*!")]
        public void Initial_NoLetterOrDigit_Empty(string name)
        {
            Assert.AreEqual(string.Empty, AvatarBadge.Initial(name));
        }
    }
}
