using LoopBlast.EditorTools.LevelEditing;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>Which tool reacts how to a press on the board canvas (Module 11).</summary>
    public sealed class CanvasPressTests
    {
        [TestCase(BoardTool.Pencil)]
        [TestCase(BoardTool.Eraser)]
        [TestCase(BoardTool.Fill)]
        [TestCase(BoardTool.Rectangle)]
        [TestCase(BoardTool.Element)]
        [TestCase(BoardTool.Select)]
        public void Decide_AnyToolOnElementOutsideSelection_SelectsAndMoves(BoardTool tool)
        {
            Assert.AreEqual(CanvasPressAction.SelectElementAndMove, CanvasPress.Decide(tool, CanvasPress.LeftButton, true, false));
        }

        [TestCase(BoardTool.Pencil, false)]
        [TestCase(BoardTool.Eraser, false)]
        [TestCase(BoardTool.Fill, false)]
        [TestCase(BoardTool.Rectangle, true)]
        [TestCase(BoardTool.Element, false)]
        [TestCase(BoardTool.Element, true)]
        [TestCase(BoardTool.Select, false)]
        [TestCase(BoardTool.Select, true)]
        public void Decide_AnyToolInsideSelection_MovesSelection(BoardTool tool, bool isOnElement)
        {
            Assert.AreEqual(CanvasPressAction.MoveSelection, CanvasPress.Decide(tool, CanvasPress.LeftButton, isOnElement, true));
        }

        [TestCase(BoardTool.Pencil)]
        [TestCase(BoardTool.Eraser)]
        [TestCase(BoardTool.Rectangle)]
        public void Decide_StrokeToolOnFreeCellOutsideSelection_Stroke(BoardTool tool)
        {
            Assert.AreEqual(CanvasPressAction.Stroke, CanvasPress.Decide(tool, CanvasPress.LeftButton, false, false));
        }

        [Test]
        public void Decide_FillOnFreeCell_Fill()
        {
            Assert.AreEqual(CanvasPressAction.Fill, CanvasPress.Decide(BoardTool.Fill, CanvasPress.LeftButton, false, false));
        }

        [Test]
        public void Decide_ElementToolOnFreeCell_CreatesElement()
        {
            Assert.AreEqual(CanvasPressAction.CreateElement, CanvasPress.Decide(BoardTool.Element, CanvasPress.LeftButton, false, false));
        }

        [Test]
        public void Decide_SelectToolOnFreeCellOutsideSelection_RectangleSelect()
        {
            Assert.AreEqual(CanvasPressAction.RectangleSelect, CanvasPress.Decide(BoardTool.Select, CanvasPress.LeftButton, false, false));
        }

        [TestCase(BoardTool.Select, true)]
        [TestCase(BoardTool.Pencil, true)]
        [TestCase(BoardTool.Element, false)]
        public void Decide_RightButton_AlwaysErases(BoardTool tool, bool isOnElement)
        {
            Assert.AreEqual(CanvasPressAction.Stroke, CanvasPress.Decide(tool, CanvasPress.RightButton, isOnElement, false));
        }

        [Test]
        public void Decide_MiddleButton_None()
        {
            const int middleButton = 2;
            Assert.AreEqual(CanvasPressAction.None, CanvasPress.Decide(BoardTool.Pencil, middleButton, false, false));
        }
    }
}
