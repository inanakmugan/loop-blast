using System;
using LoopBlast.UI;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 47 third follow-up: the name being typed in the "Your name" dialog. It starts from the current name, takes
    /// characters under the typing rule (symbols refused, no leading or double space, 12 at most), judges a surrogate pair
    /// once both halves arrived, deletes one text element per Backspace, filters the mobile keyboard's whole text, and
    /// hands its text to the profile's Rename on Save (an empty field keeps the name; Cancel saves nothing).
    /// </summary>
    public sealed class NameEditPresenterTests
    {
        private const int Max = 12;
        private const int Avatars = 12;
        private const int CombiningDiaeresis = 0x0308;
        private const int CjkExtensionBFirst = 0x20000;

        private static string Code(int codePoint) => char.ConvertFromUtf32(codePoint);

        private static NameEditPresenter Begun(string name)
        {
            var presenter = new NameEditPresenter(Max);
            presenter.Begin(name);
            return presenter;
        }

        private static void TypeAll(NameEditPresenter presenter, string text)
        {
            foreach (var c in text)
            {
                presenter.Type(c);
            }
        }

        [Test]
        public void Begin_StartsFromTheCurrentName()
        {
            Assert.AreEqual("Player", Begun("Player").Text);
        }

        [Test]
        public void Type_LettersKept_SymbolsAndExtraSpacesRefused()
        {
            var presenter = Begun(string.Empty);

            TypeAll(presenter, " İnan!  Şey_ma");

            Assert.AreEqual("İnan Şeyma", presenter.Text);
        }

        [Test]
        public void Type_TwelveAtMost()
        {
            var presenter = Begun(string.Empty);

            TypeAll(presenter, "Abcdefghijklmnop");

            Assert.AreEqual("Abcdefghijkl", presenter.Text);
        }

        [Test]
        public void Type_ReturnsWhetherAccepted_RevisionMovesOnlyThen()
        {
            var presenter = Begun("Ada");
            var revision = presenter.Revision;

            Assert.IsFalse(presenter.Type('#'));
            Assert.AreEqual(revision, presenter.Revision);
            Assert.IsTrue(presenter.Type('m'));
            Assert.Greater(presenter.Revision, revision);
        }

        // A letter outside the Basic Multilingual Plane arrives as two characters; it is judged once both are there.
        [Test]
        public void Type_SurrogatePairInTwoHalves_OneLetter()
        {
            var presenter = Begun("Ada");
            var letter = Code(CjkExtensionBFirst);

            Assert.IsFalse(presenter.Type(letter[0]), "the high half waits");
            Assert.AreEqual("Ada", presenter.Text);
            Assert.IsTrue(presenter.Type(letter[1]));
            Assert.AreEqual("Ada" + letter, presenter.Text);
            Assert.IsFalse(presenter.Type(letter[1]), "a lone low half is dropped");
        }

        [Test]
        public void Backspace_OneTextElement()
        {
            var presenter = Begun("Ada");
            presenter.Type(Code(CjkExtensionBFirst)[0]);
            presenter.Type(Code(CjkExtensionBFirst)[1]);
            presenter.Backspace();
            Assert.AreEqual("Ada", presenter.Text, "the surrogate pair went in one step");

            presenter.Begin("Zoe");
            presenter.Type((char)CombiningDiaeresis);
            presenter.Backspace();
            Assert.AreEqual("Zo", presenter.Text, "the letter and its mark went in one step");

            presenter.Begin(string.Empty);
            Assert.IsFalse(presenter.Backspace(), "nothing to remove");
        }

        // The mobile keyboard hands over its whole text: rebuilt under the same rule.
        [Test]
        public void ReplaceAll_FiltersTheKeyboardsText()
        {
            var presenter = Begun("Player");

            var filtered = presenter.ReplaceAll("  Ada!!  Lovelace and more");

            Assert.AreEqual("Ada Lovelace", filtered);
            Assert.AreEqual(filtered, presenter.Text);
            Assert.AreEqual(string.Empty, presenter.ReplaceAll(null));
        }

        [Test]
        public void Save_ThroughRename_StoresTheTypedName()
        {
            var test = new UiTestSession();
            var profile = new ProfilePresenter(test.Session, Avatars);
            var presenter = Begun(profile.Name);
            for (var i = 0; i < "Player".Length; i++)
            {
                presenter.Backspace();
            }

            TypeAll(presenter, "Ada ");

            Assert.IsTrue(profile.Rename(presenter.Text));
            Assert.AreEqual("Ada", test.Session.Profile.Name, "the trailing space is trimmed on Save");
        }

        [Test]
        public void Save_EmptyField_KeepsTheName()
        {
            var test = new UiTestSession();
            var profile = new ProfilePresenter(test.Session, Avatars);
            var presenter = Begun(profile.Name);
            presenter.ReplaceAll(string.Empty);

            Assert.IsFalse(profile.Rename(presenter.Text));
            Assert.AreEqual("Player", test.Session.Profile.Name);
        }

        // Cancel is simply not calling Rename: typing alone never touches the save.
        [Test]
        public void Cancel_TypingAlone_SavesNothing()
        {
            var test = new UiTestSession();
            var saves = test.Store.SaveCount;
            var presenter = Begun(test.Session.Profile.Name);

            TypeAll(presenter, "Zed");

            Assert.AreEqual(saves, test.Store.SaveCount);
            Assert.AreEqual("Player", test.Session.Profile.Name);
        }

        [Test]
        public void Constructor_MaxBelowOne_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new NameEditPresenter(0));
        }

        [Test]
        public void Labels()
        {
            Assert.AreEqual("Your name", NameEditPresenter.Title);
            Assert.AreEqual("Save", NameEditPresenter.SaveLabel);
            Assert.AreEqual("Cancel", NameEditPresenter.CancelLabel);
        }
    }
}
