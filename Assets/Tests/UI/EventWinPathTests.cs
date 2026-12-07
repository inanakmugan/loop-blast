using System.Linq;
using LoopBlast.Meta;
using LoopBlast.Platform;
using LoopBlast.Serialization;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// D71 on the path a map node takes to the win screen, with the objects the Menu and Game scenes use: the shipped
    /// events.json, a MetaSession over a TextSaveStore (reloaded as a new launch), the app root's LevelLoopPresenter
    /// (Play, the Won event's RecordWin), the WinScreenPresenter the Game scene builds and the map's medallion
    /// presenter. Unlocks follow the highest level reached: after reaching 15, a replay of level 10 (Hard) counts for
    /// both events; Dev Set current level 10 lowers the highest level reached, so the Pixel Pass then does not count.
    /// </summary>
    public sealed class EventWinPathTests
    {
        private const string SaveKey = "meta";
        private const string BackupKey = "meta-backup";
        private const int ReplayLevel = 10;
        private const int PassLevel = 15;
        private const int WinTicks = 300;
        private const float AdWaitSeconds = 1.5f;

        private FakeClock clock;
        private DictionaryTextStorage storage;
        private EventCatalog catalog;

        [SetUp]
        public void SetUp()
        {
            var settings = EventsJson.Read(SimTestHelpers.ShippedEventsJson());
            clock = new FakeClock(settings.SeasonStartUtc.AddDays(1));
            storage = new DictionaryTextStorage();
            catalog = settings.BuildCatalog();
        }

        // A launch of the app: the session loads what the last one saved.
        private MetaSession Launch() =>
            new MetaSession(clock, new TextSaveStore(storage, SaveKey, BackupKey, MetaConfig.Default, LevelTierTable.Default, clock, _ => { }),
                MetaConfig.Default, UnlockSchedule.Default, LevelTierTable.Default, catalog);

        // A map node through the level loop to its win screen, as AppRoot and GameBootstrap do.
        private static WinScreenPresenter WinFromNode(MetaSession session, int level)
        {
            var loop = new LevelLoopPresenter(session);
            Assert.AreEqual(PlayOutcome.Started, loop.Play(level));
            Assert.IsTrue(loop.RecordWin(WinTicks), "the Won event records the win");
            return new WinScreenPresenter(session, level, AdWaitSeconds);
        }

        private static int Stars(MetaSession session) => session.ProgressOf(session.ActiveEventOf(EventKind.PixelPass)).Points;

        [Test]
        public void ReplayOfLevel10AfterReaching15_BothCardsPlusTwoStarsAndThePassPageShowsThem()
        {
            var setup = Launch();
            setup.DevResetEvents();
            setup.DevSetCurrentLevel(PassLevel);
            var session = Launch();
            Assert.AreEqual(DifficultyTier.Hard, session.Tiers.TierOf(ReplayLevel));

            var win = WinFromNode(session, ReplayLevel);

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, win.EventCards.Select(c => c.Kind).ToArray());
            Assert.AreEqual("+2", win.EventCards[1].GainText);
            Assert.AreEqual(2, Stars(session), "the stars are recorded");
            // Module 48 (D83): the stars are on the Pixel Pass page; the map's button shows the time left.
            Assert.AreEqual(2, new PixelPassScreenPresenter(session).Stars, "the Pixel Pass page shows them");
            Assert.IsFalse(string.IsNullOrEmpty(new EventMedallionPresenter(session).TimeText), "the button shows the time left");
            Assert.AreEqual(2, Stars(Launch()), "and saved");
            Assert.AreEqual(PassLevel, session.CurrentLevel, "a replay does not move the campaign");
        }

        // What the owner's Editor log shows before the level 10 run: Dev Set current level 10 makes 9 the highest level
        // reached (earlier levels counted as won), so only the Win Streak (from 9) counts on that win.
        [Test]
        public void DevSetCurrentLevel10_LowersTheHighestLevelReached_OnlyTheWinStreakCounts()
        {
            var session = Launch();
            session.DevSetCurrentLevel(PassLevel);
            session.DevSetCurrentLevel(ReplayLevel);
            Assert.AreEqual(ReplayLevel - 1, session.State.Progression.HighestCompleted);

            var win = WinFromNode(session, ReplayLevel);

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak }, win.EventCards.Select(c => c.Kind).ToArray());
            Assert.AreEqual(ReplayLevel + 1, session.CurrentLevel);
            Assert.IsNull(session.ActiveEventOf(EventKind.PixelPass), "the Pixel Pass unlocks at 15, above the level reached");
        }

        // The same replay after a win on 15 itself.
        [Test]
        public void ReplayOfLevel10AfterWinning15_BothCards()
        {
            var session = Launch();
            session.DevSetCurrentLevel(PassLevel);
            WinFromNode(session, PassLevel);
            Assert.AreEqual(1, Stars(session), "level 15 is Normal: one star");

            var win = WinFromNode(session, ReplayLevel);

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, win.EventCards.Select(c => c.Kind).ToArray());
            Assert.AreEqual(1, win.EventCards[1].Before);
            Assert.AreEqual(3, win.EventCards[1].After);
            Assert.AreEqual("+2", win.EventCards[1].GainText);
            Assert.AreEqual(3, Stars(session));
        }
    }
}
