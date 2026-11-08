using System;
using System.Collections.Generic;
using System.IO;
using LoopBlast.Core;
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
                if (field.Name != nameof(QueueCellDto.locked) && field.Name != nameof(QueueCellDto.tube) && field.Name != nameof(QueueCellDto.hammer))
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

        // D62: a 6x6 Pipe round-trips through the existing width and height fields; nothing new is written.
        [Test]
        public void WriteThenRead_SixBySixPipe_RoundTripsItsSize()
        {
            var dto = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 24, 6, 6).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"width\": 6", json);
            StringAssert.Contains("\"height\": 6", json);
            StringAssert.DoesNotContain("\"stages\"", json);
            StringAssert.DoesNotContain("housingAtStart", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var level = LevelMapper.ToModel(roundTripped);
            var pipe = level.Elements[0];
            Assert.AreEqual((0, 0, 6, 6, 24), (pipe.X, pipe.Y, pipe.Width, pipe.Height, pipe.HitCount));
            Assert.IsFalse(HasPipeShapeError(level));
        }

        private static bool HasPipeShapeError(LoopBlast.Core.LevelData level)
        {
            foreach (var error in LoopBlast.Core.LevelValidator.Validate(level))
            {
                if (error.Code == LoopBlast.Core.LevelValidator.PipeShape)
                {
                    return true;
                }
            }

            return false;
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
        [TestCase("LevelWithoutHousingDto", "QueueWithoutTubeDto")]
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
        public void WithoutHousingElementMirror_FieldsMatchElementDtoMinusHousingPathAndStages()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(ElementDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(ElementDto.housingAtStart) && field.Name != nameof(ElementDto.path) && field.Name != nameof(ElementDto.stages))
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
                    expected.Add(field.Name + ":" + (field.Name == nameof(LevelDto.queue) ? "QueueWithoutTubeDto" : field.FieldType.Name));
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in mirror.GetFields(flags))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        // Module 15: the Snake-and-Lock mirror is LevelDto minus surprise, which is the last field.
        // Module 18: its queue cells have no tube field. Module 20: only the chain mirror writes stages.
        [TestCase("LevelWithoutSurpriseDto", "QueueWithoutTubeDto", "ElementWithoutStagesDto[]")]
        // Module 25: Tube and chain mirrors write no hammer field; only the Plank and Hammer mirror is the full shape.
        [TestCase("LevelWithTubeDto", "QueueWithoutHammerDto", "ElementWithoutStagesDto[]")]
        [TestCase("LevelWithStagesDto", "QueueWithoutHammerDto", "ElementDto[]")]
        // Module 29: the Plank mirror writes Tube members without flags; only a flagged later member writes LevelDto's shape.
        [TestCase("LevelFullDto", "QueueFullDto", "ElementDto[]")]
        [TestCase("LevelFullWithTubeFlagsDto", "QueueDto", "ElementDto[]")]
        public void FullElementMirrors_FieldsMatchLevelDtoMinusSurprise(string mirrorName, string queueTypeName, string elementsTypeName)
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(PublicInstance))
            {
                var typeName = field.Name == nameof(LevelDto.queue) ? queueTypeName
                    : field.Name == nameof(LevelDto.elements) ? elementsTypeName
                    : field.FieldType.Name;
                expected.Add(field.Name + ":" + typeName);
            }

            Assert.AreEqual(nameof(LevelDto.surprise) + ":SurpriseCellDto[]", expected[expected.Count - 1], "surprise must stay the last field for the splice");
            expected.RemoveAt(expected.Count - 1);
            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror(mirrorName).GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        // Module 18: the no-tube queue mirrors are QueueDto and QueueCellDto minus tube (and hammer, Module 25).
        [Test]
        public void WithoutTubeCellMirror_FieldsMatchQueueCellDtoMinusTube()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(QueueCellDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(QueueCellDto.tube) && field.Name != nameof(QueueCellDto.hammer))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("QueueCellWithoutTubeDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
            CollectionAssert.AreEqual(FieldNames(typeof(QueueDto)), FieldNames(Mirror("QueueWithoutTubeDto")));
        }

        // Module 15: the spliced "surprise" key gives exactly what JsonUtility writes for a full LevelDto.
        // Module 25: the full LevelDto shape, every queue key with hammer and every element key with stages, is
        // written only with a Plank or a Hammer. Module 29: with Tube member flags only when a later member has one.
        [Test]
        public void Write_SurpriseWithElementsLocksDoorsSnakeFlaggedTubeChainPlankAndHammer_ByteIdenticalToJsonUtilityOfLevelDto()
        {
            var dto = new LevelBuilder()
                .WithCell(0, 0, '.').WithCell(1, 0, '.').WithCell(5, 9, '.')
                .WithSnake(LevelBuilder.B, (5, 0), (5, 1), (4, 1))
                .WithDoor(LevelBuilder.A, 0, 0, 2, 1, 4, true)
                .WithKey(5, 9).WithLocked(0, 1)
                .WithTube(2, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 20))
                .WithPipeChain(0, 5, (LevelBuilder.A, 3), (LevelBuilder.B, 4))
                .WithPlank(3, 5, 2, 2, 1).WithHammer(1, 2)
                .WithSurprise(2, 3).WithSurprise(4, 7)
                .BuildDto();
            FindTube(dto)[1].hidden = true;

            var json = LevelJson.Write(dto);

            Assert.AreEqual(UnityEngine.JsonUtility.ToJson(dto, true), json);
        }

        // Module 20 kept: a chain level writes every element key but no "hammer" key (Module 25).
        [Test]
        public void Write_ChainWithoutPlankOrHammer_NoHammerKey()
        {
            var dto = new LevelBuilder().WithPipeChain(0, 5, (LevelBuilder.A, 3), (LevelBuilder.B, 4))
                .WithTube(2, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 20)).BuildDto();

            var json = LevelJson.Write(dto);

            StringAssert.Contains("\"stages\"", json);
            StringAssert.Contains("\"tube\"", json);
            StringAssert.DoesNotContain("hammer", json);
        }

        // Module 25: a Hammer alone (no elements) writes the full shape: hammer, locked and tube on every cell,
        // "elements" even when empty; it round trips.
        [Test]
        public void WriteThenRead_HammerNoElements_FullShapeRoundTrips()
        {
            var dto = new LevelBuilder().WithHammer(0, 2).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            Assert.AreEqual(7, CountOf(json, "\"hammer\""), "every cell writes the key");
            Assert.AreEqual(7, CountOf(json, "\"locked\""));
            Assert.AreEqual(7, CountOf(json, "\"tube\""));
            StringAssert.Contains("\"elements\": []", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            Assert.IsTrue(LevelMapper.ToModel(roundTripped).Queue.Get(0, 2).Value.IsHammer);
        }

        // Module 25: a Plank alone writes the full shape too, and round trips with its count.
        [Test]
        public void WriteThenRead_PlankWithoutHammers_FullShapeRoundTrips()
        {
            var dto = new LevelBuilder().WithPlank(1, 1, 3, 2, 4).BuildDto();

            var json = LevelJson.Write(dto);
            var model = LevelMapper.ToModel(LevelJson.Read(json));

            Assert.AreEqual(6, CountOf(json, "\"hammer\""));
            StringAssert.Contains("\"stages\"", json);
            StringAssert.Contains("\"type\": \"plank\"", json);
            Assert.AreEqual(LoopBlast.Core.ElementType.Plank, model.Elements[0].Type);
            Assert.AreEqual(4, model.Elements[0].HitCount);
        }

        // Module 25: files without a Plank or Hammer have no "hammer" key, so they stay byte-identical.
        [TestCase(false, false, TestName = "Write_NoHammerPlain_NoHammerKey")]
        [TestCase(true, false, TestName = "Write_NoHammerWithIce_NoHammerKey")]
        [TestCase(true, true, TestName = "Write_NoHammerWithIceAndTube_NoHammerKey")]
        public void Write_NoPlankOrHammer_NoHammerKey(bool withIce, bool withTube)
        {
            var builder = new LevelBuilder();
            if (withIce)
            {
                builder.WithIce(0, 0, 2, 2, 5);
            }

            if (withTube)
            {
                builder.WithTube(2, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 20));
            }

            StringAssert.DoesNotContain("hammer", LevelJson.Write(builder.BuildDto()));
        }

        // Module 25: the no-hammer queue mirrors are QueueDto and QueueCellDto minus hammer.
        [Test]
        public void WithoutHammerCellMirror_FieldsMatchQueueCellDtoMinusHammer()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(QueueCellDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(QueueCellDto.hammer))
                {
                    expected.Add(field.Name + ":" + TypeNameWithPlainTube(field));
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("QueueCellWithoutHammerDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
            CollectionAssert.AreEqual(FieldNames(typeof(QueueDto)), FieldNames(Mirror("QueueWithoutHammerDto")));
        }

        // Module 29 (L4): the Plank and Hammer queue mirrors are QueueDto and QueueCellDto with Tube members without flags.
        [Test]
        public void FullCellMirror_FieldsMatchQueueCellDtoWithPlainTubeMembers()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(QueueCellDto).GetFields(PublicInstance))
            {
                expected.Add(field.Name + ":" + TypeNameWithPlainTube(field));
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("QueueCellFullDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
            CollectionAssert.AreEqual(FieldNames(typeof(QueueDto)), FieldNames(Mirror("QueueFullDto")));
            CollectionAssert.AreEqual(
                new[] { nameof(TubeMemberDto.color), nameof(TubeMemberDto.ammo) },
                FieldNames(Mirror("TubeMemberWithoutFlagsDto")));
        }

        private static string TypeNameWithPlainTube(System.Reflection.FieldInfo field) =>
            field.Name == nameof(QueueCellDto.tube) ? "TubeMemberWithoutFlagsDto[]" : field.FieldType.Name;

        // Module 29 (L4): Tube members after the first keep their Hidden, Locked and Hammer flags through
        // a write and a read, so the validator can report them (TubeHidden, TubeLocked, HammerFlagsInvalid).
        [Test]
        public void WriteThenRead_TubeLaterMemberFlags_RoundTripAndAreReported()
        {
            var dto = new LevelBuilder().WithTube(1, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 10), (LevelBuilder.B, 10), (LevelBuilder.A, 10)).BuildDto();
            var tube = FindTube(dto);
            tube[1].hidden = true;
            tube[2].locked = true;
            tube[3] = new TubeMemberDto { color = LevelMapper.NoColor, ammo = 0, hammer = true };

            var back = LevelJson.Read(LevelJson.Write(dto));
            var level = LevelMapper.ToModel(back);

            var members = level.Queue.Get(1, 1).Value.TubeContents;
            Assert.IsTrue(members[1].Hidden);
            Assert.IsTrue(members[2].IsLocked);
            Assert.IsTrue(members[3].IsHammer);
            LevelDtoAssert.AreEqual(dto, back);
            var codes = new System.Collections.Generic.List<string>();
            foreach (var error in LevelValidator.Validate(level))
            {
                codes.Add(error.Code);
            }

            CollectionAssert.IsSubsetOf(new[] { LevelValidator.TubeHidden, LevelValidator.TubeLocked, LevelValidator.HammerFlagsInvalid }, codes);
        }

        // Module 29 (L4): without a flagged later member a Tube writes only color and ammo per member, as before.
        [Test]
        public void Write_TubeWithoutMemberFlags_NoFlagKeysInTube()
        {
            var json = LevelJson.Write(new LevelBuilder().WithTube(1, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 20)).BuildDto());

            var isFound = false;
            for (var at = json.IndexOf("\"tube\": [", StringComparison.Ordinal); at >= 0; at = json.IndexOf("\"tube\": [", at + 1, StringComparison.Ordinal))
            {
                var tubeText = json.Substring(at, json.IndexOf(']', at) - at);
                if (!tubeText.Contains("\"ammo\""))
                {
                    continue;
                }

                isFound = true;
                StringAssert.DoesNotContain("hidden", tubeText);
                StringAssert.DoesNotContain("locked", tubeText);
                StringAssert.DoesNotContain("hammer", tubeText);
            }

            Assert.IsTrue(isFound, "the Tube's member list was written");
        }

        private static TubeMemberDto[] FindTube(LevelDto dto)
        {
            foreach (var cell in dto.queue.cells)
            {
                if (cell.tube != null && cell.tube.Length > 0)
                {
                    return cell.tube;
                }
            }

            Assert.Fail("No Tube in the level.");
            return null;
        }

        // Module 29: every level file in Resources reads, maps to the model and back, and writes the same
        // text (line endings normalised: a Windows checkout holds CRLF, JsonUtility writes LF).
        [TestCaseSource(nameof(ShippedLevelNames))]
        public void Write_EveryShippedLevel_ByteIdenticalToFile(string name)
        {
            var text = File.ReadAllText(System.IO.Path.Combine(SimTestHelpers.LevelsFolder(), name)).Replace("\r\n", "\n");

            // The editor saves a final newline after JsonUtility's text.
            if (text.EndsWith("\n", StringComparison.Ordinal))
            {
                text = text.Substring(0, text.Length - 1);
            }

            var written = LevelJson.Write(LevelMapper.ToDto(LevelMapper.ToModel(LevelJson.Read(text))));

            Assert.AreEqual(text, written, name);
        }

        private static IEnumerable<string> ShippedLevelNames()
        {
            var names = new List<string>();
            foreach (var path in Directory.GetFiles(SimTestHelpers.LevelsFolder(), "*.json"))
            {
                names.Add(System.IO.Path.GetFileName(path));
            }

            names.Sort(System.StringComparer.Ordinal);
            return names;
        }

        // Module 18: a Tube level writes locked and tube on every cell and every element key but stages (Module 20).
        [Test]
        public void Write_TubeWithElementsNoChain_FullShapeWithoutStagesKey()
        {
            var dto = new LevelBuilder()
                .WithSnake(LevelBuilder.B, (5, 0), (5, 1), (4, 1))
                .WithPipe(LevelBuilder.A, 0, 0, 5)
                .WithTube(2, 1, (LevelBuilder.B, 10), (LevelBuilder.A, 20))
                .BuildDto();

            var json = LevelJson.Write(dto);

            StringAssert.Contains("\"tube\"", json);
            StringAssert.Contains("\"path\"", json);
            StringAssert.DoesNotContain("\"stages\"", json);
        }

        // D47: one-stage Pipes keep today's form, whatever else the level holds (no "stages" key anywhere).
        [TestCase(false, false, TestName = "Write_OneStagePipesPlain_NoStagesKey")]
        [TestCase(true, false, TestName = "Write_OneStagePipesWithLock_NoStagesKey")]
        [TestCase(true, true, TestName = "Write_OneStagePipesWithLockAndSnake_NoStagesKey")]
        public void Write_OneStagePipes_NoStagesKey(bool withLock, bool withSnake)
        {
            var builder = new LevelBuilder().WithPipe(LevelBuilder.A, 0, 0, 5).WithPipe(LevelBuilder.A, 0, 3, 4);
            if (withLock)
            {
                builder.WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1);
            }

            if (withSnake)
            {
                builder.WithSnake(LevelBuilder.B, (5, 0), (5, 1), (4, 1));
            }

            var json = LevelJson.Write(builder.BuildDto());

            StringAssert.DoesNotContain("\"stages\"", json);
            StringAssert.Contains("\"hitCount\": 5", json);
        }

        // D47: a chain level writes the full shape, "stages" on every element (empty but for chains), and reads back
        // to the same stages; writing again gives the same text.
        [Test]
        public void WriteThenRead_PipeChain_FullShapeRoundTrips()
        {
            var dto = new LevelBuilder()
                .WithPipeChain(0, 0, (LevelBuilder.A, 3), (LevelBuilder.B, 4), (LevelBuilder.A, 2))
                .WithCell(5, 9, '.').WithHardPixel(LevelBuilder.B, 5, 9, 1, 1, 1)
                .BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            Assert.AreEqual(2, CountOf(json, "\"stages\""), "every element writes the key");
            Assert.AreEqual(1, CountOf(json, "\"stages\": []"), "empty on the Hard Pixel");
            StringAssert.Contains("\"locked\": false", json);
            StringAssert.Contains("\"tube\"", json);
            StringAssert.Contains("\"hitCount\": 9", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            Assert.AreEqual(json, LevelJson.Write(roundTripped));
            var pipe = LevelMapper.ToModel(roundTripped).Elements[0];
            Assert.AreEqual(3, pipe.Stages.Count);
            Assert.AreEqual(LevelBuilder.B, pipe.Stages[1].Color);
        }

        // Module 20: the no-stages element mirror is ElementDto minus stages, the last field.
        [Test]
        public void WithoutStagesElementMirror_FieldsMatchElementDtoMinusStages()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(ElementDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(ElementDto.stages))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("ElementWithoutStagesDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }

        // Module 18: a Tube round trips in order; the full shape writes "elements" even when empty.
        [Test]
        public void WriteThenRead_TubeNoElements_RoundTripsFullShape()
        {
            var dto = new LevelBuilder().WithTube(1, 1, (LevelBuilder.A, 10), (LevelBuilder.B, 20), (LevelBuilder.A, 30)).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            Assert.AreEqual(6, CountOf(json, "\"tube\""), "every cell writes the key");
            Assert.AreEqual(6, CountOf(json, "\"locked\""), "every cell writes the key");
            StringAssert.Contains("\"elements\": []", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var cell = LevelMapper.ToModel(roundTripped).Queue.Get(1, 1).Value;
            Assert.IsTrue(cell.IsTube);
            Assert.AreEqual(3, cell.TubeContents.Count);
            Assert.AreEqual((LevelBuilder.B, 20), (cell.TubeContents[1].Color, cell.TubeContents[1].Ammo));
            Assert.AreEqual((LevelBuilder.A, 10), (cell.Shooter.Color, cell.Shooter.Ammo), "the first member is shown");
        }

        // Module 18: files without a Tube have no "tube" key, whatever else they hold, so they stay byte-identical.
        [TestCase(false, false, TestName = "Write_NoTubePlain_NoTubeKey")]
        [TestCase(true, false, TestName = "Write_NoTubeWithLock_NoTubeKey")]
        [TestCase(true, true, TestName = "Write_NoTubeWithLockAndSnake_NoTubeKey")]
        public void Write_NoTube_NoTubeKey(bool withLock, bool withSnake)
        {
            var builder = new LevelBuilder();
            if (withLock)
            {
                builder.WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1);
            }

            if (withSnake)
            {
                builder.WithSnake(LevelBuilder.A, (0, 0), (1, 0));
            }

            var json = LevelJson.Write(builder.BuildDto());

            StringAssert.DoesNotContain("tube", json);
            Assert.AreEqual(withLock, json.Contains("\"locked\""));
        }

        // Module 18: the tube list is the source of truth; the cell's own color and ammo are ignored, its flags go to the shown member.
        [Test]
        public void ToModel_TubeWithStaleCellValues_FirstMemberShownWithCellFlags()
        {
            var dto = new LevelBuilder().WithTube(0, 0, (LevelBuilder.A, 10), (LevelBuilder.B, 20)).BuildDto();
            dto.queue.cells[0].color = 1;
            dto.queue.cells[0].ammo = 50;
            dto.queue.cells[0].hidden = true;

            var cell = LevelMapper.ToModel(dto).Queue.Get(0, 0).Value;

            Assert.AreEqual((LevelBuilder.A, 10, true), (cell.Shooter.Color, cell.Shooter.Ammo, cell.Shooter.Hidden));
            Assert.IsFalse(cell.TubeContents[1].Hidden);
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

        // Module 19: Ice is type "ice" with color -1 and its count as hitCount; no new key, and without Doors or
        // Snakes no housingAtStart or path key.
        [Test]
        public void WriteThenRead_Ice_RoundTripsWithCountNoNewKeys()
        {
            var dto = new LevelBuilder().WithIce(0, 0, 4, 3, 30).BuildDto();

            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"type\": \"ice\"", json);
            StringAssert.Contains("\"color\": -1", json);
            StringAssert.Contains("\"hitCount\": 30", json);
            StringAssert.DoesNotContain("housingAtStart", json);
            StringAssert.DoesNotContain("\"path\"", json);
            LevelDtoAssert.AreEqual(dto, roundTripped);
            Assert.AreEqual(json, LevelJson.Write(roundTripped));
            var ice = LevelMapper.ToModel(roundTripped).Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Ice, ice.Type);
            Assert.AreEqual(30, ice.HitCount);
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

        // Module 17: a Snake is type "snake" with its path head first; with a Snake every element writes
        // housingAtStart and path ("path": [] on the others), and the rectangle and hitCount 0 come from the path.
        [TestCase(false, TestName = "WriteThenRead_SnakeNoLocks_RoundTripsPathAndOtherElementsGetEmptyPath")]
        [TestCase(true, TestName = "WriteThenRead_SnakeWithLock_RoundTripsPathAndOtherElementsGetEmptyPath")]
        public void WriteThenRead_Snake_RoundTripsPath(bool withLock)
        {
            var builder = new LevelBuilder()
                .WithSnake(LevelBuilder.A, (2, 0), (2, 1), (1, 1), (0, 1))
                .WithCell(5, 0, '.').WithHardPixel(LevelBuilder.B, 5, 0, 1, 1, 1);
            if (withLock)
            {
                builder.WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1);
            }

            var dto = builder.BuildDto();
            var json = LevelJson.Write(dto);
            var roundTripped = LevelJson.Read(json);

            StringAssert.Contains("\"type\": \"snake\"", json);
            Assert.AreEqual(withLock ? 3 : 2, CountOf(json, "\"path\""), "every element writes the key");
            Assert.AreEqual(withLock ? 3 : 2, CountOf(json, "\"housingAtStart\""), "every element writes the key");
            Assert.AreEqual(withLock, json.Contains("\"locked\""));
            LevelDtoAssert.AreEqual(dto, roundTripped);
            var snake = LevelMapper.ToModel(roundTripped).Elements[0];
            Assert.AreEqual(LoopBlast.Core.ElementType.Snake, snake.Type);
            Assert.AreEqual(LevelBuilder.A, snake.Color);
            Assert.AreEqual((0, 0, 3, 2, 4), (snake.X, snake.Y, snake.Width, snake.Height, snake.HitCount));
            Assert.AreEqual(new LoopBlast.Core.Coord(2, 0), snake.Cells[0], "head first");
            Assert.AreEqual(new LoopBlast.Core.Coord(0, 1), snake.Cells[3], "nest last");
            Assert.AreEqual(0, roundTripped.elements[0].hitCount, "hitCount is not stored");
        }

        // Module 17: files without Snakes stay byte-identical, so a Door file writes no path key.
        [TestCase(false, TestName = "Write_DoorsNoSnakesNoLocks_NoPathKey")]
        [TestCase(true, TestName = "Write_DoorsNoSnakesWithLock_NoPathKey")]
        public void Write_DoorsNoSnakes_NoPathKey(bool withLock)
        {
            var builder = new LevelBuilder().WithCell(0, 0, '.').WithCell(1, 0, '.').WithDoor(LevelBuilder.A, 0, 0, 2, 1, 4, true);
            if (withLock)
            {
                builder.WithCell(5, 9, '.').WithKey(5, 9).WithLocked(0, 1);
            }

            var json = LevelJson.Write(builder.BuildDto());

            StringAssert.Contains("\"housingAtStart\"", json);
            StringAssert.DoesNotContain("\"path\"", json);
            Assert.AreEqual(withLock, json.Contains("\"locked\""));
        }

        // Module 17 plan answer: the path is the source of truth; a stale rectangle or hitCount in the file is ignored.
        [Test]
        public void ToModel_SnakeWithStaleRectangleAndHitCount_DerivedFromPath()
        {
            var dto = new LevelBuilder().WithSnake(LevelBuilder.A, (0, 0), (1, 0)).BuildDto();
            dto.elements[0].x = 4;
            dto.elements[0].width = 9;
            dto.elements[0].hitCount = 30;

            var snake = LevelMapper.ToModel(dto).Elements[0];

            Assert.AreEqual((0, 0, 2, 1, 2), (snake.X, snake.Y, snake.Width, snake.Height, snake.HitCount));
        }

        [Test]
        public void ToModel_SnakeWithoutPath_ThrowsNamingElement()
        {
            var dto = new LevelBuilder().WithSnake(LevelBuilder.A, (0, 0), (1, 0)).BuildDto();
            dto.elements[0].path = new PathCellDto[0];

            var exception = Assert.Throws<ArgumentException>(() => LevelMapper.ToModel(dto));

            StringAssert.Contains("element 0", exception.Message);
        }

        // The no-path mirrors keep the field names and types of the classes they mirror.
        [TestCase("LevelWithoutPathDto", "QueueWithoutTubeDto")]
        [TestCase("LevelWithoutLockedOrPathDto", "QueueWithoutLockedDto")]
        public void WithoutPathLevelMirrors_FieldsMatchLevelDto(string mirrorName, string queueTypeName)
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(LevelDto).GetFields(PublicInstance))
            {
                if (field.Name == nameof(LevelDto.surprise))
                {
                    continue;
                }

                var typeName = field.Name == nameof(LevelDto.queue) ? queueTypeName
                    : field.Name == nameof(LevelDto.elements) ? "ElementWithoutPathDto[]"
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
        public void WithoutPathElementMirror_FieldsMatchElementDtoMinusPathAndStages()
        {
            var expected = new System.Collections.Generic.List<string>();
            foreach (var field in typeof(ElementDto).GetFields(PublicInstance))
            {
                if (field.Name != nameof(ElementDto.path) && field.Name != nameof(ElementDto.stages))
                {
                    expected.Add(field.Name + ":" + field.FieldType.Name);
                }
            }

            var actual = new System.Collections.Generic.List<string>();
            foreach (var field in Mirror("ElementWithoutPathDto").GetFields(PublicInstance))
            {
                actual.Add(field.Name + ":" + field.FieldType.Name);
            }

            CollectionAssert.AreEqual(expected, actual);
        }
    }
}
