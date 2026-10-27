using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>Keys and Locks in the simulation (MECHANICS 3.1 and 5.3, D30, D35, D36; Module 12).</summary>
    public sealed class KeyTests
    {
        private const int MaxTicks = 60 * 120;

        // Ten A in the Key's row to the left, B blocking the other three lines; 'K' marks the Key.
        private static readonly string[] LeftLineRows =
        {
            "AAAAA......",
            ".....B.....",
            "AAAAAKBBB..",
            ".....B.....",
            "......BBBBB"
        };

        // D35: released on the tick the last element between the Key and an edge
        // goes, in each of the four directions. The board is rotated a quarter turn
        // per case, so the clearing line points left, up, right, then down.
        [TestCase(0, -1, 0)]
        [TestCase(1, 0, -1)]
        [TestCase(2, 1, 0)]
        [TestCase(3, 0, 1)]
        public void Step_LastBlockerOfOneLineDestroyed_KeyReleasedThatTick(int quarterTurns, int dx, int dy)
        {
            var rows = LeftLineRows;
            for (var i = 0; i < quarterTurns; i++)
            {
                rows = RotateClockwise(rows);
            }

            var level = LevelWithKeys(rows, new[] { "A10", "!B10" });
            var key = level.Elements[0].Cells[0];
            var sim = new Sim(level, Config);
            var releasedTick = -1;
            var wasClearBefore = true;
            for (var i = 0; i < MaxTicks && releasedTick < 0; i++)
            {
                var wasClear = IsLineClear(sim.State.BoardView, key, dx, dy);
                var events = sim.Step(LaunchOrRelaunchColumnZero(sim.State));
                if (OfType<KeyReleased>(events).Count > 0)
                {
                    releasedTick = sim.State.Tick - 1;
                    wasClearBefore = wasClear;
                    Assert.IsTrue(IsLineClear(sim.State.BoardView, key, dx, dy), "the line is clear on the release tick");
                }
            }

            Assert.Greater(releasedTick, 0, "released during play");
            Assert.IsFalse(wasClearBefore, "the line was still blocked the tick before");
            Assert.AreEqual(KeyPhase.Flying, sim.State.Keys[0].Phase, "the Lock in front of column 1 takes it at once");
        }

        // D35: a Key free at the start is valid and released in the first Step, not at construction.
        [Test]
        public void Step_KeyFreeAtStart_ReleasedOnFirstTickAndFlies()
        {
            var level = LevelWithKeys(new[] { "K.........", "AAAAAAAAAA" }, new[] { "!A10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim);

            Assert.AreEqual(0, OfType<KeyReleased>(new List<SimEvent>(sim.InitialEvents)).Count);
            Assert.AreEqual(new KeyReleased(0, 0, new Coord(0, 0)), events[0]);
            Assert.AreEqual(new KeyFlying(0, 0, 0, 0, 30), events[1]);
            Assert.AreEqual(30, sim.KeyFlightTicks);
        }

        // D30, D35: horizontally nearest by fraction; with two Locks at the same
        // distance (Key in the middle of an odd-width board) the left one wins.
        [Test]
        public void Step_KeyMidwayBetweenTwoLocks_TakesLeftLock()
        {
            var level = WithElements(
                Level(new[] { ".....", "AAAAA", "AAAAA", "BBBBB", "BBBBB" }, new[] { "!A10", "!B10" }),
                Key(0, 2, 0),
                Key(1, 4, 0));

            var events = StepWith(new Sim(level, Config));

            var flights = OfType<KeyFlying>(events);
            Assert.AreEqual(0, flights[0].KeyElementId, "x 2 is served before x 4");
            Assert.AreEqual(0, flights[0].Column, "tie between the fractions 0.25 and 0.75 goes left");
            Assert.AreEqual(1, flights[1].Column);
        }

        // D30: Keys released on the same tick choose from left to right. The Key at
        // x 3 has element id 1, so the order is by position, not by id.
        [Test]
        public void Step_TwoKeysReleasedTogether_LeftKeyChoosesFirst()
        {
            var level = WithElements(
                Level(new[] { ".........", "AAAAAAAAA", "AAAAAAAAA", "AAB......", "BBBBBBBBB" }, new[] { "!A10", "!B10", "A10" }),
                Key(0, 4, 0),
                Key(1, 3, 0));
            var sim = new Sim(level, Config);

            var events = StepWith(sim);

            var released = OfType<KeyReleased>(events);
            var flights = OfType<KeyFlying>(events);
            Assert.AreEqual(1, released[0].KeyElementId);
            Assert.AreEqual(0, released[1].KeyElementId);
            Assert.AreEqual(new KeyFlying(0, 1, 1, 1, 30), flights[0], "x 3 is nearest to column 1");
            Assert.AreEqual(new KeyFlying(0, 0, 0, 0, 30), flights[1], "x 4 takes what is left");
        }

        // D30: no free front-row Lock, so the Key waits (one KeyWaiting) and flies
        // on the tick its Lock reaches the front. D35: the entry stays Locked
        // until ArrivalTick; a launch is rejected before it and accepted on it.
        [Test]
        public void Step_WaitingKey_FliesWhenLockReachesFrontAndOpensOnArrivalTick()
        {
            var level = LevelWithKeys(new[] { "K.........", "AAAAAAAAAA", "AAAAAAAAAA" }, new[] { "A10 !A10" });
            var sim = new Sim(level, Config);

            var first = StepWith(sim);
            var idle = StepIdle(sim, 4);
            var launch = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new KeyWaiting(0, 0), first[1]);
            Assert.AreEqual(0, OfType<KeyWaiting>(idle).Count, "KeyWaiting once");
            Assert.AreEqual(new KeyFlying(5, 0, 1, 0, 35), OfType<KeyFlying>(launch)[0]);

            StepIdle(sim, 34 - sim.State.Tick);
            var early = StepWith(sim, SimInput.LaunchFromQueue(0));
            var arrival = StepWith(sim, SimInput.LaunchFromQueue(0));

            Assert.AreEqual(new InputRejected(34, SimInput.LaunchFromQueue(0), InputRejectReason.EntryLocked), early[0]);
            Assert.AreEqual(new LockOpened(35, 0, 1, ColorOf(level, 'A'), 10), arrival[0]);
            Assert.AreEqual(1, OfType<ShooterLaunched>(arrival).Count, "launchable from the arrival tick's inputs");
            Assert.AreEqual(KeyPhase.Used, sim.State.Keys[0].Phase);
        }

        // D36: Super Shooter removes the Locked entry of its Colour with its Lock;
        // the Key released afterwards has nothing to open and is discarded.
        [Test]
        public void Step_SuperShooterRemovedTheOnlyLock_ReleasedKeyDiscarded()
        {
            var level = LevelWithKeys(new[] { "K.........", "AAAAAAAAAA", "BBBBBBBBBB" }, new[] { "A10", "!B10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));

            CollectionAssert.Contains(events, new ShooterRemoved(0, -1, 1));
            CollectionAssert.Contains(events, new KeyDiscarded(0, 0));
            Assert.AreEqual(0, OfType<KeyFlying>(events).Count);
            Assert.AreEqual(KeyPhase.Discarded, sim.State.Keys[0].Phase);
        }

        // D36: a Key flying to a Lock that Super Shooter removes waits again and is
        // served at once; the removed Lock never opens.
        [Test]
        public void Step_SuperShooterRemovesTargetOfFlyingKey_KeyServedToOtherLock()
        {
            var level = LevelWithKeys(
                new[] { "K........A", "AAAAAAAAAA", "AAAAAKAAAA", "AAAAAAAAAA", "BBBBBBBBBB" },
                new[] { "!B10", "!A10", "A20" });
            var sim = new Sim(level, Config);

            var start = StepWith(sim);
            StepIdle(sim, 2);
            var removal = StepWith(sim, SimInput.UseSuperShooter(ColorOf(level, 'B')));
            var after = StepIdle(sim, 31);

            Assert.AreEqual(new KeyFlying(0, 0, 0, 0, 30), OfType<KeyFlying>(start)[0]);
            CollectionAssert.Contains(removal, new ShooterRemoved(3, -1, 0));
            Assert.AreEqual(new KeyFlying(3, 0, 1, 1, 33), OfType<KeyFlying>(removal)[0]);
            CollectionAssert.AreEqual(new[] { new LockOpened(33, 0, 1, ColorOf(level, 'A'), 10) }, OfType<LockOpened>(after));
        }

        // D36: Shuffle leaves Locked entries in place and does not list them.
        [Test]
        public void UseShuffle_LockedEntry_StaysInItsCell()
        {
            var level = LevelWithKeys(
                new[] { "AAAAAAAAAA", "AAAAKAAAAA", "AAAAAAAAAA", "A.........", "BBBBBBBBBB" },
                new[] { "A10 !A10 B10", "A10" });
            var sim = new Sim(level, Config);
            var locked = sim.State.Queue.EntryAt(0, 1);

            var events = StepWith(sim, SimInput.UseShuffle());

            var shuffled = OfType<Shuffled>(events);
            Assert.AreEqual(1, shuffled.Count);
            Assert.AreSame(locked, sim.State.Queue.EntryAt(0, 1));
            Assert.IsTrue(locked.IsLocked);
            foreach (var move in shuffled[0].Moves)
            {
                Assert.AreNotEqual(locked.Id, move.EntryId);
            }

            Assert.AreEqual(3, sim.State.Queue.MovableCount, "the Locked entry is not movable");
        }

        // MECHANICS 5.3: a Locked front Shooter cannot be launched, and its column waits.
        [Test]
        public void LaunchFromQueue_LockedFront_RejectedEntryLocked()
        {
            var level = LevelWithKeys(
                new[] { "AAAAAAAAAA", "AAAAKAAAAA", "AAAAAAAAAA", "A........." },
                new[] { "!A10 A10 A10" });
            var sim = new Sim(level, Config);

            var events = StepWith(sim, SimInput.LaunchFromQueue(0));

            CollectionAssert.AreEqual(new[] { new InputRejected(0, SimInput.LaunchFromQueue(0), InputRejectReason.EntryLocked) }, OfType<InputRejected>(events));
            Assert.AreEqual(0, OfType<ShooterLaunched>(events).Count);
            Assert.IsFalse(sim.State.Queue.IsFrontGroupLaunchable(0));
        }

        // Keys have Hit Demand 0: the win needs no Key gone. Here the only Lock is
        // removed by Super Shooter, the Key stays in its pocket while A is cleared,
        // and the level is won.
        [Test]
        public void Run_KeyNeverOpensALock_LevelStillWon()
        {
            var level = LevelWithKeys(
                new[] { "AAAAAAAAAA", "AAAAKAAAAA", "AAAAAAAAAA", "A.........", "BBBBBBBBBB" },
                new[] { "A10 A10", "A10", "!B10" });
            var b = ColorOf(level, 'B');
            var boosters = At((0, SimInput.UseSuperShooter(b)));
            Policy policy = state =>
            {
                var inputs = new List<SimInput>(boosters(state));
                inputs.AddRange(GreedyFront(state));
                return inputs;
            };

            var result = Run(new Sim(level, Config), policy, MaxTicks);

            Assert.AreEqual(1, OfType<Won>(result.Events).Count);
            Assert.AreEqual(1, OfType<KeyDiscarded>(result.Events).Count);
            Assert.AreEqual(0, OfType<LockOpened>(result.Events).Count);
        }

        // Hit Demand 0: a Board holding only a Key is clear for the win check.
        [Test]
        public void BoardView_OnlyAKeyLeft_IsClear()
        {
            var board = Board.FromRows(new[] { "..." }, new Palette(new[] { new PaletteEntry(new ColorId(0), "a", 'A', "#FF0000") }));

            var view = new BoardView(board, new[] { Key(0, 1, 0) });

            Assert.IsTrue(view.IsClear);
            Assert.AreEqual(new Coord(1, 0), view.FirstOccupied(Edge.Bottom, 1), "the Key still blocks the ray");
        }

        // I4 with Keys released, waiting and flying.
        [Test]
        public void Run_ReplayWithKeys_IdenticalEvents()
        {
            var level = DevKeys();
            var recorded = Run(new Sim(level, Config), GreedyFront, MaxTicks);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(3, OfType<KeyReleased>(recorded.Events).Count);
            Assert.AreEqual(3, OfType<LockOpened>(recorded.Events).Count);
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }

        // I4 with a Key that waits first and then flies (no launch on tick 0).
        [Test]
        public void Run_ReplayWithWaitingKey_IdenticalEvents()
        {
            var level = DevKeys();
            Policy late = state => state.Tick < 10 ? new SimInput[0] : GreedyFront(state);
            var recorded = Run(new Sim(level, Config), late, MaxTicks);

            var replayed = Run(new Sim(level, Config), Replay(recorded.Inputs), recorded.Ticks);

            Assert.AreEqual(new KeyWaiting(0, 0), OfType<KeyWaiting>(recorded.Events)[0], "the free Key waits: no Lock in the front row");
            Assert.AreEqual(1, OfType<Won>(recorded.Events).Count);
            CollectionAssert.AreEqual(recorded.Events, replayed.Events);
        }

        // Launch column 0 while it has a Shooter, otherwise relaunch Slot 0.
        private static IReadOnlyList<SimInput> LaunchOrRelaunchColumnZero(SimState state)
        {
            if (state.Queue.Front(0) != null)
            {
                return new[] { SimInput.LaunchFromQueue(0) };
            }

            return state.CanRelaunch(0) ? new[] { SimInput.LaunchFromSlot(0) } : new SimInput[0];
        }

        // Like SimTestHelpers.Level, with 'K' cells turned into Keys (ids in reading order).
        private static LevelData LevelWithKeys(string[] rows, string[] queueColumns)
        {
            var keys = new List<BoardElement>();
            var clean = new string[rows.Length];
            for (var y = 0; y < rows.Length; y++)
            {
                var chars = rows[y].ToCharArray();
                for (var x = 0; x < chars.Length; x++)
                {
                    if (chars[x] == 'K')
                    {
                        keys.Add(Key(keys.Count, x, y));
                        chars[x] = Board.EmptySymbol;
                    }
                }

                clean[y] = new string(chars);
            }

            return WithElements(Level(clean, queueColumns), keys.ToArray());
        }

        private static string[] RotateClockwise(string[] rows)
        {
            var height = rows.Length;
            var width = rows[0].Length;
            var rotated = new string[width];
            for (var r = 0; r < width; r++)
            {
                var chars = new char[height];
                for (var c = 0; c < height; c++)
                {
                    chars[c] = rows[height - 1 - c][r];
                }

                rotated[r] = new string(chars);
            }

            return rotated;
        }

        private static bool IsLineClear(BoardView board, Coord cell, int dx, int dy)
        {
            var x = cell.X + dx;
            var y = cell.Y + dy;
            while (x >= 0 && y >= 0 && x < board.Width && y < board.Height)
            {
                if (board.Occupant(x, y).Kind != OccupantKind.Empty)
                {
                    return false;
                }

                x += dx;
                y += dy;
            }

            return true;
        }
    }
}
