using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The saved tutorial flags (Module 35): steps done per level, cards seen, the seen-through level.</summary>
    public sealed class TutorialFlagsTests
    {
        [Test]
        public void None_NothingSeen()
        {
            var flags = TutorialFlags.None;

            Assert.AreEqual(0, flags.StepsDone(1));
            Assert.AreEqual(0, flags.SeenThroughLevel);
            Assert.IsFalse(flags.IsFeatureCardSeen(Feature.Door, 16));
            Assert.IsFalse(flags.IsBoosterCardSeen(BoosterId.Hand, 6));
            CollectionAssert.IsEmpty(flags.SeenFeatures());
        }

        [Test]
        public void WithStepsDone_RaisesOnlyAndPerLevel()
        {
            var flags = TutorialFlags.None.WithStepsDone(1, 2).WithStepsDone(2, 1);

            Assert.AreEqual(2, flags.StepsDone(1));
            Assert.AreEqual(1, flags.StepsDone(2));
            Assert.AreSame(flags, flags.WithStepsDone(1, 1), "a lower count changes nothing");
            Assert.AreEqual(3, flags.WithStepsDone(1, 3).StepsDone(1));
        }

        [Test]
        public void WithCardsSeen_KeepsEachOther()
        {
            var flags = TutorialFlags.None.WithFeatureCardSeen(Feature.Door).WithBoosterCardSeen(BoosterId.Shuffle).WithStepsDone(1, 3);

            Assert.IsTrue(flags.IsFeatureCardSeen(Feature.Door, 16));
            Assert.IsFalse(flags.IsFeatureCardSeen(Feature.Wall, 28));
            Assert.IsTrue(flags.IsBoosterCardSeen(BoosterId.Shuffle, 8));
            Assert.IsFalse(flags.IsBoosterCardSeen(BoosterId.Hand, 6));
            Assert.AreEqual(3, flags.StepsDone(1));
            CollectionAssert.AreEqual(new[] { Feature.Door }, flags.SeenFeatures());
        }

        // The migration from format 1 and the Dev level jump: levels at or below count as seen.
        [Test]
        public void SeenThroughLevel_CoversCardsAtAndBelowIt()
        {
            var flags = TutorialFlags.None.WithSeenThroughLevel(16);

            Assert.IsTrue(flags.IsLevelCovered(16));
            Assert.IsFalse(flags.IsLevelCovered(17));
            Assert.IsTrue(flags.IsFeatureCardSeen(Feature.Door, 16));
            Assert.IsFalse(flags.IsFeatureCardSeen(Feature.PixelPipe, 19));
            Assert.IsTrue(flags.IsBoosterCardSeen(BoosterId.SuperShooter, 11));
        }

        // Module 38 follow-up: the once-only Slots-full step's flag.
        [Test]
        public void SlotsFullStep_NewPlayer_NotSeen()
        {
            Assert.IsFalse(TutorialFlags.None.IsSlotsFullStepFlagSet);
            Assert.IsFalse(TutorialFlags.None.IsSlotsFullStepSeen(3));
        }

        [Test]
        public void WithSlotsFullStepSeen_SetsItAndKeepsTheRest()
        {
            var flags = TutorialFlags.None.WithStepsDone(1, 3).WithFeatureCardSeen(Feature.Door).WithSlotsFullStepSeen();

            Assert.IsTrue(flags.IsSlotsFullStepSeen(3));
            Assert.AreSame(flags, flags.WithSlotsFullStepSeen(), "already seen changes nothing");
            Assert.AreEqual(3, flags.StepsDone(1));
            Assert.IsTrue(flags.IsFeatureCardSeen(Feature.Door, 16));
        }

        [Test]
        public void SlotsFullStepFlag_KeptByEveryOtherChange()
        {
            var flags = TutorialFlags.None.WithSlotsFullStepSeen()
                .WithStepsDone(2, 1).WithFeatureCardSeen(Feature.Wall).WithBoosterCardSeen(BoosterId.Hand).WithSeenThroughLevel(5);

            Assert.IsTrue(flags.IsSlotsFullStepFlagSet);
        }

        [Test]
        public void SlotsFullStep_CoveredBySeenThroughLevel_LikeEveryOtherFlag()
        {
            var flags = TutorialFlags.None.WithSeenThroughLevel(3);

            Assert.IsTrue(flags.IsSlotsFullStepSeen(3));
            Assert.IsFalse(flags.IsSlotsFullStepSeen(4));
            Assert.IsFalse(flags.IsSlotsFullStepFlagSet, "the flag itself stays unset");
        }

        [Test]
        public void Constructor_BadData_Throws()
        {
            Assert.Throws<ArgumentException>(() => new TutorialFlags(new[] { 1, 2 }, new[] { 1 }, null, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialFlags(new[] { 0 }, new[] { 1 }, null, null, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialFlags(new[] { 1 }, new[] { -1 }, null, null, 0));
            Assert.Throws<ArgumentException>(() => new TutorialFlags(new[] { 1, 1 }, new[] { 1, 2 }, null, null, 0));
            Assert.Throws<ArgumentException>(() => new TutorialFlags(null, null, null, new bool[BoosterIds.Count + 1], 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TutorialFlags(null, null, null, null, -1));
        }
    }
}
