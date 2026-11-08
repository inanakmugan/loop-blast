using LoopBlast.Core;
using LoopBlast.Runtime;
using NUnit.Framework;
using static LoopBlast.Tests.SimTestHelpers;

namespace LoopBlast.Tests
{
    /// <summary>BoardRenderer's level-sized pools (R8, Module 30): nothing is created during play.</summary>
    public sealed class BoardRendererTests
    {
        // No Pipe: no refill flight sprite.
        [Test]
        public void RefillFlightPoolSize_NoPipe_Zero()
        {
            Assert.AreEqual(0, BoardRenderer.RefillFlightPoolSize(Level001()));
        }

        // A Pipe of capacity 5 over a row of 10 Cubes of its Colour: no more flights than its capacity.
        [Test]
        public void RefillFlightPoolSize_SmallCapacity_CapacityBounds()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 3, 0, 5).Build();

            Assert.AreEqual(5, BoardRenderer.RefillFlightPoolSize(level));
        }

        // A large capacity over few Cubes of its Colour: at most one flight per such Cell.
        [Test]
        public void RefillFlightPoolSize_LargeCapacity_CellsBound()
        {
            var level = new LevelBuilder().WithPipe(LevelBuilder.A, 3, 0, 500).Build();
            var cells = 0;
            for (var y = 0; y < level.Board.Height; y++)
            {
                for (var x = 0; x < level.Board.Width; x++)
                {
                    var color = level.Board[x, y];
                    cells += color.HasValue && color.Value.Equals(LevelBuilder.A) ? 1 : 0;
                }
            }

            Assert.AreEqual(cells, BoardRenderer.RefillFlightPoolSize(level));
        }

        // The shipped Pipe levels get the sizes reported for Module 30.
        [TestCase("dev_pipe_sizes", 82)]
        [TestCase("dev_big40_elements", 82)]
        [TestCase("level_020", 62)]
        [TestCase("dev_perf", 8)]
        public void RefillFlightPoolSize_ShippedLevel_ReportedSize(string name, int size)
        {
            Assert.AreEqual(size, BoardRenderer.RefillFlightPoolSize(ShippedLevel(name)));
        }
    }
}
