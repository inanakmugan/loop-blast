using LoopBlast.EditorTools.Art;
using LoopBlast.Meta;
using NUnit.Framework;
using TMPro;
using UnityEditor;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 follow-up (D82): every letter the name rules keep from a Turkish name is in the character tables of both
    /// fonts names are drawn in: the display font (built from Loop Blast Display, Lilita One with the Turkish letters
    /// added) and the UI font of the cream text (Fredoka Bold, patched the same way). The fonts draw them themselves: no
    /// fallback font is attached. Second follow-up: both builds require printable ASCII and letters only, so the display
    /// font packs into its 1024 atlas. Needs Build Display Font and Build Gameplay Sprites. Unity only; not in the CI list.
    /// </summary>
    public sealed class NameFontCharacterTests
    {
        private const string DisplaySource = "Assets/Fonts/LoopBlastDisplay-Regular.ttf";

        // Latin-1's symbols and punctuation (U+00A0 to U+00BF) and the two signs among its letters, none of them built.
        private const int LatinSymbolsFirst = 0x00A0;
        private const int LatinSymbolsLast = 0x00BF;
        private const int MultiplicationSign = 0x00D7;
        private const int DivisionSign = 0x00F7;

        // The required sets: 95 printable ASCII characters and 77 letters (62 Latin-1, 10 Extended-A, 5 Turkish).
        private const int NameLetterCount = 77;
        private const int RequiredCount = 172;

        private static TMP_FontAsset Load(string path)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            Assert.IsNotNull(font, path + " (run Loop Blast > Art > Build Display Font and Build Gameplay Sprites)");
            return font;
        }

        // The name rules keep every Turkish letter, upper and lower case, so each one must be drawable.
        [Test]
        public void TurkishAlphabet_KeptByTheNameRules()
        {
            foreach (var letter in NameCharacters.TurkishAlphabet)
            {
                Assert.AreEqual(letter.ToString(), PlayerName.Clean(letter.ToString(), MetaConfig.Default.PlayerNameMaxLength), $"U+{(int)letter:X4}");
            }
        }

        // Both font builds require every Turkish letter (ASCII, Latin-1 letters and the patched Extended-A ones).
        [Test]
        public void TurkishAlphabet_RequiredByBothBuilds()
        {
            var display = RequiredCharacters(NameCharacters.DisplayFont());
            var ui = RequiredCharacters(NameCharacters.UiFont());
            foreach (var letter in NameCharacters.TurkishAlphabet)
            {
                StringAssert.Contains(letter.ToString(), display, $"display font U+{(int)letter:X4}");
                StringAssert.Contains(letter.ToString(), ui, $"UI font U+{(int)letter:X4}");
            }
        }

        // Second follow-up: printable ASCII and letters only: the Latin-1 letters (U+00C0 to U+00FF without the
        // multiplication and division signs), the ten Extended-A letters and the five Turkish ones.
        [Test]
        public void RequiredSets_AsciiAndLettersOnly()
        {
            foreach (var set in new[] { NameCharacters.DisplayFont(), NameCharacters.UiFont() })
            {
                Assert.AreEqual(NameLetterCount, set.Length);
                Assert.AreEqual(RequiredCount, RequiredCharacters(set).Length);
                foreach (var c in set)
                {
                    Assert.IsTrue(char.IsLetter(c), $"U+{(int)c:X4} is a letter");
                    Assert.IsFalse(c >= LatinSymbolsFirst && c <= LatinSymbolsLast, $"U+{(int)c:X4}: no Latin-1 symbol or punctuation");
                    Assert.AreNotEqual(MultiplicationSign, (int)c);
                    Assert.AreNotEqual(DivisionSign, (int)c);
                }

                StringAssert.Contains(NameCharacters.TurkishPatch, set);
                StringAssert.Contains(NameCharacters.SourceExtendedA, set);
            }
        }

        // Every required character is in the built asset's own table (the build refuses to finish otherwise).
        [TestCase(BuildDisplayFont.FontPath)]
        [TestCase(BuildGameplaySprites.UiFontPath)]
        public void FontAsset_HoldsEveryRequiredCharacter(string path)
        {
            var font = Load(path);
            foreach (var c in RequiredCharacters(NameCharacters.DisplayFont()))
            {
                Assert.IsTrue(font.HasCharacter(c, false, false), $"{path} lacks U+{(int)c:X4}");
            }
        }

        [TestCase(BuildDisplayFont.FontPath)]
        [TestCase(BuildGameplaySprites.UiFontPath)]
        public void FontAsset_HoldsTheTurkishAlphabet_InItsOwnTable(string path)
        {
            var font = Load(path);
            foreach (var letter in NameCharacters.TurkishAlphabet)
            {
                Assert.IsTrue(font.HasCharacter(letter, false, false), $"{path} lacks U+{(int)letter:X4} '{letter}'");
            }
        }

        // The fonts draw every name character themselves; the LiberationSans name fallback is gone.
        [TestCase(BuildDisplayFont.FontPath)]
        [TestCase(BuildGameplaySprites.UiFontPath)]
        public void FontAsset_NoFallbackFont(string path)
        {
            var table = Load(path).fallbackFontAssetTable;
            Assert.IsTrue(table == null || table.Count == 0, $"{path} has {table?.Count} fallback fonts");
        }

        // The display font is built from Loop Blast Display, keeping the Lilita One asset's name so no reference changes.
        [Test]
        public void DisplayFont_BuiltFromLoopBlastDisplay()
        {
            Assert.AreEqual(DisplaySource, BuildDisplayFont.SourcePath);
            Assert.AreEqual(AssetDatabase.AssetPathToGUID(DisplaySource), Load(BuildDisplayFont.FontPath).creationSettings.sourceFontFileGUID);
        }

        // The build's full required set: printable ASCII and the name letters.
        private static string RequiredCharacters(string nameLetters)
        {
            var ascii = new System.Text.StringBuilder();
            for (var c = ' '; c <= '~'; c++)
            {
                ascii.Append(c);
            }

            return ascii + nameLetters;
        }
    }
}
