using System.Collections.Generic;
using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class RuntimeLevelCatalogTests
    {
        [Test]
        public void Order_LevelNames_SortsByNumberNotText()
        {
            var ordered = RuntimeLevelCatalog.Order(new[] { "level_010", "level_002", "level_100", "level_001" });

            CollectionAssert.AreEqual(new[] { "level_001", "level_002", "level_010", "level_100" }, ordered);
        }

        [Test]
        public void Order_DifferentDigitCounts_SortsByValue()
        {
            var ordered = RuntimeLevelCatalog.Order(new[] { "level_10", "level_9", "level_0100" });

            CollectionAssert.AreEqual(new[] { "level_9", "level_10", "level_0100" }, ordered);
        }

        [Test]
        public void Order_DevNames_AfterLevelNamesAlphabetically()
        {
            var ordered = RuntimeLevelCatalog.Order(new[] { "dev_lose", "level_002", "dev_keys", "level_001" });

            CollectionAssert.AreEqual(new[] { "level_001", "level_002", "dev_keys", "dev_lose" }, ordered);
        }

        [Test]
        public void Order_OtherNames_LastAlphabetically()
        {
            var ordered = RuntimeLevelCatalog.Order(new[] { "zeta", "dev_a", "alpha", "level_001", "level_abc" });

            // level_abc has no number, so it is not a numbered level.
            CollectionAssert.AreEqual(new[] { "level_001", "dev_a", "alpha", "level_abc", "zeta" }, ordered);
        }

        [Test]
        public void Order_EqualNumbers_StableRegardlessOfInputOrder()
        {
            var forward = RuntimeLevelCatalog.Order(new[] { "level_2", "level_002", "level_02" });
            var backward = RuntimeLevelCatalog.Order(new[] { "level_02", "level_002", "level_2" });

            CollectionAssert.AreEqual(new[] { "level_002", "level_02", "level_2" }, forward);
            CollectionAssert.AreEqual(forward, backward);
        }

        [Test]
        public void Order_Empty_ReturnsEmpty()
        {
            CollectionAssert.IsEmpty(RuntimeLevelCatalog.Order(new string[0]));
        }

        [Test]
        public void List_ResourcesLevels_FindsShippedAndDevLevelsInOrder()
        {
            var levels = new List<string>(RuntimeLevelCatalog.List());

            CollectionAssert.Contains(levels, "level_001");
            CollectionAssert.Contains(levels, "dev_keys");
            Assert.Less(levels.IndexOf("level_001"), levels.IndexOf("dev_keys"));
        }
    }
}
