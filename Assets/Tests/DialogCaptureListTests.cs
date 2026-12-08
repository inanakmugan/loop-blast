using System.Collections.Generic;
using System.IO;
using LoopBlast.EditorTools.Capture;
using LoopBlast.Meta;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Module 41 review tooling: the capture list of Capture All Dialogs on the game's own data.</summary>
    public sealed class DialogCaptureListTests
    {
        private const string TutorialsPath = "Assets/Resources/Tutorial/tutorials.json";

        private TutorialScript script;
        private DialogCaptureList list;

        [SetUp]
        public void SetUp()
        {
            script = TutorialScriptJson.Read(File.ReadAllText(TutorialsPath));
            list = new DialogCaptureList(script, UnlockSchedule.Default, LevelTierTable.Default);
        }

        [Test]
        public void Shots_NamesUniqueAndLowerSnakeCase()
        {
            var names = new HashSet<string>();
            foreach (var shot in list.Shots)
            {
                Assert.IsTrue(names.Add(shot.Name), shot.Name + " repeats");
                Assert.IsTrue(DialogCaptureList.IsSnakeCase(shot.Name), shot.Name);
                Assert.AreEqual(shot.Name + ".png", shot.FileName);
            }

            foreach (var entry in list.Unreachable)
            {
                Assert.IsFalse(names.Contains(entry.Name), entry.Name + " is both captured and skipped");
                Assert.IsTrue(DialogCaptureList.IsSnakeCase(entry.Name), entry.Name);
            }
        }

        [Test]
        public void Shots_EveryListedNamePresent()
        {
            var names = new HashSet<string>();
            foreach (var shot in list.Shots)
            {
                names.Add(shot.Name);
            }

            foreach (var name in new[]
                     {
                         "map", "settings", "credits", "credits_page_2", "daily_calendar", "pixel_pass", "pixel_pass_unlocked", "win_streak", "heart_refill",
                         "heart_refill_coin_pack", "level", "pause", "pause_restart_warning", "pause_leave_warning", "booster_purchase",
                         "booster_purchase_coin_pack", "continue_offer", "continue_offer_coin_pack", "give_up_warning", "defeated",
                         "lose_overlay", "win_plain", "win_tier", "win_chest", "win_multi_tier", "win_hard", "win_very_hard", "shop",
                         "leaderboard", "notice", "continue_offer_locked", "tutorial_level_1"
                     })
            {
                Assert.IsTrue(names.Contains(name), name);
            }

            Assert.AreEqual(DialogCaptureList.Names.ShopCoinPack, list.Unreachable[0].Name);
        }

        [Test]
        public void Shots_OneImagePerIntroAndMapCard()
        {
            var featureCards = 0;
            var boosterCards = 0;
            foreach (var shot in list.Shots)
            {
                featureCards += shot.Name.StartsWith(DialogCaptureList.IntroFeaturePrefix) ? 1 : 0;
                boosterCards += shot.Name.StartsWith(DialogCaptureList.IntroBoosterPrefix) ? 1 : 0;
            }

            Assert.AreEqual(script.FeatureCards.Count, featureCards);
            Assert.AreEqual(script.BoosterCards.Count, boosterCards);
            Assert.AreEqual(script.MapCards.Count, list.MapCards.Count);
            Assert.AreEqual("map_card_daily_rewards", list.MapCards[0].Shot.Name);
            Assert.AreEqual(UnlockSchedule.Default.LevelOf(Feature.DailyRewards), list.MapCards[0].Shot.Level);
        }

        [Test]
        public void IntroLevels_AscendingFeaturesBeforeBoosters()
        {
            var previous = 0;
            foreach (var level in list.IntroLevels)
            {
                Assert.Greater(level.Level, previous);
                previous = level.Level;
                var isBoosterSeen = false;
                foreach (var card in level.Cards)
                {
                    Assert.IsFalse(isBoosterSeen && !card.IsBooster, $"level {level.Level}: feature cards open first");
                    isBoosterSeen |= card.IsBooster;
                    Assert.AreEqual(level.Level, card.Shot.Level);
                }
            }
        }

        [Test]
        public void Levels_FitTheirStates()
        {
            var tiers = LevelTierTable.Default;
            var schedule = UnlockSchedule.Default;
            Assert.AreEqual(DifficultyTier.Normal, tiers.TierOf(list.PlayLevel));
            Assert.GreaterOrEqual(list.PlayLevel, schedule.LevelOf(Feature.WinStreak), "the streak row needs the Win Streak");
            Assert.GreaterOrEqual(list.PlayLevel, schedule.LevelOf(Feature.SuperShooter), "every booster unlocked");
            Assert.Less(list.PlainWinLevel, schedule.LevelOf(Feature.WinStreak), "no event card on the plain win");
            Assert.GreaterOrEqual(list.PassLevel, schedule.LevelOf(Feature.PixelPass));
            Assert.AreEqual(DifficultyTier.Hard, tiers.TierOf(list.HardLevel));
            Assert.AreEqual(DifficultyTier.VeryHard, tiers.TierOf(list.VeryHardLevel));
        }

        // Module 42: the level screen's tier and booster states and the leaderboard's top.
        // Module 47: the Profile dialog and, its third follow-up, the "Your name" dialog over it, both on the menu scene.
        [Test]
        public void Shots_Module47Captures_ProfileAndNameEdit()
        {
            Assert.AreEqual("profile", DialogCaptureList.Names.Profile);
            Assert.AreEqual("name_edit", DialogCaptureList.Names.NameEdit);
            Assert.AreEqual(CaptureScene.Menu, list.Get(DialogCaptureList.Names.Profile).Scene);
            Assert.AreEqual(CaptureScene.Menu, list.Get(DialogCaptureList.Names.NameEdit).Scene);
            Assert.AreEqual(list.PlayLevel, list.Get(DialogCaptureList.Names.NameEdit).Level);
        }

        [Test]
        public void Shots_Module42Captures_PresentWithTheirLevels()
        {
            var tiers = LevelTierTable.Default;
            var schedule = UnlockSchedule.Default;
            Assert.AreEqual(list.HardLevel, list.Get(DialogCaptureList.Names.LevelHard).Level);
            Assert.AreEqual(list.VeryHardLevel, list.Get(DialogCaptureList.Names.LevelVeryHard).Level);
            Assert.AreEqual(list.PlayLevel, list.Get(DialogCaptureList.Names.LevelBoostersEmpty).Level);
            Assert.AreEqual(CaptureScene.Menu, list.Get(DialogCaptureList.Names.LeaderboardTop).Scene);
            Assert.AreEqual(list.BoostersLockedLevel, list.Get(DialogCaptureList.Names.LevelBoostersLocked).Level);

            var locked = list.BoostersLockedLevel;
            Assert.AreEqual(DifficultyTier.Normal, tiers.TierOf(locked));
            Assert.GreaterOrEqual(locked, schedule.LevelOf(Feature.AddTray), "one booster unlocked");
            Assert.Less(locked, schedule.LevelOf(Feature.SuperShooter), "one booster still locked");
        }

        // Module 42: shots are listed in the order the runner takes them; the new ones sit beside their scenarios.
        [Test]
        public void Shots_Module42CapturesInRunOrder()
        {
            var names = new List<string>();
            foreach (var shot in list.Shots)
            {
                names.Add(shot.Name);
            }

            Assert.AreEqual(names.IndexOf(DialogCaptureList.Names.Leaderboard) + 1, names.IndexOf(DialogCaptureList.Names.LeaderboardTop));
            Assert.AreEqual(names.IndexOf(DialogCaptureList.Names.BoosterPurchase) - 1, names.IndexOf(DialogCaptureList.Names.LevelBoostersEmpty));
            Assert.Less(names.IndexOf(DialogCaptureList.Names.HeartRefillCoinPack), names.IndexOf(DialogCaptureList.Names.LevelHard));
        }

        // Module 44: the temporary row, taken on the play level right after the loss flow, before the "Locked" offer.
        [Test]
        public void Shots_TemporaryRow_OnThePlayLevelAfterTheLossFlow()
        {
            var names = new List<string>();
            foreach (var shot in list.Shots)
            {
                names.Add(shot.Name);
            }

            var temporaryRow = list.Get(DialogCaptureList.Names.LevelTemporaryRow);
            Assert.AreEqual(list.PlayLevel, temporaryRow.Level);
            Assert.AreEqual(CaptureScene.Game, temporaryRow.Scene);
            Assert.AreEqual(names.IndexOf(DialogCaptureList.Names.Defeated) + 1, names.IndexOf(DialogCaptureList.Names.LevelTemporaryRow));
            Assert.AreEqual(names.IndexOf(DialogCaptureList.Names.LevelTemporaryRow) + 1, names.IndexOf(DialogCaptureList.Names.ContinueOfferLocked));
        }

        [TestCase("Plank and Hammer", "plank_and_hammer")]
        [TestCase("Keys and Locks", "keys_and_locks")]
        [TestCase("  Super-Shooter!! 2 ", "super_shooter_2")]
        [TestCase("", "")]
        public void SnakeCase_Text_LowerWordsJoined(string text, string expected) =>
            Assert.AreEqual(expected, DialogCaptureList.SnakeCase(text));

        // Module 50: Level Select on the menu, then the free play level and its two cards, after the wins and before the intro cards.
        [Test]
        public void Shots_Module50Captures_LevelSelectAndFreePlay()
        {
            var names = new List<string>();
            foreach (var shot in list.Shots)
            {
                names.Add(shot.Name);
            }

            Assert.AreEqual("level_select", DialogCaptureList.Names.LevelSelect);
            Assert.AreEqual(CaptureScene.Menu, list.Get(DialogCaptureList.Names.LevelSelect).Scene);
            Assert.AreEqual(CaptureScene.Game, list.Get(DialogCaptureList.Names.LevelFreePlay).Scene);
            Assert.Greater(list.FreePlayLevel, list.PlayLevel, "a level past the current one");
            Assert.Less(list.FreePlayLevel, LevelTierTable.Default.LevelCount, "its Next level exists");
            Assert.AreEqual(list.FreePlayLevel, list.Get(DialogCaptureList.Names.FreePlayWin).Level);
            Assert.AreEqual(list.FreePlayLevel + 1, list.Get(DialogCaptureList.Names.FreePlayLoss).Level);
            var first = names.IndexOf(DialogCaptureList.Names.LevelSelect);
            Assert.AreEqual(names.IndexOf(DialogCaptureList.Names.WinVeryHard) + 1, first);
            Assert.AreEqual(first + 1, names.IndexOf(DialogCaptureList.Names.LevelFreePlay));
            Assert.AreEqual(first + 2, names.IndexOf(DialogCaptureList.Names.FreePlayWin));
            Assert.AreEqual(first + 3, names.IndexOf(DialogCaptureList.Names.FreePlayLoss));
        }

        [TestCase("win_plain", true)]
        [TestCase("tutorial_level_1", true)]
        [TestCase("Win_plain", false)]
        [TestCase("win__plain", false)]
        [TestCase("_win", false)]
        [TestCase("", false)]
        public void IsSnakeCase_Name(string name, bool expected) => Assert.AreEqual(expected, DialogCaptureList.IsSnakeCase(name));
    }
}
