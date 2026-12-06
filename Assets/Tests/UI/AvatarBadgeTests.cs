using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 (D81), Module 47 (D82): which avatar a name shows. The stable 32-bit FNV-1a hash of the name (no Random,
    /// no string.GetHashCode) picks one of the kit's 12 avatars for every Leaderboard name; the player shows their choice,
    /// or their name's avatar without one.
    /// </summary>
    public sealed class AvatarBadgeTests
    {
        // The kit's avatar count (UiKitSet.AvatarCount, a Runtime constant this engine-free test cannot read; tied there by
        // the UiKitSet tests).
        private const int Avatars = 12;

        private static readonly string[] First =
        {
            "Sunny", "Mint", "Turbo", "Lucky", "Fuzzy", "Brave", "Pixel", "Cosmic", "Jolly", "Swift", "Tiny", "Mighty", "Neon", "Bouncy", "Sleepy", "Zippy"
        };

        private static readonly string[] Second =
        {
            "Otter", "Comet", "Panda", "Rocket", "Pebble", "Falcon", "Muffin", "Tiger", "Cactus", "Badger", "Noodle", "Walrus", "Maple", "Gecko",
            "Biscuit", "Llama"
        };

        // The standard FNV-1a values, so the hash can never drift between runs, platforms or builds.
        [TestCase("", 2166136261u)]
        [TestCase("a", 3826002220u)]
        [TestCase("You", 3049115964u)]
        [TestCase("Brave Rocket", 862768315u)]
        public void Hash_FnvOneA_KnownValues(string name, uint expected)
        {
            Assert.AreEqual(expected, AvatarBadge.Hash(name));
        }

        // The hash modulo 12: the same name always shows the same avatar, a new string of it included.
        [TestCase("You", 3049115964u % 12u)]
        [TestCase("Brave Rocket", 862768315u % 12u)]
        [TestCase("", 2166136261u % 12u)]
        public void AvatarIndex_SameNameSameAvatar(string name, uint expected)
        {
            Assert.AreEqual((int)expected, AvatarBadge.AvatarIndex(name, Avatars));
            Assert.AreEqual(AvatarBadge.AvatarIndex(name, Avatars), AvatarBadge.AvatarIndex(new string(name.ToCharArray()), Avatars));
        }

        [Test]
        public void AvatarIndex_NullIsTheEmptyName_NoAvatarsThrows()
        {
            Assert.AreEqual(AvatarBadge.AvatarIndex(string.Empty, Avatars), AvatarBadge.AvatarIndex(null, Avatars));
            Assert.Throws<ArgumentOutOfRangeException>(() => AvatarBadge.AvatarIndex("You", 0));
        }

        // The shipped roster's word pairs spread over the 12: every avatar is used, always in range, none takes a quarter.
        [Test]
        public void AvatarIndex_RosterNames_InRangeAndSpreadOverTheTwelve()
        {
            var counts = new int[Avatars];
            var total = 0;
            foreach (var first in First)
            {
                foreach (var second in Second)
                {
                    var index = AvatarBadge.AvatarIndex(first + " " + second, Avatars);
                    Assert.That(index, Is.InRange(0, Avatars - 1));
                    counts[index]++;
                    total++;
                }
            }

            for (var i = 0; i < Avatars; i++)
            {
                Assert.Greater(counts[i], 0, $"avatar {i} is used");
                Assert.Less(counts[i], total / 4, $"avatar {i} holds less than a quarter of the names");
            }
        }

        [TestCase(0)]
        [TestCase(5)]
        [TestCase(11)]
        public void PlayerAvatarIndex_ValidChoice_TheChoice(int choice)
        {
            Assert.AreEqual(choice, AvatarBadge.PlayerAvatarIndex(choice, "Player", Avatars));
        }

        // A save without a choice (-1, older saves too) or a choice the kit has no picture for: the name's avatar.
        [TestCase(-1)]
        [TestCase(12)]
        [TestCase(40)]
        public void PlayerAvatarIndex_NoUsableChoice_TheNamesAvatar(int choice)
        {
            Assert.AreEqual(AvatarBadge.AvatarIndex("Player", Avatars), AvatarBadge.PlayerAvatarIndex(choice, "Player", Avatars));
        }
    }
}
