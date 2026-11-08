using System;
using System.Collections.Generic;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Sim construction and the launch inputs (MECHANICS 5, 5.2, 6).</summary>
    public sealed class LaunchTests
    {
        [Test]
        public void Constructor_InvalidLevel_ThrowsListingCodes()
        {
            var level = Level(new[] { "AAAAA", "AAAAA" }, new[] { "A20" });

            var exception = Assert.Throws<ArgumentException>(() => new Sim(level, Config));

            StringAssert.Contains("AmmoMismatch", exception.Message);
        }

        [Test]
        public void Constructor_ValidLevel_StartsAtTickZeroInNormal()
        {
            var sim = new Sim(TinyLevel(), Config);

            Assert.AreEqual(0, sim.State.Tick);
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
            Assert.AreEqual(LapGeometry.UnitsPerTick, sim.State.Speed);
            Assert.AreEqual(5, sim.State.FreeTrays);
            Assert.AreEqual(5, sim.State.FreeSlots);
            Assert.AreEqual(10, sim.State.BoardView.TotalCubeCount);
            CollectionAssert.IsEmpty(sim.InitialEvents);
        }

        [Test]
        public void LaunchFromQueue_TrayFree_LaunchesEntersAndAdvances()
        {
            var level = TinyLevel();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new ShooterLaunched(0, 0, 0, a, 10, null), events[0]);
            Assert.AreEqual(new QueueChanged(0, 0, 0), events[1]);
            Assert.AreEqual(new ShooterEntered(0, 0), events[2]);
            Assert.AreEqual(4, sim.State.FreeTrays);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(0, sim.State.Queue.Remaining);
            Assert.AreEqual(1, sim.State.Tick);
        }

        // MECHANICS 6: with 0 free Trays a tap does nothing; it is a wait, not a loss.
        [Test]
        public void LaunchFromQueue_NoFreeTray_RejectedNotEnoughTrays()
        {
            var sim = new Sim(TwoColorLevel(trays: 1), Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));

            CollectionAssert.Contains(events, new InputRejected(0, SimInput.LaunchFromQueue(1), InputRejectReason.NotEnoughTrays));
            Assert.AreEqual(0, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.Queue.RowCount(1));
            Assert.AreEqual(SimPhase.Normal, sim.State.Phase);
        }

        // MECHANICS 6: no spacing or cooldown between separate launches.
        [Test]
        public void LaunchFromQueue_TwoInOneTick_BothEnterAtPositionZero()
        {
            var sim = new Sim(PairLevel(trays: 2), Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));

            CollectionAssert.Contains(events, new ShooterEntered(0, 0));
            CollectionAssert.Contains(events, new ShooterEntered(0, 1));
            Assert.AreEqual(sim.State.Shooters[0].Position, sim.State.Shooters[1].Position);
            Assert.AreEqual(sim.State.Speed, sim.State.Shooters[0].Position);
        }

        [Test]
        public void LaunchFromQueue_EmptyOrMissingColumn_RejectedNoFrontShooter()
        {
            var sim = new Sim(TinyLevel(), Config);

            var events = StepWith(
                sim,
                SimInput.LaunchFromQueue(0),
                SimInput.LaunchFromQueue(0),
                SimInput.LaunchFromQueue(3),
                SimInput.LaunchFromQueue(-1));

            var rejected = OfType<InputRejected>(events);
            Assert.AreEqual(3, rejected.Count);
            foreach (var r in rejected)
            {
                Assert.AreEqual(InputRejectReason.NoFrontShooter, r.Reason);
            }

            Assert.AreEqual(1, sim.State.Shooters.Count);
        }

        // MECHANICS 5.2 / D20: a diagonal link cannot launch while its back member
        // has a non-member in front of it.
        [Test]
        public void LaunchFromQueue_DiagonalLink_RejectedGroupNotLaunchable()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "B10 A10" },
                links: new[] { (0, 0), (1, 1) });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new InputRejected(0, SimInput.LaunchFromQueue(0), InputRejectReason.GroupNotLaunchable), events[0]);
            Assert.AreEqual(0, sim.State.Shooters.Count);
            Assert.AreEqual(5, sim.State.FreeTrays);
        }

        // MECHANICS 5.2 / D11: a horizontal link launches together, one Tray per
        // member, on consecutive Trays; the follower enters once the leader is
        // TrayGapUnits along, exactly that far behind it.
        [Test]
        public void LaunchFromQueue_HorizontalLink_LaunchesAllWithSpacing()
        {
            var level = PairLevel(trays: 2, linked: true);
            var sim = new Sim(level, Config);

            var first = StepWith(sim, SimInput.LaunchFromQueue(1));

            Assert.AreEqual(2, OfType<ShooterLaunched>(first).Count);
            Assert.AreEqual(1, sim.State.Groups.Count);
            CollectionAssert.AreEqual(new[] { 0, 1 }, sim.State.Groups[0].MemberIds);
            Assert.AreEqual(0, sim.State.Groups[0].LinkId);
            Assert.AreEqual(0, sim.State.FreeTrays);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(ShooterLocation.Pending, sim.State.Shooters[1].Location);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
            Assert.AreEqual(1, sim.State.Queue.RowCount(1));

            var later = StepIdle(sim, GapTicks);

            CollectionAssert.Contains(later, new ShooterEntered(GapTicks, 1));
            Assert.AreEqual(Config.TrayGapUnits, sim.State.Shooters[0].Position - sim.State.Shooters[1].Position);
        }

        [Test]
        public void LaunchFromQueue_LinkMembers_OrderedLeftToRight()
        {
            var level = PairLevel(trays: 2, linked: true);
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            var launched = OfType<ShooterLaunched>(events);
            Assert.AreEqual(0, launched[0].ShooterId);
            Assert.AreEqual(1, launched[1].ShooterId);
            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0, 0), new QueueChanged(0, 1, 0) }, OfType<QueueChanged>(events));
        }

        // MECHANICS 5.2 / D20: a vertical pair launches together. It takes one Tray
        // per member, its column closes up by two (one QueueChanged), and the front
        // member boards first (the stated default; boarding order is OPEN, OQ14).
        [Test]
        public void LaunchFromQueue_VerticalPair_TwoTraysColumnClosesUpByTwoFrontBoardsFirst()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10 A10", "B10" },
                links: new[] { (0, 0), (0, 1) });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            var launched = OfType<ShooterLaunched>(events);
            Assert.AreEqual(2, launched.Count);
            Assert.AreEqual(a, launched[0].Color, "front member first");
            Assert.AreEqual(b, launched[1].Color);
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0, 0) }, OfType<QueueChanged>(events));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(ShooterLocation.Pending, sim.State.Shooters[1].Location);
            Assert.AreEqual(0, sim.State.Shooters[1].AheadId, "boards behind the front member");
        }

        // R6 (Module 29): each group keeps its own member id array; a later launch never changes an earlier group's.
        [Test]
        public void LaunchFromQueue_TwoGroupsBackToBack_FirstGroupMembersUnchanged()
        {
            var sim = new Sim(PairLevel(trays: 5, linked: true), Config);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            var first = new List<int>(sim.State.Groups[0].MemberIds);

            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepWith(sim, SimInput.LaunchFromQueue(1));

            Assert.AreEqual(3, sim.State.Groups.Count);
            CollectionAssert.AreEqual(new[] { 0, 1 }, first);
            CollectionAssert.AreEqual(first, sim.State.Groups[0].MemberIds);
            CollectionAssert.AreEqual(new[] { 2 }, sim.State.Groups[1].MemberIds);
            CollectionAssert.AreEqual(new[] { 3 }, sim.State.Groups[2].MemberIds);
        }

        // L1 (Module 29), D20 / MECHANICS 5.1: a hidden member launched as the
        // back of a vertical pair is revealed (at its row, before it launches),
        // then the column's new front is.
        [Test]
        public void LaunchFromQueue_VerticalPairHiddenBackMember_RevealsBackMemberThenNewFront()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 ?B10 ?A10", "B10" },
                links: new[] { (0, 0), (0, 1) });
            var a = ColorOf(level, 'A');
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(0, OfType<InputRejected>(events).Count);
            CollectionAssert.AreEqual(
                new[] { new ShooterRevealed(0, 0, 1, b, 10), new ShooterRevealed(0, 0, 0, a, 10) },
                OfType<ShooterRevealed>(events));
            Assert.Less(events.IndexOf(new ShooterRevealed(0, 0, 1, b, 10)), events.IndexOf(new ShooterLaunched(0, 1, 0, b, 10, null)),
                "the back member shows its Color before it rides");
        }

        // MECHANICS 5.1: a hidden Shooter is revealed when it reaches the front row.
        [Test]
        public void LaunchFromQueue_HiddenBehind_EmitsQueueChangedThenRevealed()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" });
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            var advancedAt = events.IndexOf(new QueueChanged(0, 0, 0));
            var revealedAt = events.IndexOf(new ShooterRevealed(0, 0, 0, b, 10));
            Assert.GreaterOrEqual(advancedAt, 0);
            Assert.AreEqual(advancedAt + 1, revealedAt);
        }

        [Test]
        public void Constructor_HiddenFrontRow_RevealedInInitialEvents()
        {
            var level = Level(new[] { "AAAAA", "AAAAA" }, new[] { "?A10" });
            var a = ColorOf(level, 'A');

            var sim = new Sim(level, Config);

            CollectionAssert.AreEqual(new[] { new ShooterRevealed(0, 0, 0, a, 10) }, sim.InitialEvents);
        }
    }
}
