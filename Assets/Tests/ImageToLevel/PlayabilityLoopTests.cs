using System.Linq;
using LoopBlast.ImageToLevel;
using LoopBlast.Simulation;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class PlayabilityLoopTests
    {
        private static PlayabilityLoop Loop(ImageToLevelSettings settings, ConversionOptions options = null, IQueueBuilder builder = null, RgbaImage image = null) =>
            new PlayabilityLoop(image ?? Badge(), "badge.png", options ?? Options(), settings, Master, builder ?? new RoundRobinQueueBuilder(), SimConfigData.Default);

        [Test]
        public void Run_BandCoveringEverything_StopsAfterTheFirstTry()
        {
            var settings = FastLoopSettings(v =>
            {
                v.bandMinPercent = new[] { 0, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });

            var result = Loop(settings).RunToEnd();

            Assert.AreEqual(Verdict.InBand, result.Verdict);
            Assert.AreEqual(1, result.Tries.Count);
            Assert.AreEqual(TryOutcome.Measured, result.Best.Outcome);
            Assert.IsNotNull(result.ConfirmedPercent);
            Assert.IsNotNull(result.Level);
        }

        [Test]
        public void Run_UnreachableBand_UsesTheTryLimitAndKeepsTheFirstClosest()
        {
            var settings = FastLoopSettings(v =>
            {
                v.bandMinPercent = new[] { 100, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });

            var result = Loop(settings).RunToEnd();

            Assert.AreEqual(Verdict.Closest, result.Verdict);
            Assert.AreEqual(3, result.Tries.Count(t => t.Number > 0));
            Assert.AreEqual(1, result.Best.Number, "Ties keep the earliest try.");
        }

        [Test]
        public void Run_TryOrder_ProfilesThenSeedsThenFewerColours()
        {
            var settings = FastLoopSettings(v =>
            {
                v.colorCountMin = 2;
                v.tryLimit = 8;
                v.seedsPerProfile = 1;
                v.bandMinPercent = new[] { 100, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });

            var result = Loop(settings, Options(2, 3)).RunToEnd();

            var order = result.Tries.Where(t => t.Number > 0).Select(t => (t.RequestedColors, t.Profile.Value)).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                (3, QueueProfile.Mixed), (3, QueueProfile.ManySmall), (3, QueueProfile.FewLarge),
                (2, QueueProfile.Mixed), (2, QueueProfile.ManySmall), (2, QueueProfile.FewLarge)
            }, order);
        }

        [Test]
        public void Cancel_AfterOneTry_KeepsTheBestWithoutConfirming()
        {
            var settings = FastLoopSettings(v =>
            {
                v.bandMinPercent = new[] { 100, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });
            var loop = Loop(settings);

            loop.Step();
            loop.Cancel();
            var result = loop.Result();

            Assert.IsTrue(loop.IsFinished);
            Assert.IsTrue(result.Cancelled);
            Assert.AreEqual(1, result.Tries.Count);
            Assert.IsNotNull(result.Best);
            Assert.IsNull(result.ConfirmedPercent);
            Assert.IsFalse(loop.Step());
        }

        [Test]
        public void Run_BuilderFails_NoPlayableTry()
        {
            var result = Loop(FastLoopSettings(), builder: new BrokenQueueBuilder(false)).RunToEnd();

            Assert.AreEqual(Verdict.NoPlayableTry, result.Verdict);
            Assert.IsTrue(result.Tries.All(t => t.Outcome == TryOutcome.BuildFailed));
            Assert.IsNull(result.Level);
        }

        [Test]
        public void Run_InvalidLevel_RecordedAsInvalid()
        {
            var result = Loop(FastLoopSettings(), builder: new BrokenQueueBuilder(true)).RunToEnd();

            Assert.IsTrue(result.Tries.All(t => t.Outcome == TryOutcome.Invalid));
            StringAssert.Contains("AmmoMismatch", result.Tries[0].Detail);
        }

        [Test]
        public void Constructor_RefusedImage_FinishesWithoutTries()
        {
            var builder = new RoundRobinQueueBuilder();
            var loop = Loop(FastLoopSettings(v => v.minForegroundCells = 1000), builder: builder);

            var result = loop.RunToEnd();

            Assert.AreEqual(Verdict.Refused, result.Verdict);
            Assert.AreEqual(0, result.Tries.Count);
            Assert.AreEqual(0, builder.Calls);
            Assert.IsTrue(result.RefusalLines().Single().Contains("TooFewForegroundCells"));
        }

        [Test]
        public void Run_EveryColourCountRefused_Refused()
        {
            var result = Loop(FastLoopSettings(v => v.minClusterDistance = 1.0)).RunToEnd();

            Assert.AreEqual(Verdict.Refused, result.Verdict);
            Assert.AreEqual(TryOutcome.ColorCountRefused, result.Tries.Single().Outcome);
            StringAssert.Contains("ColorsTooClose", result.Tries[0].Detail);
        }

        [Test]
        public void Run_Twice_SameTriesAndVerdict()
        {
            var settings = FastLoopSettings(v =>
            {
                v.bandMinPercent = new[] { 100, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });

            var a = Loop(settings).RunToEnd();
            var b = Loop(settings).RunToEnd();

            CollectionAssert.AreEqual(a.Tries.Select(t => t.Line()).ToArray(), b.Tries.Select(t => t.Line()).ToArray());
            Assert.AreEqual(ShowcaseReport.VerdictLine(a), ShowcaseReport.VerdictLine(b));
        }

        // A loop whose measure is scripted: `search` gives the 2-seed percent of each try in order, `confirm` the
        // 3-seed percent of each confirmation in order. The band is Normal, 5 to 20.
        private static PlayabilityLoop Scripted(int[] search, int[] confirm, int tryLimit = 3)
        {
            var searched = 0;
            var confirmed = 0;
            var settings = FastLoopSettings(v => v.tryLimit = tryLimit);
            return new PlayabilityLoop(
                Badge(), "badge.png", Options(), settings, Master, new RoundRobinQueueBuilder(), SimConfigData.Default,
                (level, seeds) => seeds == settings.MeasureSeeds ? search[searched++] : confirm[confirmed++]);
        }

        [Test]
        public void Confirm_InBand_EndsTheLoopAtOnce()
        {
            var result = Scripted(new[] { 10, 99, 99 }, new[] { 12 }).RunToEnd();

            Assert.AreEqual(Verdict.InBand, result.Verdict);
            Assert.AreEqual(1, result.Tries.Count);
            Assert.AreEqual(12, result.ConfirmedPercent);
        }

        [Test]
        public void Confirm_FallsOutOfTheBand_SearchContinuesAndTheNextInBandTryIsConfirmed()
        {
            // Try 1: 10% then 2% confirmed (out). Try 2: 0% (not in band). Try 3: 15% then 8% confirmed (in).
            var result = Scripted(new[] { 10, 0, 15 }, new[] { 2, 8 }).RunToEnd();

            Assert.AreEqual(Verdict.InBand, result.Verdict);
            Assert.AreEqual(3, result.Tries.Count);
            Assert.AreEqual(3, result.Best.Number);
            Assert.AreEqual(8, result.ConfirmedPercent);
            Assert.AreEqual(2, result.Tries[0].ConfirmedPercent);
            Assert.IsNull(result.Tries[1].ConfirmedPercent);
            StringAssert.Contains("confirmed 2%, 3 points from the band", result.Tries[0].Line());
        }

        [Test]
        public void Confirm_NoneStaysInBand_KeepsTheConfirmedTryClosestToTheBand()
        {
            // Both in-band tries fall out when confirmed: 2% (3 points away) and 4% (1 point away). The verdict stands on
            // the confirmation seeds, so try 3 is kept although try 1 came first.
            var result = Scripted(new[] { 10, 0, 15 }, new[] { 2, 4 }).RunToEnd();

            Assert.AreEqual(Verdict.Closest, result.Verdict);
            Assert.AreEqual(3, result.Best.Number);
            Assert.AreEqual(4, result.ConfirmedPercent);
        }

        [Test]
        public void Confirm_NoTryInBand_TheClosestIsConfirmedOnceAtTheEnd()
        {
            var result = Scripted(new[] { 0, 3, 1 }, new[] { 4 }).RunToEnd();

            Assert.AreEqual(Verdict.Closest, result.Verdict);
            Assert.AreEqual(2, result.Best.Number);
            Assert.AreEqual(4, result.ConfirmedPercent);
            Assert.AreEqual(1, result.Tries.Count(t => t.ConfirmedPercent.HasValue));
        }

        [Test]
        public void Confirm_ClosestTurnsOutInBand_InBand()
        {
            var result = Scripted(new[] { 0, 3, 1 }, new[] { 6 }).RunToEnd();

            Assert.AreEqual(Verdict.InBand, result.Verdict);
            Assert.AreEqual(6, result.VerdictPercent);
        }

        [Test]
        public void Confirm_TryLimitStillBounds_TheSearch()
        {
            // Every try is in band on 2 seeds and out on 3: the loop still stops at the try limit.
            var result = Scripted(new[] { 10, 10, 10, 10 }, new[] { 0, 0, 0, 0 }).RunToEnd();

            Assert.AreEqual(3, result.Tries.Count);
            Assert.AreEqual(3, result.Tries.Count(t => t.ConfirmedPercent.HasValue));
            Assert.AreEqual(1, result.Best.Number, "Equal confirmed distances keep the earliest try.");
        }

        [Test]
        public void Ladder_Defaults_SlotsDownThenLinks()
        {
            // Normal: Slots 5, 4, 3 (the minimum), then 1 and 2 linked pairs at 3 Slots. Hidden stays at its only step, 0.
            CollectionAssert.AreEqual(
                new[] { (5, 0, 0), (4, 0, 0), (3, 0, 0), (3, 0, 1), (3, 0, 2) },
                Loop(Settings()).Ladder);
            CollectionAssert.AreEqual(
                new[] { (4, 0, 0), (3, 0, 0), (3, 0, 1), (3, 0, 2) },
                Loop(Settings(), Options(tier: TargetTier.Hard)).Ladder);
        }

        [Test]
        public void Ladder_HiddenSteps_ComeBetweenSlotsAndLinks()
        {
            var settings = Settings(v =>
            {
                v.minSlotCount = 4;
                v.hiddenPercentSteps = new[] { 0, 10, 20 };
                v.linkCountSteps = new[] { 0, 1 };
            });

            CollectionAssert.AreEqual(
                new[] { (5, 0, 0), (4, 0, 0), (4, 10, 0), (4, 20, 0), (4, 20, 1) },
                Loop(settings).Ladder);
        }

        [Test]
        public void Run_EveryTryTooEasy_ClimbsTheLadderInOrder()
        {
            var settings = FastLoopSettings(v =>
            {
                v.minSlotCount = 3;
                v.tryLimit = 7;
                v.bandMinPercent = new[] { 100, 20, 40 };
                v.bandMaxPercent = new[] { 100, 40, 65 };
            });

            var result = Loop(settings).RunToEnd();

            var order = result.Tries.Where(t => t.Number > 0).Select(t => (t.Slots, t.Profile.Value)).ToArray();
            CollectionAssert.AreEqual(new[]
            {
                (5, QueueProfile.Mixed), (5, QueueProfile.ManySmall), (5, QueueProfile.FewLarge),
                (4, QueueProfile.Mixed), (4, QueueProfile.ManySmall), (4, QueueProfile.FewLarge),
                (3, QueueProfile.Mixed)
            }, order);
            Assert.AreEqual(result.Best.Slots, result.Best.Level.SlotCount);
            StringAssert.Contains("Slots " + result.Best.Slots, ShowcaseReport.VerdictLine(result));
        }

        [Test]
        public void Run_RungWithNoEasyTry_SkipsTheHarderRungs()
        {
            // Nothing on the first rung measured below the band (nothing was built), so the harder rungs are not tried.
            var settings = FastLoopSettings(v =>
            {
                v.minSlotCount = 3;
                v.tryLimit = 20;
            });

            var result = Loop(settings, builder: new BrokenQueueBuilder(false)).RunToEnd();

            Assert.AreEqual(3, result.Tries.Count);
            Assert.IsTrue(result.Tries.All(t => t.Slots == 5));
        }

        [Test]
        public void StepEstimate_CoversTriesAndConfirmation()
        {
            Assert.AreEqual(4, Loop(FastLoopSettings()).StepEstimate);
        }
    }
}
