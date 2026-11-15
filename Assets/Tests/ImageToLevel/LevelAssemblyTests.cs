using System;
using System.Collections.Generic;
using LoopBlast.Core;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class LevelAssemblyTests
    {
        [TestCase("rocket_white_body.png", "img_rocket_white_body")]
        [TestCase(@"C:\pics\My Cat 2.JPG", "img_my_cat_2")]
        [TestCase("folder/Été.jpeg", "img__t_")]
        public void LevelId_FromFileName(string file, string expected)
        {
            Assert.AreEqual(expected, LevelAssembly.LevelId(file));
        }

        [TestCase("rocket_white_body.png", "Rocket White Body")]
        [TestCase("sail-boat.jpg", "Sail Boat")]
        public void LevelName_FromFileName(string file, string expected)
        {
            Assert.AreEqual(expected, LevelAssembly.LevelName(file));
        }

        [Test]
        public void BuildBoard_UnusedColour_IsDropped()
        {
            var colors = new List<NamedColor> { Master[0], Master[1], Master[2] };

            var board = LevelAssembly.BuildBoard(Grid("00", "22"), colors);

            Assert.AreEqual(2, board.Palette.Count);
            Assert.AreEqual("yellow", board.Palette[1].Name);
            Assert.AreEqual(1, board[0, 1]);
        }

        [Test]
        public void ToLevelData_RoundRobinQueue_Validates()
        {
            var board = LevelAssembly.BuildBoard(Grid("0000011111", "0000011111"), new List<NamedColor> { Master[0], Master[7] });
            var request = new QueueRequest("img_test", "Test", QueueProfile.Mixed, 1, 2, 5, 5);

            var level = new RoundRobinQueueBuilder().Build(board, request).Level;

            Assert.AreEqual(string.Empty, LevelAssembly.ValidationCodes(level));
            Assert.AreEqual("img_test", level.Id);
            Assert.AreEqual(2, level.Queue.Cells.Count);
        }

        [Test]
        public void ValidationCodes_AmmoMismatch_Listed()
        {
            var board = LevelAssembly.BuildBoard(Grid("0000000000", "0000000000"), new List<NamedColor> { Master[0] });
            var request = new QueueRequest("img_test", "Test", QueueProfile.Mixed, 1, 1, 5, 5);

            var level = new BrokenQueueBuilder(true).Build(board, request).Level;

            StringAssert.Contains(LevelValidator.AmmoMismatch, LevelAssembly.ValidationCodes(level));
        }

        [Test]
        public void CubeBoard_IndexOutsidePalette_Throws()
        {
            Assert.Throws<ArgumentException>(() => new CubeBoard(Grid("01"), new List<NamedColor> { Master[0] }));
        }

        [Test]
        public void CubeBoard_Counts()
        {
            var board = new CubeBoard(Grid("0.1", "000"), new List<NamedColor> { Master[0], Master[1] });
            Assert.AreEqual(5, board.CubeCount);
            Assert.AreEqual(4, board.CountOf(0));
        }
    }
}
