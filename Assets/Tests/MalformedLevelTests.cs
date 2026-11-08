using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.Serialization;
using LoopBlast.Simulation;
using LoopBlast.Solver;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 29, section 3: malformed level data is always reported, never
    /// thrown at as an unrelated exception. A file either fails to load with a
    /// named ArgumentException (LevelMapper) or FormatException (LevelJson), or
    /// loads and gets validator errors; the validator itself never throws; and a
    /// level that passes the validator constructs and plays without throwing.
    /// </summary>
    public sealed class MalformedLevelTests
    {
        private const int PlayTicks = 5000;
        private const int MutationsPerLevel = 150;
        private const int MutationSeed = 29;

        private static readonly int[] InterestingValues = { -1, 0, 1, 2, 3, 5, 10, 20, 64, 65536, int.MinValue, int.MaxValue };

        // Checks one DTO; returns "rejected", "invalid" or "valid" for the cases that care.
        private static string Check(LevelDto dto)
        {
            LevelData level;
            try
            {
                level = LevelMapper.ToModel(LevelJson.Read(LevelJson.Write(dto)));
            }
            catch (ArgumentException exception)
            {
                Assert.IsNotEmpty(exception.Message);
                return "rejected";
            }
            catch (FormatException exception)
            {
                Assert.IsNotEmpty(exception.Message);
                return "rejected";
            }

            IReadOnlyList<ValidationError> errors = null;
            Assert.DoesNotThrow(() => errors = LevelValidator.Validate(level), "the validator never throws");
            if (errors.Count > 0)
            {
                return "invalid";
            }

            Assert.DoesNotThrow(() => Play(level), $"a valid level plays without throwing: {LevelJson.Write(dto)}");
            return "valid";
        }

        private static void Play(LevelData level)
        {
            var sim = new Sim(level, Config);
            var policy = new FrontFirstPolicy();
            for (var i = 0; i < PlayTicks && sim.State.Phase != SimPhase.Won && sim.State.Phase != SimPhase.Lost; i++)
            {
                sim.Step(policy.Decide(sim.State));
            }
        }

        private static IEnumerable<TestCaseData> NamedCases()
        {
            yield return Case("missing element color", d => d.elements[0].color = LevelMapper.NoColor, Pixel());
            yield return Case("missing stage color", d => d.elements[0].stages[1].color = LevelMapper.NoColor, Chain());
            yield return Case("missing queue cell color", d => d.queue.cells[0].color = LevelMapper.NoColor);
            yield return Case("missing tube member color", d => TubeOf(d)[1].color = LevelMapper.NoColor, Tube());
            yield return Case("missing column", d => d.queue.cells[3].column = LevelMapper.MissingValue);
            yield return Case("missing element x", d => d.elements[0].x = LevelMapper.MissingValue, Pixel());
            yield return Case("Ice 65536x65536", d => { d.elements[0].width = 65536; d.elements[0].height = 65536; }, Ice());
            yield return Case("Ice 50000x50000", d => { d.elements[0].width = 50000; d.elements[0].height = 50000; }, Ice());
            yield return Case("Ice 0x3", d => d.elements[0].width = 0, Ice());
            yield return Case("element at x -5", d => d.elements[0].x = -5, Pixel());
            yield return Case("link of 6 on 5 Trays", null, new LevelBuilder().WithColumnCount(6)
                .WithShooter(3, 0, LevelBuilder.A, 10).WithShooter(4, 0, LevelBuilder.B, 10).WithShooter(5, 0, LevelBuilder.A, 10)
                .WithLink(0, (0, 0), (1, 0), (2, 0), (3, 0), (4, 0), (5, 0)));
            yield return Case("interlocked links", null, new LevelBuilder().WithLink(0, (0, 0), (1, 1)).WithLink(1, (1, 0), (0, 1)));
            yield return Case("65 Locks", null, Locks(65));
            yield return Case("Tube Hammer member", d => TubeOf(d)[1] = new TubeMemberDto { color = LevelMapper.NoColor, hammer = true }, Tube());
            yield return Case("Tube hidden member", d => TubeOf(d)[1].hidden = true, Tube());
            yield return Case("Tube locked member", d => TubeOf(d)[1].locked = true, Tube());
            yield return Case("chain stage Colour without Cubes", null, new LevelBuilder().WithExtraColor("gamma", 'C')
                .WithPipeChain(0, 0, (LevelBuilder.A, 3), (new ColorId(2), 4)));
            yield return Case("snake path cell missing", d => d.elements[0].path[1].y = LevelMapper.MissingValue,
                new LevelBuilder().WithSnake(LevelBuilder.A, (0, 0), (1, 0), (2, 0)));
            yield return Case("zero Trays", d => d.trayCount = 0);
            yield return Case("seven columns", d => d.queue.columnCount = 7);
        }

        private static TestCaseData Case(string name, Action<LevelDto> change, LevelBuilder builder = null) =>
            new TestCaseData(builder ?? new LevelBuilder(), change).SetName("Check_Malformed_" + name.Replace(' ', '_') + "_ReportedNeverThrown");

        [TestCaseSource(nameof(NamedCases))]
        public void Check_Malformed_ReportedNeverThrown(LevelBuilder builder, Action<LevelDto> change)
        {
            var dto = builder.BuildDto();
            change?.Invoke(dto);

            Assert.AreNotEqual("valid", Check(dto));
        }

        // A level that passes the validator never throws in play: a seeded run of single-field mutations
        // of two shipped levels, each loaded, validated and, when valid, played.
        [TestCase("level_001")]
        [TestCase("dev_tube")]
        [TestCase("dev_keys")]
        public void Check_SeededMutations_NeverThrowUnexpectedly(string levelName)
        {
            var original = LevelMapper.ToDto(ShippedLevel(levelName));
            var random = new Random(MutationSeed);
            var outcomes = new Dictionary<string, int>();
            for (var i = 0; i < MutationsPerLevel; i++)
            {
                var dto = LevelJson.Read(LevelJson.Write(original));
                Mutate(dto, random);
                var outcome = Check(dto);
                outcomes.TryGetValue(outcome, out var count);
                outcomes[outcome] = count + 1;
            }

            TestContext.Out.WriteLine($"{levelName}: " + string.Join(", ", outcomes));
        }

        // Valid edge cases that used to be near a limit: a 40-row column (StallDetector.MaxAdvance was 31).
        [Test]
        public void Run_FortyRowColumn_WonWithoutThrowing()
        {
            var rows = new string[20];
            for (var y = 0; y < rows.Length; y++)
            {
                rows[y] = "AAAAAAAAAAAAAAAAAAAA";
            }

            var column = string.Join(" ", System.Linq.Enumerable.Repeat("A10", 40));
            var level = Level(rows, new[] { column });
            Assert.IsEmpty(LevelValidator.Validate(level));
            var sim = new Sim(level, Config);

            var result = SimTestHelpers.Run(sim, GreedyFront, 60000);

            Assert.AreEqual(SimPhase.Won, sim.State.Phase);
            Assert.AreEqual(40, OfType<ShooterLaunched>(result.Events).Count - OfType<ShooterLaunched>(result.Events).FindAll(e => e.FromSlot.HasValue).Count);
        }

        private static void Mutate(LevelDto dto, Random random)
        {
            int Value() => random.Next(3) == 0 ? random.Next(-3, 40) : InterestingValues[random.Next(InterestingValues.Length)];
            var cells = dto.queue.cells;
            var cell = cells[random.Next(cells.Length)];
            switch (random.Next(12))
            {
                case 0:
                    cell.column = Value();
                    break;
                case 1:
                    cell.row = Value();
                    break;
                case 2:
                    cell.color = Value();
                    break;
                case 3:
                    cell.ammo = Value();
                    break;
                case 4:
                    cell.linkId = Value();
                    break;
                case 5:
                    cell.hidden = !cell.hidden;
                    break;
                case 6:
                    cell.locked = !cell.locked;
                    break;
                case 7:
                    cell.hammer = !cell.hammer;
                    break;
                case 8:
                    dto.trayCount = Value();
                    break;
                case 9:
                    dto.slotCount = Value();
                    break;
                case 10:
                    dto.queue.columnCount = Value();
                    break;
                default:
                    if (dto.elements != null && dto.elements.Length > 0)
                    {
                        var element = dto.elements[random.Next(dto.elements.Length)];
                        switch (random.Next(5))
                        {
                            case 0:
                                element.x = Value();
                                break;
                            case 1:
                                element.y = Value();
                                break;
                            case 2:
                                element.width = Value();
                                break;
                            case 3:
                                element.height = Value();
                                break;
                            default:
                                element.color = Value();
                                break;
                        }
                    }
                    else if (cell.tube != null && cell.tube.Length > 1)
                    {
                        cell.tube[1].color = Value();
                    }
                    else
                    {
                        dto.board.width = Value();
                    }

                    break;
            }
        }

        private static TubeMemberDto[] TubeOf(LevelDto dto) => Array.Find(dto.queue.cells, c => c.tube != null && c.tube.Length > 0).tube;

        private static LevelBuilder Pixel() => new LevelBuilder().WithHardPixel(LevelBuilder.A, 0, 0, 1, 1, 1);

        private static LevelBuilder Chain() => new LevelBuilder().WithPipeChain(0, 0, (LevelBuilder.A, 3), (LevelBuilder.B, 4));

        private static LevelBuilder Tube() => new LevelBuilder().WithTube(1, 1, (LevelBuilder.A, 10), (LevelBuilder.B, 10));

        private static LevelBuilder Ice() => new LevelBuilder().WithIce(0, 0, 2, 2, 5);

        private static LevelBuilder Locks(int count)
        {
            var builder = new LevelBuilder().WithColumnCount(6);
            var placed = 0;
            for (var row = 0; placed < count; row++)
            {
                for (var column = 0; column < 6 && placed < count; column++)
                {
                    builder.WithShooter(column, row, LevelBuilder.A, 10).WithLocked(column, row);
                    placed++;
                }
            }

            return builder;
        }
    }
}
