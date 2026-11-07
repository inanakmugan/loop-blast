using LoopBlast.Runtime;
using NUnit.Framework;

namespace LoopBlast.Tests
{
    /// <summary>
    /// Module 28 sorting: element marks draw above the Cubes and neighbouring
    /// elements; counts above the Board, its marks, Board Keys and projectiles,
    /// but below the Conveyor Bots (and the Super Shooter flyover, a Bot), the
    /// HUD and the overlays.
    /// </summary>
    public sealed class ElementSortingTests
    {
        [Test]
        public void Sorting_Marks_AboveCubesIceAndDoorBars()
        {
            Assert.Greater(Layout.Sorting.DoorHousing, Layout.Sorting.Ice);
            Assert.Greater(Layout.Sorting.SnakeNest, Layout.Sorting.Plank);
            Assert.Greater(Layout.Sorting.DoorBar, Layout.Sorting.DoorHousing, "the bar comes out of the housing's slot");
            Assert.Greater(Layout.Sorting.SnakeBody, Layout.Sorting.SnakeNest, "the body comes out of the nest");
            Assert.Greater(Layout.Sorting.SnakeHead, Layout.Sorting.SnakeBody);
            Assert.Greater(Layout.Sorting.DoorBarFade, Layout.Sorting.DoorBar);
            Assert.Greater(Layout.Sorting.SurpriseMark, Layout.Sorting.SnakeHead);
            Assert.Greater(Layout.Sorting.SurpriseMark, Layout.Sorting.DoorBarFade);
            Assert.Greater(Layout.Sorting.Ice, Layout.Sorting.Board);
        }

        // Module 28 follow-up: the Door's dark edge is above everything it may overflow onto and below what it outlines.
        [Test]
        public void Sorting_DoorEdge_BetweenTheBoardAndTheDoor()
        {
            Assert.Greater(Layout.Sorting.DoorEdge, Layout.Sorting.Board);
            Assert.Greater(Layout.Sorting.DoorEdge, Layout.Sorting.Ice);
            Assert.Greater(Layout.Sorting.DoorEdge, Layout.Sorting.Plank);
            Assert.Greater(Layout.Sorting.DoorEdge, Layout.Sorting.IceShards);
            Assert.Less(Layout.Sorting.DoorEdge, Layout.Sorting.DoorHousing);
            Assert.Less(Layout.Sorting.DoorEdge, Layout.Sorting.DoorBar);
            Assert.Greater(Layout.Sorting.Board, Layout.Sorting.GateTrays);
            Assert.Greater(Layout.Sorting.Board, Layout.Sorting.BoardShadow);
        }

        // Module 28 third follow-up: a Hard Pixel's edge lies under its body and the Cubes, above every shadow and the
        // gate's Trays, on an order of its own so all edges batch.
        [Test]
        public void Sorting_HardPixelEdge_UnderTheBoardAboveTheShadows()
        {
            Assert.Less(Layout.Sorting.HardPixelEdge, Layout.Sorting.Board);
            Assert.Greater(Layout.Sorting.HardPixelEdge, Layout.Sorting.BoardShadow);
            Assert.Greater(Layout.Sorting.HardPixelEdge, Layout.Sorting.GateTrays);
        }

        [Test]
        public void Sorting_Counts_AboveMarksKeysAndProjectiles()
        {
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.SurpriseMark);
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.PopCube);
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.RefillFlight);
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.BoardKey);
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.ProjectileGlow);
            Assert.Greater(Layout.Sorting.ElementText, Layout.Sorting.ProjectileGlowCore);
            Assert.Greater(Layout.Sorting.ProjectileGlowCore, Layout.Sorting.ProjectileGlow);
            Assert.Greater(Layout.Sorting.BoardKey, Layout.Sorting.SurpriseMark);
        }

        [Test]
        public void Sorting_Counts_BelowConveyorBotsHudAndOverlays()
        {
            Assert.Less(Layout.Sorting.ElementText, Layout.Sorting.Bots, "Conveyor Bots and the Super Shooter flyover draw as one unit at Bots");
            Assert.Less(Layout.Sorting.ElementText, Layout.Sorting.Hud);
            Assert.Less(Layout.Sorting.ElementText, Layout.Sorting.Overlay);
            Assert.Greater(Layout.Sorting.Keys, Layout.Sorting.Bots, "a flying Key still lands over its Lock");
        }
    }
}
