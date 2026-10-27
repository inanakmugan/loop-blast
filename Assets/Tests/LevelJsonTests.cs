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

        [Test]
        public void WriteThenRead_LevelWithElements_YieldsEqualDto()
        {
            var dto = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"elements\"", json);
            StringAssert.Contains("\"hardPixel\"", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
        }

        // Files without elements stay byte-identical: no "elements" key, even for an empty array.
        [Test]
        public void Write_NoElements_NoElementsKeyAndSameAsBeforeElementsExisted()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.elements = new ElementDto[0];

            var json = LevelJson.Write(dto);
            dto.elements = null;

            StringAssert.DoesNotContain("elements", json);
            Assert.AreEqual(json, LevelJson.Write(dto));
        }

        [Test]
        public void Read_NoElementsKey_NoElements()
        {
            var json = LevelJson.Write(new LevelBuilder().BuildDto());

            var dto = LevelJson.Read(json);

            Assert.IsTrue(dto.elements == null || dto.elements.Length == 0);
            CollectionAssert.IsEmpty(LevelMapper.ToModel(dto).Elements);
        }

        // The writing mirror must keep LevelDto's fields, names and order, minus elements.
        [Test]
        public void WithoutElementsMirror_FieldsMatchLevelDtoMinusElements()
        {
            var flags = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;
            var mirror = typeof(LevelJson).GetNestedType("LevelWithoutElementsDto", System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(mirror);
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(flags))
            {
                if (field.Name != nameof(LevelDto.elements))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in mirror.GetFields(flags))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }
    }
}
