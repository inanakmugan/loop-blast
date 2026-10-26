using System;
using System.IO;
using System.Linq;
using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class MasterPaletteTests
    {
        private const string TwoColors =
            "{ \"colors\": [ { \"name\": \"red\", \"symbol\": \"R\", \"hex\": \"#E53935\" }, { \"name\": \"blue\", \"symbol\": \"B\", \"hex\": \"#1E88E5\" } ] }";

        [Test]
        public void Parse_ValidJson_ColorsInFileOrder()
        {
            var result = MasterPalette.Parse(TwoColors);

            Assert.IsTrue(result.Succeeded, result.Error);
            Assert.AreEqual(2, result.Colors.Count);
            Assert.AreEqual(("red", 'R', "#E53935"), (result.Colors[0].Name, result.Colors[0].Symbol, result.Colors[0].Hex));
            Assert.AreEqual(("blue", 'B', "#1E88E5"), (result.Colors[1].Name, result.Colors[1].Symbol, result.Colors[1].Hex));
        }

        [TestCase("{ \"colors\": [ { \"name\": ")]
        [TestCase("not json at all")]
        [TestCase("")]
        [TestCase("{}")]
        public void Parse_MalformedOrNoColorsArray_ErrorWithoutThrowing(string json)
        {
            var result = MasterPalette.Parse(json);

            Assert.IsFalse(result.Succeeded);
            Assert.IsNotEmpty(result.Error);
            Assert.AreEqual(0, result.Colors.Count);
        }

        [Test]
        public void Parse_DuplicateSymbol_ErrorNamesTheSymbol()
        {
            var json = "{ \"colors\": [ { \"name\": \"red\", \"symbol\": \"R\", \"hex\": \"#E53935\" }, { \"name\": \"rose\", \"symbol\": \"R\", \"hex\": \"#F06292\" } ] }";

            var result = MasterPalette.Parse(json);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("symbol 'R'", result.Error);
            StringAssert.Contains("rose", result.Error);
        }

        [Test]
        public void Parse_DuplicateHexInOtherCase_Error()
        {
            var json = "{ \"colors\": [ { \"name\": \"red\", \"symbol\": \"R\", \"hex\": \"#E53935\" }, { \"name\": \"red2\", \"symbol\": \"Q\", \"hex\": \"#e53935\" } ] }";

            var result = MasterPalette.Parse(json);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains("red2", result.Error);
        }

        [TestCase("\"name\": \"red\", \"symbol\": \"R\", \"hex\": \"E53935\"")]
        [TestCase("\"name\": \"red\", \"symbol\": \"RR\", \"hex\": \"#E53935\"")]
        [TestCase("\"name\": \"red\", \"symbol\": \".\", \"hex\": \"#E53935\"")]
        [TestCase("\"name\": \"\", \"symbol\": \"R\", \"hex\": \"#E53935\"")]
        public void Parse_EntryBreakingPaletteRules_Error(string entry)
        {
            var result = MasterPalette.Parse("{ \"colors\": [ { " + entry + " } ] }");

            Assert.IsFalse(result.Succeeded);
        }

        [Test]
        public void Load_MissingFile_ErrorNamingThePath()
        {
            var path = Path.Combine(Path.GetTempPath(), "LoopBlastTests", Guid.NewGuid().ToString("N"), "MasterPalette.json");

            var result = MasterPalette.Load(path);

            Assert.IsFalse(result.Succeeded);
            StringAssert.Contains(path, result.Error);
            Assert.AreEqual(0, result.Colors.Count);
        }

        [Test]
        public void Load_ShippedFile_SixteenColorsInTheAgreedOrder()
        {
            var result = MasterPalette.Load(MasterPalette.DefaultPath);

            Assert.IsTrue(result.Succeeded, result.Error);
            CollectionAssert.AreEqual(
                new[] { "red", "orange", "yellow", "lime", "green", "teal", "cyan", "blue", "navy", "purple", "pink", "brown", "beige", "white", "grey", "black" },
                result.Colors.Select(c => c.Name).ToArray());
            Assert.AreEqual("ROYLGTCBNVPDEWSK", new string(result.Colors.Select(c => c.Symbol).ToArray()));
        }

        [Test]
        public void Starter_ShippedFile_PinkThenCyan()
        {
            var starter = MasterPalette.Starter(MasterPalette.Load(MasterPalette.DefaultPath).Colors);

            Assert.AreEqual(2, starter.Count);
            Assert.AreEqual(("pink", 'P', "#F063B0"), (starter[0].Name, starter[0].Symbol, starter[0].Hex));
            Assert.AreEqual(("cyan", 'C', "#4FD8F0"), (starter[1].Name, starter[1].Symbol, starter[1].Hex));
        }

        [Test]
        public void Starter_CyanMissing_Null()
        {
            Assert.IsNull(MasterPalette.Starter(MasterPalette.Parse(TwoColors).Colors));
        }
    }
}
