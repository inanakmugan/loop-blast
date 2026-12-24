using System.Collections.Generic;
using System.Linq;
using LoopBlast.EditorTools.Art;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 46 (D81): the candidate finder of Loop Blast > Art > Remove Unused Kit Images. It keeps the toy parts, coin
    /// packs and medals, anything an asset references and anything the kit config lists; it finds the old kit images,
    /// the old Slot pad and (Module 53) an icon nothing uses; a second run on what is left finds nothing.
    /// </summary>
    public sealed class UnusedKitImagesTests
    {
        private const string Kit = UnusedKitImages.KitFolder + "/";

        private static readonly string[] Project =
        {
            Kit + "menu_bg.png", Kit + "dialog_panel.png", Kit + "dialog_panel_hard.png", Kit + "topbar_pill.png", Kit + "badge_blue.png",
            Kit + "toy_card_cream.png", Kit + "toy_avatar_disc.png", Kit + "icon_close.png", Kit + "icon_gear.png", Kit + "icon_home.png",
            Kit + "coin_pack_3.png", Kit + "medal_gold.png", Kit + "referenced.png", Kit + "listed.png",
            UnusedKitImages.SlotImage, "Assets/Art/Sprites/tray.png", "Assets/Art/UI/Icons/coin.png", "Assets/Art/UI/Kit/Sub/old.png",
            "Assets/Art/UI/UiKit.asset", Kit + "notes.txt"
        };

        private static IReadOnlyList<string> FindIn(IEnumerable<string> paths) =>
            UnusedKitImages.Find(paths, new HashSet<string> { Kit + "referenced.png", Kit + "icon_home.png" },
                new HashSet<string> { "listed.png", "icon_gear.png" });

        [Test]
        public void Find_OldKitImagesAndTheSlotPad_Sorted()
        {
            var found = FindIn(Project);

            CollectionAssert.AreEqual(new[]
            {
                Kit + "badge_blue.png", Kit + "dialog_panel.png", Kit + "dialog_panel_hard.png", Kit + "icon_close.png", Kit + "menu_bg.png",
                Kit + "topbar_pill.png", UnusedKitImages.SlotImage
            }.OrderBy(path => path, System.StringComparer.Ordinal).ToArray(), found);
        }

        // Never touched: toy parts, coin packs, medals, an icon the config lists (gear) or an asset references (home), other
        // gameplay art, the icon folder, sub-folders.
        [Test]
        public void Find_KeepsProtectedReferencedListedAndOutsidePaths()
        {
            var found = FindIn(Project);

            foreach (var kept in new[]
                     {
                         Kit + "toy_card_cream.png", Kit + "toy_avatar_disc.png", Kit + "icon_gear.png", Kit + "icon_home.png", Kit + "coin_pack_3.png",
                         Kit + "medal_gold.png", Kit + "referenced.png", Kit + "listed.png", "Assets/Art/Sprites/tray.png",
                         "Assets/Art/UI/Icons/coin.png", "Assets/Art/UI/Kit/Sub/old.png", "Assets/Art/UI/UiKit.asset", Kit + "notes.txt"
                     })
            {
                CollectionAssert.DoesNotContain(found, kept, kept);
            }
        }

        // Once the found images are gone, a second run finds nothing and changes nothing.
        [Test]
        public void Find_SecondRunOnWhatIsLeft_FindsNothing()
        {
            var first = FindIn(Project);
            var left = Project.Where(path => !first.Contains(path)).ToArray();

            CollectionAssert.IsEmpty(FindIn(left));
        }

        [Test]
        public void IsCandidate_KitPngsAndTheSlotOnly()
        {
            Assert.IsTrue(UnusedKitImages.IsCandidate(Kit + "path.png"));
            Assert.IsTrue(UnusedKitImages.IsCandidate("Assets\\Art\\UI\\Kit\\path.png"), "either slash");
            Assert.IsTrue(UnusedKitImages.IsCandidate(UnusedKitImages.SlotImage));
            Assert.IsFalse(UnusedKitImages.IsCandidate("Assets/Art/Sprites/cube.png"));
            Assert.IsFalse(UnusedKitImages.IsCandidate(Kit + "Sub/old.png"));
            Assert.IsFalse(UnusedKitImages.IsCandidate(Kit + "notes.txt"));
            Assert.IsFalse(UnusedKitImages.IsCandidate(null));
        }

        // An atlas goes to the trash only when this run takes out everything it held; an atlas already empty is left alone.
        [Test]
        public void IsLeftEmpty_OnlyWhenEveryPackableWasRemoved()
        {
            var removed = new HashSet<string> { "a.png", "b.png" };

            Assert.IsTrue(UnusedKitImages.IsLeftEmpty(new[] { "a.png", "b.png" }, removed));
            Assert.IsFalse(UnusedKitImages.IsLeftEmpty(new[] { "a.png", "c.png" }, removed));
            Assert.IsFalse(UnusedKitImages.IsLeftEmpty(new string[0], removed));
        }
    }
}
