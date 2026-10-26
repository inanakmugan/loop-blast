using System;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class QueueToolsTests
    {
        [Test]
        public void SetColumnCount_Shrink_DealsRemovedShootersRoundRobinKeepingFlags()
        {
            var draft = Draft("A").WithQueue("A10", "B10", "A20 ?B20", "C10");
            QueueTools.Link(draft, new[] { (1, 0), (2, 0) });

            QueueTools.SetColumnCount(draft, 2);

            Assert.AreEqual(2, draft.ColumnCount);
            Assert.AreEqual("A10 A20#0 C10", ColumnText(draft, 0));
            Assert.AreEqual("B10#0 ?B20", ColumnText(draft, 1));
            Assert.AreEqual(5, draft.ShooterCount);
        }

        [Test]
        public void SetColumnCount_Grow_AddsEmptyColumns()
        {
            var draft = Draft("A").WithQueue("A10");

            QueueTools.SetColumnCount(draft, 3);

            Assert.AreEqual(3, draft.ColumnCount);
            Assert.AreEqual(0, draft.Column(2).Count);
        }

        [Test]
        public void SetColumnCount_OutsideLimits_Throws()
        {
            var draft = Draft("A").WithQueue("A10");

            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetColumnCount(draft, QueueLayout.MaxColumnCount + 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetColumnCount(draft, 0));
        }

        [Test]
        public void InsertRemoveMove_EditColumns()
        {
            var draft = Draft("A").WithQueue("A10 B10", "C10");

            QueueTools.Insert(draft, 0, 1, C, 30, true);
            QueueTools.Remove(draft, 0, 0);
            QueueTools.Move(draft, 0, 1, 1, 0);

            Assert.AreEqual("?C30", ColumnText(draft, 0));
            Assert.AreEqual("B10 C10", ColumnText(draft, 1));
        }

        [Test]
        public void SetColorAmmoHidden_ChangeOneShooter()
        {
            var draft = Draft("A").WithQueue("A10");

            QueueTools.SetColor(draft, 0, 0, B);
            QueueTools.SetAmmo(draft, 0, 0, 25);
            QueueTools.SetHidden(draft, 0, 0, true);

            Assert.AreEqual("?B25", ColumnText(draft, 0));
        }

        [Test]
        public void SetAmmo_Zero_Throws()
        {
            var draft = Draft("A").WithQueue("A10");

            Assert.Throws<ArgumentOutOfRangeException>(() => QueueTools.SetAmmo(draft, 0, 0, 0));
        }

        [Test]
        public void Link_Groups_RenumberedByFirstMemberInColumnRowOrder()
        {
            var draft = Draft("A").WithQueue("A10 A10", "B10 B10", "C10 C10");

            QueueTools.Link(draft, new[] { (1, 1), (2, 1) });
            QueueTools.Link(draft, new[] { (0, 1), (1, 0) });

            Assert.AreEqual("A10 A10#0", ColumnText(draft, 0));
            Assert.AreEqual("B10#0 B10#1", ColumnText(draft, 1));
            Assert.AreEqual("C10 C10#1", ColumnText(draft, 2));
        }

        [Test]
        public void Link_FewerThanTwoCells_Throws()
        {
            var draft = Draft("A").WithQueue("A10", "B10");

            Assert.Throws<ArgumentException>(() => QueueTools.Link(draft, new[] { (0, 0), (0, 0) }));
        }

        [Test]
        public void Unlink_OneMember_RemovesWholeGroupAndRenumbers()
        {
            var draft = Draft("A").WithQueue("A10 A10", "B10 B10", "C10 C10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0), (2, 0) });
            QueueTools.Link(draft, new[] { (0, 1), (1, 1) });

            QueueTools.Unlink(draft, 2, 0);

            Assert.AreEqual("A10 A10#0", ColumnText(draft, 0));
            Assert.AreEqual("B10 B10#0", ColumnText(draft, 1));
            Assert.AreEqual("C10 C10", ColumnText(draft, 2));
        }

        [Test]
        public void Remove_LinkedPairMember_UnlinksTheOther()
        {
            var draft = Draft("A").WithQueue("A10", "B10");
            QueueTools.Link(draft, new[] { (0, 0), (1, 0) });

            QueueTools.Remove(draft, 0, 0);

            Assert.AreEqual("B10", ColumnText(draft, 1));
        }

        [Test]
        public void Clear_RemovesEveryShooterKeepsColumns()
        {
            var draft = Draft("A").WithQueue("A10", "B10 C10");

            QueueTools.Clear(draft);

            Assert.AreEqual(2, draft.ColumnCount);
            Assert.AreEqual(0, draft.ShooterCount);
        }
    }
}
