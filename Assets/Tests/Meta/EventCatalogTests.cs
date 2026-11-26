using System;
using System.Linq;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The event catalog (Module 37): the always-on Win Streak plus the season running at a time.</summary>
    public sealed class EventCatalogTests
    {
        [Test]
        public void Current_BeforeTheStartDate_OnlyTheWinStreak()
        {
            var events = EventFixtures.Catalog().Current(EventFixtures.SeasonStart.AddDays(-1));

            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(EventKind.WinStreak, events[0].Kind);
        }

        [Test]
        public void Current_InASeason_WinStreakThenTheSeason()
        {
            var events = EventFixtures.Catalog().Current(EventFixtures.SeasonStart.AddDays(20));

            CollectionAssert.AreEqual(new[] { EventKind.WinStreak, EventKind.PixelPass }, events.Select(e => e.Kind).ToArray());
            Assert.AreEqual("pixel-pass-2", events[1].Id);
        }

        // D71: the Win Streak is always on, no end within any reachable date.
        [Test]
        public void WinStreak_ActiveFromLongAgoToFarFuture()
        {
            var streak = EventFixtures.Catalog().FixedEvents[0];

            Assert.IsTrue(streak.IsActive(new DateTime(1990, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.IsTrue(streak.IsActive(new DateTime(9000, 1, 1, 0, 0, 0, DateTimeKind.Utc)));
            Assert.IsTrue(streak.Rule.RepeatsAfterTop);
            Assert.AreEqual(LossRule.ResetToZero, streak.Rule.LossRule, "D71: a loss resets the streak to 0");
            CollectionAssert.AreEqual(new[] { 3, 6, 10 }, streak.Rule.Checkpoints);
        }

        [Test]
        public void Fixed_SameListAtAnyTime()
        {
            var pass = EventDefs.PixelPass("p", MetaTime.Start, MetaTime.Start.AddDays(1));
            var catalog = EventCatalog.Fixed(new[] { pass });

            Assert.AreSame(pass, catalog.Current(MetaTime.Start.AddYears(5)).Single());
            Assert.IsNull(catalog.Seasons);
        }

        [Test]
        public void Fixed_DuplicateId_Throws()
        {
            var pass = EventDefs.PixelPass("p", MetaTime.Start, MetaTime.Start.AddDays(1));

            Assert.Throws<ArgumentException>(() => EventCatalog.Fixed(new[] { pass, pass }));
        }

        [Test]
        public void None_HasNoEvents()
        {
            CollectionAssert.IsEmpty(EventCatalog.None.Current(MetaTime.Start));
        }
    }
}
