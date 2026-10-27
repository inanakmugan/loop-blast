using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Super Shooter booster (MECHANICS 9, D16).</summary>
    public sealed class SuperShooterTests
    {
        // B and D sealed inside C: nobody hits anything, so a group of B and D
        // comes back with full Ammo.
        private static readonly string[] SealedRows =
        {
            "CCCCCCCCCCCC",
            "CBBBBBBBBBBC",
            "CDDDDDDDDDDC",
            "CCCCCCCCCCCC",
            "C..........C"
        };

        // A on the outside clears in one lap; B sealed inside C.
        private static readonly string[] OuterARows =
        {
            ".AAAAAAAAAA.",
            "CCCCCCCCCCCC",
            "CBBBBBBBBBBC",
            "CCCCCCCCCCCC",
            "CC........CC"
        };

        private static readonly SimConfigData NoStallConfig = ConfigWith(stallCheckLaps: 100);

        // Five Shooters against four Slots, so the Finale (D19) does not start at
        // once and returning Shooters park.
        private const int FourSlots = 4;

        private static LevelData LinkedPairLevel(string[] rows, char first, char second) => Level(
            rows,
            new[] { first + "10", second + "10", "C10 C10 C10" },
            slots: FourSlots,
            links: new[] { (0, 0), (1, 0) });

        // I1 after the use: every Color's Cubes equal the Ammo still in play.
        private static void AssertHitDemandMatchesAmmo(LevelData level, SimState state)
        {
            foreach (var entry in level.Palette.Entries)
            {
                var ammo = 0;
                foreach (var queued in state.Queue.Entries)
                {
                    if (queued.Shooter.Color == entry.Id)
                    {
                        ammo += queued.Shooter.Ammo;
                    }
                }

                foreach (var shooter in state.Shooters)
                {
                    if (shooter.Location != ShooterLocation.Gone && shooter.Color == entry.Id)
                    {
                        ammo += shooter.Ammo;
                    }
                }

                Assert.AreEqual(state.BoardView.CubeCount(entry.Id), ammo, $"I1 for {entry.Name}");
            }
        }

        // D16: every Cube of the Color goes, swept left to right; Queue Shooters of
        // the Color leave the Queue.
        [Test]
        public void UseSuperShooter_QueueOnly_CubesAndQueueShootersRemoved()
        {
            var level = TwoColorLevel();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(new SuperShooterUsed(0, a), events[0]);
            var destroyed = OfType<CubeDestroyed>(events);
            Assert.AreEqual(20, destroyed.Count);
            for (var i = 0; i < destroyed.Count; i++)
            {
                Assert.AreEqual(-1, destroyed[i].ShooterId);
                Assert.AreEqual(a, destroyed[i].Color);
                if (i > 0)
                {
                    Assert.LessOrEqual(destroyed[i - 1].Cell.X, destroyed[i].Cell.X, "left to right");
                }
            }

            // Entries: 0 = (0,0) A, 1 = (0,1) B, 2 = (1,0) B, 3 = (1,1) A.
            CollectionAssert.AreEqual(new[] { new ShooterRemoved(0, -1, 0), new ShooterRemoved(0, -1, 3) }, OfType<ShooterRemoved>(events));
            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0), new QueueChanged(0, 1) }, OfType<QueueChanged>(events));
            Assert.AreEqual(0, sim.State.BoardView.CubeCount(a));
            Assert.AreEqual(2, sim.State.Queue.Remaining);
            Assert.AreEqual(1, sim.State.Queue.RowCount(0));
            AssertHitDemandMatchesAmmo(level, sim.State);
        }

        // D16: hidden "?" Shooters of the Color are removed too.
        [Test]
        public void UseSuperShooter_HiddenQueueShooter_Removed()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.AreEqual(new[] { new ShooterRemoved(0, -1, 1) }, OfType<ShooterRemoved>(events));
            Assert.AreEqual(1, sim.State.Queue.Remaining);
        }

        // D16: a Shooter on the Conveyor is removed and its Tray returns.
        [Test]
        public void UseSuperShooter_ShooterOnConveyor_RemovedTrayReturned()
        {
            var level = ColumnLevel();
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.LaunchFromQueue(0), SimInput.LaunchFromQueue(1));
            Assert.AreEqual(3, sim.State.FreeTrays);
            var bId = sim.State.Shooters[1].Color == b ? 1 : 0;

            var events = StepWith(sim, SimInput.UseSuperShooter(b));

            CollectionAssert.AreEqual(new[] { new ShooterRemoved(1, bId, -1) }, OfType<ShooterRemoved>(events));
            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[bId].Location);
            Assert.AreEqual(4, sim.State.FreeTrays);
            AssertHitDemandMatchesAmmo(level, sim.State);
        }

        // D16: a parked Shooter is removed and its Slot frees.
        [Test]
        public void UseSuperShooter_ParkedShooter_RemovedSlotFreed()
        {
            var level = Level(SealedRows, new[] { "B10", "D10", "C10 C10 C10" }, slots: FourSlots);
            var b = ColorOf(level, 'B');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Parked, 1000);

            StepWith(sim, SimInput.UseSuperShooter(b));

            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[0].Location);
            Assert.AreEqual(FourSlots, sim.State.FreeSlots);
            Assert.AreEqual(5, sim.State.FreeTrays);
            AssertHitDemandMatchesAmmo(level, sim.State);
        }

        // Module 09: a parked group that loses a member keeps the rest parked; the
        // Slots close up and the survivor is no longer linked.
        [Test]
        public void UseSuperShooter_ParkedGroupLosesMember_RestStaysParked()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, 1000);
            Assert.AreEqual(0, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(1, sim.State.Shooters[1].SlotIndex);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var survivor = sim.State.Shooters[1];
            Assert.AreEqual(ShooterLocation.Parked, survivor.Location);
            Assert.AreEqual(0, survivor.SlotIndex);
            CollectionAssert.Contains(events, new SlotsShifted(tick, 1, 0, 1));
            var group = sim.State.Groups[0];
            Assert.AreEqual(1, group.MemberCount);
            Assert.IsNull(group.LinkId);
            Assert.IsTrue(sim.State.CanRelaunch(0));
            AssertHitDemandMatchesAmmo(level, sim.State);
        }

        // Owner's ruling: a group left with only 0-Ammo members is spent and vanishes.
        [Test]
        public void UseSuperShooter_ParkedGroupLeftSpent_Vanishes()
        {
            var level = LinkedPairLevel(OuterARows, 'A', 'B');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, 1000);
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(10, sim.State.Shooters[1].Ammo);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.AreEqual(new[] { new ShooterRemoved(tick, 1, -1) }, OfType<ShooterRemoved>(events));
            CollectionAssert.AreEqual(new[] { new ShooterVanished(tick, 0) }, OfType<ShooterVanished>(events));
            Assert.AreEqual(FourSlots, sim.State.FreeSlots);
            AssertHitDemandMatchesAmmo(level, sim.State);
        }

        // A Pending follower whose leader is removed boards on its own.
        [Test]
        public void UseSuperShooter_LeaderRemovedFollowerPending_FollowerEnters()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(ShooterLocation.Pending, sim.State.Shooters[1].Location);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.Contains(events, new ShooterEntered(1, 1));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);
            Assert.AreEqual(4, sim.State.FreeTrays);
        }

        [Test]
        public void UseSuperShooter_PendingShooter_RemovedTrayReturned()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'D')));

            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[1].Location);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(4, sim.State.FreeTrays);
            Assert.AreEqual(1, sim.State.Groups[0].MemberCount);
        }

        // Module 09: a Queue link left with one member becomes unlinked.
        [Test]
        public void UseSuperShooter_QueueLinkLosesMember_SurvivorUnlinked()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "A10 B10", "B10 A10" },
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);

            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var survivor = sim.State.Queue.Front(0);
            Assert.AreEqual(ColorOf(level, 'A'), survivor.Shooter.Color);
            Assert.IsNull(survivor.LinkId);
            Assert.AreEqual(ColorOf(level, 'A'), sim.State.Queue.Front(1).Shooter.Color);
            Assert.AreEqual(2, sim.State.Queue.MovableCount);
        }

        // I3: clearing the last Color wins in the same tick.
        [Test]
        public void UseSuperShooter_ClearsBoard_WonSameTick()
        {
            var level = TinyLevel();
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.Contains(events, new Won(0));
            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(0, sim.State.Queue.Remaining);
        }

        [TestCase(5)]
        [TestCase(-1)]
        public void UseSuperShooter_ColorNotOnBoard_RejectedNothingChanged(int colorValue)
        {
            var sim = new Sim(TwoColorLevel(), Config);
            var input = new SimInput(InputKind.UseSuperShooter, colorValue);

            var events = StepWith(sim, input);

            CollectionAssert.AreEqual(new[] { new InputRejected(0, input, InputRejectReason.ColorNotOnBoard) }, OfType<InputRejected>(events));
            CollectionAssert.IsEmpty(OfType<SuperShooterUsed>(events));
            Assert.AreEqual(40, sim.State.BoardView.TotalCubeCount);
        }

        [Test]
        public void UseSuperShooter_ColorAlreadyCleared_RejectedColorNotOnBoard()
        {
            var level = TwoColorLevel();
            var a = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(a));

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(InputRejectReason.ColorNotOnBoard, OfType<InputRejected>(events)[0].Reason);
        }
    }
}
