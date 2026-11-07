using LoopBlast.Core;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>The element rule table, MECHANICS 3.1 and D21 (Module 10).</summary>
    public sealed class ElementRulesTests
    {
        private static readonly BoardElement PinkHardPixel = new BoardElement(0, ElementType.HardPixel, new ColorId(0), 0, 0, 3, 1, 6);

        // MECHANICS 3.1: a Hard Pixel blocks every ray like a Cube.
        [Test]
        public void BlocksRay_HardPixel_True()
        {
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.HardPixel));
        }

        // MECHANICS 3.1: accepts only its own Color.
        [Test]
        public void Accepts_HardPixel_OwnColorOnly()
        {
            Assert.IsTrue(ElementRules.Accepts(PinkHardPixel, new ColorId(0)));
            Assert.IsFalse(ElementRules.Accepts(PinkHardPixel, new ColorId(1)));
        }

        // D21: Hit Demand N, independent of the Cells covered.
        [Test]
        public void HitDemand_HardPixel_IsHitCount()
        {
            Assert.AreEqual(6, ElementRules.HitDemand(PinkHardPixel));
        }

        private static readonly BoardElement AKey = new BoardElement(1, ElementType.Key, null, 2, 2, 1, 1, 0);

        // D35: a Key blocks every ray, accepts no Color, Hit Demand 0.
        [Test]
        public void BlocksRay_Key_True()
        {
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Key));
        }

        [TestCase(0)]
        [TestCase(1)]
        public void Accepts_Key_NoColor(int color)
        {
            Assert.IsFalse(ElementRules.Accepts(AKey, new ColorId(color)));
        }

        [Test]
        public void HitDemand_Key_Zero()
        {
            Assert.AreEqual(0, ElementRules.HitDemand(AKey));
            Assert.IsNull(AKey.Color);
        }

        [Test]
        public void HasColorAndStoredHitCount_HardPixelYesKeyNo()
        {
            Assert.IsTrue(ElementRules.HasColor(ElementType.HardPixel));
            Assert.IsTrue(ElementRules.HasStoredHitCount(ElementType.HardPixel));
            Assert.IsFalse(ElementRules.HasColor(ElementType.Key));
            Assert.IsFalse(ElementRules.HasStoredHitCount(ElementType.Key));
        }

        // A horizontal Door of 10 Cells with 20 hits, housed at the left end; and the same at the right end.
        private static readonly BoardElement LeftHousedDoor = new BoardElement(2, ElementType.Door, new ColorId(1), 0, 4, 10, 1, 20, true);
        private static readonly BoardElement RightHousedDoor = new BoardElement(3, ElementType.Door, new ColorId(1), 0, 4, 10, 1, 20, false);

        // D37: a Door blocks every ray, accepts its own Color, Hit Demand = hit count (not its length, D31).
        [Test]
        public void Rules_Door_BlocksAcceptsOwnColorDemandIsHitCount()
        {
            Assert.AreEqual(ElementType.Door, (ElementType)2);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Door));
            Assert.IsTrue(ElementRules.Accepts(LeftHousedDoor, new ColorId(1)));
            Assert.IsFalse(ElementRules.Accepts(LeftHousedDoor, new ColorId(0)));
            Assert.AreEqual(20, ElementRules.HitDemand(LeftHousedDoor));
            Assert.IsTrue(ElementRules.HasColor(ElementType.Door));
            Assert.IsTrue(ElementRules.HasStoredHitCount(ElementType.Door));
        }

        // D31, D37: length = ceiling(length x hitsLeft / hitCount), at least 1 while hits are left, 0 at the end.
        [TestCase(10, 20, 20, 10, TestName = "DoorLength_AtStart_Full")]
        [TestCase(10, 10, 20, 5, TestName = "DoorLength_Half_Proportional")]
        [TestCase(10, 19, 20, 10, TestName = "DoorLength_NineAndAHalf_RoundsUp")]
        [TestCase(10, 11, 20, 6, TestName = "DoorLength_FiveAndAHalf_RoundsUp")]
        [TestCase(10, 1, 20, 1, TestName = "DoorLength_BeforeLastHit_One")]
        [TestCase(10, 0, 20, 0, TestName = "DoorLength_AfterLastHit_Zero")]
        [TestCase(10, 2, 3, 7, TestName = "DoorLength_HitCountSmallerThanLength_TwoThirds")]
        [TestCase(10, 1, 3, 4, TestName = "DoorLength_HitCountSmallerThanLength_OneThird")]
        [TestCase(1, 5, 9, 1, TestName = "DoorLength_OneCell_OneWhileHitsLeft")]
        public void DoorLength_Cases(int length, int hitsLeft, int hitCount, int expected)
        {
            Assert.AreEqual(expected, ElementRules.DoorLength(length, hitsLeft, hitCount));
        }

        [Test]
        public void DoorLength_LengthOrHitCountBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.DoorLength(0, 1, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.DoorLength(3, 1, 0));
        }

        // D37: the occupied Cells are the ones nearest the housing; Cells is ordered from the left or top end.
        [Test]
        public void DoorCellRange_EachHousingEnd_NearestCells()
        {
            Assert.AreEqual((0, 4), ElementRules.DoorCellRange(LeftHousedDoor, 4));
            Assert.AreEqual((6, 4), ElementRules.DoorCellRange(RightHousedDoor, 4));
            Assert.AreEqual((10, 0), ElementRules.DoorCellRange(RightHousedDoor, 0));
            Assert.Throws<System.ArgumentException>(() => ElementRules.DoorCellRange(PinkHardPixel, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.DoorCellRange(LeftHousedDoor, 11));
        }

        private static readonly BoardElement CyanPipe = new BoardElement(4, ElementType.Pipe, new ColorId(1), 0, 0, 3, 3, 15);

        // D38: a Pipe blocks every ray, is never hit (not even by its own Color), Hit Demand = capacity.
        [Test]
        public void Rules_Pipe_BlocksAcceptsNoneDemandIsCapacity()
        {
            Assert.AreEqual(ElementType.Pipe, (ElementType)3);
            Assert.AreEqual(3, ElementRules.PipeMinSize);
            Assert.AreEqual(8, ElementRules.PipeMaxSize);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Pipe));
            Assert.IsFalse(ElementRules.Accepts(CyanPipe, new ColorId(1)));
            Assert.IsFalse(ElementRules.Accepts(CyanPipe, new ColorId(0)));
            Assert.AreEqual(15, ElementRules.HitDemand(CyanPipe));
            Assert.IsTrue(ElementRules.HasColor(ElementType.Pipe));
            Assert.IsTrue(ElementRules.HasStoredHitCount(ElementType.Pipe));
        }

        private static readonly BoardElement Wall = new BoardElement(5, ElementType.Wall, null, 0, 0, 4, 2, 0);

        // D39: a Wall blocks every ray, accepts no Color, Hit Demand 0, and stores neither a Color nor a hit count.
        [Test]
        public void Rules_Wall_BlocksAcceptsNoneDemandZero()
        {
            Assert.AreEqual(ElementType.Wall, (ElementType)4);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Wall));
            Assert.IsFalse(ElementRules.Accepts(Wall, new ColorId(0)));
            Assert.IsFalse(ElementRules.Accepts(Wall, new ColorId(1)));
            Assert.AreEqual(0, ElementRules.HitDemand(Wall));
            Assert.IsFalse(ElementRules.HasColor(ElementType.Wall));
            Assert.IsFalse(ElementRules.HasStoredHitCount(ElementType.Wall));
        }

        // A 5-Cell Snake with one bend: head (2, 0), down to (2, 2), then left to the nest (0, 2).
        private static readonly BoardElement BentSnake = BoardElement.Snake(
            6, new ColorId(1), new[] { new Coord(2, 0), new Coord(2, 1), new Coord(2, 2), new Coord(1, 2), new Coord(0, 2) });

        // D44: a Snake blocks every ray and accepts its own Color, exactly like a Door; it has a Color but no stored hit count.
        [Test]
        public void Rules_Snake_BlocksAcceptsOwnColorNoStoredHitCount()
        {
            Assert.AreEqual(ElementType.Snake, (ElementType)5);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Snake));
            Assert.IsTrue(ElementRules.Accepts(BentSnake, new ColorId(1)));
            Assert.IsFalse(ElementRules.Accepts(BentSnake, new ColorId(0)));
            Assert.IsTrue(ElementRules.HasColor(ElementType.Snake));
            Assert.IsFalse(ElementRules.HasStoredHitCount(ElementType.Snake));
        }

        // D44: Hit Demand = path length, nest included.
        [Test]
        public void HitDemand_Snake_PathLengthNestIncluded()
        {
            Assert.AreEqual(5, ElementRules.HitDemand(BentSnake));
        }

        // D44: the Snake retracts from the head end, so with n Cells left the head is at index Count - n.
        [Test]
        public void SnakeHeadIndex_Lengths_CountsFromTheHeadEnd()
        {
            Assert.AreEqual(0, ElementRules.SnakeHeadIndex(BentSnake, 5));
            Assert.AreEqual(3, ElementRules.SnakeHeadIndex(BentSnake, 2));
            Assert.AreEqual(4, ElementRules.SnakeHeadIndex(BentSnake, 1), "only the nest is left");
            Assert.AreEqual(5, ElementRules.SnakeHeadIndex(BentSnake, 0));
            Assert.Throws<System.ArgumentException>(() => ElementRules.SnakeHeadIndex(LeftHousedDoor, 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.SnakeHeadIndex(BentSnake, 6));
        }

        private static readonly BoardElement Ice = new BoardElement(7, ElementType.Ice, null, 1, 1, 3, 2, 40);

        // D42: Ice blocks every ray, accepts no Color and has Hit Demand 0; it stores its count but no Color.
        [Test]
        public void Rules_Ice_BlocksAcceptsNoneDemandZeroStoresCount()
        {
            Assert.AreEqual(ElementType.Ice, (ElementType)6);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Ice));
            Assert.IsFalse(ElementRules.Accepts(Ice, new ColorId(0)));
            Assert.AreEqual(0, ElementRules.HitDemand(Ice));
            Assert.IsFalse(ElementRules.HasColor(ElementType.Ice));
            Assert.IsTrue(ElementRules.HasStoredHitCount(ElementType.Ice));
        }

        private static readonly BoardElement Plank = new BoardElement(3, ElementType.Plank, null, 0, 0, 4, 4, 4);

        // D56: a Plank blocks every ray, accepts no Color and has Hit Demand 0; it stores its count but no Color.
        [Test]
        public void Rules_Plank_BlocksAcceptsNoneDemandZeroStoresCount()
        {
            Assert.AreEqual(ElementType.Plank, (ElementType)7);
            Assert.IsTrue(ElementRules.BlocksRay(ElementType.Plank));
            Assert.IsFalse(ElementRules.Accepts(Plank, new ColorId(0)));
            Assert.AreEqual(0, ElementRules.HitDemand(Plank));
            Assert.IsFalse(ElementRules.HasColor(ElementType.Plank));
            Assert.IsTrue(ElementRules.HasStoredHitCount(ElementType.Plank));
        }

        // D46, D56: only Ice and the Plank lie over the Cube grid.
        [Test]
        public void SharesCellsWithCubes_OnlyIceAndPlank_True()
        {
            Assert.IsTrue(ElementRules.SharesCellsWithCubes(ElementType.Ice));
            Assert.IsTrue(ElementRules.SharesCellsWithCubes(ElementType.Plank));
            Assert.IsFalse(ElementRules.SharesCellsWithCubes(ElementType.HardPixel));
            Assert.IsFalse(ElementRules.SharesCellsWithCubes(ElementType.Wall));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.SharesCellsWithCubes((ElementType)99));
        }

        [Test]
        public void BlocksRay_UnknownType_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => ElementRules.BlocksRay((ElementType)99));
        }
    }
}
