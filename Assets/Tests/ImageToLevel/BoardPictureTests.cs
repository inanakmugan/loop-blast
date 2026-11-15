using System;
using System.Collections.Generic;
using LoopBlast.ImageToLevel;
using NUnit.Framework;
using static LoopBlast.Tests.ImageToLevel.ImageToLevelTestSupport;

namespace LoopBlast.Tests.ImageToLevel
{
    public sealed class BoardPictureTests
    {
        [Test]
        public void Render_CellsGapsAndBackground()
        {
            var board = new CubeBoard(Grid("0."), new List<NamedColor> { new NamedColor("red", 'R', "#FF0000") });

            var picture = BoardPicture.Render(board, 4, 1, "#3B3F6B");

            Assert.AreEqual((8, 4), (picture.Width, picture.Height));
            Assert.AreEqual(255, picture.R(1, 1));
            Assert.AreEqual(0x3B, picture.R(3, 1), "gap column");
            Assert.AreEqual(0x3B, picture.R(5, 1), "empty cell");
            Assert.AreEqual(255, picture.A(5, 1));
        }

        [Test]
        public void Render_GapNotSmallerThanCell_Throws()
        {
            var board = new CubeBoard(Grid("0"), new List<NamedColor> { Master[0] });
            Assert.Throws<ArgumentOutOfRangeException>(() => BoardPicture.Render(board, 2, 2, "#000000"));
        }
    }
}
