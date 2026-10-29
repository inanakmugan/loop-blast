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
                // surprise is never in a mirror; Write splices it in.
                if ((!isWithoutElements || field.Name != nameof(LevelDto.elements)) && field.Name != nameof(LevelDto.surprise))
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

        // Module 13: a Door round trips with both housing ends; with a Door every element writes housingAtStart.
        [TestCase(false, TestName = "WriteThenRead_DoorsNoLocks_RoundTripBothHousingEnds")]
        [TestCase(true, TestName = "WriteThenRead_DoorsWithLock_RoundTripBothHousingEnds")]
        public void WriteThenRead_Doors_RoundTripBothHousingEnds(bool withLock)
        {
            var builder = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(2, 0, '.').WithCell(0, 1, '.').WithCell(0, 2, '.').WithCell(5, 9, '.')
                .WithDoor(LevelBuilder.A, 0, 0, 3, 1, 5, true)
                .WithDoor(LevelBuilder.A, 0, 1, 1, 2, 4, false)
                .WithHardPixel(LevelBuilder.B, 5, 9, 1, 1, 1);
            if (withLock)
            {
                builder.WithCell(4, 9, '.').WithKey(4, 9).WithLocked(0, 1);
            }

            var dto = builder.BuildDto();
            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"door\"", json);
            StringAssert.Contains("\"housingAtStart\": true", json);
            StringAssert.Contains("\"housingAtStart\": false", json);
            Assert.AreEqual(withLock ? 4 : 3, CountOf(json, "\"housingAtStart\""), "every element writes the key");
            Assert.AreEqual(withLock, json.Contains("\"locked\""));
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var level = LevelMapper.ToModel(roundTripped);
            Assert.IsTrue(level.Elements[0].HousingAtStart);
            Assert.IsFalse(level.Elements[1].HousingAtStart);
        }

        // Files with elements but no Doors stay byte-identical: no housingAtStart key, with or without Locks.
        [TestCase(false, TestName = "Write_ElementsNoDoorsNoLocks_NoHousingKey")]
        [TestCase(true, TestName = "Write_ElementsNoDoorsWithLock_NoHousingKey")]
        public void Write_ElementsNoDoors_NoHousingKey(bool withLock)
        {
            var builder = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1);
            if (withLock)
            {
                builder.WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1);
            }

            var json = LevelJson.Write(builder.BuildDto());

            StringAssert.Contains("\"elements\"", json);
            StringAssert.DoesNotContain("housingAtStart", json);
            Assert.AreEqual(withLock, json.Contains("\"locked\""));
        }

        // Module 14: a Pipe is type "pipe" with its capacity as hitCount; without a Door no housingAtStart key is written.
        [Test]
        public void WriteThenRead_Pipe_RoundTripCapacityAsHitCount()
        {
            var dto = new LevelBuilder().WithPipe(LevelBuilder.B, 3, 0, 9).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"type\": \"pipe\"", json);
            StringAssert.Contains("\"hitCount\": 9", json);
            StringAssert.DoesNotContain("housingAtStart", json);
            StringAssert.DoesNotContain("\"locked\"", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var pipe = LevelMapper.ToModel(roundTripped).Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Pipe, pipe.Type);
            Assert.AreEqual(LevelBuilder.B, pipe.Color);
            Assert.AreEqual((3, 0, 3, 3, 9), (pipe.X, pipe.Y, pipe.Width, pipe.Height, pipe.HitCount));
        }

        // housingAtStart is read only for Doors; a stray true on another type is ignored.
        [Test]
        public void ToModel_HousingOnHardPixel_Ignored()
        {
            var dto = new LevelBuilder().WithCell(0, 0, '.').WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1).BuildDto();
            dto.elements[0].housingAtStart = true;

            Assert.IsFalse(LevelMapper.ToModel(dto).Elements[0].HousingAtStart);
        }

        // The no-housing mirrors keep the field names and types of the classes they mirror.
        [TestCase("LevelWithoutHousingDto", "QueueDto")]
        [TestCase("LevelWithoutLockedOrHousingDto", "QueueWithoutLockedDto")]
        public void WithoutHousingLevelMirrors_FieldsMatchLevelDto(string mirrorName, string queueTypeName)
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(PublicInstance))
            {
                if (field.Name == nameof(LevelDto.surprise))
                {
                    continue;
                }

                var typeName = field.Name == nameof(LevelDto.queue) ? queueTypeName
                    : field.Name == nameof(LevelDto.elements) ? "ElementWithoutHousingDto[]"
                    : field.FieldType.Name;
                expected.Add(field.Name + ":" + typeName);
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror(mirrorName).GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        [Test]
        public void WithoutHousingElementMirror_FieldsMatchElementDtoMinusHousing()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(ElementDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(ElementDto.housingAtStart))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("ElementWithoutHousingDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        private static int CountOf(string text, string value)
        {
            var count = 0;
            for (var index = text.IndexOf(value, StringComparison.Ordinal); index >= 0; index = text.IndexOf(value, index + 1, StringComparison.Ordinal))
            {
                count++;
            }

            return count;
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
                if (field.Name != nameof(LevelDto.elements) && field.Name != nameof(LevelDto.surprise))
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

        // Module 15: the full-shape mirror is LevelDto minus surprise, which is the last field.
        [Test]
        public void WithoutSurpriseMirror_FieldsMatchLevelDtoMinusSurprise()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(PublicInstance))
            {
                expected.Add(field.Name + ":" + field.FieldType.Name);
            }

            Assert.AreEqual(nameof(LevelDto.surprise) + ":SurpriseCellDto[]", expected[expected.Count - 1], "surprise must stay the last field for the splice");
            expected.RemoveAt(expected.Count - 1);
            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("LevelWithoutSurpriseDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        // Module 15: the spliced "surprise" key gives exactly what JsonUtility writes for a full LevelDto.
        [Test]
        public void Write_SurpriseWithElementsLocksAndDoors_ByteIdenticalToJsonUtilityOfLevelDto()
        {
            var dto = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(5, 9, '.')
                .WithDoor(LevelBuilder.A, 0, 0, 2, 1, 4, true)
                .WithKey(5, 9).WithLocked(0, 1)
                .WithSurprise(2, 3).WithSurprise(4, 7)
                .BuildDto();

            var json = LevelJson.Write(dto);

            Assert.AreEqual(UnityEngine.JsonUtility.ToJson(dto, true), json);
        }

        [Test]
        public void WriteThenRead_Surprise_RoundTrips()
        {
            var dto = new LevelBuilder().WithSurprise(1, 2).WithSurprise(0, 5).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"surprise\"", json);
            StringAssert.DoesNotContain("\"elements\"", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var board = LevelMapper.ToModel(roundTripped).Board;
            Assert.AreEqual(2, board.SurpriseCount);
            Assert.IsTrue(board.IsSurprise(1, 2));
            Assert.IsTrue(board.IsSurprise(0, 5));
        }

        // Module 15: files without Surprise Cubes have no "surprise" key, so they stay byte-identical.
        [Test]
        public void Write_NoSurprise_NoSurpriseKeyAndSameAsNullList()
        {
            var dto = new LevelBuilder().WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1).BuildDto();
            dto.surprise = new SurpriseCellDto[0];

            var json = LevelJson.Write(dto);
            dto.surprise = null;

            StringAssert.DoesNotContain("surprise", json);
            Assert.AreEqual(json, LevelJson.Write(dto));
        }

        [Test]
        public void Read_SurpriseOutsideBoard_ToModelThrowsNamingCell()
        {
            var dto = new LevelBuilder().BuildDto();
            dto.surprise = new[] { new SurpriseCellDto { x = 6, y = 0 } };

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("(6, 0)", exception.Message);
        }

        // Module 15: a Wall is type "wall", written with color -1 and hitCount 0, both ignored on read.
        [Test]
        public void WriteThenRead_Wall_RoundTripsWithoutColor()
        {
            var dto = new LevelBuilder().WithWall(2, 4, 2, 3).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"type\": \"wall\"", json);
            StringAssert.Contains("\"color\": -1", json);
            StringAssert.Contains("\"hitCount\": 0", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var wall = LevelMapper.ToModel(roundTripped).Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Wall, wall.Type);
            Assert.IsNull(wall.Color);
            Assert.AreEqual(0, wall.HitCount);
            Assert.AreEqual(2, wall.Width);
            Assert.AreEqual(3, wall.Height);
        }

        [Test]
        public void ToModel_WallWithColorAndHitCount_Ignored()
        {
            var dto = new LevelBuilder().WithWall(2, 4).BuildDto();
            dto.elements[0].color = 1;
            dto.elements[0].hitCount = 7;

            var wall = LevelMapper.ToModel(dto).Elements[0];

            Assert.IsNull(wall.Color);
            Assert.AreEqual(0, wall.HitCount);
        }
    }
}
