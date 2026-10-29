using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;
using static LoopBlast.Tests.DraftFixtures;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    public sealed class QueueGeneratorTests
    {
        private const int Seed = 1234;

        // I1 and I1a: per Color, Queue Ammo equals Hit Demand, in multiples of 10.
        [Test]
        public void Generate_Level001Board_EachProfileSatisfiesI1AndI1a(
            [Values(QueueProfile.ManySmall, QueueProfile.FewLarge, QueueProfile.Mixed)] QueueProfile profile)
        {
            var draft = LevelDraft.FromLevel(Level001());

            var result = QueueGenerator.Generate(draft, 3, profile, Seed);

            Assert.IsTrue(result.Succeeded, result.Error);
            QueueTools.SetColumns(draft, result.Columns);
            var build = draft.TryBuild();
            Assert.IsTrue(build.Succeeded, string.Join("\n", build.Problems));
            CollectionAssert.IsEmpty(LevelValidator.Validate(build.Level));
            var (min, max) = Bounds(profile);
            foreach (var column in result.Columns)
            {
                foreach (var shooter in column)
                {
                    Assert.AreEqual(0, shooter.Ammo % LevelValidator.AmmoUnit);
                    Assert.LessOrEqual(shooter.Ammo, max, profile.ToString());
                    if (profile != QueueProfile.FewLarge)
                    {
                        Assert.GreaterOrEqual(shooter.Ammo, min, profile.ToString());
                    }
                }
            }
        }

        // D45: Queue Generate does not keep Tubes; it builds ordinary Shooters only, like it drops Locks.
        [Test]
        public void Generate_DraftWithTube_NoTubeInResult()
        {
            var draft = LevelDraft.FromLevel(DevTube());

            var result = QueueGenerator.Generate(draft, 3, QueueProfile.Mixed, Seed, 50, 2);

            Assert.IsTrue(result.Succeeded, result.Error);
            foreach (var column in result.Columns)
            {
                foreach (var shooter in column)
                {
                    Assert.IsFalse(shooter.IsTube);
                }
            }
        }

        [Test]
        public void Generate_SameSeed_SameQueue()
        {
            var draft = LevelDraft.FromLevel(Level001());

            var first = QueueGenerator.Generate(draft, 4, QueueProfile.Mixed, Seed, 50, 2);
            var second = QueueGenerator.Generate(draft, 4, QueueProfile.Mixed, Seed, 50, 2);

            Assert.IsTrue(first.Succeeded, first.Error);
            Assert.AreEqual(Describe(first), Describe(second));
        }

        [Test]
        public void Generate_DemandNotMultipleOf10_FailsNamingColorAndRemainder()
        {
            var draft = Draft("AAAAAAAAAA", "BBB.......");

            var result = QueueGenerator.Generate(draft, 2, QueueProfile.Mixed, Seed);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("'color2'", result.Error);
            StringAssert.Contains("remainder 3", result.Error);
            StringAssert.DoesNotContain("'color1'", result.Error);
            Assert.AreEqual(0, result.Columns.Count);
        }

        [Test]
        public void Generate_OuterColorHasHigherIndex_ExposedColorComesFirst()
        {
            var draft = Draft(
                "CCCCCCCC",
                "CAAAAAAC",
                "CAAAA..C",
                "CCCCCCCC");

            var result = QueueGenerator.Generate(draft, 2, QueueProfile.FewLarge, Seed);

            Assert.IsTrue(result.Succeeded, result.Error);
            Assert.AreEqual(C, result.Columns[0][0].ColorIndex);
            Assert.AreEqual(20, result.Columns[0][0].Ammo);
            Assert.AreEqual(A, result.Columns[1][0].ColorIndex);
            Assert.AreEqual(10, result.Columns[1][0].Ammo);
        }

        [Test]
        public void Generate_EqualDepth_ChunksInterleavedByPaletteIndexAndDealtRoundRobin()
        {
            var draft = LevelDraft.FromLevel(Level001());

            var result = QueueGenerator.Generate(draft, 3, QueueProfile.ManySmall, Seed);

            Assert.IsTrue(result.Succeeded, result.Error);
            var dealt = Flatten(result.Columns, 3);
            for (var i = 0; i < 6; i++)
            {
                Assert.AreEqual(i % 2, dealt[i].ColorIndex, $"Shooter {i} in deal order.");
            }
        }

        [Test]
        public void Generate_HiddenPercent_NeverInFrontRowAndRoundedDown()
        {
            var draft = LevelDraft.FromLevel(Level001());

            var all = QueueGenerator.Generate(draft, 3, QueueProfile.ManySmall, Seed, 100);
            var half = QueueGenerator.Generate(draft, 3, QueueProfile.ManySmall, Seed, 50);

            Assert.IsTrue(all.Succeeded, all.Error);
            var nonFront = 0;
            var hiddenInHalf = 0;
            for (var c = 0; c < 3; c++)
            {
                Assert.IsFalse(all.Columns[c][0].Hidden, $"Front of column {c}.");
                Assert.IsFalse(half.Columns[c][0].Hidden, $"Front of column {c}.");
                for (var r = 1; r < all.Columns[c].Count; r++)
                {
                    Assert.IsTrue(all.Columns[c][r].Hidden);
                    nonFront++;
                }

                for (var r = 1; r < half.Columns[c].Count; r++)
                {
                    hiddenInHalf += half.Columns[c][r].Hidden ? 1 : 0;
                }
            }

            Assert.AreEqual(nonFront * 50 / 100, hiddenInHalf);
        }

        // D20: every generated link can launch once the queue drains to it.
        [Test]
        public void Generate_Links_AlwaysLaunchableAtSomePoint([Values(1, 7, 99)] int seed)
        {
            var draft = LevelDraft.FromLevel(Level001());

            var result = QueueGenerator.Generate(draft, 4, QueueProfile.ManySmall, seed, 0, 3);

            Assert.IsTrue(result.Succeeded, result.Error);
            QueueTools.SetColumns(draft, result.Columns);
            var build = draft.TryBuild();
            Assert.IsTrue(build.Succeeded, string.Join("\n", build.Problems));
            Assert.AreEqual(3, build.Level.Queue.Links.Count);
            Assert.IsTrue(Drains(build.Level.Queue), "Some group could never launch.");
        }

        [Test]
        public void Generate_MoreLinksThanPairs_Fails()
        {
            var draft = Draft("AAAAAAAAAA");

            var result = QueueGenerator.Generate(draft, 2, QueueProfile.ManySmall, Seed, 0, 5);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("5 were requested", result.Error);
        }

        [Test]
        public void Generate_ColumnCountOutsideLimits_Fails()
        {
            var draft = LevelDraft.FromLevel(Level001());

            var result = QueueGenerator.Generate(draft, QueueLayout.MaxColumnCount + 1, QueueProfile.Mixed, Seed);

            Assert.IsFalse(result.Succeeded);
        }

        private static (int Min, int Max) Bounds(QueueProfile profile)
        {
            switch (profile)
            {
                case QueueProfile.ManySmall:
                    return (QueueGenerator.ManySmallMin, QueueGenerator.ManySmallMax);
                case QueueProfile.FewLarge:
                    return (QueueGenerator.FewLargeMin, QueueGenerator.FewLargeMax);
                default:
                    return (QueueGenerator.MixedMin, QueueGenerator.MixedMax);
            }
        }

        private static List<DraftShooter> Flatten(IReadOnlyList<IReadOnlyList<DraftShooter>> columns, int columnCount)
        {
            var dealt = new List<DraftShooter>();
            for (var row = 0; ; row++)
            {
                var any = false;
                for (var c = 0; c < columnCount; c++)
                {
                    if (row < columns[c].Count)
                    {
                        dealt.Add(columns[c][row]);
                        any = true;
                    }
                }

                if (!any)
                {
                    return dealt;
                }
            }
        }

        private static string Describe(QueueGeneratorResult result)
        {
            var text = new List<string>();
            foreach (var column in result.Columns)
            {
                foreach (var shooter in column)
                {
                    text.Add($"{shooter.ColorIndex}:{shooter.Ammo}:{shooter.Hidden}:{shooter.LinkId}");
                }

                text.Add("|");
            }

            return string.Join(" ", text);
        }

        // Launches any launchable front Shooter or group until the queue is empty or stuck.
        private static bool Drains(QueueLayout queue)
        {
            var front = new int[queue.ColumnCount];
            var launched = new HashSet<(int, int)>();
            var total = queue.Cells.Count;
            while (launched.Count < total)
            {
                var progressed = false;
                for (var c = 0; c < queue.ColumnCount && !progressed; c++)
                {
                    var cell = queue.Get(c, front[c]);
                    if (!cell.HasValue)
                    {
                        continue;
                    }

                    var members = cell.Value.LinkId.HasValue
                        ? queue.Links[cell.Value.LinkId.Value]
                        : (IReadOnlyList<QueueCell>)new[] { cell.Value };
                    if (!QueueRules.IsGroupLaunchable(members, front))
                    {
                        continue;
                    }

                    foreach (var member in members)
                    {
                        launched.Add((member.Column, member.Row));
                        front[member.Column]++;
                    }

                    progressed = true;
                }

                if (!progressed)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
