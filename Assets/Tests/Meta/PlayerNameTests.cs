using System;
using LoopBlast.Meta;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 (D82): the player name rules. Trimmed; 1 to 12 characters; letters of any script, digits and single
    /// spaces only, anything else removed; an empty or cancelled answer keeps the old name.
    /// </summary>
    public sealed class PlayerNameTests
    {
        private const int Max = 12;

        [TestCase("  Ada  ", "Ada")]
        [TestCase("\tAda\n", "Ada")]
        [TestCase("Ada   Lovelace", "Ada Lovelace")]
        [TestCase("Ada \t Byron", "Ada Byron")]
        public void Clean_TrimsAndKeepsSingleSpaces(string raw, string expected)
        {
            Assert.AreEqual(expected, PlayerName.Clean(raw, Max));
        }

        [TestCase("Ada!", "Ada")]
        [TestCase("<b>Ada</b>", "bAdab")]
        [TestCase("Ada_Lovelace-1", "AdaLovelace1")]
        [TestCase("R2-D2", "R2D2")]
        [TestCase("Ada\U0001F600", "Ada")]
        [TestCase("Ada ❤️", "Ada")]
        [TestCase("a - b", "a b")]
        public void Clean_RemovesEverythingButLettersDigitsAndSpaces(string raw, string expected)
        {
            Assert.AreEqual(expected, PlayerName.Clean(raw, Max));
        }

        [Test]
        public void Clean_LongName_CutToTwelveCharacters()
        {
            Assert.AreEqual("Abcdefghijkl", PlayerName.Clean("Abcdefghijklmnop", Max));
            Assert.AreEqual(Max, PlayerName.LengthOf(PlayerName.Clean("Abcdefghijklmnop", Max)));
        }

        // A cut that ends on a space drops it, so the name never ends with a space.
        [Test]
        public void Clean_CutOnASpace_TrimmedAgain()
        {
            Assert.AreEqual("Abcdefghijk", PlayerName.Clean("Abcdefghijk lmno", Max));
        }

        // Other scripts are letters too (D82); the display and UI fonts carry the Turkish letters themselves.
        [TestCase("İnan Şeyma", "İnan Şeyma")]
        [TestCase("Güneş Çağrı", "Güneş Çağrı")]
        [TestCase("Иван", "Иван")]
        [TestCase("Ελένη", "Ελένη")]
        [TestCase("محمد", "محمد")]
        [TestCase("さくら", "さくら")]
        [TestCase("李小龙", "李小龙")]
        [TestCase("Zoë", "Zoë")]
        public void Clean_OtherScripts_Kept(string raw, string expected)
        {
            Assert.AreEqual(expected, PlayerName.Clean(raw, Max));
        }

        // Combining marks after a letter stay (Devanagari vowel signs, a decomposed accent), and a letter with its marks
        // counts as one character.
        [Test]
        public void Clean_CombiningMarks_KeptWithTheirLetter_CountedOnce()
        {
            Assert.AreEqual("नमस्ते", PlayerName.Clean("नमस्ते", Max));
            var decomposed = "Zoë";
            Assert.AreEqual(decomposed, PlayerName.Clean(decomposed, Max));
            Assert.AreEqual(3, PlayerName.LengthOf(decomposed));
            Assert.AreEqual("e", PlayerName.Clean("̈e", Max), "a mark with no letter before it is removed");
        }

        // A letter outside the Basic Multilingual Plane (a surrogate pair) is one character and is kept whole.
        [Test]
        public void Clean_SurrogatePairLetter_KeptWholeCountedOnce()
        {
            var name = "\U00020000\U00020001";
            Assert.AreEqual(name, PlayerName.Clean(name, Max));
            Assert.AreEqual(2, PlayerName.LengthOf(name));
            Assert.AreEqual("\U00020000", PlayerName.Clean(name, 1));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        [TestCase("!?*")]
        public void Clean_NothingUsable_Empty(string raw)
        {
            Assert.AreEqual(string.Empty, PlayerName.Clean(raw, Max));
        }

        [Test]
        public void Apply_Cancelled_KeepsTheOldName()
        {
            Assert.AreEqual("Ada", PlayerName.Apply("Ada", null, Max));
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase("***")]
        public void Apply_EmptyOrNothingUsable_KeepsTheOldName(string answer)
        {
            Assert.AreEqual("Ada", PlayerName.Apply("Ada", answer, Max));
        }

        [Test]
        public void Apply_Answer_TheCleanedAnswer()
        {
            Assert.AreEqual("Grace Hopper", PlayerName.Apply("Ada", "  Grace   Hopper! ", Max));
        }

        [Test]
        public void OrDefault_SavedNameCleanedOrTheDefault()
        {
            Assert.AreEqual("Ada", PlayerName.OrDefault(" Ada# ", "Player", Max));
            Assert.AreEqual("Player", PlayerName.OrDefault("", "Player", Max));
            Assert.AreEqual("Player", PlayerName.OrDefault(null, "Player", Max));
        }

        [Test]
        public void IsValid_OnlyCleanNames()
        {
            Assert.IsTrue(PlayerName.IsValid("Player", Max));
            Assert.IsFalse(PlayerName.IsValid(" Player", Max));
            Assert.IsFalse(PlayerName.IsValid("Player!", Max));
            Assert.IsFalse(PlayerName.IsValid("", Max));
            Assert.IsFalse(PlayerName.IsValid("Abcdefghijklm", Max));
        }

        [Test]
        public void Clean_MaxLengthBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => PlayerName.Clean("Ada", 0));
        }

        // MetaConfig's defaults: "Player", 12 characters; a default name that is not clean is refused.
        [Test]
        public void MetaConfig_DefaultsAndRefusals()
        {
            Assert.AreEqual("Player", MetaConfig.Default.DefaultPlayerName);
            Assert.AreEqual(12, MetaConfig.Default.PlayerNameMaxLength);
            Assert.Throws<ArgumentException>(() => new MetaConfig(defaultPlayerName: " Player"));
            Assert.Throws<ArgumentException>(() => new MetaConfig(defaultPlayerName: "Player", playerNameMaxLength: 3));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MetaConfig(playerNameMaxLength: 0));
        }

        // ---- Module 47 third follow-up: the typing rule of the in-game name dialog ----

        private const int CombiningDiaeresis = 0x0308;
        private const int CjkExtensionBFirst = 0x20000;
        private const int GrinningFace = 0x1F600;

        private static string Code(int codePoint) => char.ConvertFromUtf32(codePoint);

        private static string Typed(string text, string piece)
        {
            PlayerName.TryAppend(text, piece, Max, out var result);
            return result;
        }

        [TestCase("A")]
        [TestCase("z")]
        [TestCase("7")]
        [TestCase("Ş")]
        [TestCase("ğ")]
        [TestCase("İ")]
        [TestCase("Ж")]
        [TestCase("さ")]
        public void TryAppend_LetterOrDigit_Accepted(string piece)
        {
            Assert.IsTrue(PlayerName.TryAppend("Ada", piece, Max, out var result));
            Assert.AreEqual("Ada" + piece, result);
        }

        [TestCase("!")]
        [TestCase("_")]
        [TestCase("-")]
        [TestCase(".")]
        [TestCase("<")]
        [TestCase("\t")]
        [TestCase("\n")]
        [TestCase("\b")]
        public void TryAppend_SymbolPunctuationOrControl_Refused(string piece)
        {
            Assert.IsFalse(PlayerName.TryAppend("Ada", piece, Max, out var result));
            Assert.AreEqual("Ada", result, "unchanged");
        }

        [Test]
        public void TryAppend_Emoji_Refused()
        {
            Assert.IsFalse(PlayerName.TryAppend("Ada", Code(GrinningFace), Max, out _));
        }

        [Test]
        public void TryAppend_Spaces_NoLeadingNoDouble()
        {
            Assert.IsFalse(PlayerName.TryAppend(string.Empty, " ", Max, out _), "no leading space");
            Assert.AreEqual("Ada ", Typed("Ada", " "));
            Assert.IsFalse(PlayerName.TryAppend("Ada ", " ", Max, out _), "no double space");
        }

        [Test]
        public void TryAppend_TwelveCharacters_TheThirteenthRefused()
        {
            Assert.IsTrue(PlayerName.TryAppend("Abcdefghijk", "l", Max, out var twelve));
            Assert.IsFalse(PlayerName.TryAppend(twelve, "m", Max, out _));
            Assert.IsFalse(PlayerName.TryAppend(twelve, " ", Max, out _), "a space at the limit too");
        }

        // A combining mark joins the letter before it: accepted even at 12, refused at the start or after a space.
        [Test]
        public void TryAppend_CombiningMark_AfterALetterOnly()
        {
            var mark = Code(CombiningDiaeresis);
            Assert.IsTrue(PlayerName.TryAppend("Abcdefghijke", mark, Max, out var marked), "at the limit");
            Assert.AreEqual(Max, PlayerName.LengthOf(marked));
            Assert.IsFalse(PlayerName.TryAppend(string.Empty, mark, Max, out _), "at the start");
            Assert.IsFalse(PlayerName.TryAppend("Ada ", mark, Max, out _), "after a space");
        }

        // A letter outside the Basic Multilingual Plane is one piece (a surrogate pair) and one character.
        [Test]
        public void TryAppend_SurrogatePairLetter_OneCharacter()
        {
            var letter = Code(CjkExtensionBFirst);
            Assert.IsTrue(PlayerName.TryAppend("Ada", letter, Max, out var result));
            Assert.AreEqual(4, PlayerName.LengthOf(result));
            Assert.IsFalse(PlayerName.TryAppend("Ada", letter.Substring(0, 1), Max, out _), "half a pair is refused");
        }

        // Text built only by the typing rule is a clean name once a trailing space is trimmed.
        [Test]
        public void TryAppend_TypedText_CleanAfterTrim()
        {
            var text = string.Empty;
            foreach (var c in " Ada!  Ş  2")
            {
                text = Typed(text, c.ToString());
            }

            Assert.AreEqual("Ada Ş 2", text);
            Assert.IsTrue(PlayerName.IsValid(text.Trim(), Max));
        }

        [Test]
        public void RemoveLast_OneTextElement()
        {
            Assert.AreEqual("Ad", PlayerName.RemoveLast("Ada"));
            Assert.AreEqual("Ada", PlayerName.RemoveLast("Ada" + Code(CjkExtensionBFirst)), "a surrogate pair in one step");
            Assert.AreEqual("Zo", PlayerName.RemoveLast("Zoe" + Code(CombiningDiaeresis)), "a letter with its mark in one step");
            Assert.AreEqual(string.Empty, PlayerName.RemoveLast("A"));
            Assert.AreEqual(string.Empty, PlayerName.RemoveLast(string.Empty));
            Assert.AreEqual(string.Empty, PlayerName.RemoveLast(null));
        }
    }
}
