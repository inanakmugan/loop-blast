using LoopBlast.EditorTools;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The Editor Play start scene rule (Module 31 follow-up): the Menu unless an override, the level list or a test run.</summary>
    public sealed class PlayStartSceneTests
    {
        [Test]
        public void Choose_NothingSetMenuExists_Menu()
        {
            Assert.IsTrue(PlayStartScene.Choose(string.Empty, false, false, true));
        }

        [Test]
        public void Choose_MenuMissing_OpenScene()
        {
            Assert.IsFalse(PlayStartScene.Choose(string.Empty, false, false, false));
        }

        [Test]
        public void Choose_PlayLevelOverride_OpenScene()
        {
            Assert.IsFalse(PlayStartScene.Choose("level_010", false, false, true));
        }

        [TestCase(null)]
        [TestCase("   ")]
        public void Choose_BlankOverride_CountsAsNone(string levelOverride)
        {
            Assert.IsTrue(PlayStartScene.Choose(levelOverride, false, false, true));
        }

        [Test]
        public void Choose_StartWithLevelList_OpenScene()
        {
            Assert.IsFalse(PlayStartScene.Choose(string.Empty, true, false, true));
        }

        [Test]
        public void Choose_TestRunScene_OpenScene()
        {
            Assert.IsFalse(PlayStartScene.Choose(string.Empty, false, true, true));
        }

        [Test]
        public void ContainsTestRunner_ControllerAmongRoots_True()
        {
            Assert.IsTrue(PlayStartScene.ContainsTestRunner(new[] { "Main Camera", PlayStartScene.TestRunnerObjectName }));
        }

        [Test]
        public void ContainsTestRunner_OrdinaryScene_False()
        {
            Assert.IsFalse(PlayStartScene.ContainsTestRunner(new[] { "Main Camera", "GameBootstrap", "code-based tests runner" }));
        }
    }
}
