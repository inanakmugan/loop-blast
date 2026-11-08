using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>The Super Shooter booster (MECHANICS 9, D40).</summary>
    public sealed class SuperShooterTests
    {
        private const int MaxTicks = 8000;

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

        // 12x5: a C ring (30) seals a 10x3 interior holding aCubes A Cubes, filled
        // row by row, and an A Hard Pixel at (10, 3) that makes A's Hit Demand 40.
        // No Shooter can hit A, so launched A Shooters ride with full Ammo and
        // park. Columns: A10 A10 A10 A10 and C10 C10 C10.
        private static LevelData SealedALevel(int aCubes)
        {
            var rows = new string[5];
            rows[0] = "CCCCCCCCCCCC";
            rows[4] = "CCCCCCCCCCCC";
            for (var row = 0; row < 3; row++)
            {
                var inner = new char[10];
                for (var x = 0; x < 10; x++)
                {
                    inner[x] = row * 10 + x < aCubes ? 'A' : '.';
                }

                rows[row + 1] = "C" + new string(inner) + "C";
            }

            var cubes = Level(rows, new[] { "A10 A10 A10 A10", "C10 C10 C10" });
            return WithElements(cubes, HardPixel(0, ColorOf(cubes, 'A'), 10, 3, 1, 1, 40 - aCubes));
        }

        // I1 after the use (D40): per Color, the Ammo still in play (Queue
        // entries, including those at 0, and launched Shooters) equals the
        // remaining Hit Demand (Cubes plus hits left on live elements).
        internal static void AssertAmmoMatchesHitDemand(LevelData level, SimState state)
        {
            var board = state.BoardView;
            foreach (var entry in level.Palette.Entries)
            {
                var ammo = 0;
                foreach (var queued in state.Queue.Entries)
                {
                    if (queued.Shooter.Color == entry.Id)
                    {
                        ammo += queued.Ammo;
                    }
                }

                foreach (var shooter in state.Shooters)
                {
                    if (shooter.Location != ShooterLocation.Gone && shooter.Color == entry.Id)
                    {
                        ammo += shooter.Ammo;
                    }
                }

                var demand = board.CubeCount(entry.Id);
                for (var id = 0; id < board.Elements.Count; id++)
                {
                    var element = board.Elements[id];
                    if (board.IsElementRemoved(id))
                    {
                        continue;
                    }

                    if (element.Type == ElementType.Pipe)
                    {
                        // D47: each stage left is demand of its own Colour.
                        for (var s = 0; s < element.Stages.Count; s++)
                        {
                            if (element.Stages[s].Color == entry.Id)
                            {
                                demand += board.PipeStageLeft(id, s);
                            }
                        }
                    }
                    else if (element.Color == entry.Id)
                    {
                        demand += board.ElementHitsLeft(id);
                    }
                }

                Assert.AreEqual(demand, ammo, $"I1 for {entry.Name}");
            }
        }

        // D40: every Cube of the Color goes, swept left to right; the Ammo comes
        // off the front row first; the front entry left at 0 vanishes at once,
        // the one behind keeps its cell at 0.
        [Test]
        public void UseSuperShooter_QueueOnly_CubesRemovedAmmoTakenFrontFirst()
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
            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(0, -1, 0, 0), new ShooterAmmoChanged(0, -1, 3, 0) },
                OfType<ShooterAmmoChanged>(events));
            CollectionAssert.AreEqual(new[] { new ShooterRemoved(0, -1, 0) }, OfType<ShooterRemoved>(events));
            CollectionAssert.AreEqual(new[] { new QueueChanged(0, 0, 0) }, OfType<QueueChanged>(events));
            Assert.AreEqual(0, sim.State.BoardView.CubeCount(a));
            Assert.AreEqual(3, sim.State.Queue.Remaining);
            Assert.AreEqual(2, sim.State.Queue.RemainingToRide);
            Assert.AreEqual(0, sim.State.Queue.EntryAt(1, 1).Ammo, "kept its cell at 0");
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: an entry at 0 vanishes, without a Tray, on the tick it reaches the
        // front; ShooterRemoved comes before the column's QueueChanged.
        [Test]
        public void LaunchFromQueue_ZeroEntryReachesFront_VanishesSameTick()
        {
            var level = TwoColorLevel();
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            var events = StepWith(sim, SimInput.LaunchFromQueue(1));

            var removed = events.IndexOf(new ShooterRemoved(1, -1, 3));
            Assert.GreaterOrEqual(removed, 0);
            Assert.Less(removed, events.IndexOf(new QueueChanged(1, 1, 0)));
            Assert.AreEqual(0, sim.State.Queue.RowCount(1));
            Assert.AreEqual(4, sim.State.FreeTrays, "only the launched B holds a Tray");
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a boundary Shooter keeps a partial amount (20 becomes 5); the one
        // behind is untouched; the Hard Pixel of the Color stays.
        [Test]
        public void UseSuperShooter_BoundaryEntry_KeepsPartialAmmoHardPixelStays()
        {
            var cubes = Level(new[] { "AAAAA", "AAAAA", "AAAAA", "....." }, new[] { "A20 A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, HardPixel(0, a, 0, 3, 1, 1, 15));
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            CollectionAssert.AreEqual(new[] { new ShooterAmmoChanged(0, -1, 0, 5) }, OfType<ShooterAmmoChanged>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            CollectionAssert.IsEmpty(OfType<ElementRemoved>(events));
            CollectionAssert.IsEmpty(OfType<ElementHit>(events));
            Assert.AreEqual(5, sim.State.Queue.Front(0).Ammo);
            Assert.AreEqual(10, sim.State.Queue.EntryAt(0, 1).Ammo);
            Assert.IsFalse(sim.State.BoardView.IsElementRemoved(0));
            Assert.AreEqual(15, sim.State.BoardView.ElementHitsLeft(0));
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a reduced entry launches with its reduced Ammo, and the level is
        // still won on the Hard Pixel.
        [Test]
        public void Run_AfterPartialDeduction_ReducedShooterLaunchesAndLevelWon()
        {
            var cubes = Level(new[] { "AAAAA", "AAAAA", "AAAAA", "....." }, new[] { "A20 A10" });
            var a = ColorOf(cubes, 'A');
            var level = WithElements(cubes, HardPixel(0, a, 0, 3, 1, 1, 15));
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(a));

            var launch = StepWith(sim, SimInput.LaunchFromQueue(0));
            var result = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(5, OfType<ShooterLaunched>(launch)[0].Ammo);
            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
        }

        // D40 order: Conveyor first, then Slots, then the Queue front row; the
        // Shooters reaching 0 leave at once and free their Tray and Slot.
        [Test]
        public void UseSuperShooter_ConveyorThenSlotThenQueue_DeductedInOrder()
        {
            var level = SealedALevel(25);
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[0].Location == ShooterLocation.Parked, MaxTicks);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, 10);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.AreEqual(
                new[]
                {
                    new ShooterAmmoChanged(tick, 1, -1, 0),
                    new ShooterAmmoChanged(tick, 0, -1, 0),
                    new ShooterAmmoChanged(tick, -1, 2, 5)
                },
                OfType<ShooterAmmoChanged>(events));
            CollectionAssert.AreEqual(
                new[] { new ShooterRemoved(tick, 1, -1), new ShooterRemoved(tick, 0, -1) },
                OfType<ShooterRemoved>(events));
            Assert.AreEqual(10, sim.State.Queue.EntryAt(0, 1).Ammo, "behind the boundary: untouched");
            Assert.AreEqual(5, sim.State.FreeTrays);
            Assert.AreEqual(5, sim.State.FreeSlots);
            Assert.IsFalse(sim.State.BoardView.IsElementRemoved(0));
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40 Conveyor order: the Shooter nearest its lap end loses first.
        [Test]
        public void UseSuperShooter_TwoOnConveyor_NearestLapEndFirst()
        {
            var level = SealedALevel(15);
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, 60);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, 5);
            Assert.Greater(sim.State.Shooters[0].Position, sim.State.Shooters[1].Position);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(tick, 0, -1, 0), new ShooterAmmoChanged(tick, 1, -1, 5) },
                OfType<ShooterAmmoChanged>(events));
            Assert.AreEqual(ShooterLocation.Gone, sim.State.Shooters[0].Location);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[1].Location);
            Assert.AreEqual(4, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40 Slot order: left to right; the Slot freed is closed up.
        [Test]
        public void UseSuperShooter_TwoParked_LeftSlotFirst()
        {
            var level = SealedALevel(15);
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, MaxTicks);
            Assert.AreEqual(0, sim.State.Shooters[0].SlotIndex);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(tick, 0, -1, 0), new ShooterAmmoChanged(tick, 1, -1, 5) },
                OfType<ShooterAmmoChanged>(events));
            CollectionAssert.AreEqual(new[] { new ShooterRemoved(tick, 0, -1) }, OfType<ShooterRemoved>(events));
            CollectionAssert.Contains(events, new SlotsShifted(tick, 1, 0, 1));
            Assert.AreEqual(5, sim.State.Shooters[1].Ammo);
            Assert.AreEqual(4, sim.State.FreeSlots);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a Shooter on the Conveyor left at 0 is removed and its Tray returns.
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
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40 with MECHANICS 7 (owner correction): a parked group whose member
        // Super Shooter leaves at 0 stays parked whole, linked, in both Slots.
        [Test]
        public void UseSuperShooter_ParkedGroupMemberAtZero_GroupStaysParkedWhole()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, 1000);
            Assert.AreEqual(0, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(1, sim.State.Shooters[1].SlotIndex);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.AreEqual(new[] { new ShooterAmmoChanged(tick, 0, -1, 0) }, OfType<ShooterAmmoChanged>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            CollectionAssert.IsEmpty(OfType<ShooterVanished>(events));
            CollectionAssert.IsEmpty(OfType<SlotsShifted>(events));
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(0, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(1, sim.State.Shooters[1].SlotIndex);
            var group = sim.State.Groups[0];
            Assert.AreEqual(2, group.MemberCount);
            Assert.IsNotNull(group.LinkId);
            Assert.AreEqual(FourSlots - 2, sim.State.FreeSlots);
            Assert.IsTrue(sim.State.CanRelaunch(0));
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a parked group whose last member with Ammo Super Shooter takes to 0
        // is spent and vanishes whole, freeing both Slots.
        [Test]
        public void UseSuperShooter_ParkedGroupLeftSpent_VanishesWhole()
        {
            var level = LinkedPairLevel(OuterARows, 'A', 'B');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.Parked, 1000);
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);
            Assert.AreEqual(10, sim.State.Shooters[1].Ammo);
            var tick = sim.State.Tick;

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            CollectionAssert.AreEqual(new[] { new ShooterVanished(tick, 0), new ShooterVanished(tick, 1) }, OfType<ShooterVanished>(events));
            Assert.AreEqual(FourSlots, sim.State.FreeSlots);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a launched group whose leader Super Shooter leaves at 0 keeps both
        // members and both Trays; the Pending follower still boards behind it.
        [Test]
        public void UseSuperShooter_LaunchedGroupLeaderAtZero_KeepsMembersAndTrays()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            Assert.AreEqual(ShooterLocation.Pending, sim.State.Shooters[1].Location);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            StepUntil(sim, s => s.Shooters[1].Location == ShooterLocation.OnConveyor, 1000);

            CollectionAssert.AreEqual(new[] { new ShooterAmmoChanged(1, 0, -1, 0) }, OfType<ShooterAmmoChanged>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(2, sim.State.Groups[0].MemberCount);
            Assert.AreEqual(3, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a Pending member left at 0 stays Pending in its group and keeps its Tray.
        [Test]
        public void UseSuperShooter_PendingMemberAtZero_StaysWithItsGroup()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'D')));

            CollectionAssert.AreEqual(new[] { new ShooterAmmoChanged(1, 1, -1, 0) }, OfType<ShooterAmmoChanged>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreNotEqual(ShooterLocation.Gone, sim.State.Shooters[1].Location);
            Assert.AreEqual(ShooterLocation.OnConveyor, sim.State.Shooters[0].Location);
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.Groups[0].MemberCount);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40 with MECHANICS 5.2 and 7: a riding group with a member left at 0
        // holds both Trays for the whole lap, then parks as a whole in two Slots.
        [Test]
        public void Run_MixedGroupAtLapEnd_ParksAsAWhole()
        {
            var level = LinkedPairLevel(SealedRows, 'B', 'D');
            var sim = new Sim(level, NoStallConfig);
            StepWith(sim, SimInput.LaunchFromQueue(0));
            StepIdle(sim, 10);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            Assert.AreEqual(0, sim.State.Shooters[0].Ammo);

            while (sim.State.Shooters[0].Location != ShooterLocation.Parked && sim.State.Tick < 1000)
            {
                Assert.AreEqual(3, sim.State.FreeTrays, $"both Trays held at tick {sim.State.Tick}");
                StepIdle(sim, 1);
            }

            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[0].Location);
            Assert.AreEqual(ShooterLocation.Parked, sim.State.Shooters[1].Location);
            Assert.AreEqual(0, sim.State.Shooters[0].SlotIndex);
            Assert.AreEqual(1, sim.State.Shooters[1].SlotIndex);
            Assert.AreEqual(5, sim.State.FreeTrays);
            Assert.AreEqual(FourSlots - 2, sim.State.FreeSlots);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40, Q5 of the plan review: a hidden entry at 0 keeps hiding and
        // vanishes at the front without ShooterRevealed.
        [Test]
        public void UseSuperShooter_HiddenEntryAtZero_VanishesAtFrontUnrevealed()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 ?B10" });
            var sim = new Sim(level, Config);

            var sweep = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            var hidden = sim.State.Queue.EntryAt(0, 1);
            var launch = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(new[] { new ShooterAmmoChanged(0, -1, 1, 0) }, OfType<ShooterAmmoChanged>(sweep));
            Assert.IsFalse(hidden.IsRevealed);
            CollectionAssert.AreEqual(new[] { new ShooterRemoved(1, -1, 1) }, OfType<ShooterRemoved>(launch));
            CollectionAssert.IsEmpty(OfType<ShooterRevealed>(launch));
            Assert.AreEqual(0, sim.State.Queue.Remaining);
        }

        // 5x10: A10 B10 in column 0, A10 A10 B10 in column 1; the two B entries
        // are linked diagonally, (0,1) and (1,2). Entries: 0 = (0,0) A,
        // 1 = (0,1) B, 2 = (1,0) A, 3 = (1,1) A, 4 = (1,2) B.
        private static LevelData DiagonalBLinkLevel() => Level(
            new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
            new[] { "A10 B10", "A10 A10 B10" },
            links: new[] { (0, 1), (1, 2) });

        // D40: a linked group whose members are all at 0 keeps its cells while
        // the link rule (D20) blocks it, also at the front, and vanishes whole,
        // without a Tray, the tick the other column advances enough to make it
        // launchable.
        [Test]
        public void LaunchFromQueue_DiagonalAllZeroLink_VanishesWhenOtherColumnAdvances()
        {
            var level = DiagonalBLinkLevel();
            var sim = new Sim(level, Config);

            var sweep = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            var first = StepWith(sim, SimInput.LaunchFromQueue(0));
            var second = StepWith(sim, SimInput.LaunchFromQueue(1));
            Assert.AreEqual(0, sim.State.Queue.Front(0).Ammo, "at the front at 0, still linked");
            Assert.IsNotNull(sim.State.Queue.Front(0).LinkId);
            var third = StepWith(sim, SimInput.LaunchFromQueue(1));

            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(0, -1, 1, 0), new ShooterAmmoChanged(0, -1, 4, 0) },
                OfType<ShooterAmmoChanged>(sweep));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(sweep));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(first));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(second));
            CollectionAssert.AreEqual(
                new[] { new ShooterRemoved(3, -1, 1), new ShooterRemoved(3, -1, 4) },
                OfType<ShooterRemoved>(third));
            CollectionAssert.AreEqual(new[] { new QueueChanged(3, 0, 0), new QueueChanged(3, 1, 0) }, OfType<QueueChanged>(third));
            Assert.AreEqual(1, OfType<ShooterLaunched>(third).Count, "only the A takes a Tray");
            Assert.AreEqual(0, sim.State.Queue.Remaining);
            Assert.AreEqual(2, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: an all-0 pair already launchable in the front row vanishes in the sweep tick.
        [Test]
        public void UseSuperShooter_AllZeroPairInFrontRow_VanishesInSweepTick()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "BBBBBBBBBB", "BBBBBBBBBB" },
                new[] { "B10 A10", "B10" },
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            // Entries: 0 = (0,0) B, 1 = (0,1) A, 2 = (1,0) B.
            CollectionAssert.AreEqual(
                new[] { new ShooterRemoved(0, -1, 0), new ShooterRemoved(0, -1, 2) },
                OfType<ShooterRemoved>(events));
            Assert.AreEqual(1, sim.State.Queue.Remaining);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: Hand on a member of an all-0 group is refused, nothing spent.
        [TestCase(0, 1)]
        [TestCase(1, 2)]
        public void UseHand_MemberOfAllZeroGroup_RejectedEntryHasNoAmmo(int column, int row)
        {
            var level = DiagonalBLinkLevel();
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            var input = SimInput.UseHand(column, row);

            var events = StepWith(sim, input);

            CollectionAssert.AreEqual(new[] { new InputRejected(1, input, InputRejectReason.EntryHasNoAmmo) }, OfType<InputRejected>(events));
            CollectionAssert.IsEmpty(OfType<HandUsed>(events));
            Assert.AreEqual(5, sim.State.Queue.Remaining);
            Assert.AreEqual(5, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // 4x10: B10 A10 in column 0, A10 A10 in column 1; the front row is a
        // linked pair. Entries: 0 = (0,0) B, 1 = (0,1) A, 2 = (1,0) A, 3 = (1,1) A.
        private static LevelData MixedFrontPairLevel() => Level(
            new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
            new[] { "B10 A10", "A10 A10" },
            links: new[] { (0, 0), (1, 0) });

        // D40 (owner's dev_links report): a linked member at 0 at the front keeps
        // its cell and its link while its partner has Ammo; it does not vanish.
        [Test]
        public void UseSuperShooter_MixedLinkFrontMemberAtZero_KeepsCellAndLink()
        {
            var level = MixedFrontPairLevel();
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            CollectionAssert.IsEmpty(OfType<QueueChanged>(events));
            var zero = sim.State.Queue.Front(0);
            Assert.AreEqual(0, zero.Id);
            Assert.AreEqual(0, zero.Ammo);
            Assert.IsNotNull(zero.LinkId);
            Assert.AreEqual(zero.LinkId, sim.State.Queue.Front(1).LinkId);
            Assert.AreEqual(2, sim.State.Queue.RowCount(0));
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40 (owner correction): a front-row tap on either column of a mixed
        // group launches every member, the one at 0 too, each on its own Tray;
        // nothing vanishes and the group stays linked.
        [TestCase(0)]
        [TestCase(1)]
        public void LaunchFromQueue_MixedGroup_EveryMemberLaunchesOnItsOwnTray(int column)
        {
            var level = MixedFrontPairLevel();
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var events = StepWith(sim, SimInput.LaunchFromQueue(column));

            var launched = OfType<ShooterLaunched>(events);
            Assert.AreEqual(2, launched.Count);
            Assert.AreEqual(ColorOf(level, 'B'), launched[0].Color);
            Assert.AreEqual(0, launched[0].Ammo);
            Assert.AreEqual(ColorOf(level, 'A'), launched[1].Color);
            Assert.AreEqual(10, launched[1].Ammo);
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.Groups[0].MemberCount);
            Assert.IsNotNull(sim.State.Groups[0].LinkId);
            Assert.AreEqual(2, sim.State.Queue.Remaining);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: the Tray check counts every member of a mixed group, the one at 0 too. Two Trays
        // (D63 rejects a group larger than the Trays); a single A10 takes one first.
        [Test]
        public void LaunchFromQueue_MixedGroupOneTrayFree_RejectedNotEnoughTrays()
        {
            var level = Level(
                new[] { "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "B10 A10", "A10 A10", "A10" },
                trays: 2,
                slots: 2,
                links: new[] { (0, 0), (1, 0) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            StepWith(sim, SimInput.LaunchFromQueue(2));
            Assert.AreEqual(1, sim.State.FreeTrays);
            var input = SimInput.LaunchFromQueue(1);

            var events = StepWith(sim, input);

            CollectionAssert.AreEqual(new[] { new InputRejected(2, input, InputRejectReason.NotEnoughTrays) }, OfType<InputRejected>(events));
            CollectionAssert.IsEmpty(OfType<ShooterLaunched>(events));
            Assert.AreEqual(1, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40: a vertical pair whose back member is at 0 launches whole on two
        // Trays and stays linked.
        [Test]
        public void LaunchFromQueue_VerticalPairWithZeroMember_BothLaunchTwoTrays()
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 B10" }, links: new[] { (0, 0), (0, 1) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(2, OfType<ShooterLaunched>(events).Count);
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.Groups[0].MemberCount);
            Assert.IsNotNull(sim.State.Groups[0].LinkId);
            Assert.AreEqual(0, sim.State.Queue.Remaining);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40, Q1 of the plan review: Hand on an entry at 0 is refused, nothing spent.
        [Test]
        public void UseHand_EntryAtZero_RejectedEntryHasNoAmmo()
        {
            var level = TwoColorLevel();
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));
            var input = SimInput.UseHand(1, 1);

            var events = StepWith(sim, input);

            CollectionAssert.AreEqual(new[] { new InputRejected(1, input, InputRejectReason.EntryHasNoAmmo) }, OfType<InputRejected>(events));
            CollectionAssert.IsEmpty(OfType<HandUsed>(events));
            Assert.AreEqual(3, sim.State.Queue.Remaining);
            Assert.AreEqual(5, sim.State.FreeTrays);
        }

        // D40: Hand on a mixed group launches every member on its own Tray,
        // whichever member is picked, the one at 0 too.
        [TestCase(0)]
        [TestCase(1)]
        public void UseHand_MixedGroup_EveryMemberLaunchesOnItsOwnTray(int row)
        {
            var level = Level(new[] { "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10 B10" }, links: new[] { (0, 0), (0, 1) });
            var sim = new Sim(level, Config);
            StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            var events = StepWith(sim, SimInput.UseHand(0, row));

            Assert.AreEqual(new HandUsed(1, 0, row), OfType<HandUsed>(events)[0]);
            Assert.AreEqual(2, OfType<ShooterLaunched>(events).Count);
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreEqual(3, sim.State.FreeTrays);
            Assert.AreEqual(2, sim.State.Groups[0].MemberCount);
            Assert.AreEqual(0, sim.State.Queue.Remaining);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // D40, Q3 of the plan review: entries at 0 do not count for the Finale (D19).
        [Test]
        public void UseSuperShooter_ZeroEntriesLeft_NotCountedForFinale()
        {
            var level = TwoColorLevel(trays: 2);
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'A')));

            Assert.AreEqual(3, sim.State.Queue.Remaining);
            CollectionAssert.Contains(events, new FinaleEntered(0));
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

        // D40: a Color left only as elements (here after its Cubes were swept) is
        // rejected, and the elements stay.
        [Test]
        public void UseSuperShooter_OnlyElementsOfColorLeft_RejectedColorNotOnBoard()
        {
            var cubes = Level(new[] { "AAAAA", "AAAAA", "AAAAA", "....." }, new[] { "A20 A10" });
            var a = ColorOf(cubes, 'A');
            var sim = new Sim(WithElements(cubes, HardPixel(0, a, 0, 3, 1, 1, 15)), Config);
            StepWith(sim, SimInput.UseSuperShooter(a));

            var events = StepWith(sim, SimInput.UseSuperShooter(a));

            Assert.AreEqual(InputRejectReason.ColorNotOnBoard, OfType<InputRejected>(events)[0].Reason);
            Assert.AreEqual(15, sim.State.BoardView.ElementHitsLeft(0));
        }

        // Owner's dev_links report (D40): Super Shooter on amber at a fixed tick
        // takes 10 from each front-row amber. The amber linked to the blue
        // behind it keeps its cell at 0 and its link; the unlinked amber
        // vanishes. The level is then won with the amber at 0 riding in its pair.
        [Test]
        public void Run_DevLinksSuperShooterOnAmber_LinkedAmberKeepsLinkUnlinkedVanishes()
        {
            var level = DevLinks();
            var amber = ColorOf(level, 'A');
            var sim = new Sim(level, Config);
            StepIdle(sim, 30);

            var events = StepWith(sim, SimInput.UseSuperShooter(amber));

            // Entries: 0 = (0,0) A link 0, 1 = (0,1) B link 0, 2 = (0,2) G, 3 = (1,0) B link 1,
            // 4 = (1,1) G, 5 = (2,0) A, 6 = (2,1) B link 1, 7 = (2,2) G.
            CollectionAssert.AreEqual(
                new[] { new ShooterAmmoChanged(30, -1, 0, 0), new ShooterAmmoChanged(30, -1, 5, 0) },
                OfType<ShooterAmmoChanged>(events));
            CollectionAssert.AreEqual(new[] { new ShooterRemoved(30, -1, 5) }, OfType<ShooterRemoved>(events));
            CollectionAssert.AreEqual(new[] { new QueueChanged(30, 2, 0) }, OfType<QueueChanged>(events));
            var queue = sim.State.Queue;
            var linkedAmber = queue.Front(0);
            Assert.AreEqual(0, linkedAmber.Id);
            Assert.AreEqual(0, linkedAmber.Ammo);
            Assert.IsNotNull(linkedAmber.LinkId);
            Assert.AreEqual(2, queue.GroupOf(linkedAmber).Count, "still linked to the blue behind it");
            Assert.AreEqual(3, queue.RowCount(0));
            Assert.AreEqual(2, queue.RowCount(2));
            AssertAmmoMatchesHitDemand(level, sim.State);

            var run = Run(sim, GreedyFront, MaxTicks);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.IsTrue(OfType<ShooterLaunched>(run.Events).Exists(l => l.Color == amber && l.Ammo == 0), "the linked amber launched at 0");
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(run.Events), "nothing else is removed");
        }

        // Owner correction on dev_links (D40, MECHANICS 7): after Super Shooter
        // on amber, a tap on column 0 launches the amber at 0 and the blue
        // together on two Trays. Both Trays stay taken while the blue has Ammo;
        // when the blue is spent the pair vanishes and both Trays return.
        [Test]
        public void Run_DevLinksAmberAtZeroLaunchedWithBlue_HoldsBothTraysUntilGroupSpent()
        {
            var level = DevLinks();
            var amber = ColorOf(level, 'A');
            var blue = ColorOf(level, 'B');
            var sim = new Sim(level, Config);
            StepIdle(sim, 30);
            StepWith(sim, SimInput.UseSuperShooter(amber));

            var launch = StepWith(sim, SimInput.LaunchFromQueue(0));

            var launched = OfType<ShooterLaunched>(launch);
            Assert.AreEqual(2, launched.Count);
            Assert.AreEqual(amber, launched[0].Color);
            Assert.AreEqual(0, launched[0].Ammo);
            Assert.AreEqual(blue, launched[1].Color);
            Assert.AreEqual(10, launched[1].Ammo);
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(launch));
            Assert.AreEqual(3, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);

            var amberId = launched[0].ShooterId;
            var blueId = launched[1].ShooterId;
            var events = new List<SimEvent>();
            while (sim.State.Shooters[blueId].Ammo > 0 && sim.State.Tick < MaxTicks)
            {
                Assert.AreEqual(3, sim.State.FreeTrays, $"both Trays held at tick {sim.State.Tick}");
                Assert.AreNotEqual(ShooterLocation.Gone, sim.State.Shooters[amberId].Location);
                events.AddRange(StepIdle(sim, 1));
            }

            var spentTick = sim.State.Tick - 1;
            CollectionAssert.AreEqual(
                new[] { new ShooterVanished(spentTick, amberId), new ShooterVanished(spentTick, blueId) },
                OfType<ShooterVanished>(events));
            CollectionAssert.IsEmpty(OfType<ShooterRemoved>(events));
            Assert.AreEqual(5, sim.State.FreeTrays);
            AssertAmmoMatchesHitDemand(level, sim.State);
        }

        // Spec test: dev_doors keeps winning under the solver's front-first
        // policy when Super Shooter sweeps a Door Colour at a fixed tick; I1
        // holds right after the sweep.
        [Test]
        public void Run_DevDoorsSuperShooterOnDoorColorAtTick60_StillWon()
        {
            var level = DevDoors();
            var pink = ColorOf(level, 'P');
            const int sweepTick = 60;
            var isChecked = false;
            Policy policy = state =>
            {
                if (state.Tick == sweepTick + 1 && !isChecked)
                {
                    AssertAmmoMatchesHitDemand(level, state);
                    isChecked = true;
                }

                return state.Tick == sweepTick ? (IReadOnlyList<SimInput>)new[] { SimInput.UseSuperShooter(pink) } : GreedyFront(state);
            };

            var result = Run(new Sim(level, Config), policy, MaxTicks);

            Assert.IsTrue(isChecked);
            Assert.AreEqual(1, OfType<SuperShooterUsed>(result.Events).Count);
            CollectionAssert.IsEmpty(OfType<ElementRemoved>(result.Events).FindAll(e => e.Tick == sweepTick));
            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
        }
    }
}
