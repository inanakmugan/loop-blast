using System;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelMapperTests
    {
        [Test]
        public void ToDtoOfToModel_BuiltDto_EqualsOriginal()
        {
            var dto = new LevelBuilder().WithLink(5, (1, 0), (1, 1)).BuildDto();

            var roundTripped = LevelMapper.ToDto(LevelMapper.ToModel(dto));

            LevelDtoAssert.AreEqual(dto, roundTripped);
        }

        [Test]
        public void ToModel_NoLinkSentinel_MapsToNullLinkId()
        {
            var dto = new LevelBuilder().BuildDto();
            Assert.AreEqual(LevelMapper.NoLinkId, dto.queue.cells[0].linkId);

            var level = LevelMapper.ToModel(dto);

            Assert.IsNull(level.Queue.Get(0, 0)?.LinkId);
        }

        [Test]
        public void ToDto_NullLinkIdAndLinkedCell_MapToSentinelAndId()
        {
            var level = new LevelBuilder().WithLink(5, (1, 0), (1, 1)).Build();

            var dto = LevelMapper.ToDto(level);

            Assert.AreEqual(LevelMapper.NoLinkId, dto.queue.cells[0].linkId);
            Assert.AreEqual(5, dto.queue.cells[2].linkId);
            Assert.AreEqual(5, dto.queue.cells[3].linkId);
        }

        [Test]
        public void ToModel_UnknownBoardSymbol_FailsWithBoardMessage()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.board.rows[3] = "AAXBBB";

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("Unknown board symbol 'X' at (2, 3)", exception.Message);
        }

        [Test]
        public void ToModel_DeclaredSizeDiffersFromRows_Throws()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.board.width = 7;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("7x10", exception.Message);
        }

        [Test]
        public void ToModelThenToDto_HardPixel_RoundTrips()
        {
            var dto = new LevelBuilder().WithCell(0, 0, '.').WithCell(1, 0, '.')
                .WithHardPixel(LevelBuilder.A, 0, 0, 2, 1, 7).BuildDto();

            var level = LevelMapper.ToModel(dto);

            Assert.AreEqual(1, level.Elements.Count);
            var element = level.Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.HardPixel, element.Type);
            Assert.AreEqual(2, element.Width);
            Assert.AreEqual(7, element.HitCount);
            Assert.AreEqual(LevelMapper.HardPixelTypeName, dto.elements[0].type);
            LevelDtoAssert.AreEqual(dto, LevelMapper.ToDto(level));
        }

        // Module 12: a Key is written as type "key" with color NoColor (-1) and hitCount 0.
        [Test]
        public void ToModelThenToDto_Key_RoundTripsWithoutColor()
        {
            var dto = new LevelBuilder().WithCell(3, 2, '.').WithKey(3, 2).WithLocked(1, 1).BuildDto();

            var level = LevelMapper.ToModel(dto);

            var key = level.Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Key, key.Type);
            Assert.IsNull(key.Color);
            Assert.AreEqual(0, key.HitCount);
            Assert.AreEqual(LevelMapper.KeyTypeName, dto.elements[0].type);
            Assert.AreEqual(LevelMapper.NoColor, dto.elements[0].color);
            Assert.AreEqual(0, dto.elements[0].hitCount);
            Assert.AreEqual(1, dto.elements[0].width);
            Assert.AreEqual(1, dto.elements[0].height);
            LevelDtoAssert.AreEqual(dto, LevelMapper.ToDto(level));
        }

        // Module 14: a Pipe is written as type "pipe" and keeps its Color and capacity (hitCount).
        [Test]
        public void TypeName_Pipe_RoundTripsThroughTryParseType()
        {
            Assert.AreEqual("pipe", LevelMapper.TypeName(LoopBlast.Core.ElementType.Pipe));
            Assert.IsTrue(LevelMapper.TryParseType(LevelMapper.PipeTypeName, out var type));
            Assert.AreEqual(LoopBlast.Core.ElementType.Pipe, type);
            Assert.IsFalse(LevelMapper.TryParseType("Pipe", out _), "type names are case-sensitive");
        }

        // Module 15: a Wall is written as type "wall".
        [Test]
        public void TypeName_Wall_RoundTripsThroughTryParseType()
        {
            Assert.AreEqual("wall", LevelMapper.TypeName(LoopBlast.Core.ElementType.Wall));
            Assert.IsTrue(LevelMapper.TryParseType(LevelMapper.WallTypeName, out var type));
            Assert.AreEqual(LoopBlast.Core.ElementType.Wall, type);
        }

        // Module 19: Ice is written as type "ice".
        [Test]
        public void TypeName_Ice_RoundTripsThroughTryParseType()
        {
            Assert.AreEqual("ice", LevelMapper.TypeName(LoopBlast.Core.ElementType.Ice));
            Assert.IsTrue(LevelMapper.TryParseType(LevelMapper.IceTypeName, out var type));
            Assert.AreEqual(LoopBlast.Core.ElementType.Ice, type);
        }

        // Module 19: Ice keeps its count in hitCount; its color is written as -1 and ignored on read; the Cubes
        // under it stay on the board.
        [Test]
        public void ToDtoThenToModel_Ice_CountKeptNoColorCubesKept()
        {
            var level = new LevelBuilder().WithIce(1, 2, 3, 2, 25).Build();

            var dto = LevelMapper.ToDto(level);
            dto.elements[0].color = 1;
            var model = LevelMapper.ToModel(dto);

            Assert.AreEqual(LevelMapper.IceTypeName, dto.elements[0].type);
            Assert.AreEqual(25, dto.elements[0].hitCount);
            var ice = model.Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Ice, ice.Type);
            Assert.IsNull(ice.Color);
            Assert.AreEqual(25, ice.HitCount);
            Assert.AreEqual((1, 2, 3, 2), (ice.X, ice.Y, ice.Width, ice.Height));
            Assert.AreEqual(level.Board.TotalCubeCount, model.Board.TotalCubeCount);
        }

        // Module 25: a Plank is written as type "plank", count in hitCount, color -1 and ignored on read.
        [Test]
        public void ToDtoThenToModel_Plank_TypeNameCountKeptNoColor()
        {
            var level = new LevelBuilder().WithPlank(1, 2, 3, 2, 4).WithHammer(0, 2).Build();

            var dto = LevelMapper.ToDto(level);
            dto.elements[0].color = 1;
            var model = LevelMapper.ToModel(dto);

            Assert.AreEqual("plank", LevelMapper.TypeName(LoopBlast.Core.ElementType.Plank));
            Assert.IsTrue(LevelMapper.TryParseType(LevelMapper.PlankTypeName, out var type));
            Assert.AreEqual(LoopBlast.Core.ElementType.Plank, type);
            Assert.AreEqual(LevelMapper.PlankTypeName, dto.elements[0].type);
            Assert.AreEqual(4, dto.elements[0].hitCount);
            var plank = model.Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Plank, plank.Type);
            Assert.IsNull(plank.Color);
            Assert.AreEqual((1, 2, 3, 2, 4), (plank.X, plank.Y, plank.Width, plank.Height, plank.HitCount));
            Assert.AreEqual(level.Board.TotalCubeCount, model.Board.TotalCubeCount);
        }

        // Module 25: a Hammer cell writes hammer true, color -1 and ammo 0; color and ammo are ignored on read, the
        // flags are kept so the validator can report them; Shooter cells write hammer false.
        [Test]
        public void ToDtoThenToModel_HammerCell_PlaceholderValuesFlagsKept()
        {
            var level = new LevelBuilder().WithPlank(0, 0, 1, 1, 1).WithHammer(0, 2).Build();

            var dto = LevelMapper.ToDto(level);
            var hammerDto = System.Array.Find(dto.queue.cells, c => c.column == 0 && c.row == 2);
            Assert.IsTrue(hammerDto.hammer);
            Assert.AreEqual(LevelMapper.NoColor, hammerDto.color);
            Assert.AreEqual(0, hammerDto.ammo);
            Assert.IsFalse(System.Array.Find(dto.queue.cells, c => c.column == 0 && c.row == 0).hammer);

            hammerDto.color = 1;
            hammerDto.ammo = 30;
            hammerDto.hidden = true;
            hammerDto.locked = true;
            hammerDto.linkId = 4;
            System.Array.Find(dto.queue.cells, c => c.column == 1 && c.row == 0).linkId = 4;
            var cell = LevelMapper.ToModel(dto).Queue.Get(0, 2).Value;

            Assert.IsTrue(cell.IsHammer);
            Assert.AreEqual(0, cell.Shooter.Ammo);
            Assert.IsTrue(cell.Shooter.Hidden);
            Assert.IsTrue(cell.Shooter.IsLocked);
            Assert.AreEqual(4, cell.LinkId);
        }

        // Module 25: a hammer flag on a Tube cell makes its shown member a Hammer, for HammerFlagsInvalid.
        [Test]
        public void ToModel_HammerFlagOnTube_ShownMemberIsHammer()
        {
            var dto = new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 10), (LevelBuilder.B, 10)).BuildDto();
            System.Array.Find(dto.queue.cells, c => c.column == 0 && c.row == 0).hammer = true;

            var cell = LevelMapper.ToModel(dto).Queue.Get(0, 0).Value;

            Assert.IsTrue(cell.IsTube);
            Assert.IsTrue(cell.IsHammer);
            Assert.IsFalse(cell.TubeContents[1].IsHammer);
        }

        // Module 15: Surprise Cells are written row by row from the top, left to right; none means an empty list.
        [Test]
        public void ToDto_Surprise_RowMajorOrder()
        {
            var level = new LevelBuilder().WithSurprise(4, 2).WithSurprise(1, 2).WithSurprise(3, 0).Build();

            var dto = LevelMapper.ToDto(level);

            Assert.AreEqual(3, dto.surprise.Length);
            Assert.AreEqual((3, 0), (dto.surprise[0].x, dto.surprise[0].y));
            Assert.AreEqual((1, 2), (dto.surprise[1].x, dto.surprise[1].y));
            Assert.AreEqual((4, 2), (dto.surprise[2].x, dto.surprise[2].y));
            CollectionAssert.IsEmpty(LevelMapper.ToDto(new LevelBuilder().Build()).surprise);
        }

        // A Key's color and hitCount are ignored on read, whatever a file holds.
        [Test]
        public void ToModel_KeyWithColorAndHitCount_Ignored()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new[] { new ElementDto { type = LevelMapper.KeyTypeName, color = 1, x = 2, y = 3, width = 1, height = 1, hitCount = 5 } };

            var key = LevelMapper.ToModel(dto).Elements[0];

            Assert.IsNull(key.Color);
            Assert.AreEqual(0, key.HitCount);
            Assert.AreEqual(new LoopBlast.Core.Coord(2, 3), key.Cells[0]);
        }

        [Test]
        public void ToModelThenToDto_LockedShooter_RoundTrips()
        {
            var dto = new LevelBuilder().WithLocked(2, 1).BuildDto();

            var level = LevelMapper.ToModel(dto);

            Assert.IsTrue(level.Queue.Get(2, 1).Value.Shooter.IsLocked);
            Assert.IsFalse(level.Queue.Get(2, 0).Value.Shooter.IsLocked);
            LevelDtoAssert.AreEqual(dto, LevelMapper.ToDto(level));
        }

        [Test]
        public void ToModel_UnknownElementType_NamesTypeAndIndex()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new[]
            {
                new ElementDto { type = LevelMapper.HardPixelTypeName, color = 0, x = 0, y = 0, width = 1, height = 1, hitCount = 1 },
                new ElementDto { type = "egg", color = 0, x = 0, y = 0, width = 1, height = 1, hitCount = 1 }
            };

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 1 has unknown type 'egg'", exception.Message);
        }

        [Test]
        public void ToModel_ElementSizeBelowOne_NamesElement()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new[] { new ElementDto { type = LevelMapper.HardPixelTypeName, color = 0, x = 0, y = 0, width = 0, height = 1, hitCount = 1 } };

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0", exception.Message);
        }

        // Module 18: a Tube maps to the "tube" list in order, the cell's color and ammo copied from its first member;
        // ordinary cells get no list.
        [Test]
        public void ToDtoThenToModel_Tube_MembersInOrderOrdinaryCellsWithoutList()
        {
            var level = new LevelBuilder().WithTube(1, 1, (LevelBuilder.B, 20), (LevelBuilder.A, 10), (LevelBuilder.B, 30)).Build();

            var dto = LevelMapper.ToDto(level);
            var back = LevelMapper.ToModel(dto);

            var tubeDto = dto.queue.cells[3];
            Assert.AreEqual((1, 1), (tubeDto.column, tubeDto.row));
            Assert.AreEqual((1, 20), (tubeDto.color, tubeDto.ammo));
            Assert.AreEqual(3, tubeDto.tube.Length);
            Assert.AreEqual((0, 10), (tubeDto.tube[1].color, tubeDto.tube[1].ammo));
            Assert.IsNull(dto.queue.cells[0].tube);
            var cell = back.Queue.Get(1, 1).Value;
            Assert.AreEqual(3, cell.TubeContents.Count);
            Assert.AreEqual(30, cell.TubeContents[2].Ammo);
            Assert.IsFalse(back.Queue.Get(0, 0).Value.IsTube);
        }

        [Test]
        public void ToModel_TubeWithNullMember_NamesCell()
        {
            var dto = new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 10), (LevelBuilder.B, 10)).BuildDto();
            dto.queue.cells[0].tube[1] = null;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("(column 0, row 0)", exception.Message);
        }

        // D47: a chain writes its stages, with color and hitCount from its first stage and its total; the round trip
        // gives the same stages back.
        [Test]
        public void ToDtoThenToModel_PipeChain_StagesKeptColorAndHitCountDerived()
        {
            var level = new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.B, 3), (LevelBuilder.A, 4), (LevelBuilder.B, 2)).Build();

            var dto = LevelMapper.ToDto(level);
            var back = LevelMapper.ToModel(dto);

            var pipeDto = dto.elements[0];
            Assert.AreEqual(LevelMapper.PipeTypeName, pipeDto.type);
            Assert.AreEqual((1, 9), (pipeDto.color, pipeDto.hitCount));
            Assert.AreEqual(3, pipeDto.stages.Length);
            Assert.AreEqual((0, 4), (pipeDto.stages[1].color, pipeDto.stages[1].capacity));
            CollectionAssert.AreEqual(level.Elements[0].Stages, back.Elements[0].Stages);
            LevelDtoAssert.AreEqual(dto, LevelMapper.ToDto(back));
        }

        // D47: a one-stage Pipe keeps today's shape, its Color and capacity in color and hitCount, no stages.
        [Test]
        public void ToDto_OneStagePipe_NoStages()
        {
            var dto = new LevelBuilder().WithPipe(LevelBuilder.B, 0, 0, 7).BuildDto();

            Assert.AreEqual((1, 7), (dto.elements[0].color, dto.elements[0].hitCount));
            CollectionAssert.IsEmpty(dto.elements[0].stages);
        }

        // D47: the stage list is the source of truth; color and hitCount are ignored when it is present.
        [Test]
        public void ToModel_PipeWithStages_ColorAndHitCountIgnored()
        {
            var dto = new LevelBuilder().WithPipe(LevelBuilder.B, 0, 0, 7).BuildDto();
            dto.elements[0].color = 0;
            dto.elements[0].hitCount = 99;
            dto.elements[0].stages = new[] { new PipeStageDto { color = 1, capacity = 5 }, new PipeStageDto { color = 0, capacity = 6 } };

            var pipe = LevelMapper.ToModel(dto).Elements[0];

            Assert.AreEqual(LevelBuilder.B, pipe.Color);
            Assert.AreEqual(11, pipe.HitCount);
            Assert.AreEqual(2, pipe.Stages.Count);
        }

        [Test]
        public void ToModel_PipeWithNullStage_NamesElement()
        {
            var dto = new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.A, 5), (LevelBuilder.B, 5)).BuildDto();
            dto.elements[0].stages[1] = null;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0", exception.Message);
            StringAssert.Contains("stage at index 1", exception.Message);
        }

        // Module 29: JsonUtility keeps a missing key at its field initializer, so every int whose 0 is a
        // real value reads as a sentinel: -1 for linkId and colors, MissingValue for coordinates and ids.
        [Test]
        public void FromJson_MissingKeys_ReadAsSentinels()
        {
            var cell = UnityEngine.JsonUtility.FromJson<QueueCellDto>("{\"ammo\": 10}");
            var element = UnityEngine.JsonUtility.FromJson<ElementDto>("{\"type\": \"hardPixel\"}");
            var stage = UnityEngine.JsonUtility.FromJson<PipeStageDto>("{\"capacity\": 3}");
            var member = UnityEngine.JsonUtility.FromJson<TubeMemberDto>("{\"ammo\": 10}");
            var path = UnityEngine.JsonUtility.FromJson<PathCellDto>("{}");
            var surprise = UnityEngine.JsonUtility.FromJson<SurpriseCellDto>("{}");
            var entry = UnityEngine.JsonUtility.FromJson<PaletteEntryDto>("{\"name\": \"red\"}");

            Assert.AreEqual(LevelMapper.NoLinkId, cell.linkId);
            Assert.AreEqual(LevelMapper.NoColor, cell.color);
            Assert.AreEqual((LevelMapper.MissingValue, LevelMapper.MissingValue), (cell.column, cell.row));
            Assert.AreEqual(LevelMapper.NoColor, element.color);
            Assert.AreEqual((LevelMapper.MissingValue, LevelMapper.MissingValue), (element.x, element.y));
            Assert.AreEqual(LevelMapper.NoColor, stage.color);
            Assert.AreEqual(LevelMapper.NoColor, member.color);
            Assert.AreEqual((LevelMapper.MissingValue, LevelMapper.MissingValue), (path.x, path.y));
            Assert.AreEqual((LevelMapper.MissingValue, LevelMapper.MissingValue), (surprise.x, surprise.y));
            Assert.AreEqual(LevelMapper.MissingValue, entry.id);
        }

        // H2 regression: a file written without any "linkId" key has no links, not one link of every Shooter.
        [Test]
        public void ToModel_FileWithoutLinkIdKeys_NoLinksAndValid()
        {
            var json = LevelJson.Write(new LevelBuilder().BuildDto());
            var stripped = System.Text.RegularExpressions.Regex.Replace(json, ",\\s*\"linkId\": -?\\d+", string.Empty);
            StringAssert.DoesNotContain("linkId", stripped);

            var level = LevelMapper.ToModel(LevelJson.Read(stripped));

            Assert.AreEqual(0, level.Queue.Links.Count);
            CollectionAssert.IsEmpty(LoopBlast.Core.LevelValidator.Validate(level));
        }

        // Module 29: a missing color is a named error, not Colour 0.
        [Test]
        public void ToModel_ElementWithoutColor_ThrowsNamingElement()
        {
            var dto = new LevelBuilder().WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto();
            dto.elements[0].color = LevelMapper.NoColor;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0 (hardPixel)", exception.Message);
            StringAssert.Contains("no color", exception.Message);
        }

        [Test]
        public void ToModel_StageWithoutColor_ThrowsNamingElementAndStage()
        {
            var dto = new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.A, 3), (LevelBuilder.B, 4)).BuildDto();
            dto.elements[0].stages[1].color = LevelMapper.NoColor;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0 (pipe)", exception.Message);
            StringAssert.Contains("stage 1 has no color", exception.Message);
        }

        [Test]
        public void ToModel_QueueCellWithoutColor_ThrowsNamingCell()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.queue.cells[2].color = LevelMapper.NoColor;
            var cell = dto.queue.cells[2];

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains($"queue cell (column {cell.column}, row {cell.row})", exception.Message);
            StringAssert.Contains("no color", exception.Message);
        }

        [Test]
        public void ToModel_TubeMemberWithoutColor_ThrowsNamingCellAndMember()
        {
            var dto = new LevelBuilder().WithTube(1, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 10)).BuildDto();
            var cell = Array.Find(dto.queue.cells, c => c.tube != null && c.tube.Length > 0);
            cell.tube[1].color = LevelMapper.NoColor;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("queue cell (column 1, row 1)", exception.Message);
            StringAssert.Contains("Tube member 1 has no color", exception.Message);
        }

        [Test]
        public void ToModel_QueueCellWithoutRow_ThrowsNamingIndex()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.queue.cells[1].row = LevelMapper.MissingValue;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("queue cell at index 1 has no column or no row", exception.Message);
        }

        [Test]
        public void ToModel_ElementWithoutX_ThrowsNamingElement()
        {
            var dto = new LevelBuilder().WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto();
            dto.elements[0].x = LevelMapper.MissingValue;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0 (hardPixel): it has no x or no y", exception.Message);
        }

        // M2: the rectangle is checked before any Cell is allocated; a 65536x65536 Ice is a named error,
        // not an IndexOutOfRangeException or an OverflowException.
        [TestCase(65536, 65536)]
        [TestCase(50000, 50000)]
        [TestCase(7, 1)]
        [TestCase(1, 0)]
        [TestCase(-3, 2)]
        public void ToModel_ElementLargerThanBoardOrNotPositive_ThrowsNamingElement(int width, int height)
        {
            var dto = new LevelBuilder().WithIce(0, 0, 2, 2, 5).BuildDto();
            dto.elements[0].width = width;
            dto.elements[0].height = height;

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0 (ice)", exception.Message);
            StringAssert.Contains($"is {width}x{height}", exception.Message);
        }

        // M2: an element of a plausible size that sticks out still loads, for ElementOutOfBounds to report.
        [Test]
        public void ToModel_ElementStickingOut_LoadsAndValidatorReportsIt()
        {
            var dto = new LevelBuilder().WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto();
            dto.elements[0].x = 5;
            dto.elements[0].width = 3;

            var level = LevelMapper.ToModel(dto);

            CollectionAssert.Contains(
                Array.ConvertAll(System.Linq.Enumerable.ToArray(LoopBlast.Core.LevelValidator.Validate(level)), e => e.Code),
                LoopBlast.Core.LevelValidator.ElementOutOfBounds);
        }
    }
}
