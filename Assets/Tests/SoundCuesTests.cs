using System.Collections.Generic;
using System.IO;
using LoopBlast.Core;
using LoopBlast.Runtime;
using LoopBlast.Simulation;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class SoundCuesTests
    {
        private const string SfxFolder = "Assets/Audio/Sfx";
        private static readonly ColorId Red = new ColorId(0);
        private static readonly Coord Cell = new Coord(1, 2);

        [Test]
        public void ForEvent_ShooterLaunched_Launch() =>
            Assert.AreEqual(SoundCue.Launch, SoundCues.ForEvent(new ShooterLaunched(1, 0, 0, Red, 10, null)));

        [Test]
        public void ForEvent_LaunchFromSlot_Launch() =>
            Assert.AreEqual(SoundCue.Launch, SoundCues.ForEvent(new ShooterLaunched(1, 0, 0, Red, 3, 2)));

        [Test]
        public void ForEvent_ShooterParked_Park() =>
            Assert.AreEqual(SoundCue.Park, SoundCues.ForEvent(new ShooterParked(1, 0, 0, 5)));

        [Test]
        public void ForEvent_ShooterVanished_Vanish() =>
            Assert.AreEqual(SoundCue.Vanish, SoundCues.ForEvent(new ShooterVanished(1, 0)));

        [Test]
        public void ForEvent_ShooterRemovedBySuperShooter_Vanish() =>
            Assert.AreEqual(SoundCue.Vanish, SoundCues.ForEvent(new ShooterRemoved(1, -1, 4)));

        [Test]
        public void ForEvent_IceBroken_IceBreak() =>
            Assert.AreEqual(SoundCue.IceBreak, SoundCues.ForEvent(new IceBroken(1, 3)));

        // Module 25 placeholders: a Hammer flies like a Key, lands like a hit, and the Plank breaks like Ice.
        [Test]
        public void ForEvent_HammerLaunched_KeyFly() =>
            Assert.AreEqual(SoundCue.KeyFly, SoundCues.ForEvent(new HammerLaunched(1, 4, 0, 31)));

        [Test]
        public void ForEvent_PlankCountChanged_ElementHit() =>
            Assert.AreEqual(SoundCue.ElementHit, SoundCues.ForEvent(new PlankCountChanged(31, 0, 3)));

        [Test]
        public void ForEvent_PlankBroken_IceBreak() =>
            Assert.AreEqual(SoundCue.IceBreak, SoundCues.ForEvent(new PlankBroken(31, 0)));

        [Test]
        public void ForEvent_KeyFlying_KeyFly() =>
            Assert.AreEqual(SoundCue.KeyFly, SoundCues.ForEvent(new KeyFlying(1, 2, 7, 1, 20)));

        [Test]
        public void ForEvent_LockOpened_Unlock() =>
            Assert.AreEqual(SoundCue.Unlock, SoundCues.ForEvent(new LockOpened(20, 2, 7, Red, 10)));

        [Test]
        public void ForEvent_SurpriseRevealed_SurpriseFlip() =>
            Assert.AreEqual(SoundCue.SurpriseFlip, SoundCues.ForEvent(new SurpriseRevealed(1, Cell, Red)));

        [Test]
        public void ForEvent_TubeAdvanced_TubeAdvance() =>
            Assert.AreEqual(SoundCue.TubeAdvance, SoundCues.ForEvent(new TubeAdvanced(1, 5, Red, 20, 2)));

        // MECHANICS 7: the Slots-full warning sounds when it turns on, not when it turns off.
        [Test]
        public void ForEvent_SlotsFullWarningOn_SlotsFull() =>
            Assert.AreEqual(SoundCue.SlotsFull, SoundCues.ForEvent(new SlotsFullWarning(1, true)));

        [Test]
        public void ForEvent_SlotsFullWarningOff_None() =>
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new SlotsFullWarning(1, false)));

        // Module 49: the Super bot flight plays launch and the super_shooter jet itself (the jet through the whole flight since
        // the Module 50 device fixes).
        [Test]
        public void ForEvent_SuperShooterUsed_None() =>
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new SuperShooterUsed(1, Red)));

        [Test]
        public void ForEvent_HandUsed_Booster() =>
            Assert.AreEqual(SoundCue.Booster, SoundCues.ForEvent(new HandUsed(1, 0, 2)));

        [Test]
        public void ForEvent_Shuffled_Booster() =>
            Assert.AreEqual(SoundCue.Booster, SoundCues.ForEvent(new Shuffled(1, new List<ShuffleMove>())));

        // D53: the Finale has no sound.
        [Test]
        public void ForEvent_FinaleEntered_None() =>
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new FinaleEntered(1)));

        [Test]
        public void ForEvent_InputRejected_None() =>
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new InputRejected(1, SimInput.UseShuffle(), default)));

        // Cues on a view moment, not an event: shot, pops and hits at the projectile, win and loss after the reveal.
        [Test]
        public void ForEvent_ViewMomentEvents_None()
        {
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new CubeDestroyed(1, 0, Cell, Red, 9)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new ElementHit(1, 0, 0, Cell, 3, 9)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new CubeRefilled(1, Cell, Red, 0, 4, 4)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new TraysAdded(1, 6)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new Won(1)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new Lost(1, LossReason.SlotOverflow)));
        }

        [Test]
        public void ForEvent_QuietEvents_None()
        {
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new ShooterEntered(1, 0)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new QueueChanged(1, 0, 0)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new KeyReleased(1, 2, Cell)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new KeyWaiting(1, 2)));
            Assert.AreEqual(SoundCue.None, SoundCues.ForEvent(new ShooterRevealed(0, 0, 0, Red, 10)));
        }

        [Test]
        public void FileName_EveryCue_HasAClipInTheSfxFolder()
        {
            for (var i = 0; i < SoundCues.Count; i++)
            {
                var name = SoundCues.FileName((SoundCue)i);
                Assert.IsNotEmpty(name, ((SoundCue)i).ToString());
                Assert.IsTrue(File.Exists(Path.Combine(SfxFolder, name + ".wav")), name);
            }
        }

        [Test]
        public void FileName_None_IsEmpty() => Assert.AreEqual(string.Empty, SoundCues.FileName(SoundCue.None));

        [Test]
        public void FileName_AreDistinct()
        {
            var names = new HashSet<string>();
            for (var i = 0; i < SoundCues.Count; i++)
            {
                Assert.IsTrue(names.Add(SoundCues.FileName((SoundCue)i)));
            }
        }
    }
}
