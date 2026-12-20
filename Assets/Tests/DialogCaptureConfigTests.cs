using LoopBlast.EditorTools.Capture;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>Module 51: the portfolio values of the capture config.</summary>
    public sealed class DialogCaptureConfigTests
    {
        private DialogCaptureConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<DialogCaptureConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        [Test]
        public void Defaults_AreValidAndTheChosenMoments()
        {
            Assert.IsEmpty(config.Validate());
            Assert.AreEqual(39, config.PortfolioLevel);
            Assert.AreEqual(97472, config.PortfolioPolicySeed);
            Assert.AreEqual(3, config.PortfolioPolicyPercent);
            Assert.AreEqual(705, config.LevelShotTick);
            Assert.AreEqual(50, config.FinaleShotTicks);
            Assert.AreEqual(480, config.SuperBotUseTick);
            Assert.AreEqual(1, config.SuperBotColor);
            Assert.AreEqual(1f, config.SuperBotShotSeconds);
            Assert.AreEqual(39, config.MapScrollLevel);
        }

        [TestCase("portfolioLevel", 0)]
        [TestCase("portfolioPolicyPercent", 0)]
        [TestCase("portfolioPolicyPercent", 101)]
        [TestCase("levelShotTick", 0)]
        [TestCase("finaleShotTicks", 0)]
        [TestCase("superBotUseTick", 0)]
        [TestCase("superBotColor", -1)]
        [TestCase("mapScrollLevel", 0)]
        public void Validate_ValueOutOfRange_NamesTheField(string field, int value)
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty(field).intValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var errors = config.Validate();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains(field, errors[0]);
        }

        [Test]
        public void Validate_ShotSecondsZero_NamesTheField()
        {
            var serialized = new SerializedObject(config);
            serialized.FindProperty("superBotShotSeconds").floatValue = 0f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            var errors = config.Validate();
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("superBotShotSeconds", errors[0]);
        }
    }
}
