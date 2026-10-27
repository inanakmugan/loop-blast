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

        // Module 12: files without Locks have no "locked" key on any cell, so they stay byte-identical.
        [Test]
        public void Write_NoLocks_NoLockedKey()
        {
            var json = LevelJson.Write(new LevelBuilder().BuildDto());

            StringAssert.DoesNotContain("locked", json);
        }

        [Test]
        public void Write_NoLocksWithElements_NoLockedKey()
        {
            var json = LevelJson.Write(new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto());

            StringAssert.Contains("\"elements\"", json);
            StringAssert.DoesNotContain("locked", json);
        }

        // With at least one Lock every cell carries "locked" (mirror classes, Module 12 plan answer).
        [Test]
        public void WriteThenRead_LockedShooterNoElements_RoundTrips()
        {
            var dto = new LevelBuilder().WithLocked(1, 0).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"locked\": true", json);
            StringAssert.Contains("\"locked\": false", json);
            StringAssert.DoesNotContain("elements", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
        }

        [Test]
        public void WriteThenRead_KeyAndLock_RoundTrips()
        {
            var dto = new LevelBuilder().WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"key\"", json);
            StringAssert.Contains("\"color\": -1", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            Assert.IsNull(LevelMapper.ToModel(roundTripped).Elements[0].Color);
        }

        [Test]
        public void Read_NoLockedKey_NoShooterLocked()
        {
            var level = LevelMapper.ToModel(LevelJson.Read(LevelJson.Write(new LevelBuilder().BuildDto())));

            foreach (var cell in level.Queue.Cells)
            {
                Assert.IsFalse(cell.Shooter.IsLocked);
            }
        }

        // The no-locked mirrors keep the field names and order of the classes they mirror.
        [TestCase("LevelWithoutLockedDto", false)]
        [TestCase("LevelWithoutElementsOrLockedDto", true)]
        public void WithoutLockedLevelMirrors_FieldNamesMatchLevelDto(string mirrorName, bool isWithoutElements)
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(PublicInstance))
            {
                if (!isWithoutElements || field.Name != nameof(LevelDto.elements))
                {
                    expected.Add(field.Name);
                }
            }

            CollectionAssert.AreEqual(expected, FieldNames(Mirror(mirrorName)));
        }

        [Test]
        public void WithoutLockedCellMirror_FieldsMatchQueueCellDtoMinusLocked()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(QueueCellDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(QueueCellDto.locked))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("QueueCellWithoutLockedDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
            CollectionAssert.AreEqual(FieldNames(typeof(QueueDto)), FieldNames(Mirror("QueueWithoutLockedDto")));
        }

        private const System.Reflection.BindingFlags PublicInstance = System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance;

        private static System.Type Mirror(string name)
        {
            var mirror = typeof(LevelJson).GetNestedType(name, System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(mirror, name);
            return mirror;
        }

        private static System.Collections.Generic.List<string> FieldNames(System.Type type)
        {
            var names = new System.Collections.Generic.List<string>();
            foreach (var field in type.GetFields(PublicInstance))
            {
                names.Add(field.Name);
            }

            return names;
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
