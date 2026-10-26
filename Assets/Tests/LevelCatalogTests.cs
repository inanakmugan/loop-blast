using System;
using System.IO;
using LoopBlast.EditorTools;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class LevelCatalogTests
    {
        private string folder;

        [SetUp]
        public void SetUp()
        {
            // Outside Assets, so the Editor never imports these files.
            folder = Path.Combine(Path.GetTempPath(), "LoopBlastTests", nameof(LevelCatalogTests), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(folder))
            {
                Directory.Delete(folder, true);
            }
        }

        [Test]
        public void List_DefaultFolder_ContainsShippedLevels()
        {
            var names = LevelCatalog.List(LevelCatalog.DefaultFolder);

            CollectionAssert.Contains(names, "level_001");
            CollectionAssert.Contains(names, "dev_lose");
        }

        [Test]
        public void List_MetaFiles_AreIgnored()
        {
            Touch("level_001.json");
            Touch("level_001.json.meta");

            var names = LevelCatalog.List(folder);

            CollectionAssert.AreEqual(new[] { "level_001" }, names);
        }

        [Test]
        public void List_NonJsonFiles_AreIgnored()
        {
            Touch("level_001.json");
            Touch("notes.txt");
            Touch("level_002.json.bak");

            var names = LevelCatalog.List(folder);

            CollectionAssert.AreEqual(new[] { "level_001" }, names);
        }

        [Test]
        public void List_MixedNames_SortedOrdinally()
        {
            Touch("level_1.json");
            Touch("a.json");
            Touch("level_010.json");
            Touch("B.json");

            var names = LevelCatalog.List(folder);

            CollectionAssert.AreEqual(new[] { "B", "a", "level_010", "level_1" }, names);
        }

        [Test]
        public void List_MissingFolder_ReturnsEmpty()
        {
            var names = LevelCatalog.List(Path.Combine(folder, "missing"));

            CollectionAssert.IsEmpty(names);
        }

        private void Touch(string fileName) => File.WriteAllText(Path.Combine(folder, fileName), "{}");
    }
}
