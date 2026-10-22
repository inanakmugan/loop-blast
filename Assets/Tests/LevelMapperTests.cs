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
    }
}
