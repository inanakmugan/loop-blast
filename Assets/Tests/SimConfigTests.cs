using LoopBlast.Runtime;
using NUnit.Framework;
using UnityEngine;

namespace LoopBlast.Tests
{
    /// <summary>The Runtime SimConfig asset's own field, MaxStepsPerFrame (D64, Module 30).</summary>
    public sealed class SimConfigTests
    {
        private SimConfig config;

        [SetUp]
        public void SetUp() => config = ScriptableObject.CreateInstance<SimConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(config);

        // D64: today's 4 is the default, and it is valid.
        [Test]
        public void MaxStepsPerFrame_Default_FourAndValid()
        {
            Assert.AreEqual(4, config.MaxStepsPerFrame);
            Assert.AreEqual(SimConfig.DefaultMaxStepsPerFrame, config.MaxStepsPerFrame);
            CollectionAssert.IsEmpty(config.Validate());
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void Validate_MaxStepsPerFrameBelowOne_ReportsIt(int value)
        {
            JsonUtility.FromJsonOverwrite("{\"maxStepsPerFrame\":" + value + "}", config);

            var errors = config.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("maxStepsPerFrame", errors[0]);
        }
    }
}
