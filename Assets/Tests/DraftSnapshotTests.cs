using System;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;

namespace LoopBlast.Tests
{
    public sealed class DraftSnapshotTests
    {
        [Test]
        public void ToDtoThenFromDto_HalfFinishedDraft_ContentEqual()
        {
            var draft = HalfFinished();

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.AreEqual("Not A Valid Id", restored.Id);
            Assert.AreEqual(9, restored[2, 0]);
            Assert.IsNull(restored.Column(0)[2].LinkId);
            Assert.AreEqual(0, restored.Column(0)[0].LinkId);
            Assert.AreEqual(0, restored.Column(1).Count);
            Assert.IsFalse(restored.TryBuild().Succeeded);
        }

        // Module 18: a Tube's members survive a domain reload in order, a fresh one-member Tube included.
        [Test]
        public void ToDtoThenFromDto_WithTubes_ContentEqualMembersInOrder()
        {
            var draft = Draft("AB").WithQueue("A10+B20+A30 B10", "A10");
            QueueTools.MakeTube(draft, 1, 0);

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.AreEqual("A10+B20+A30 B10", ColumnText(restored, 0));
            Assert.AreEqual("A10+", ColumnText(restored, 1));
        }

        // Module 25: Hammers and a Plank survive a domain reload.
        [Test]
        public void ToDtoThenFromDto_WithHammersAndPlank_ContentEqual()
        {
            var draft = Draft("AB", "AB").WithQueue("H A10", "B10 H");
            ElementTools.CreatePlank(draft, 0, 0, 1, 0, 2);

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.AreEqual("H A10", ColumnText(restored, 0));
            Assert.AreEqual(LoopBlast.Core.ElementType.Plank, restored.Elements[0].Type);
        }

        // Snapshots written before Tubes existed have no tube field: every cell is ordinary.
        [Test]
        public void FromDto_NoTubeField_OrdinaryCells()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB").WithQueue("A10 B10"));
            foreach (var shooter in dto.columns[0].shooters)
            {
                shooter.tube = null;
            }

            var restored = DraftSnapshot.FromDto(dto);

            Assert.AreEqual("A10 B10", ColumnText(restored, 0));
        }

        // Module 10: elements survive a domain reload, including a broken one (zero hits, overlap).
        [Test]
        public void ToDtoThenFromDto_WithElements_ContentEqual()
        {
            var draft = Draft("A...", "....");
            ElementTools.Create(draft, LoopBlast.Core.ElementType.HardPixel, B, 1, 0, 3, 1, 12);
            draft.ElementList.Add(new DraftElement(LoopBlast.Core.ElementType.HardPixel, C, 0, 0, 1, 1, 0));

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.AreEqual(2, restored.Elements.Count);
        }

        // Module 17: a Snake's path survives a domain reload in order, head first.
        [Test]
        public void ToDtoThenFromDto_Snake_PathKeptInOrder()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateSnake(draft, B, new[] { (3, 0), (3, 1), (2, 1), (1, 1) });
            ElementTools.CreateKey(draft, 0, 0);

            var dto = DraftSnapshot.ToDto(draft);
            var restored = DraftSnapshot.FromDto(dto);

            Assert.IsTrue(restored.ContentEquals(draft));
            CollectionAssert.AreEqual(new[] { 3, 0, 3, 1, 2, 1, 1, 1 }, dto.elements[0].path);
            CollectionAssert.IsEmpty(dto.elements[1].path);
        }

        [Test]
        public void FromDto_SnakeWithOddPath_ThrowsFormatException()
        {
            var draft = Draft("..");
            ElementTools.CreateSnake(draft, A, new[] { (0, 0), (1, 0) });
            var dto = DraftSnapshot.ToDto(draft);
            dto.elements[0].path = new[] { 0, 0, 1 };

            Assert.Throws<FormatException>(() => DraftSnapshot.FromDto(dto));
        }

        // Module 12: Keys and Locked flags survive a domain reload.
        [Test]
        public void ToDtoThenFromDto_KeyAndLocked_ContentEqual()
        {
            var draft = Draft("A...").WithQueue("!A10 B10");
            ElementTools.CreateKey(draft, 2, 0);

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.IsTrue(restored.Column(0)[0].IsLocked);
            Assert.AreEqual(LoopBlast.Core.ElementType.Key, restored.Elements[0].Type);
        }

        // Module 13: a Door's housing end survives a domain reload, both ends.
        [Test]
        public void ToDtoThenFromDto_DoorsBothHousingEnds_ContentEqual()
        {
            var draft = Draft("....", "....");
            ElementTools.CreateDoor(draft, A, 0, 0, 3, 0);
            ElementTools.CreateDoor(draft, B, 3, 1, 0, 1);

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.IsTrue(restored.Elements[0].HousingAtStart);
            Assert.IsFalse(restored.Elements[1].HousingAtStart);
        }

        [Test]
        public void FromDto_SnapshotWithoutElements_NoElements()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB"));
            dto.elements = null;

            CollectionAssert.IsEmpty(DraftSnapshot.FromDto(dto).Elements);
        }

        [Test]
        public void ToDtoThenFromDto_NoQueueColumns_StillNone()
        {
            var draft = Draft("AB");
            draft.ColumnList.Clear();

            var restored = DraftSnapshot.FromDto(DraftSnapshot.ToDto(draft));

            Assert.AreEqual(0, restored.ColumnCount);
            Assert.IsTrue(restored.ContentEquals(draft));
        }

        [Test]
        public void FromDto_GridNotMatchingSize_FormatException()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB", "BA"));
            dto.cells = new[] { 0, 1, 1 };

            Assert.Throws<FormatException>(() => DraftSnapshot.FromDto(dto));
        }

        [Test]
        public void FromDto_MissingPalette_FormatException()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB"));
            dto.palette = null;

            Assert.Throws<FormatException>(() => DraftSnapshot.FromDto(dto));
        }

        [Test]
        public void FromDto_SymbolNotOneCharacter_FormatException()
        {
            var dto = DraftSnapshot.ToDto(Draft("AB"));
            dto.palette[0].symbol = "AB";

            Assert.Throws<FormatException>(() => DraftSnapshot.FromDto(dto));
        }

        // D47: a Pipe chain survives a reload with its stages in order; a one-stage Pipe writes no stages.
        [Test]
        public void ToDtoThenFromDto_PipeChainAndOneStagePipe_ContentEqual()
        {
            var draft = Draft("......", "......", "......");
            ElementTools.CreatePipe(draft, A, 0, 0);
            ElementTools.AddPipeStage(draft, 0);
            ElementTools.SetPipeStageColor(draft, 0, 1, C);
            ElementTools.SetPipeStageCapacity(draft, 0, 1, 7);
            ElementTools.CreatePipe(draft, B, 3, 0);

            var dto = DraftSnapshot.ToDto(draft);
            var restored = DraftSnapshot.FromDto(dto);

            CollectionAssert.AreEqual(new[] { A, 10, C, 7 }, dto.elements[0].stages);
            CollectionAssert.IsEmpty(dto.elements[1].stages);
            Assert.IsTrue(restored.ContentEquals(draft));
            Assert.AreEqual(2, restored.Elements[0].Stages.Count);
        }

        [Test]
        public void FromDto_PipeStagesOddLength_FormatException()
        {
            var draft = Draft("...", "...", "...");
            ElementTools.CreatePipe(draft, A, 0, 0);
            var dto = DraftSnapshot.ToDto(draft);
            dto.elements[0].stages = new[] { A, 10, B };

            Assert.Throws<FormatException>(() => DraftSnapshot.FromDto(dto));
        }

        // An invalid id, a board cell outside the palette, an unused color (C), a linked pair, a lone link member
        // and an empty second column: a draft that cannot build and must still survive a reload.
        internal static LevelDraft HalfFinished()
        {
            var draft = Draft("AB.", "..A").WithQueue("A10 B20 A30", "");
            QueueTools.Link(draft, new[] { (0, 0), (0, 1) });
            draft.ColumnList[0][2] = draft.ColumnList[0][2].WithLinkId(null);
            draft.ColumnList[0].Add(new DraftShooter(1, 40, true, 5));
            draft.SetCell(2, 0, 9);
            draft.Id = "Not A Valid Id";
            draft.Name = "work in progress";
            draft.TrayCount = 7;
            draft.SlotCount = 3;
            return draft;
        }
    }
}
