using System;
using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    public sealed class ValidationErrorTests
    {
        [Test]
        public void Constructor_NullCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ValidationError(null, "Message"));
        }

        [Test]
        public void Constructor_EmptyCode_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ValidationError("", "Message"));
        }

        [Test]
        public void Constructor_NullMessage_Throws()
        {
            Assert.Throws<ArgumentException>(() => new ValidationError(LevelValidator.EmptyBoard, null));
        }

        [Test]
        public void ToString_CodeAndMessage_FormatsAsCodeColonMessage()
        {
            var error = new ValidationError(LevelValidator.EmptyBoard, "Board 6x10 has no cubes.");

            var text = error.ToString();

            Assert.AreEqual("EmptyBoard: Board 6x10 has no cubes.", text);
        }
    }
}
