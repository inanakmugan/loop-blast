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

        [Test]
        public void ToModel_UnknownElementType_NamesTypeAndIndex()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new[]
            {
                new ElementDto { type = LevelMapper.HardPixelTypeName, color = 0, width = 1, height = 1, hitCount = 1 },
                new ElementDto { type = "egg", color = 0, width = 1, height = 1, hitCount = 1 }
            };

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 1 has unknown type 'egg'", exception.Message);
        }

        [Test]
        public void ToModel_ElementSizeBelowOne_NamesElement()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new[] { new ElementDto { type = LevelMapper.HardPixelTypeName, color = 0, width = 0, height = 1, hitCount = 1 } };

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0", exception.Message);
        }
    }
}
