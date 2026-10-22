using System;
using LoopBlast.Serialization;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelJsonTests
    {
        [Test]
        public void Read_WrongFormatVersion_ThrowsFormatException()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.formatVersion = 2;
            var json = LevelJson.Write(dto);

            Assert.Throws<FormatException>(() => LevelJson.Read(json));
        }

        [Test]
        public void Read_MissingFormatVersion_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelJson.Read("{ \"id\": \"level_001\" }"));
        }

        [Test]
        public void Read_MalformedJson_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelJson.Read("{ \"formatVersion\": "));
        }

        [Test]
        public void WriteThenRead_BuiltLevel_YieldsEqualDto()
        {
            var dto = new LevelBuilder().WithLink(3, (0, 0), (1, 0)).BuildDto();

            var roundTripped = LevelJson.Read(LevelJson.Write(dto));

            LevelDtoAssert.AreEqual(dto, roundTripped);
        }
    }
}
